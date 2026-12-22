using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A point of a lane's list in an appearance (<see cref="SetKind.Points" />): its bar from 1 and its beat from 1 in quarters
///     within the appearance, its adjustment, added to an additive kind and a factor of a multiplicative one, and whether it
///     glides to it from the point before.
/// </summary>
public sealed record LanePoint(int Bar, double Beat, double Value, bool Glide);

/// <summary>
///     The lanes' points landed on the song (<c>plans/track-editor/daw.md</c> §5): each lane's lists, an appearance's own or its
///     section's for every appearance (<see cref="SongSets.PointsAt" />), one more layer of the lane's kind, "Points", joined by
///     the kind's own aggregate and clamped to the lane's domain. Every appearance starts unadjusted; a point holds to the next
///     or to the appearance's end, a glide reaching it in 16ths from the point before or the appearance's start, a straight line on
///     the lane's axis, and a point past its bar's or its appearance's end, or at another's place, is not applied, said on its list. A landing draws nothing, and leaves a song given no points
///     as it was.
/// </summary>
internal static class LanePoints
{
    /// <summary>How far apart a glide's steps are, in beats: a 16th.</summary>
    private const double GlideStep = 0.25;

    /// <summary>The layer the points are, as the states read from it record it.</summary>
    private const string LayerName = "Points";

    /// <summary>The song's lanes' points, its tempo's and its fade's, on its timeline before the notes, which every stage after reads as played.</summary>
    internal static SongDraft Song(SongDecisions song, SongDraft draft) => Land(song, draft, LaneLanding.Song);

    /// <summary>The mix filter's points, on the timeline its stage wrote (<see cref="MixFilter" />).</summary>
    internal static SongDraft Mix(SongDecisions song, SongDraft draft) => Land(song, draft, LaneLanding.Mix);

    private static SongDraft Land(SongDecisions song, SongDraft draft, LaneLanding landing)
    {
        var map = song.Form.Map;
        ImmutableArray<LaneEntry> lanes = [..LaneEntries.All.Where(x => x.Landing == landing && x.NoPoints is null)];
        // each lane's adjustment where it changes, and each list's points left out
        var steps = lanes.ToDictionary(x => x, _ => new SortedDictionary<double, double>());
        var left = new List<(Set List, string Reason, int Points)>();
        foreach (var list in Placed(song, lanes, left))
            Steps(steps[list.Lane], map.Sections[list.Index], list.Fit, list.Lane.Kind.Aggregation == Aggregation.Multiplicative);

        if (steps.Values.All(x => x.Count == 0) && left.Count == 0)
            return draft;

        var common = draft.Timeline.CommonStateTimelineMap;
        var layers = lanes.Where(x => steps[x].Count > 0)
            .Select(x => (Kind: Kind(x), Layer: Layer(Kind(x), common.GetStateTimeline(Kind(x)), [..steps[x].Select(s => (s.Key, s.Value))], x.Domain!.Value, map.Duration)))
            .ToArray();
        return draft with
        {
            Timeline = draft.Timeline.MergeStateTimelineMap(layers.Select(x => (IStateTimeline)x.Layer).ToStateTimelineMap(map.Duration)),
            Unadjusted = draft.Unadjusted.SetItems(layers.Select(x => KeyValuePair.Create((IStateKind)x.Kind, (IStateTimeline)common.GetStateTimeline(x.Kind)))),
            NotApplied = [..draft.NotApplied, ..NotApplied(left)]
        };
    }

    /// <summary>
    ///     The parts' lanes' points, on the notes as their expression left them (<c>plans/track-editor/daw.md</c> §5): each note in
    ///     a point's span adjusted where its lane's kind plays on it, by the kind's own aggregate, clamped to the lane's domain, the
    ///     timing's milliseconds turned into beats at the tempo where the note plays. A note doubling another part's line takes
    ///     that part's points of a lane that follows the line, at its own place, and its own part's of a lane of its sound; a
    ///     vibrato given a note that sings none shakes at its section's drawn rate and wait. The ending's notes, which play in the
    ///     sound their part last played in (<see cref="Expression" />), take the adjustment of its sound its last note before them
    ///     took. A list where no note of its part from its first point on takes it is not applied, with why.
    /// </summary>
    internal static SongDraft Notes(SongDecisions song, SongDraft draft)
    {
        var map = song.Form.Map;
        ImmutableArray<LaneEntry> lanes = [..LaneEntries.All.Where(x => x.Landing == LaneLanding.Notes && x.NoPoints is null)];
        var left = new List<(Set List, string Reason, int Points)>();
        var placed = Placed(song, lanes, left).ToArray();
        if (placed.Length == 0 && left.Count == 0)
            return draft;

        // each lane's adjustment of each part where it changes, as its places and its values in order
        var steps = new Dictionary<(LaneEntry Lane, TrackRole Part), SortedDictionary<double, double>>();
        foreach (var list in placed)
        {
            var key = (list.Lane, list.Part ?? throw new InvalidOperationException($"{list.List.Choice} names no part."));
            Steps(steps.TryGetValue(key, out var made) ? made : steps[key] = new SortedDictionary<double, double>(), map.Sections[list.Index], list.Fit,
                list.Lane.Kind.Aggregation == Aggregation.Multiplicative);
        }
        var adjustments = steps.ToDictionary(x => x.Key, x => (Positions: x.Value.Keys.ToArray(), Values: x.Value.Values.ToArray()));
        // the adjustment a part's lane makes at a position, none before its first step
        double At(LaneEntry lane, TrackRole part, double position)
        {
            if (!adjustments.TryGetValue((lane, part), out var adjustment))
                return Neutral(lane.Kind);
            var index = Array.BinarySearch(adjustment.Positions, position + TimelineItem.Tolerance);
            index = index >= 0 ? index : ~index - 1;
            return index >= 0 ? adjustment.Values[index] : Neutral(lane.Kind);
        }

        var holds = draft.Holds(song);
        var tempo = draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo);
        var definitions = song.Tracks.Definitions;
        var notes = SongStages.NotesOf(draft);
        // whether a lane's kind plays on a note: on every note, the band's hits but where it spares them, where it is off its
        // default, or always; a doubled note of a lane that follows the line its source's
        bool Plays(LaneEntry lane, TimelineItem<RealizedNote> note) => lane.Plays switch
        {
            LanePlays.EveryNote => !(lane.SparesHits && Pocket.Anchored(holds, note.Position)),
            LanePlays.OffDefault => !note.Value.State.GetState(lane.Kind).IsDefault,
            _ => true
        };
        TrackRole Whose(LaneEntry lane, TrackRole role, RealizedNote note) =>
            lane.Follows == LaneFollows.Line && note.State.GetStateValue(CompositionStateKinds.Doubled) is var source and > 0 ? (TrackRole)(source - 1) : role;

        // the lanes of the sound the ending's notes take from the last note before them, as their expression copies it
        ImmutableArray<LaneEntry> steady = [..lanes.Where(x => x.Follows == LaneFollows.Sound && Expression.IsSteady(x.Kind))];
        var result = notes.ToBuilder();
        foreach (var (track, timeline) in notes)
        {
            var role = definitions[track].Role;
            var program = definitions[track] is PitchInstrumentTrack pitched ? pitched.InstrumentCode : -1;
            // what each steady lane adjusted the last note before the ending by
            var last = steady.ToDictionary(x => x, x => Neutral(x.Kind));
            result[track] = EventTimeline.Create(timeline.Duration, timeline.Select(note =>
            {
                var played = note.Value;
                var beat = Meter.SecondsPerBeat(tempo.GetEffectiveValueAt(note.Position));
                var ending = note.Position >= map.Ending.Start - TimelineItem.Tolerance;
                foreach (var lane in lanes)
                {
                    var by = ending && last.TryGetValue(lane, out var before) ? before : At(lane, Whose(lane, role, played), note.Position);
                    var plays = Plays(lane, note);
                    if (!ending && last.ContainsKey(lane))
                        last[lane] = plays ? by : Neutral(lane.Kind);
                    if (by == Neutral(lane.Kind) || !plays)
                        continue;
                    // in the kind's unit, the timing's milliseconds at the tempo where the note plays
                    var milliseconds = lane.Conversion == LaneConversion.MillisecondsToBeats ? 1000 * beat : 1;
                    var made = LaneEntries.NumberOf(played.State.GetState(lane.Kind).Value)!.Value * milliseconds;
                    var joined = lane.Kind.Aggregation switch
                    {
                        Aggregation.Additive => made + by,
                        Aggregation.Multiplicative => made * by,
                        _ => throw new InvalidOperationException($"{lane.Kind.Name} is neither added to nor multiplied, which no point adjusts.")
                    };
                    // within the domain, or no farther from it than the note was, so that a point never moves it against its own way
                    var (lowest, highest) = lane.Domain!.Value;
                    var value = Math.Clamp(joined, Math.Min(lowest, made), Math.Max(highest, made)) / milliseconds;
                    // a vibrato given a note that sings none at its section's drawn rate and the wait the note leaves
                    if (lane.Kind == CompositionStateKinds.Vibrato && played.State.GetStateValue(CompositionStateKinds.VibratoRate) <= 0 && value > 0
                        && map.PlayingAt(note.Position) is { Index: var index })
                    {
                        var plan = draft.Expression ?? throw new InvalidOperationException("A vibrato's points are landed before its expression is chosen.");
                        played = played with
                        {
                            State = Expression.Timed(played.State, plan.Parts[track].Sections[index].Vibrato.Rate, played.Duration * beat, 0.5 * beat,
                                InstrumentsOverTime.ProgramOf(played.State, program))
                        };
                    }
                    played = With(played, lane.Kind, value);
                }

                return ReferenceEquals(played, note.Value) ? note : played.ToTimelineItem(note.Position);
            }));
        }

        // a list no note of its part takes in an appearance from its first point on, said with why
        foreach (var list in placed.Where(x => x.Fit.Length > 0))
        {
            var span = map.Sections[list.Index];
            var first = list.Fit[0].Position;
            var part = list.Part!.Value;
            var where = Appearance(song, list.Index, list.List.Appearance is null);
            var name = SongDescriptions.PartName(part);
            // a part the song leaves out said where the song is decided
            var all = definitions.Where(x => x.Value.Role == part && notes.ContainsKey(x.Key)).SelectMany(x => notes[x.Key]).ToArray();
            if (all.Length == 0)
                continue;
            var inSpan = all.Where(x => x.IsWithin(span.Start, span.End)).ToArray();
            var fromFirst = inSpan.Where(x => x.Position >= first - TimelineItem.Tolerance).ToArray();
            var doubled = inSpan.Select(x => x.Value.State.GetStateValue(CompositionStateKinds.Doubled)).Where(x => x > 0).ToArray();
            var source = doubled.Length == 0 ? null : SongDescriptions.PartName((TrackRole)(doubled.GroupBy(x => x).MaxBy(x => x.Count())!.Key - 1));
            string? reason = inSpan.Length == 0 ? $"the {name} plays no note in {where}"
                : fromFirst.Length == 0 ? $"the {name} plays no note in {where} from the list's first point on"
                : fromFirst.Any(x => Whose(list.Lane, part, x.Value) == part && Plays(list.Lane, x)) ? null
                : list.Lane.Follows == LaneFollows.Line && doubled.Length == inSpan.Length
                    ? $"the {name} doubles the {source} in {where}; its notes follow the {source}'s"
                    : list.Lane.Plays == LanePlays.OffDefault ? $"no {list.Lane.Label.ToLowerInvariant()} plays in {where}"
                    : $"every note of the {name} in {where} is one of the band's hits, which keep their place";
            // and a sweep where the part is played twice, which plays none
            if (reason is null && list.Lane.NotForDoubled && definitions.First(x => x.Value.Role == part).Value is PitchInstrumentTrack twice
                && DoubleTracking.PlaysTwice(part, twice.InstrumentCode, all.Select(x => x.Value)))
                reason = $"the {name} is played twice, from side to side, which sweeps no pan";
            if (reason is not null)
                left.Add((list.List, reason, SongSets.PointsOf(list.List.Option!, list.Lane.Kind.Aggregation == Aggregation.Additive)!.Value.Length));
        }

        return draft with { Notes = result.ToImmutable(), UnadjustedNotes = placed.Length == 0 ? draft.UnadjustedNotes : notes, NotApplied = [..draft.NotApplied, ..NotApplied(left)] };
    }

    /// <summary>A note with a kind's value, a whole number's rounded, its velocity's sum through <see cref="RealizedNote.WithVelocity" />.</summary>
    private static RealizedNote With(RealizedNote note, IStateKind kind, double value) => kind switch
    {
        _ when kind == StateKinds.Velocity => note.WithVelocity(value),
        StateKind<double> number => note with { State = note.State.With(number, value) },
        StateKind<int> whole => note with { State = note.State.With(whole, (int)Math.Round(value)) },
        _ => throw new InvalidOperationException($"{kind.Name} is no number a point adjusts.")
    };

    /// <summary>
    ///     Each appearance's lists of the lanes given, in the song's order, each lane's in its name's, with the points that fit in
    ///     it placed in the song, in order; those past their bar's or the appearance's end, or at another's place, said on their
    ///     lists.
    /// </summary>
    private static IEnumerable<(LaneEntry Lane, TrackRole? Part, int Index, Set List, ImmutableArray<(double Position, LanePoint Point)> Fit)> Placed(SongDecisions song,
        ImmutableArray<LaneEntry> lanes, List<(Set List, string Reason, int Points)> left)
    {
        var map = song.Form.Map;
        for (var index = 0; index < map.Sections.Length; index++)
        {
            var span = map.Sections[index];
            foreach (var (choice, list) in song.Sets.PointsAt(song.KeyOf(span.SectionId), song.AppearancesAt[index]).OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                if (LaneEntries.OfChoice(choice) is not var (lane, part) || !lanes.Contains(lane))
                    continue;
                var points = SongSets.PointsOf(list.Option!, lane.Kind.Aggregation == Aggregation.Additive)
                             ?? throw new InvalidOperationException($"{list.Choice}'s points {list.Option} were not checked.");
                // in order of the list, each where it falls; one past its bar, its appearance's end or another's place not applied
                var placed = points.Select(x => (Point: x, Position: span.Start + (x.Bar - 1) * span.Meter.BarDuration + x.Beat - 1)).ToArray();
                var pastBar = placed.Where(x => x.Point.Beat - 1 >= span.Meter.BarDuration - TimelineItem.Tolerance).ToArray();
                var pastEnd = placed.Except(pastBar).Where(x => x.Position >= span.End - TimelineItem.Tolerance).ToArray();
                var kept = placed.Except(pastBar).Except(pastEnd).ToArray();
                var fit = kept.DistinctBy(x => Math.Round(x.Position, 9)).OrderBy(x => x.Position).ToArray();
                var where = Appearance(song, index, list.Appearance is null);
                left.AddRange(new[] { (pastBar.Length, $"past its bar's end in {where}"), (pastEnd.Length, $"past {where}'s end"), (kept.Length - fit.Length, $"at another point's place in {where}") }
                    .Where(x => x.Item1 > 0).Select(x => (list, $"{x.Item1} of {placed.Length} points {x.Item2}", x.Item1)));
                yield return (lane, part, index, list, [..fit.Select(x => (x.Position, x.Point))]);
            }
        }
    }

    /// <summary>
    ///     The lists' points left out, each list's reasons in one, said on the list, with how many of its points they leave out, all
    ///     of them at most, a list an appearance leaves out whole counted whole however many of its points another left out.
    /// </summary>
    private static IEnumerable<NotApplied> NotApplied(IEnumerable<(Set List, string Reason, int Points)> left) =>
        left.GroupBy(x => x.List).Select(x => new NotApplied("set", string.Join("; ", x.Select(r => r.Reason).Distinct()))
        {
            Section = x.Key.Section.Value, Choice = x.Key.Choice, Part = LaneEntries.OfChoice(x.Key.Choice)?.Part is { } part ? SongSets.NameOfPart(part) : null,
            Appearance = x.Key.Appearance,
            Points = Math.Min(x.Sum(r => r.Points), SongSets.PointsOf(x.Key.Option!, LaneEntries.OfChoice(x.Key.Choice)!.Value.Entry.Kind.Aggregation == Aggregation.Additive)!.Value.Length)
        });

    /// <summary>
    ///     An appearance as a list's points left out in it are said: "the chorus" for its own list, and for its section's list
    ///     for every appearance the one that left them out, "the 2nd chorus".
    /// </summary>
    private static string Appearance(SongDecisions song, int index, bool every)
    {
        var role = song.Structure.Roles[song.Form.Map.Sections[index].SectionId];
        var name = role == SectionRole.Free ? "section" : SongDescriptions.RoleName(role).ToLowerInvariant();
        if (!every)
            return role == SectionRole.Free ? "its section" : $"the {name}";
        var nth = song.Form.Map.TimesBefore(index) + 1;
        var ordinal = $"{nth}{(nth % 100 is 11 or 12 or 13 ? "th" : (nth % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" })}";
        return role == SectionRole.Free ? $"its section's {ordinal} appearance" : $"the {ordinal} {name}";
    }

    /// <summary>A lane's kind, a number's; a kind of another value fails, as no lane adjusts it.</summary>
    private static StateKind<double> Kind(LaneEntry lane) =>
        lane.Kind as StateKind<double> ?? throw new InvalidOperationException($"{lane.Name}'s kind {lane.Kind.Name} is no number a point adjusts.");

    /// <summary>The adjustment that changes nothing, 0 added or 1 multiplied: the kind's own default.</summary>
    private static double Neutral(IStateKind kind) => kind.Aggregation switch
    {
        Aggregation.Additive => 0,
        Aggregation.Multiplicative => 1,
        _ => throw new InvalidOperationException($"{kind.Name} is neither added to nor multiplied, which no point adjusts.")
    };

    /// <summary>
    ///     An appearance's adjustment where it changes, written into a lane's: unadjusted from its start, each point held to the
    ///     next, a glide reaching it in 16ths from the point before or the start, and unadjusted again from its end. A glide is a
    ///     straight line on its lane's axis: an added adjustment's even steps, a factor's even ratios.
    /// </summary>
    /// <param name="points">The points that fit in it, in order, each at its place in the song.</param>
    /// <param name="multiplies">Whether the lane's adjustment is a factor, its neutral 1 and its glide's steps ratios, rather than added, its neutral 0.</param>
    private static void Steps(SortedDictionary<double, double> steps, SectionSpan span, ImmutableArray<(double Position, LanePoint Point)> points, bool multiplies)
    {
        var (from, value) = (span.Start, multiplies ? 1.0 : 0.0);
        foreach (var (position, point) in points)
        {
            if (point.Glide)
                for (var at = from + GlideStep; at < position - TimelineItem.Tolerance; at += GlideStep)
                {
                    var share = (at - from) / (position - from);
                    steps[at] = multiplies ? value * Math.Pow(point.Value / value, share) : value + (point.Value - value) * share;
                }
            steps[position] = point.Value;
            (from, value) = (position, point.Value);
        }

        steps[span.End] = multiplies ? 1 : 0;
    }

    /// <summary>
    ///     A lane's layer of points: the adjustment where it changes, and wherever the kind's value as made changes under it,
    ///     joined by the kind's own aggregate, its result clamped to the lane's domain, the layer then the clamped difference
    ///     from the value as made; so that a fade where the value is 0 stays 0, and an adjustment that changes nothing writes
    ///     nothing.
    /// </summary>
    /// <param name="unadjusted">The kind's value as the stages before made it.</param>
    /// <param name="adjustment">The adjustment where it changes, in order.</param>
    /// <param name="domain">The least and the most the kind's value may come to.</param>
    internal static StateTimeline<double> Layer(StateKind<double> kind, StateTimeline<double> unadjusted, ImmutableArray<(double Position, double Value)> adjustment,
        (double Lowest, double Highest) domain, double duration)
    {
        var neutral = Neutral(kind);
        var adds = kind.Aggregation == Aggregation.Additive;
        var positions = adjustment.Select(x => x.Position)
            .Concat(unadjusted.Positions.Where(x => x > adjustment[0].Position && x < adjustment[^1].Position))
            .Distinct().Order();
        var items = positions.Select(position =>
        {
            var by = adjustment.Last(x => x.Position <= position).Value;
            var made = unadjusted.GetEffectiveValueAt(position);
            var joined = adds ? made + by : made * by;
            var clamped = Math.Clamp(joined, domain.Lowest, domain.Highest);
            // as adjusted where its result is within the domain, the clamped difference where not, and none where the value
            // multiplied is none
            var layer = by == neutral || clamped == joined ? by : adds ? clamped - made : made == 0 ? neutral : clamped / made;
            return layer.ToTimelineItem(position);
        });
        return StateTimeline.Create(duration, kind, items).WithLayer(LayerName);
    }
}

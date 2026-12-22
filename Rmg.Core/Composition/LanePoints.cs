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
///     The song's ends as a point list meets them (<c>plans/track-editor/daw.md</c> §5, the brackets): its intro's kind and whether
///     it plays time before the first section, its ending's kind and whether it plays a final chord, recorded as the form makes
///     them (<see cref="TracePoints.SongEnds" />), for an edit to draw lists into the brackets the song has.
/// </summary>
public sealed record SongEnds(IntroKind Intro, bool IntroTakesTime, EndingKind Ending, bool HasFinalChord)
{
    /// <summary>A song's ends as its map plays them.</summary>
    public static SongEnds Of(SongMap map) => new(map.Intro.Kind, map.Origin > TimelineItem.Tolerance, map.Ending.Kind, map.Ending.Duration > TimelineItem.Tolerance);

    /// <summary>
    ///     Why a lane's list in a bracket plays nowhere, none where it plays: an intro of no time of its own, a cold start's; an
    ///     intro of entries, which plays as the first section, its window before it playing that section's lists; the hook
    ///     intro's tempo, swing and parts, which it plays as its chorus; an ending of no final chord, a fade's or an open one's.
    /// </summary>
    public string? NotTaken(Bracket bracket, LaneEntry lane, TrackRole? part) => bracket switch
    {
        Bracket.Intro when Intro == IntroKind.Entries => "the intro plays as the first section: its points are its",
        Bracket.Intro when !IntroTakesTime => "the song has no intro now",
        Bracket.Intro when Intro == IntroKind.Hook && part is not null => "the hook intro plays its chorus's",
        Bracket.Intro when Intro == IntroKind.Hook && (lane.Kind == StateKinds.Tempo || lane.Kind == StateKinds.SwingDelay) => $"the hook intro plays its chorus's {lane.Label.ToLowerInvariant()}",
        Bracket.Ending when !HasFinalChord => "the song has no final chord now",
        _ => null
    };
}

/// <summary>
///     The lanes' points landed on the song (<c>plans/track-editor/daw.md</c> §5): each lane's lists, an appearance's own or its
///     section's for every appearance (<see cref="SongSets.PointsAt" />), one more layer of the lane's kind, "Points", joined by
///     the kind's own aggregate and clamped to the lane's domain. Every appearance starts unadjusted; a point holds to the next
///     or to the appearance's end, a glide reaching it in 16ths from the point before or the appearance's start, a straight line on
///     the lane's axis, and a point past its bar's or its appearance's end, or at another's place, is not applied, said on its list.
///     The intro and the ending's final chord take lists of their own (<see cref="Bracket" />), placed as an appearance's, but
///     for the hook intro's tempo, swing and parts, which it plays as its chorus, its swing's lists over it too; an intro of
///     entries plays as the first section, its window before it the first section's lists. The swing's points play where the song
///     swings pairs alone, each at its pair's start and a glide stepped from pair to pair, so that every pair is swung as one, its
///     ends on the beat. A landing draws nothing, and leaves a song given no points as it was.
/// </summary>
internal static class LanePoints
{
    /// <summary>How far apart a glide's steps are, in beats: a 16th.</summary>
    private const double GlideStep = 0.25;

    /// <summary>Why a swing list plays nowhere where the meter holds none of the pairs the song swings, as the view tells it too (<see cref="LaneView.NoPairs" />).</summary>
    internal const string NoPairs = "no pair swings there, as its meter groups its notes otherwise";

    /// <summary>The layer the points are, as the states read from it record it.</summary>
    private const string LayerName = "Points";

    /// <summary>The song's lanes' points, its tempo's, its swing's and its fade's, on its timeline before the notes, which every stage after reads as played.</summary>
    internal static SongDraft Song(SongDecisions song, SongDraft draft) => Land(song, draft, LaneLanding.Song);

    /// <summary>The mix filter's points, on the timeline its stage wrote (<see cref="MixFilter" />).</summary>
    internal static SongDraft Mix(SongDecisions song, SongDraft draft) => Land(song, draft, LaneLanding.Mix);

    private static SongDraft Land(SongDecisions song, SongDraft draft, LaneLanding landing)
    {
        var map = song.Form.Map;
        ImmutableArray<LaneEntry> lanes = [..LaneEntries.All.Where(x => x.Landing == landing)];
        // each lane's adjustment where it changes, and each list's points left out
        var steps = lanes.ToDictionary(x => x, _ => new SortedDictionary<double, double>());
        var left = new List<(Set List, string Reason, int Points)>();
        foreach (var list in Placed(song, lanes, left))
            Steps(steps[list.Lane], list.Span, list.Fit, list.Lane.Kind.Aggregation == Aggregation.Multiplicative, list.Pairs);

        if (steps.Values.All(x => x.Count == 0) && left.Count == 0)
            return draft;

        var common = draft.Timeline.CommonStateTimelineMap;
        var layers = lanes.Where(x => steps[x].Count > 0)
            .Select(x => (Kind: Kind(x), Layer: Layer(Kind(x), common.GetStateTimeline(Kind(x)), [..steps[x].Select(s => (s.Key, s.Value))], x.In(song.Swing).Domain!.Value, map.Duration)))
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
    ///     took, and the ending's own list's on top of it, so that a list there adds to what the chord carries. A list where no
    ///     note of its part from its first point on takes it is not applied, with why.
    /// </summary>
    internal static SongDraft Notes(SongDecisions song, SongDraft draft)
    {
        var map = song.Form.Map;
        ImmutableArray<LaneEntry> lanes = [..LaneEntries.All.Where(x => x.Landing == LaneLanding.Notes)];
        var left = new List<(Set List, string Reason, int Points)>();
        var placed = Placed(song, lanes, left).ToArray();
        if (placed.Length == 0 && left.Count == 0)
            return draft;

        // each lane's adjustment of each part where it changes, as its places and its values in order
        var steps = new Dictionary<(LaneEntry Lane, TrackRole Part), SortedDictionary<double, double>>();
        foreach (var list in placed)
        {
            var key = (list.Lane, list.Part ?? throw new InvalidOperationException($"{list.List.Choice} names no part."));
            Steps(steps.TryGetValue(key, out var made) ? made : steps[key] = new SortedDictionary<double, double>(), list.Span, list.Fit,
                list.Lane.Kind.Aggregation == Aggregation.Multiplicative, list.Pairs);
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
                    // the ending's own adjustment on what its notes carry from before it
                    var at = At(lane, Whose(lane, role, played), note.Position);
                    var by = ending && last.TryGetValue(lane, out var before) ? Joined(lane.Kind, before, at) : at;
                    var plays = Plays(lane, note);
                    if (!ending && last.ContainsKey(lane))
                        last[lane] = plays ? by : Neutral(lane.Kind);
                    if (by == Neutral(lane.Kind) || !plays)
                        continue;
                    // in the kind's unit, the timing's milliseconds at the tempo where the note plays
                    var milliseconds = lane.Conversion == LaneConversion.MillisecondsToBeats ? 1000 * beat : 1;
                    var made = LaneEntries.NumberOf(played.State.GetState(lane.Kind).Value)!.Value * milliseconds;
                    var joined = Joined(lane.Kind, made, by);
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
        foreach (var list in placed.Where(x => x.Fit.Length > 0 && !x.Quoted))
        {
            var span = list.Span;
            var first = list.Fit[0].Position;
            var part = list.Part!.Value;
            var where = list.Where;
            var name = SongDescriptions.PartName(part);
            // a part the song leaves out said where the song is decided, but in a bracket, of no section, said here
            var all = definitions.Where(x => x.Value.Role == part && notes.ContainsKey(x.Key)).SelectMany(x => notes[x.Key]).ToArray();
            if (all.Length == 0 && list.Bracket is null)
                continue;
            if (song.Absent.Contains(part))
            {
                left.Add((list.List, $"the song has no {name}", SongSets.PointsOf(list.List.Option!, list.Lane.Kind.Aggregation == Aggregation.Additive)!.Value.Length));
                continue;
            }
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
    ///     Each appearance's lists of the lanes given, and each bracket's, the intro's first and the ending's last, in the song's
    ///     order, each lane's in its name's, with the span its points are placed in, its words, and the points that fit in it
    ///     placed in the song, in order; those past their bar's or the span's end, or at another's place, said on their lists, and
    ///     a list in a bracket the song does not play there (<see cref="SongEnds.NotTaken" />), or of its swing where no pair
    ///     swings, said whole; the swing's points each at the start of the pair it falls in, with the span's pairs' starts, which
    ///     its glides step at. An intro of entries' window before the first section plays the first section's lists as it plays its
    ///     bars, quoted, and a hook intro its chorus's of its swing, its notes quoted with their own: those that fall past it left
    ///     out unsaid, as the section plays them.
    /// </summary>
    private static IEnumerable<(LaneEntry Lane, TrackRole? Part, SectionSpan Span, string Where, Bracket? Bracket, bool Quoted, Set List, ImmutableArray<(double Position, LanePoint Point)> Fit,
            ImmutableArray<double>? Pairs)>
        Placed(SongDecisions song, ImmutableArray<LaneEntry> lanes, List<(Set List, string Reason, int Points)> left)
    {
        var map = song.Form.Map;
        var ends = SongEnds.Of(map);
        var brackets = Brackets(map);
        ImmutableDictionary<string, Set> ListsAt(int index) => song.Sets.PointsAt(song.KeyOf(map.Sections[index].SectionId), song.AppearancesAt[index]);
        // an intro that plays as a section, a hook's of its swing's lists alone
        var intro = map.Origin > TimelineItem.Tolerance ? map.PlayingAt(0) : null;
        var swing = LaneEntries.ChoiceOf(LaneEntries.Of("swing"), null);
        IEnumerable<(Bracket? Bracket, bool Quoted, int Index, SectionSpan? Span, string Words, ImmutableDictionary<string, Set> Lists)> places =
        [
            (Bracket.Intro, false, -1, brackets.Intro?.Span, brackets.Intro?.Words ?? "the intro", song.Sets.PointsIn(Bracket.Intro)),
            ..intro is { } play
                ? [((Bracket?)null, true, play.Index, (SectionSpan?)play.Span, "", ListsAt(play.Index).Where(x => map.Intro.Kind != IntroKind.Hook || x.Key == swing).ToImmutableDictionary())]
                : Array.Empty<(Bracket?, bool, int, SectionSpan?, string, ImmutableDictionary<string, Set>)>(),
            ..map.Sections.Select((span, index) => ((Bracket?)null, false, index, (SectionSpan?)span, "", ListsAt(index))),
            (Bracket.Ending, false, map.Sections.Length, brackets.Ending, "the ending", song.Sets.PointsIn(Bracket.Ending))
        ];
        foreach (var (bracket, quoted, index, span, words, lists) in places)
        {
            foreach (var (choice, list) in lists.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                if (LaneEntries.OfChoice(choice) is not var (lane, part) || !lanes.Contains(lane))
                    continue;
                var points = SongSets.PointsOf(list.Option!, lane.Kind.Aggregation == Aggregation.Additive)
                             ?? throw new InvalidOperationException($"{list.Choice}'s points {list.Option} were not checked.");
                var where = bracket is null ? Appearance(song, index, list.Appearance is null) : words;
                ImmutableArray<double>? pairs = lane.Plays == LanePlays.SwingsPairs ? span is { } over && song.Swing.Delay > 0 ? PairsOver(map, over, song.Swing.Period) : [] : null;
                // a bracket the song does not play, an intro of entries, and the hook intro's tempo, swing and parts, which it plays
                // as its chorus; and the swing where the song swings no pairs, or the meter there holds none
                var why = (bracket is { } at ? ends.NotTaken(at, lane, part) : null)
                          ?? (pairs is not { IsEmpty: true } ? null : song.Swing.Delay > 0 ? NoPairs : "the song does not swing");
                if (why is { } whole)
                {
                    left.Add((list, whole, points.Length));
                    continue;
                }
                var within = span ?? throw new InvalidOperationException($"{list.Choice} in {words} has no span to be placed in.");
                // in order of the list, each where it falls; one past its bar, its span's end or another's place not applied
                var placed = points.Select(x => (Point: x, Position: within.Start + (x.Bar - 1) * within.Meter.BarDuration + x.Beat - 1)).ToArray();
                var pastBar = placed.Where(x => x.Point.Beat - 1 >= within.Meter.BarDuration - TimelineItem.Tolerance).ToArray();
                var pastEnd = placed.Except(pastBar).Where(x => x.Position >= within.End - TimelineItem.Tolerance).ToArray();
                var kept = placed.Except(pastBar).Except(pastEnd).ToArray();
                // the swing's at the start of the pair it falls in, which is swung as one, a second in the pair at the first's place
                if (pairs is { } starts)
                    kept = [..kept.Select(x => (x.Point, starts.LastOrDefault(at => at <= x.Position + TimelineItem.Tolerance && x.Position < at + song.Swing.Period - TimelineItem.Tolerance, x.Position)))];
                var fit = kept.DistinctBy(x => Math.Round(x.Position, 9)).OrderBy(x => x.Position).ToArray();
                if (!quoted)
                    left.AddRange(new[] { (pastBar.Length, $"past its bar's end in {where}"), (pastEnd.Length, $"past {where}'s end"), (kept.Length - fit.Length, $"at another point's place in {where}") }
                    .Where(x => x.Item1 > 0).Select(x => (list, $"{x.Item1} of {placed.Length} points {x.Item2}", x.Item1)));
                yield return (lane, part, within, where, bracket, quoted, list, [..fit.Select(x => (x.Position, x.Point))], pairs);
            }
        }
    }

    /// <summary>Where each pair the swing moves starts in a span, in order, counted from where the span's groups are (<see cref="Swing.GroupedFrom" />), one the span starts inside at its start.</summary>
    private static ImmutableArray<double> PairsOver(SongMap map, SectionSpan span, double period)
    {
        var (from, meter) = Swing.GroupedFrom(map).Last(x => x.Start <= span.Start + TimelineItem.Tolerance);
        var inBar = Swing.PairsIn(meter, period);
        return
        [
            ..Enumerable.Range(0, (int)Math.Ceiling((span.End - from) / meter.BarDuration)).SelectMany(bar => inBar.Select(x => from + bar * meter.BarDuration + x))
                .Where(x => x + period > span.Start + TimelineItem.Tolerance && x < span.End - TimelineItem.Tolerance).Select(x => Math.Max(x, span.Start))
        ];
    }

    /// <summary>
    ///     The brackets a song plays, each as a span its points are placed in, its bars counted from its start: the intro before
    ///     the first section in the song's first meter, as the view counts its bars, and its words, "the count-in", "the hook
    ///     intro"; and the ending's final chord after the last section, in its meter; none for an intro or an ending that plays no
    ///     time of its own, a cold start's or a fade's, nor for an intro of entries, which plays as the first section.
    /// </summary>
    private static ((SectionSpan Span, string Words)? Intro, SectionSpan? Ending) Brackets(SongMap map)
    {
        if (map.Sections.IsEmpty)
            return (null, null);
        var (first, last) = (map.Sections[0], map.Sections[^1]);
        var intro = map.Origin > TimelineItem.Tolerance && map.Intro.Kind != IntroKind.Entries
            ? (new SectionSpan(first.SectionId, 0, map.Origin, map.Meter, 0),
                map.Intro.Kind switch { IntroKind.CountIn => "the count-in", IntroKind.Hook => "the hook intro", _ => "the intro" })
            : ((SectionSpan, string)?)null;
        var ending = map.Ending.Duration > TimelineItem.Tolerance ? new SectionSpan(last.SectionId, map.Ending.Start, map.Ending.Duration, last.Meter, 0) : null;
        return (intro, ending);
    }

    /// <summary>
    ///     The lists' points left out, each list's reasons in one, said on the list, with how many of its points they leave out, all
    ///     of them at most, a list an appearance leaves out whole counted whole however many of its points another left out.
    /// </summary>
    private static IEnumerable<NotApplied> NotApplied(IEnumerable<(Set List, string Reason, int Points)> left) =>
        left.GroupBy(x => x.List).Select(x => new NotApplied("set", string.Join("; ", x.Select(r => r.Reason).Distinct()))
        {
            Section = x.Key.Bracket is null ? x.Key.Section.Value : null, Bracket = x.Key.Bracket is { } bracket ? GenreChoices.Name(bracket.ToString()) : null, Choice = x.Key.Choice, Part = LaneEntries.OfChoice(x.Key.Choice)?.Part is { } part ? SongSets.NameOfPart(part) : null,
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

    /// <summary>A value and an adjustment joined by the kind's own aggregate, added or multiplied.</summary>
    private static double Joined(IStateKind kind, double value, double by) => kind.Aggregation switch
    {
        Aggregation.Additive => value + by,
        Aggregation.Multiplicative => value * by,
        _ => throw new InvalidOperationException($"{kind.Name} is neither added to nor multiplied, which no point adjusts.")
    };

    /// <summary>The adjustment that changes nothing, 0 added or 1 multiplied: the kind's own default.</summary>
    private static double Neutral(IStateKind kind) => kind.Aggregation switch
    {
        Aggregation.Additive => 0,
        Aggregation.Multiplicative => 1,
        _ => throw new InvalidOperationException($"{kind.Name} is neither added to nor multiplied, which no point adjusts.")
    };

    /// <summary>
    ///     An appearance's adjustment where it changes, written into a lane's: unadjusted from its start, each point held to the
    ///     next, a glide reaching it in 16ths, or a step a pair, from the point before or the start, and unadjusted again from its
    ///     end. A glide is a straight line on its lane's axis: an added adjustment's even steps, a factor's even ratios.
    /// </summary>
    /// <param name="points">The points that fit in it, in order, each at its place in the song.</param>
    /// <param name="multiplies">Whether the lane's adjustment is a factor, its neutral 1 and its glide's steps ratios, rather than added, its neutral 0.</param>
    /// <param name="pairs">Where a glide steps, the swing's pairs' starts; none for every 16th.</param>
    private static void Steps(SortedDictionary<double, double> steps, SectionSpan span, ImmutableArray<(double Position, LanePoint Point)> points, bool multiplies,
        ImmutableArray<double>? pairs)
    {
        var (from, value) = (span.Start, multiplies ? 1.0 : 0.0);
        foreach (var (position, point) in points)
        {
            if (point.Glide)
                foreach (var at in pairs?.Where(x => x > from + TimelineItem.Tolerance && x < position - TimelineItem.Tolerance) ?? Sixteenths(from, position))
                {
                    var share = (at - from) / (position - from);
                    steps[at] = multiplies ? value * Math.Pow(point.Value / value, share) : value + (point.Value - value) * share;
                }
            steps[position] = point.Value;
            (from, value) = (position, point.Value);
        }

        steps[span.End] = multiplies ? 1 : 0;
    }

    /// <summary>Every 16th from a place on, after it and before the place given.</summary>
    private static IEnumerable<double> Sixteenths(double from, double to)
    {
        for (var at = from + GlideStep; at < to - TimelineItem.Tolerance; at += GlideStep)
            yield return at;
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

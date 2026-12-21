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
        // each lane's adjustment where it changes, and each list's points left out, by the appearances it reaches
        var steps = lanes.ToDictionary(x => x, _ => new SortedDictionary<double, double>());
        var left = new List<(Set List, string Reason)>();
        for (var index = 0; index < map.Sections.Length; index++)
        {
            var span = map.Sections[index];
            var lists = song.Sets.PointsAt(song.KeyOf(span.SectionId), song.AppearancesAt[index]);
            foreach (var lane in lanes)
            {
                if (!lists.TryGetValue(LaneEntries.ChoiceOf(lane, null), out var list))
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
                    .Where(x => x.Item1 > 0).Select(x => (list, $"{x.Item1} of {placed.Length} points {x.Item2}")));
                Steps(steps[lane], span, [..fit.Select(x => (x.Position, x.Point))], lane.Kind.Aggregation == Aggregation.Multiplicative);
            }
        }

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
            NotApplied =
            [
                ..draft.NotApplied, ..left.GroupBy(x => x.List).Select(x => new NotApplied("set", string.Join("; ", x.Select(r => r.Reason).Distinct()))
                {
                    Section = x.Key.Section.Value, Choice = x.Key.Choice, Part = LaneEntries.OfChoice(x.Key.Choice)?.Part is { } part ? SongSets.NameOfPart(part) : null,
                    Appearance = x.Key.Appearance
                })
            ]
        };
    }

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

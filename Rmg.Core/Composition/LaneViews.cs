using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A lane as a song plays it (<see cref="LaneEntry" />): its played value as steps, each where it changes, in seconds as
///     the song sounds, swung, merged where equal; a lane read each bar (<see cref="LaneEntry.PerBar" />) its notes' median
///     there, the velocity's the median MIDI velocity of the part's notes and the median of their sums, which a point adjusts
///     (<see cref="LaneEntries.VelocityMapping" />).
/// </summary>
/// <param name="Name">The lane's (<see cref="LaneEntry.Name" />).</param>
/// <param name="Part">The part it is of; none for the song's.</param>
/// <param name="Steps">Each step, <c>[seconds, value]</c>, the velocity's <c>[seconds, MIDI, sum]</c>, its value in the lane's unit, rounded to its decimals.</param>
/// <param name="ReadOnly">Why this lane takes no points in this song, beyond its entry: the riff's twin's line, which follows the riff's, and a song that does not swing; none else.</param>
public sealed record LaneView(string Name, TrackRole? Part, ImmutableArray<ImmutableArray<double>> Steps, string? ReadOnly)
{
    /// <summary>Where the song's points change the lane, its value as it would play without them, as its steps, at the seconds the song sounds them; none elsewhere.</summary>
    public ImmutableArray<ImmutableArray<double>>? Unadjusted { get; init; }

    /// <summary>Why a list of the lane in the intro plays nowhere in this song, its rule's words (<see cref="SongEnds.NotTaken" />); none where it plays, or where the lane takes no points.</summary>
    public string? Intro { get; init; }

    /// <summary>Why a list of the lane in the ending plays nowhere in this song (<see cref="SongEnds.NotTaken" />); none where it plays, or where the lane takes no points.</summary>
    public string? Ending { get; init; }

    /// <summary>
    ///     The swing's, in a song that swings pairs: where each pair starts in a bar, in beats from the bar's start, of the intro,
    ///     each appearance in the song's order and the ending, whose points are placed at them (<see cref="LanePoints" />), none in
    ///     a meter that pairs none of its notes; none for any other lane.
    /// </summary>
    public ImmutableArray<ImmutableArray<double>>? Pairs { get; init; }

    /// <summary>The swing's: why a list of it plays nowhere in an appearance whose <see cref="Pairs" /> are none (<see cref="LanePoints.NoPairs" />); none where every one has some, and for any other lane.</summary>
    public string? NoPairs { get; init; }

    /// <summary>The swing's, in a song that swings pairs: how much a point may adjust it and its domain, scaled to the song's pair (<see cref="LaneEntry.In" />); none for any other lane, whose entry's they are.</summary>
    public LaneRange? Range { get; init; }
}

/// <summary>How much a point may adjust a lane, the least and the most and its step, and the least and the most its value may come to (<see cref="LaneEntry.Adjustment" />, <see cref="LaneEntry.Domain" />).</summary>
public sealed record LaneRange(double Least, double Most, double Step, double Lowest, double Highest);

/// <summary>
///     A song's lanes as the editor draws them (<c>plans/track-editor/daw.md</c> §5), from the song as it plays: the song's
///     read off its common timeline, a part's off its notes, each onset's or each bar's, a riser's left out of its carrier's
///     and a doubled note out of a lane that follows the line, whose source's it is; it decides nothing, so that a song
///     viewed is the song made.
/// </summary>
public static class LaneViews
{
    /// <summary>How finely a step's place is served, in seconds: a millisecond.</summary>
    private const int SecondsDecimals = 3;

    /// <summary>How finely a velocity's sum is served.</summary>
    private const int SumDecimals = 3;

    /// <summary>
    ///     Every lane the song plays: each lane of the song's, the swing's in a song that does not swing too, read-only; each
    ///     part's lane on every part it is for where it plays always or on every note, and any other where its kind is off its
    ///     default; and each read-only kind where it is off its default, the song's or a part's.
    /// </summary>
    /// <param name="bars">Where every bar of the song starts, in beats, which a lane read each bar takes its medians over.</param>
    public static ImmutableArray<LaneView> Of(Song song, RenderedSong rendered, IReadOnlyList<double> bars)
    {
        var common = song.TrackEventStateTimelineMap.CommonStateTimelineMap;
        var tempo = common.GetStateTimeline(StateKinds.Tempo);
        var seconds = Clock(song, rendered);
        var swing = Render.GetSwing(song);
        var lanes = ImmutableArray.CreateBuilder<LaneView>();
        // why a lane's list in each bracket plays nowhere, as the landing leaves it out (LanePoints)
        var ends = song.Map is { } map ? SongEnds.Of(map) : null;
        LaneView Brackets(LaneView lane, LaneEntry entry) => ends is null || entry.Adjustment is null || lane.ReadOnly is not null ? lane
            : lane with { Intro = ends.NotTaken(Bracket.Intro, entry, lane.Part), Ending = ends.NotTaken(Bracket.Ending, entry, lane.Part) };

        foreach (var entry in LaneEntries.All.Where(x => x.Owner == LaneOwner.Song))
        {
            var steps = SongSteps(common, entry, song.Duration).ToArray();
            if (entry.Plays == LanePlays.OffDefault && steps.All(x => x.Value == Shown(entry, entry.Kind.DefaultState.Value)))
                continue;
            // the swing as the song has it without its points, which may straighten it
            var isSwing = entry.Plays == LanePlays.SwingsPairs;
            var swings = !isSwing || song.Unadjusted.GetValueOrDefault(entry.Kind, common.GetStateTimeline(StateKinds.SwingDelay)).GetEffectiveStateAt(0).Value is > 0.0;
            var played = Merged(steps.Select(x => (seconds(x.Position), x.Value)), entry.Decimals);
            // and as it would play without the song's points, where they change it
            var without = song.Unadjusted.TryGetValue(entry.Kind, out var made) ? Merged(Steps(made, entry, song.Duration).Select(x => (seconds(x.Position), x.Value)), entry.Decimals) : played;
            var lane = Brackets(new LaneView(entry.Name, null, played, swings ? null : "This song does not swing.") { Unadjusted = Same(without, played) ? null : without }, entry);
            lanes.Add(isSwing && swings && song.Map is { } of ? Paired(lane, entry, of, swing) : lane);
        }

        // and each part's notes as they would play without the song's points, where it is given some, in the same order
        var unadjusted = song.UnadjustedNotes is { } before ? Parts(song, Restored(song.Notes!, before)).ToDictionary(x => x.Role, x => x.Notes) : null;
        foreach (var (role, all) in Parts(song))
        {
            var doubled = Doubled(song, role, all);
            // each note's seconds once, which every lane of the part reads
            var at = all.Select(x => seconds(x.Position)).ToImmutableArray();
            // the restored notes are the played ones' tracks, note for note (Restored), so that they hold every part played
            var made = unadjusted?[role] ?? all;
            foreach (var entry in LaneEntries.All.Where(x => x.Owner == LaneOwner.Part && !x.NotFor.Contains(role) && !(x.NotForDoubled && doubled)))
            {
                var notes = Read(entry, all, at);
                if (notes.Length == 0 || entry.Plays is LanePlays.OffDefault && notes.All(x => x.Note.Value.State.GetState(entry.Kind).IsDefault))
                    continue;
                // the twin's line is the riff's, struck and placed as the riff's is
                var readOnly = LaneEntries.ReadOnlyOn(entry, role) is { } why ? $"This lane {why}." : null;
                var steps = PartSteps(entry, notes, bars, seconds, tempo);
                var without = unadjusted is null ? steps : PartSteps(entry, Read(entry, made, at), bars, seconds, tempo);
                lanes.Add(Brackets(new LaneView(entry.Name, role, steps, readOnly) { Unadjusted = Same(without, steps) ? null : without }, entry));
            }
        }

        return lanes.ToImmutable();
    }

    /// <summary>The swing's lane with its pairs, why a list plays nowhere in a place that has none, a bracket's where its own rule gives no reason, and its range as the song's pair has it.</summary>
    private static LaneView Paired(LaneView lane, LaneEntry entry, SongMap map, Swing swing)
    {
        ImmutableArray<ImmutableArray<double>> pairs = [..Swing.GroupedFrom(map).Select(x => Swing.PairsIn(x.Meter, swing.Period))];
        string? Why(ImmutableArray<double> at) => at.IsEmpty ? LanePoints.NoPairs : null;
        var ((least, most, step), (lowest, highest)) = (entry.In(swing).Adjustment!.Value, entry.In(swing).Domain!.Value);
        return lane with
        {
            Pairs = pairs, NoPairs = pairs.Select(Why).FirstOrDefault(x => x is not null), Intro = lane.Intro ?? Why(pairs[0]), Ending = lane.Ending ?? Why(pairs[^1]),
            Range = new LaneRange(least, most, step, lowest, highest)
        };
    }

    /// <summary>
    ///     A part's lane's steps off the notes it reads: each onset's, the median of those starting together, or a lane read each
    ///     bar its notes' median there, the velocity's its MIDI velocity's and its sum's (<see cref="VelocitySteps" />).
    /// </summary>
    private static ImmutableArray<ImmutableArray<double>> PartSteps(LaneEntry entry, ImmutableArray<(TimelineItem<RealizedNote> Note, double Seconds)> notes,
        IReadOnlyList<double> bars, Func<double, double> seconds, StateTimeline<double> tempo) =>
        !entry.PerBar
            ? Merged(notes.GroupBy(x => x.Seconds).Select(x => (x.Key, Median(x.Select(n => Value(entry, n.Note, tempo))))), entry.Decimals)
            : entry.Kind == StateKinds.Velocity
                ? VelocitySteps(notes, bars, seconds)
                : Merged(notes.GroupBy(x => BarOf(bars, x.Note.Position)).Select(x => (seconds(bars[x.Key]), Median(x.Select(n => Value(entry, n.Note, tempo))))), entry.Decimals);

    /// <summary>Whether two lanes' steps are the same.</summary>
    private static bool Same(ImmutableArray<ImmutableArray<double>> a, ImmutableArray<ImmutableArray<double>> b) => a.SequenceEqual(b, (x, y) => x.SequenceEqual(y));

    /// <summary>
    ///     Each track's notes as played, but those the parts' lanes' points adjusted as they were before (<see cref="Song.UnadjustedNotes" />),
    ///     each found by its place and its pitches; in the same order. A note a stage after "Points" made or moved, the hook
    ///     intro's quote of its chorus (<see cref="SongStages.HookIntro" />) or a note "Silent start" moved, is found by neither
    ///     and stays as it plays, its chorus's points and all, so that the line without them is the played one there.
    /// </summary>
    private static ImmutableSortedDictionary<int, EventTimeline<RealizedNote>> Restored(ImmutableSortedDictionary<int, EventTimeline<RealizedNote>> played,
        ImmutableSortedDictionary<int, EventTimeline<RealizedNote>> before) =>
        played.ToImmutableSortedDictionary(x => x.Key, x =>
        {
            if (!before.TryGetValue(x.Key, out var made))
                return x.Value;
            var at = made.ToLookup(n => (Math.Round(n.Position, 6), string.Join(",", n.Value.Pitches)));
            var taken = new Dictionary<(double, string), int>();
            return EventTimeline.Create(x.Value.Duration, x.Value.Select(n =>
            {
                var key = (Math.Round(n.Position, 6), string.Join(",", n.Value.Pitches));
                var nth = taken.GetValueOrDefault(key);
                taken[key] = nth + 1;
                return at[key].Skip(nth).Select(t => (TimelineItem<RealizedNote>?)t).FirstOrDefault() ?? n;
            }));
        });

    /// <summary>
    ///     The notes a part's lane reads, each with its seconds: all of them, or, a lane that follows the line, those of the
    ///     part's own line, a note doubling another part's taking its source's (<see cref="LaneFollows.Line" />).
    /// </summary>
    internal static ImmutableArray<(TimelineItem<RealizedNote> Note, double Seconds)> Read(LaneEntry entry, ImmutableArray<TimelineItem<RealizedNote>> notes,
        ImmutableArray<double> seconds) =>
    [
        ..notes.Select((x, i) => (x, seconds[i]))
            .Where(x => entry.Follows != LaneFollows.Line || x.x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0)
    ];

    /// <summary>
    ///     Where a position sounds, in seconds as served, to the millisecond: swung, as the render places its notes, and at the
    ///     tempo there, the song's tempo map summed once, so that every lane's every step reads it alike.
    /// </summary>
    public static Func<double, double> Clock(Song song, RenderedSong rendered)
    {
        var swing = Render.GetSwing(song);
        var tempo = rendered.TempoTimeline;
        // each change of tempo after the start, the seconds before it and the seconds a beat from it, as the rendering sums them
        // (RenderedSong.SecondsAt)
        var changes = tempo.Select(x => x.Position).Where(x => x > 0).Distinct().Order().Prepend(0).ToArray();
        var beat = changes.Select(x => Meter.SecondsPerBeat(tempo.GetEffectiveValueAt(x))).ToArray();
        var before = new double[changes.Length];
        for (var i = 1; i < changes.Length; i++)
            before[i] = before[i - 1] + (changes[i] - changes[i - 1]) * beat[i - 1];
        return position =>
        {
            var swung = swing.Apply(position);
            if (swung <= 0)
                return Math.Round(swung * beat[0], SecondsDecimals);
            var (low, high) = (0, changes.Length - 1);
            while (low < high)
            {
                var middle = (low + high + 1) / 2;
                if (changes[middle] < swung)
                    low = middle;
                else
                    high = middle - 1;
            }

            return Math.Round(before[low] + (swung - changes[low]) * beat[low], SecondsDecimals);
        };
    }

    /// <summary>
    ///     Every part's notes the song plays, its tracks' together, the drums' every drum's, in the order they start, a riser's
    ///     left out, which follows its carrier's note; in the parts' order. A note of a track with no definition fails, as the
    ///     render fails on it.
    /// </summary>
    public static ImmutableArray<(TrackRole Role, ImmutableArray<TimelineItem<RealizedNote>> Notes)> Parts(Song song) => Parts(song, song.Notes!);

    private static ImmutableArray<(TrackRole Role, ImmutableArray<TimelineItem<RealizedNote>> Notes)> Parts(Song song, ImmutableSortedDictionary<int, EventTimeline<RealizedNote>> notes) =>
    [
        ..notes.GroupBy(x => song.TrackDefinitions[x.Key].Role)
            .OrderBy(x => x.Key)
            .Select(x => (x.Key, x.OrderBy(t => t.Key).SelectMany(t => t.Value).Where(n => !Risers.IsRiser(n.Value.State)).OrderBy(n => n.Position).ToImmutableArray()))
            .Where(x => x.Item2.Length > 0)
    ];

    /// <summary>A kind's value as its lane reads, in its unit; the timing's in beats, which its lane converts at the note's tempo.</summary>
    private static double Shown(LaneEntry entry, object value) =>
        entry.Shown(LaneEntries.NumberOf(value) ?? throw new InvalidOperationException($"{entry.Kind.Name}'s value is no number, which its lane would draw."));

    /// <summary>A note's value as a part's lane reads it, in the lane's unit, the timing's in milliseconds at the tempo where the note plays.</summary>
    internal static double Value(LaneEntry entry, TimelineItem<RealizedNote> note, StateTimeline<double> tempo)
    {
        var value = Shown(entry, note.Value.State.GetState(entry.Kind).Value);
        return entry.Conversion == LaneConversion.MillisecondsToBeats ? value * Meter.SecondsPerBeat(tempo.GetEffectiveValueAt(note.Position)) * 1000 : value;
    }

    /// <summary>A song's lane's value wherever its timeline changes, from the song's start to its end.</summary>
    private static IEnumerable<(double Position, double Value)> SongSteps(StateTimelineMap common, LaneEntry entry, double duration) =>
        common.StateTimelines.FirstOrDefault(x => x.StateKind == entry.Kind) is { } timeline ? Steps(timeline, entry, duration) : [(0, Shown(entry, entry.Kind.DefaultState.Value))];

    /// <summary>A timeline's value wherever it changes, from the song's start to its end, in its lane's unit.</summary>
    private static IEnumerable<(double Position, double Value)> Steps(IStateTimeline timeline, LaneEntry entry, double duration) =>
        timeline.Positions.Where(x => x > 0 && x < duration).Prepend(0).Distinct().Order()
            .Select(x => (x, Shown(entry, timeline.GetEffectiveStateAt(x).Value)));

    /// <summary>The MIDI velocity a note's own pitches are written at by its part's first take, unmixed (<see cref="Render.PlayedVelocity" />).</summary>
    internal static int MidiVelocity(RealizedNote note) => Midi.VelocityOf(Render.PlayedVelocity(note));

    /// <summary>
    ///     A part's velocity, each bar's where it has notes: the median MIDI velocity its notes are written at
    ///     (<see cref="MidiVelocity" />), and the median of their sums, which a point adjusts.
    /// </summary>
    private static ImmutableArray<ImmutableArray<double>> VelocitySteps(ImmutableArray<(TimelineItem<RealizedNote> Note, double Seconds)> notes, IReadOnlyList<double> bars,
        Func<double, double> seconds)
    {
        var steps = ImmutableArray.CreateBuilder<ImmutableArray<double>>();
        foreach (var bar in notes.GroupBy(x => BarOf(bars, x.Note.Position)))
        {
            var step = ImmutableArray.Create(seconds(bars[bar.Key]), Math.Round(Median(bar.Select(x => (double)MidiVelocity(x.Note.Value))), 1),
                Math.Round(Median(bar.Select(x => x.Note.Value.Velocity)), SumDecimals));
            if (steps.Count == 0 || steps[^1][1] != step[1] || steps[^1][2] != step[2])
                steps.Add(step);
        }

        return steps.ToImmutable();
    }

    /// <summary>The bar a position is in, the last to start at or before it, the first for one before the song's start.</summary>
    internal static int BarOf(IReadOnlyList<double> bars, double position)
    {
        var (low, high) = (0, bars.Count - 1);
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (bars[middle] <= position + TimelineItem.Tolerance)
                low = middle;
            else
                high = middle - 1;
        }

        return low;
    }

    /// <summary>The middle of the values, the mean of the two in the middle of an even count.</summary>
    internal static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return sorted.Length % 2 == 1 ? sorted[sorted.Length / 2] : (sorted[sorted.Length / 2 - 1] + sorted[sorted.Length / 2]) / 2;
    }

    /// <summary>Whether a part is played twice somewhere, its own program or one its notes switch to a driven guitar's (<see cref="DoubleTracking" />).</summary>
    private static bool Doubled(Song song, TrackRole role, ImmutableArray<TimelineItem<RealizedNote>> notes) =>
        song.TrackDefinitions.Values.OfType<PitchInstrumentTrack>().Where(x => x.Role == role).Select(x => x.InstrumentCode).FirstOrDefault(-1) is var own and >= 0
        && DoubleTracking.PlaysTwice(role, own, notes.Select(x => x.Value));

    /// <summary>Steps where their value, rounded to the decimals given, changes, each served as <c>[seconds, value]</c>.</summary>
    private static ImmutableArray<ImmutableArray<double>> Merged(IEnumerable<(double Seconds, double Value)> steps, int decimals) => [..MergedSteps(steps, decimals)];

    private static IEnumerable<ImmutableArray<double>> MergedSteps(IEnumerable<(double Seconds, double Value)> steps, int decimals)
    {
        double? last = null;
        foreach (var (seconds, unrounded) in steps)
        {
            var value = Math.Round(unrounded, decimals);
            if (value == last)
                continue;
            last = value;
            yield return [seconds, value];
        }
    }
}

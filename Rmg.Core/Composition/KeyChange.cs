using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A song changing key at the start of a pattern, by the scale facet of its unconventionality: never in the
///     plainest song, which keeps its key; at the middle, now and then for a last section that came back before, as a
///     last chorus goes up a whole step or a half, or for a section in a key of its own, a chorus or a bridge the
///     likelier, up or down a fourth most often, every time it plays; and at the wild end at every pattern's start and in
///     every section but the first, by any step. The whole band moves, and the lines, placed after, go on into the new
///     key.
/// </summary>
/// <param name="Position">Where the new key starts, a pattern's start.</param>
/// <param name="Semitones">The new key, as its step from the song's own, from -7 to 7, the step nearest the key before, but for a lift from within that range, which goes on up past 7 and is brought back at the next change.</param>
public sealed record KeyChange(double Position, int Semitones)
{

    /// <summary>How a key change is led into, where it is: a chain of chords, or a pivot chord both keys share.</summary>
    public enum Device
    {
        Chain,
        Pivot,
        Pedal,
        Sequence
    }

    /// <summary>
    ///     How a key change is led into, by the scale facet: a pivot chord, the smoothest, the plainer, a chain of chords,
    ///     the more striking, a pedal on the new key's dominant under the old key's last bar, the wilder, and the section's
    ///     last pattern, its phrase again, played halfway to the new key, a sequence climbing into it.
    /// </summary>
    public static ImmutableArray<(Device Device, ByConvention Weight)> Devices { get; } =
    [
        (Device.Chain, new ByConvention(1, 0.6, 0.4)),
        (Device.Pivot, new ByConvention(1, 0.3, 0.2)),
        (Device.Pedal, new ByConvention(0, 0.1, 0.4)),
        (Device.Sequence, new ByConvention(0, 0.1, 0.2))
    ];

    /// <summary>The steps of the new key a pivot chord may be on, a predominant's the likeliest, and how likely.</summary>
    public static ImmutableArray<Weighted<int>> PivotSteps { get; } = [new(1, 1), new(1, 3), new(0.6, 5), new(0.3, 2)];

    /// <summary>
    ///     The chance a last section that came back before changes key: none of the plainest songs, a few at the middle
    ///     and every one at the wild end.
    /// </summary>
    public static ByConvention LastSectionChance { get; } = new(0, 0.08, 1);

    /// <summary>The chance any other pattern's start changes key, which only the wilder songs take.</summary>
    public static ByConvention ElsewhereChance { get; } = new(0, 0, 1);

    /// <summary>
    ///     The steps a key changes by: up a whole step or a half at the plain end and the middle, as a last chorus goes,
    ///     and any step as likely at the wild end.
    /// </summary>
    public static ImmutableArray<(int Step, ByConvention Weight)> Steps { get; } =
    [
        (1, new ByConvention(0.4, 0.4, 1)),
        (2, new ByConvention(0.6, 0.6, 1)),
        ..new[] { 3, 4, 5, 6, 7, 8, 9, 10, 11 }.Select(x => (x, new ByConvention(0, 0, 1)))
    ];

    /// <summary>A step as a genre names it, "semitones3".</summary>
    public static string NameOf(int step) => $"semitones{step}";

    /// <summary>
    ///     The chance a section, but the song's first, plays in a key of its own, before its contrast leans it: none of the
    ///     plainest songs, few at the middle and every one at the wild end.
    /// </summary>
    public static ByConvention SectionChance { get; } = new(0, 0.08, 1);

    /// <summary>
    ///     The steps a section's own key is from the song's: up or down a fourth most often, a whole step now and then, and
    ///     any step as likely at the wild end.
    /// </summary>
    public static ImmutableArray<(int Step, ByConvention Weight)> SectionSteps { get; } =
    [
        (5, new ByConvention(0.3, 0.3, 1)),
        (7, new ByConvention(0.25, 0.25, 1)),
        (2, new ByConvention(0.2, 0.2, 1)),
        (10, new ByConvention(0.1, 0.1, 1)),
        (3, new ByConvention(0.1, 0.1, 1)),
        (9, new ByConvention(0.05, 0.05, 1)),
        ..new[] { 1, 4, 6, 8, 11 }.Select(x => (x, new ByConvention(0, 0, 1)))
    ];

    /// <param name="context">The last section's draws.</param>
    /// <param name="places">Every other pattern's draws, by its appearance's place among the song's and the pattern's in it, each of its own.</param>
    /// <param name="sections">Every section's draws of its own key, by its id, each of its own.</param>
    /// <param name="unconventionality">The scale facet of the song's unconventionality.</param>
    /// <param name="sectionIds">The song's sections in its order, before any it plays again to fade out.</param>
    /// <param name="roles">What each section does in the song's form, by its id.</param>
    /// <param name="liftAt">The appearance, by its place, a last section's lift may come at: the last section, its repeat, or the one before an outro.</param>
    /// <param name="genre">The genre whose lifts and sections' own keys the song takes, where it names them (<see cref="GenreChoices.KeyChanges" />).</param>
    /// <param name="keepsKey">Whether a pattern's start keeps the key whatever it draws, a deceptive cadence's two passes', whose V–vi and V–I a change would undo (<see cref="DeceptiveCadence" />).</param>
    /// <param name="given">
    ///     The key the editor sets an appearance, by its place, in semitones from the song's, none where it is set none
    ///     (<see cref="SongSets.Key" />): played in place of its section's own, every draw made as it was, but by the song's
    ///     first appearance, which sets the song's key, and by a loop, which plays in the key of the section it loops.
    /// </param>
    /// <param name="loopsAt">Whether an appearance loops another section's lines, by its place, as it plays (<see cref="GeneratedSection.LinesFrom" />).</param>
    /// <returns>The key changes; and every appearance's own key and the key it starts in, as drawn and as played, by its place (<see cref="AppearanceKey" />).</returns>
    internal static (ImmutableArray<KeyChange> Changes, ImmutableArray<AppearanceKey> Appearances) Generate(
        IGenerationContext context,
        Func<int, int, IGenerationContext> places,
        Func<int, IGenerationContext> sections,
        double unconventionality,
        SongMap map,
        IReadOnlyList<int> sectionIds,
        IReadOnlyDictionary<int, SectionRole> roles,
        Func<int, int?> linesFrom,
        int liftAt,
        Genre genre,
        Func<double, bool> keepsKey,
        Func<int, int?> given,
        Func<int, bool> loopsAt
    )
    {
        var (lastSection, ownKey, elsewhere) = (genre.Chance(GenreChoices.KeyChanges, "lastSection"), genre.Chance(GenreChoices.KeyChanges, "sections"),
            genre.Chance(GenreChoices.KeyChanges, "patterns"));
        // the section the lift may come at having played before
        var cameBack = map.Sections.Take(liftAt).Any(x => x.SectionId == map.Sections[liftAt].SectionId);
        var ownKeys = sectionIds.Distinct().ToDictionary(id => id, id =>
        {
            var drawing = sections(id);
            var hasOwn = drawing.TestProbability(SectionContrast.Of(roles[id]).Chance(SectionChance.At(unconventionality, ownKey), 1));
            var step = drawing.Pick(ByConvention.Weigh(SectionSteps, unconventionality, genre.Pool<int>(GenreChoices.SectionKey, NameOf)));
            // the first section sets the song's key
            return hasOwn && id != sectionIds[0] ? step : 0;
        });
        // a section that loops another's lines in its source's key, its own drawn all the same
        ownKeys = ownKeys.ToDictionary(x => x.Key, x => linesFrom(x.Key) is { } source ? ownKeys[source] : x.Value);
        foreach (var (id, own) in ownKeys)
            StateTrace.RecordSection(TracePoints.SectionKey, SectionGenerator.SectionTrace, id, $"{own}", own);
        var changes = ImmutableArray.CreateBuilder<KeyChange>();
        var appearances = ImmutableArray.CreateBuilder<AppearanceKey>();
        // how far the key has moved for good, and the key playing, both from the song's own; and the key as it would play with
        // none set, for whoever set one
        var lift = 0;
        var (key, unset) = (0, 0);

        // a key as a step from the song's own, the one nearest the key before, so that a lift is heard as a lift, and within a
        // fifth of the song's either way, so that the band's register stays near where the song put it, but for a lift from
        // within it, which goes on up past it and is brought back at the next change; nor the same key an octave away, which
        // brings a lift's key back only at a change that moves it
        int Next(int before, int own, bool isChanging)
        {
            var next = before + ((lift + own - before + 6).Mod(12) - 6);
            next = isChanging && next > before && before <= 7 ? next : next > 7 ? next - 12 : next < -7 ? next + 12 : next;
            return (next - before).Mod(12) == 0 ? before : next;
        }

        foreach (var (section, index) in map.Sections.Select((x, i) => (x, i)))
        {
            var drawn = ownKeys[section.SectionId];
            // the key set it, but the first appearance's, the song's, and a loop's, its source's
            var set = given(index);
            var rule = set is null ? (StageRule?)null : index == 0 ? StageRule.First : loopsAt(index) ? StageRule.Loop : null;
            var own = rule is null ? set ?? drawn : drawn;
            var (liftBefore, startsIn, startsUnset) = (lift, key, unset);
            foreach (var (pattern, start, _) in section.Patterns)
            {
                // the song starts in its own key
                if (index == 0 && pattern == 0) continue;

                var isLastSection = index == liftAt && pattern == 0;
                var drawing = isLastSection ? context : places(index, pattern);
                var chance = isLastSection && cameBack ? LastSectionChance.At(unconventionality, lastSection) : ElsewhereChance.At(unconventionality, elsewhere);
                // drawn all the same where the pattern keeps the key
                var isChanging = drawing.TestProbability(chance) && !keepsKey(start);
                var step = drawing.Pick(ByConvention.Weigh(Steps, unconventionality, genre.Pool<int>(GenreChoices.KeyLift, NameOf)));
                if (isChanging)
                    lift += step;

                var next = Next(key, own, isChanging);
                if (next != key)
                    changes.Add(new KeyChange(start, next));
                (key, unset) = (next, Next(unset, drawn, isChanging));
                if (pattern == 0)
                    (startsIn, startsUnset) = (key, unset);
            }
            appearances.Add(new AppearanceKey(drawn, own, rule, lift - liftBefore, startsIn, startsUnset));
        }

        return (changes.ToImmutable(), appearances.ToImmutable());
    }

    /// <summary>
    ///     An appearance's key (<see cref="Generate" />): its own, in semitones from the song's, as its section drew it and as
    ///     it plays it, a set's where it is set one; why a set does not play, none where it plays; how far the song's key lifts
    ///     for good in it; and the key it starts in, as it plays and as it would with none set, which a set before it may play
    ///     an octave away, nearest its own.
    /// </summary>
    internal readonly record struct AppearanceKey(int Drawn, int Used, StageRule? Rule, int Lift, int Starts, int StartsUnset);

    /// <summary>The chance a key change is led into by a chain of chords, rather than jumped to; no wilder than a jump.</summary>
    public const double PrepareChance = 0.5;

    /// <summary>How many chords lead into a key change, by the scale facet: the dominant alone the plainest, a chain the wilder.</summary>
    public static ImmutableArray<(int Chords, ByConvention Weight)> ChainLengths { get; } =
    [
        (1, new ByConvention(1, 0.6, 0.3)),
        (2, new ByConvention(0, 0.3, 0.4)),
        (3, new ByConvention(0, 0.1, 0.3))
    ];

    /// <summary>
    ///     How a chord of a chain leads to the one after it, as a chord of a key: the key's tonic in semitones from the next
    ///     chord's root, and its root's step in that key. The dominant, a fifth above, the plainest; a tritone's substitute,
    ///     a half step above, and the leading tone's chord, a half step below, from the middle out; a mediant, a major third
    ///     above, at the wild end. A chain repeats one, so that chains of fifths, chromatic dominants and cycles of thirds
    ///     come of it.
    /// </summary>
    public static ImmutableArray<((int KeyFromNext, int RootStep) Link, ByConvention Weight)> Links { get; } =
    [
        ((0, 4), new ByConvention(1, 0.75, 0.25)),
        ((-6, 4), new ByConvention(0, 0.15, 0.25)),
        ((0, 6), new ByConvention(0, 0.1, 0.25)),
        ((4, 0), new ByConvention(0, 0, 0.25))
    ];

    /// <summary>
    ///     The key changes with every one prepared that draws to be: the last chords of the pattern before it, as many as its
    ///     chain has and it has, each a key change of one chord whose root its link puts it on, leading to the next, the
    ///     last to the new key's first chord; each change drawing from a sequence of its own. The chords keep their shapes,
    ///     a chain's scale making each lead as its link does whatever the mode (Leading).
    /// </summary>
    /// <param name="common">The song's common state, its chords and scales, before any key change.</param>
    /// <param name="streams">A key change's draws, by where it is (<see cref="SongMap.PlaceKey" />).</param>
    /// <param name="home">A section's home where a position is, in scale steps, which a chord's root plays over the progression's.</param>
    /// <param name="keepsKey">Whether a pattern's start keeps the key, a deceptive cadence's two passes', which a sequence's halfway key does not take (<see cref="Generate" />).</param>
    /// <param name="resolves">
    ///     Whether a chord is the V a cadential six-four resolves to (<see cref="Progressions.SixFour" />), which a chain or a
    ///     pivot takes with its six-four as one chord, both moved onto the chord it puts there, so that no six-four is left
    ///     unresolved.
    /// </param>
    /// <returns>The key changes, the chains' among them; the roots' moves, a layer of the common state; and every chain, for the trace.</returns>
    internal static (ImmutableArray<KeyChange> Keys, StateTimelineMap Roots, ImmutableArray<(double Change, ImmutableArray<double> Chords, Device Device)> Chains) Prepare(
        ImmutableArray<KeyChange> changes,
        StateTimelineMap common,
        SongMap map,
        double unconventionality,
        Func<long, IGenerationContext> streams,
        Func<double, int> home,
        Func<double, bool> keepsKey,
        Func<double, bool> resolves
    )
    {
        var allStarts = common.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).ToArray();
        var chordStarts = allStarts.Where(x => !resolves(x)).ToArray();
        var keys = changes.ToList();
        var roots = new List<TimelineItem<int>>();
        // a chord the change puts in a key of its own plays the section's scale there, set deeper than its chord's own
        // scale (ChordScales), which it wins over, as far as the next chord, where the section's shows again
        var scales = new List<TimelineItem<LayerValue<StepAlterations>>>();
        // and unmoved by semitones, as a chromatic passing chord was
        var shifts = new List<TimelineItem<int>>();
        void Plain(double from, double to, StepAlterations steps)
        {
            scales.Add(new LayerValue<StepAlterations>(KeysOwnScale.Depth, steps).ToTimelineItem(from));
            scales.Add(LayerValue<StepAlterations>.Unset.ToTimelineItem(to));
            shifts.Add((-common.GetEffectiveStateMapAt(from).GetStateValue(StateKinds.ChordShift)).ToTimelineItem(from));
            shifts.Add(0.ToTimelineItem(to));
        }
        // a chromatic passing chord sliding into a chord the change moves, unshifted, as it would slide towards a chord no
        // longer there
        void Unslide(double chord)
        {
            var before = chordStarts.LastOrDefault(x => x < chord - 1e-9, double.NaN);
            if (double.IsNaN(before) || common.GetEffectiveStateMapAt(before).GetStateValue(StateKinds.ChordShift) == 0 || shifts.Any(x => Math.Abs(x.Position - before) < 1e-9))
                return;
            shifts.Add((-common.GetEffectiveStateMapAt(before).GetStateValue(StateKinds.ChordShift)).ToTimelineItem(before));
            shifts.Add(0.ToTimelineItem(chord));
        }
        // a chain chord's scale, which makes it lead as its link does whatever the section's mode: the dominant and its
        // tritone substitute a dominant, Mixolydian on its root, a fifth above, raised where the mode has it diminished, as
        // Locrian does, and the leading tone's chord a half step below, its step raised where the mode has it a whole step below
        StepAlterations Leading(double position, int step)
        {
            var offsets = common.GetEffectiveStateMapAt(position).GetStateValue(StateKinds.ScaleOffsets);
            StepAlterations Dominant(ImmutableArray<int> on) => ChordScales.Toward(on, 4, Scales.Mixolydian.Offsets, ChordScaleKind.Applied)?.Steps ?? StepAlterations.None;
            return step switch
            {
                4 when offsets[4] == 6 => Dominant(offsets.SetItem(4, 7)).Raise(4),
                4 => Dominant(offsets),
                6 when offsets[6] == Realizer.OctaveNoteCount - 2 => StepAlterations.Of([6], []),
                _ => StepAlterations.None
            };
        }

        var chains = ImmutableArray.CreateBuilder<(double, ImmutableArray<double>, Device)>();
        // a chord's root as it plays: the progression's, which the common state holds, over its section's home
        int Root(double position) => common.GetEffectiveStateMapAt(position).GetStateValue(StateKinds.ChordRoot) + home(position);
        // a chord moved onto a step up to the next, a six-four's V with it
        void Move(double from, double to, int step)
        {
            foreach (var start in allStarts.Where(x => x >= from - 1e-9 && x < to - 1e-9))
                roots.Add((step - Root(start)).ToTimelineItem(start));
            roots.Add(0.ToTimelineItem(to));
        }
        // the state where a chord the change moves plays, in the section's scale, as it will (Plain)
        StateMap Moved(double position) => common.GetEffectiveStateMapAt(position).With(StateKinds.ScaleAlterations, KeysOwnScale).With(StateKinds.ChordShift, 0);
        int RootPitch(StateMap state, int key, int step) => (key + Realizer.GetChord(state.With(StateKinds.ChordRoot, step)).Chord.GetPitch(0)).Mod(12);
        // a triad's pitch classes on a step of the scale there, in a key, and the scale's
        int[] Triad(double position, int key, int step) => [..new[] { 0, 2, 4 }.Select(x => (key + Realizer.GetChord(Moved(position).With(StateKinds.ChordRoot, step)).Chord.GetPitch(x)).Mod(12))];
        HashSet<int> Scale(double position, int key) => [..Enumerable.Range(0, Scales.StepCount).Select(x => RootPitch(Moved(position), key, x))];
        for (var i = 0; i < changes.Length; i++)
        {
            // each change's from a sequence of its own, by its place, so that a change before it leaves it as it was
            var context = streams(map.PlaceKey(changes[i].Position));
            var prepares = context.TestProbability(PrepareChance);
            var length = context.Pick(ByConvention.Weigh(ChainLengths, unconventionality));
            var (keyFromNext, rootStep) = context.Pick(ByConvention.Weigh(Links, unconventionality));
            var device = context.Pick(ByConvention.Weigh(Devices, unconventionality));
            var (change, target) = (changes[i].Position, changes[i].Semitones);
            // the section the change ends, and its last pattern, counted from its start in its own meter, a short last bar's
            // cut among it
            var section = map.Sections.LastOrDefault(x => x.Start < change - 1e-9);
            var patternStart = section is null ? Math.Max(0, change - map.Meter.PatternDuration) : section.Patterns.Last(x => x.Start < change - 1e-9).Start;
            // the chords of the pattern before, after any change before it
            var since = Math.Max(i > 0 ? changes[i - 1].Position : 0, patternStart);
            var chords = chordStarts.Where(x => x > since + 1e-9 && x < change - 1e-9).TakeLast(length).ToArray();
            if (!prepares || chords.Length == 0)
                continue;

            // a pivot: the last chord before the change on a step of the new key whose triad the old key has too, as
            // likely as its step is, a chain where none is
            var before = i > 0 ? changes[i - 1].Semitones : 0;
            var old = Scale(chords[^1], before);
            // its triad as it sounds where it plays, the scale and any raised step there, in the new key
            ImmutableArray<Weighted<int>> pivots = [..PivotSteps.Where(x => Triad(chords[^1], target, x.Value).All(old.Contains))];
            // a sequence: the section's last pattern, its phrase again, halfway to the new key, where the section plays its
            // phrase twice and the change leaves a step between
            var pattern = change - patternStart;
            // the way to the new key round the octave, as a whole step up from 5 to -5 is
            var way = (target - before + 6).Mod(12) - 6;
            // and the key halfway along it, between the two, as the keys either side lie, unfolded
            var halfway = before + (int)Math.Round(way / 2.0, MidpointRounding.AwayFromZero);
            if (device == Device.Sequence && Math.Abs(way) >= 2 && !keepsKey(change - pattern) && section is not null && section.Start <= patternStart - section.Meter.PatternDuration + 1e-9 && (i == 0 || changes[i - 1].Position < change - pattern - 1e-9))
            {
                keys.Add(new KeyChange(change - pattern, halfway));
                chains.Add((change, [change - pattern], Device.Sequence));
                continue;
            }

            // a pedal: the old key's chords as they are, the bass holding the new key's dominant over their last bar, from a
            // six-four's start where the bar starts on its V, which it holds with it
            if (device == Device.Pedal)
            {
                var from = Math.Max(since, change - map.BarBefore(change));
                chains.Add((change, [resolves(from) ? Math.Max(since, chordStarts.LastOrDefault(x => x < from - 1e-9, since)) : from], Device.Pedal));
                continue;
            }

            if (device == Device.Pivot && !pivots.IsEmpty)
            {
                var pivot = context.Pick(pivots);
                keys.Add(new KeyChange(chords[^1], target));
                Move(chords[^1], change, pivot);
                Plain(chords[^1], change, StepAlterations.None);
                Unslide(chords[^1]);
                chains.Add((change, [chords[^1]], Device.Pivot));
                continue;
            }

            // from the new key's first chord back, every chord the one leading to the one after it
            // the new key's first chord as it plays, in its own scale
            var next = RootPitch(common.GetEffectiveStateMapAt(change), target, Root(change));
            // and the chord it leads into as it plays, which a chord of the chain sounding major, a dominant, resolves to only
            // where it has a perfect fifth: the chain starts after a dominant that would lead into a diminished chord, a Locrian
            // tonic or a leading tone's chord, and where its last would, the key jumps
            var led = Realizer.GetChord(common.GetEffectiveStateMapAt(change).With(StateKinds.ChordRoot, Root(change))).Chord;
            static int Above(ChordContext chord, int step) => (chord.GetPitch(step) - chord.GetPitch(0)).Mod(12);
            // and every chord's key the one nearest the key it leads into, as every key change's is, not an octave away from it
            var into = target;
            var start = chords.Length;
            for (var j = chords.Length - 1; j >= 0; j--)
            {
                var state = Moved(chords[j]).With(StateKinds.ScaleAlterations, new LayerValue<StepAlterations>(KeysOwnScale.Depth, Leading(chords[j], rootStep)));
                var chord = Realizer.GetChord(state.With(StateKinds.ChordRoot, rootStep)).Chord;
                if (Above(chord, 2) == 4 && Above(chord, 4) == 7 && Above(led, 4) != 7)
                    break;
                var key = into + ((next + keyFromNext - into + 6).Mod(12) - 6);
                into = key;
                keys.Add(new KeyChange(chords[j], key));
                Move(chords[j], j + 1 < chords.Length ? chords[j + 1] : change, rootStep);
                Plain(chords[j], j + 1 < chords.Length ? chords[j + 1] : change, Leading(chords[j], rootStep));
                next = RootPitch(state, key, rootStep);
                (led, start) = (chord, j);
            }

            if (start == chords.Length)
                continue;
            Unslide(chords[start]);
            chains.Add((change, [..chords[start..]], Device.Chain));
        }

        var duration = common.Duration;
        var moved = roots.Count == 0
            ? StateTimelineMap.Create(duration)
            : StateTimelineMap.Create(duration,
            [
                // the chords it moves in the section's scale, unshifted, as every chord a root moves is (Plain)
                StateTimeline.Create(duration, StateKinds.ChordRoot, [..roots.GroupBy(x => x.Position).Select(x => x.First()).OrderBy(x => x.Position)]).WithLayer("Key change"),
                StateTimeline.Create(duration, StateKinds.ScaleAlterations, [..scales.GroupBy(x => x.Position).Select(x => x.First()).OrderBy(x => x.Position)]).WithLayer("Key change"),
                StateTimeline.Create(duration, StateKinds.ChordShift, [..shifts.GroupBy(x => x.Position).Select(x => x.First()).OrderBy(x => x.Position)]).WithLayer("Key change")
            ]);
        return ([..keys.OrderBy(x => x.Position)], moved, chains.ToImmutable());
    }

    /// <summary>The section's own scale, at the depth of a chord the change puts in a key of its own, deeper than its chord's.</summary>
    private static LayerValue<StepAlterations> KeysOwnScale { get; } = new(StateDepths.BarPattern, StepAlterations.None);

    /// <summary>
    ///     The song with the bass holding every pedal's note, a chord's root as a place has it (a key change's, the new key's
    ///     dominant; a section's, its home or its dominant), in the octave nearest each of its notes there, its rhythm as it
    ///     was; made once the bass's line and walks are placed. A part that plays no line, the pad, holds it so in place of
    ///     its chords, its open fifth, in its range's lowest octave as a line's note is placed (<see cref="Realizer" />). Where
    ///     each holds is the part's state too, so that a note held into a pedal is struck again on its note.
    /// </summary>
    /// <param name="pedals">Every pedal: where it starts and ends, the place whose scale and key it is in, and its root there, in the scale's steps above the key's tonic.</param>
    internal static TrackEventStateTimelineMap<StateMap> Pedal(TrackEventStateTimelineMap<StateMap> song, int heldTrack, PitchInstrumentTrack definition,
        IEnumerable<(double From, double To, double At, int Root)> pedals)
    {
        if (!song.TrackTimelineMap.TryGetValue(heldTrack, out var track))
            return song;
        // a line's note as it is, a chord part's its open fifth
        StateMap Held(StateMap note) => definition.Role.PlaysLine() ? note : note.With(CompositionStateKinds.PowerChord, 1);

        var common = song.CommonStateTimelineMap;
        var events = track.EventTimeline.ToArray();
        var holds = new List<(double From, double To, int Note)>();
        foreach (var (from, change, at, root) in pedals)
        {
            // the root, as the chord on its step there has it
            var dominant = Realizer.GetChord(common.GetEffectiveStateMapAt(at).With(StateKinds.ChordRoot, root)).Chord.GetPitch(0).Mod(12);
            holds.Add((from, change, dominant));
            for (var i = 0; i < events.Length; i++)
            {
                var (position, note) = (events[i].Position, events[i].Value);
                if (position < from - 1e-9 || position >= change - 1e-9)
                    continue;

                var chord = Realizer.ChordAt(note, position, track, definition, common);
                var pitch = LinePlacement.PitchOf(chord, note);
                var held = pitch + ((dominant - pitch).Mod(12) is var up && up > 6 ? up - 12 : up);
                var step = LinePlacement.GetScaleStep(chord, held);
                // the pedal's note, a doubling's no longer, which the pedal holds under the line it doubled
                events[i] = Held(note.Except([CompositionStateKinds.Doubled]).With(StateKinds.ScaleStep, step).With(StateKinds.Alteration, held - chord.GetPitch(step)).With(CompositionStateKinds.Pedal, 1))
                    .ToTimelineItem(position);
            }
        }

        // and the note each holds where it holds, the part's state, the later pedal's where two do, as over the events, so that
        // a note held into a pedal is struck again on its note (Realizer.Struck)
        var spans = holds.ToArray();
        var holding = StateTimeline.Create(track.Duration, CompositionStateKinds.PedalNote, spans.SelectMany(x => new[] { x.From, x.To }).Distinct().Order()
            .Select(at => (spans.LastOrDefault(x => at >= x.From - 1e-9 && at < x.To - 1e-9) is { To: > 0 } pedal ? pedal.Note + 1 : 0).ToTimelineItem(at))).WithLayer("Pedal");
        return TrackEventStateTimelineMap.Create(song.Duration, song.TrackTimelineMap.SetItem(heldTrack, EventStateTimelineMap.Create(track.Duration, EventTimeline.Create(track.EventTimeline.Duration, events),
            StateTimelineMap.Merge([track.StateTimelineMap, StateTimelineMap.Create(track.Duration, [holding])]))), song.CommonStateTimelineMap);
    }

    /// <summary>The key's step from the song's own, from each change on; none for a song that keeps its key.</summary>
    internal static StateTimelineMap ToStateTimelineMap(ImmutableArray<KeyChange> changes, double duration)
    {
        return changes.IsEmpty
            ? StateTimelineMap.Create(duration)
            : StateTimelineMap.Create(duration, [StateTimeline.Create(duration, StateKinds.KeyOffset, [..changes.Select(x => x.Semitones.ToTimelineItem(x.Position))])]);
    }
}

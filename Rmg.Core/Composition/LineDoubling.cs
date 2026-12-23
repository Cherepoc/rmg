using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A line doubled in a section now and then: by another part, note for note, the other part's own notes there giving
///     way: the counter-melody a third or a sixth above or below the melody, as a second voice harmonises a tune, or, a
///     genre's, in unison with it, and the bass with the riff, in its own register, as a band plays a riff together; a part
///     doubles one line in a section at a time. A doubled note keeps its step above its
///     chord's root, moved by the interval, so that it stays in the scale over the same chords; a part plays it from its own
///     first note in the section to its last, and a section where either part rests is not doubled. A twin, the riff's,
///     plays the whole line in every section it leads, a third above or a sixth below, having no notes of its
///     own; or by its own part an octave apart, the melody's, the counter-melody's or the riff's, the likelier the louder
///     the section and a little the wilder the song, a part playing one doubling at a time. The bass with the riff is a
///     convention, always in the plainest songs and never in the wildest, the harmony alike at every end, and the twin's
///     interval leans by the song's melody facet: a third or a sixth in a middling song, and the wilder the song, the oftener a
///     fourth, a fifth, a second or a seventh. A twin harmonises a lead line, up the neck, in the sections it leads
///     (<see cref="TwinLeadChance" />), and where a genre tunes its riff down, the riff and its twin play an octave up where the twin plays, where
///     the songs' riffs do, rather than thirds in the mud.
/// </summary>
internal static class LineDoubling
{
    /// <summary>What a doubling keeps out of: a cadenza's hold, the melody running alone over the band.</summary>
    internal const Hold KeepsOutOf = Hold.Cadenza;

    /// <summary>What a later copy keeps out of as well, the song's final chord, which the band strikes together.</summary>
    internal const Hold LaterKeepsOutOf = KeepsOutOf | Hold.Final;

    /// <summary>Where the octaves' sequences are keyed, by their part, past any pair's.</summary>
    private const int OctavePlaces = 1000;

    /// <summary>
    ///     The steps a twin plays apart from the riff: a third above and a sixth below, the plainest, and a fourth above, a
    ///     fifth below, a second above and a seventh below, the wilder.
    /// </summary>
    public static ImmutableArray<(int Step, ByConvention Weight)> TwinSteps { get; } =
    [
        (2, new ByConvention(1, 0.55, 0.2)),
        (-5, new ByConvention(1, 0.35, 0.2)),
        (3, new ByConvention(0, 0.05, 0.2)),
        (-4, new ByConvention(0, 0.05, 0.2)),
        (1, new ByConvention(0, 0, 0.1)),
        (-6, new ByConvention(0, 0, 0.1))
    ];

    /// <summary>The chance the counter-melody harmonises the melody in a section, a third or a sixth apart.</summary>
    public static ByConvention HarmonyChance { get; } = new(0.25, 0.25, 0.25);

    /// <summary>
    ///     The chance a section's harmonised melody plays in a block, three voices, as a horn section plays a soli: the
    ///     counter-melody's note stacking its chord's under it, from a minor third down, where its note is the chord's, and
    ///     alone where not, as a passing note is (<see cref="CompositionStateKinds.LineVoices" />); a genre's alone.
    /// </summary>
    public static ByConvention BlockChance { get; } = new(0, 0, 0);

    /// <summary>The notes a block's counter-melody stacks, its own and its chord's under it: with the melody's, three voices.</summary>
    internal const int BlockVoices = 2;

    /// <summary>
    ///     The chance the bass plays the riff with it in a section, as a band plays a riff together, by the melody facet: a
    ///     convention, every time in a plain band, half the time in a middling one, and never in the wildest, whose bass
    ///     goes its own way.
    /// </summary>
    public static ByConvention RiffChance { get; } = new(1, 0.5, 0);

    /// <summary>
    ///     The chance the rhythm part plays the riff with it in a section, in unison, in the riff's register on its own
    ///     instrument, as a metal band's two guitars double the riff: a genre's alone.
    /// </summary>
    public static ByConvention RhythmChance { get; } = new(0, 0, 0);

    /// <summary>
    ///     The chance the counter-melody imitates the melody in a section, its phrase a bar later, an octave below, each note
    ///     on the same step above the chord it falls on as the melody's above its own, as a canon moves with the harmony: a
    ///     genre's alone.
    /// </summary>
    public static ByConvention ImitationChance { get; } = new(0, 0, 0);

    /// <summary>
    ///     The chance the counter-melody echoes the melody in a section, as a chip or FM composer echoed a lead by hand on a
    ///     spare channel: its notes an 8th later, or a dotted 8th or a quarter in a wilder song, in the melody's own sound and
    ///     register and on its pitch, quieter (<see cref="EchoDrop" />); a genre's alone.
    /// </summary>
    public static ByConvention EchoChance { get; } = new(0, 0, 0);

    /// <summary>
    ///     The chance the counter-melody sings the melody with it in a section, in unison, in the melody's register on its
    ///     own instrument, as a wordless voice doubles a pianist's line: a genre's alone.
    /// </summary>
    public static ByConvention UnisonChance { get; } = new(0, 0, 0);

    /// <summary>How much later an echo plays: an 8th, the plainest, a dotted 8th, and a quarter, the wildest.</summary>
    private static ImmutableArray<(DoublingDelay Delay, ByConvention Weight)> EchoDelays { get; } =
    [
        (new DoublingDelay(0, 0.5), new ByConvention(1, 0.5, 0.3)),
        (new DoublingDelay(0, 0.75), new ByConvention(0, 0.5, 0.4)),
        (new DoublingDelay(0, 1), new ByConvention(0, 0, 0.3))
    ];

    /// <summary>How much quieter an echo's note sounds than its source's, in the velocity's sum.</summary>
    public const double EchoDrop = -0.75;

    /// <summary>
    ///     Who doubles whom, by how many scale steps, weighed by the song's melody facet, the chance of a section, alike at
    ///     every end, the option of <see cref="GenreChoices.Doubling" /> it is a genre's by, none for a twin, which doubles
    ///     wherever it plays, whether the target is the source's twin, and how much later it plays the source's notes, weighed
    ///     by the song's melody facet, a song drawing one for each pair (<see cref="DelayOf" />).
    /// </summary>
    public static ImmutableArray<(TrackRole Source, TrackRole Target, ImmutableArray<(int Step, ByConvention Weight)> Steps, ByConvention Chance, string? Option, bool IsTwin, ImmutableArray<(DoublingDelay Delay, ByConvention Weight)> Delays)> Pairs { get; } =
    [
        (TrackRole.Melody, TrackRole.CounterMelody, [(2, Any), (-2, Any), (5, Any), (-5, Any), (3, Never), (-3, Never), (4, Never), (-4, Never)], HarmonyChance, "harmony", false, Together),
        (TrackRole.Riff, TrackRole.Bass, [(0, Any)], RiffChance, "riff", false, Together),
        (TrackRole.Riff, TrackRole.RiffTwin, TwinSteps, Any, null, true, Together),
        (TrackRole.Melody, TrackRole.CounterMelody, [(-7, Any)], ImitationChance, "imitation", false, [(new DoublingDelay(1, 0), Any)]),
        (TrackRole.Riff, TrackRole.Rhythm, [(0, Any)], RhythmChance, "rhythm", false, Together),
        (TrackRole.Melody, TrackRole.CounterMelody, [(0, Any)], EchoChance, "channelEcho", false, EchoDelays),
        (TrackRole.Melody, TrackRole.CounterMelody, [(0, Any)], UnisonChance, "unison", false, Together)
    ];

    /// <summary>Whether a pair played as late as given echoes its source: a copy in unison, later, which repeats its source's pitch rather than moving with the harmony as an imitation does.</summary>
    internal static bool Echoes(int pair, DoublingDelay delay) => delay.IsLater && Pairs[pair].Steps is [(0, _)];

    /// <summary>A pair that plays its source's notes as they fall.</summary>
    private static ImmutableArray<(DoublingDelay Delay, ByConvention Weight)> Together => [(default, Any)];

    /// <summary>How much later a song's pair plays its source's notes, drawn from a stream of the pair's own, by the song's melody facet.</summary>
    public static DoublingDelay DelayOf(int pair, IGenerationContext context, double melody) => context.Pick(ByConvention.Weigh(Pairs[pair].Delays, melody));


    /// <summary>
    ///     The chance a section of a song with a twin is the twin's, a lead line: the riff in single notes, busier, played as a
    ///     soloist plays, and its twin with it; a section that is not plays no twin. As often in a plain song as a wild one,
    ///     as whether the song has a twin leans already (<see cref="SongParts.TwinChance" />).
    /// </summary>
    public static ByConvention TwinLeadChance { get; } = new(0.5, 0.5, 0.5);

    /// <summary>How much fuller a twin lead's riff is than the song's, a lead line busier than a riff.</summary>
    public const double TwinLeadFullness = 0.3;

    /// <summary>The chance a counter-melody doubling the melody plays it in the melody's sound, twin leads a third apart.</summary>
    public const double TwinTimbreChance = 0.5;

    /// <summary>A step a doubling plays whatever the song's melody facet.</summary>
    private static ByConvention Any => new(1, 1, 1);

    /// <summary>A step the songs' doubling never plays, a genre's alone: the melody harmonised in fourths or fifths, an organum's.</summary>
    private static ByConvention Never => new(0, 0, 0);

    /// <summary>
    ///     The kinds of interval a doubling plays, by how many scale steps apart, as a genre names them
    ///     (<see cref="GenreChoices.HarmonyInterval" />): thirds and sixths, fourths and fifths, and seconds and sevenths, each
    ///     with its inversion.
    /// </summary>
    public static string IntervalOf(int step) => step.Mod(Scales.StepCount) switch
    {
        2 or 5 => "thirds",
        3 or 4 => "fourths",
        1 or 6 => "seconds",
        _ => throw new ArgumentOutOfRangeException(nameof(step), step, "A unison has no interval to harmonise in.")
    };

    /// <summary>
    ///     A pair's steps as a genre's intervals play them: each interval the genre keeps as heavy as it names it at each
    ///     end, its weight shared among the pair's steps of it as their own weights share it, evenly where the pair plays it
    ///     nowhere, so that a genre's fourths reach a melody's harmony that the songs keep in thirds; the steps of an interval
    ///     the genre leaves out left out.
    /// </summary>
    internal static ImmutableArray<(int Step, ByConvention Weight)> Leaned(ImmutableArray<(int Step, ByConvention Weight)> steps, Func<int, ByConvention?> intervals)
    {
        var kept = steps.Where(x => intervals(x.Step) is not null).ToArray();
        double Share(int step, double own, Func<ByConvention, double> end)
        {
            var of = kept.Where(x => IntervalOf(x.Step) == IntervalOf(step)).ToArray();
            var total = of.Sum(x => end(x.Weight));
            return end(intervals(step)!.Value) * (total > 0 ? own / total : 1.0 / of.Length);
        }
        return [..kept.Select(x => (x.Step, new ByConvention(Share(x.Step, x.Weight.Plain, w => w.Plain), Share(x.Step, x.Weight.Tuned, w => w.Tuned), Share(x.Step, x.Weight.Wild, w => w.Wild))))];
    }

    /// <summary>The parts that play their line in octaves now and then.</summary>
    public static ImmutableArray<TrackRole> OctaveRoles { get; } = [TrackRole.Melody, TrackRole.CounterMelody, TrackRole.Riff];

    /// <summary>
    ///     The chance a part plays a section's line in octaves, by the song's sound facet: a conventional doubling, a plain
    ///     song's too, and a little oftener in a wild one.
    /// </summary>
    public static ByConvention OctaveChance { get; } = new(0.07, 0.11, 0.15);

    /// <summary>How far the section's energy leans the octaves, as a doubled line lifts a loud section.</summary>
    public const double OctaveCoupling = 0.4;

    /// <summary>
    ///     The doublings each section draws, from a sequence of the pair's own for each section, read off the parts' notes as
    ///     they are before any is copied: who doubles whom where, by how many steps, from where to where, and how it sounds
    ///     (<see cref="Copy" /> makes them).
    /// </summary>
    /// <param name="streams">A pair's sequence for a section, by the pair's place and the section's.</param>
    /// <param name="melody">The song's melody facet, which the steps lean by.</param>
    /// <param name="delays">How much later each pair plays its source's notes in the song, by the pair's place (<see cref="DelayOf" />).</param>
    /// <param name="twinLeads">Whether an appearance is one its twin leads in, by its place, the only kind that plays a twin.</param>
    /// <param name="twinRests">Whether an appearance, by its place, leaves the riff's twin out, which then plays none of the riff.</param>
    /// <param name="playsAFigure">Whether a part plays a figure in an appearance, by its place, which no doubling into it replaces (<see cref="Figures" />).</param>
    /// <param name="blocks">A section's sequence of whether its harmonised melody plays in a block, by the section's place.</param>
    /// <param name="backs">Whether a part backs a solo in an appearance, by its place, which neither doubles a line there nor is doubled (<see cref="Solos.Backgrounds" />).</param>
    /// <param name="genre">The genre whose chances of the doublings a section draws (<see cref="GenreChoices.Doubling" />).</param>
    /// <param name="holds">What the song holds: a final chord a solo runs over, a cadenza's, where the melody runs alone and nothing doubles it.</param>
    public static ImmutableArray<DoubledLine> Plan(
        TrackEventStateTimelineMap<StateMap> song,
        IReadOnlyDictionary<int, TrackRole> roles,
        SongMap map,
        double melody,
        IReadOnlyList<DoublingDelay> delays,
        Func<int, int, IGenerationContext> streams,
        Func<int, IGenerationContext> timbres,
        Func<int, IGenerationContext> blocks,
        Func<int, bool> twinLeads,
        Func<int, bool> twinRests,
        Func<int, TrackRole, bool> playsAFigure,
        Func<int, TrackRole, bool> backs,
        Genre genre,
        IReadOnlyDictionary<int, IInstrumentTrack> definitions,
        Holds holds
    )
    {
        var trackOf = roles.TrackOf();
        // the parts doubled into in an appearance, by its place, and the pair that doubles them, which play no other pair's
        // doubling in any stretch of it, the ending's among them
        var doubling = new Dictionary<(int Track, int Index), int>();
        var plan = ImmutableArray.CreateBuilder<DoubledLine>();
        // every stretch the song plays as a section, an intro's window and the ending among them, drawn as the section it plays
        // as is; an appearance traced once, in the first stretch it doubles in
        var traced = new HashSet<(string Point, int Track, int Index)>();
        bool Traces(string point, int track, int index) => traced.Add((point, track, index));
        var events = song.TrackTimelineMap;
        foreach (var ((source, target, steps, chance, option, isTwin, _), pair) in Pairs.Select((x, i) => (x, i)))
        {
            var delay = delays[pair];
            // the pair's own steps, or a genre's intervals in their place, each its amount shared among the pair's steps of it
            // (Leaned); but an imitation's octave, which harmonises nothing, and the bass with the riff in unison, which no
            // interval of a genre's moves
            var intervals = !delay.IsLater && steps.Any(x => x.Step != 0) ? genre.Pool<int>(GenreChoices.HarmonyInterval, IntervalOf) : null;
            var leaned = intervals is null ? steps : Leaned(steps, intervals);
            // a genre whose intervals keep none of the pair's never doubles it
            var allowed = leaned.Length > 0;
            if (!trackOf.TryGetValue(source, out var sourceTrack) || !trackOf.TryGetValue(target, out var targetTrack))
                continue;

            foreach (var (span, index) in map.Plays.Select(x => (x.Span, x.Index)))
            {
                var context = streams(pair, index);
                var isDoubled = context.TestProbability(chance.At(melody, option is null ? null : genre.Chance(GenreChoices.Doubling, option)));
                // the pair's draws made all the same, but a pair a genre's intervals all leave out never doubling
                if (!allowed)
                    continue;
                var step = context.Pick(intervals is null ? ByConvention.Weigh(steps, melody) : ByConvention.WeighFilled(leaned, melody));
                // nor a final chord a solo runs over, a cadenza's, the melody running alone over the band's hold; nor, later, the
                // song's final chord, which the band strikes together and the copy would answer after its last hit
                if (holds.Meets(delay.IsLater ? LaterKeepsOutOf : KeepsOutOf, span.Start, span.End))
                    continue;
                bool Plays(int track) => events[track].EventTimeline.Any(x => x.IsWithin(span.Start, span.End));
                // a twin in the sections it leads alone, but an appearance that leaves it out, a calm section's
                // nor into a part playing a figure there, the bass's rolling or offbeat rhythm, which it keeps as a pedal is kept,
                // nor the bass with a riff the twin leads in, a lead line, under which the bass plays its own; nor a solo's
                // background, held under the soloist, nor into it
                if (!isDoubled || !Plays(sourceTrack) || !isTwin && !Plays(targetTrack) || isTwin && (!twinLeads(index) || twinRests(index)) || playsAFigure(index, target)
                    || target == TrackRole.Bass && twinLeads(index) || backs(index, source) || backs(index, target))
                    continue;

                // a section another pair doubles into already, the counter-melody harmonising it, not imitated, echoed nor sung
                // in unison too; the pair's own stretches of it, an intro's window and a hook intro as their sources, all alike
                if (doubling.TryGetValue((targetTrack, index), out var holder) && holder != pair)
                    continue;
                var echoes = Echoes(pair, delay);
                if (echoes && Traces(TracePoints.LineEcho, targetTrack, index))
                    StateTrace.RecordSection(TracePoints.LineEcho, targetTrack, span.SectionId, $"{source} {delay.In(span.Meter)} beats later", (index, source, delay.In(span.Meter)));
                else if (delay.IsLater && !echoes && Traces(TracePoints.Imitation, targetTrack, index))
                    StateTrace.RecordSection(TracePoints.Imitation, targetTrack, span.SectionId, $"{source} {delay.Bars} bar later", (index, source, delay.Bars));
                else if (!delay.IsLater && Traces(TracePoints.LineDoubling, targetTrack, index))
                    StateTrace.RecordSection(TracePoints.LineDoubling, targetTrack, span.SectionId, $"{source} {step}", (index, source, target, step));
                doubling.TryAdd((targetTrack, index), pair);
                // where the doubling part plays in the section, from the start of its first note's bar to the end of its last's
                // phrase, so that it joins in no earlier bar than it would, as into an intro that brings it in, and plays the
                // line through the bar it comes in in, its source's first beat there among it, and the phrase it holds its last
                // note over
                var own = events[isTwin ? sourceTrack : targetTrack].EventTimeline.Where(x => x.IsWithin(span.Start, span.End)).Select(x => x.Position).ToArray();
                // a counter-melody harmonising the melody in the melody's own sound now and then, as twin leads play, and in
                // a block now and then, its notes stacking their chord's
                // an echo always in its source's own sound
                // but a unison's, which in its source's sound would add nothing
                var inUnison = steps is [(0, _)];
                var inTimbre = echoes || source == TrackRole.Melody && !isTwin && !delay.IsLater && !inUnison && timbres(index).TestProbability(TwinTimbreChance);
                var block = source == TrackRole.Melody && !isTwin && !delay.IsLater && !inUnison && blocks(index).TestProbability(BlockChance.At(melody, genre.Chance(GenreChoices.Doubling, "block")));
                // a guitar doubling another's line in unison in its register, on its own instrument, as the riff and the rhythm
                // part play the riff together, and an echo on its source's; the bass with the riff in its own, an octave or two
                // under it
                var unison = inUnison && target != TrackRole.Bass && definitions[sourceTrack] is PitchInstrumentTrack sourcePart && definitions[targetTrack] is PitchInstrumentTrack targetPart
                    ? new LayerValue<PartInstrument>(StateDepths.Note, new PartInstrument((echoes ? sourcePart : targetPart).InstrumentCode, sourcePart.MinOctaveOffset, sourcePart.MaxOctaveOffset))
                    : LayerValue<PartInstrument>.Unset;
                if (block && Traces(TracePoints.BlockHarmony, targetTrack, index))
                    StateTrace.RecordSection(TracePoints.BlockHarmony, targetTrack, span.SectionId, $"{step}", index);
                plan.Add(new DoubledLine(pair, index, span, step, delay, span.BarAt(own.Min()).Start, span.PhraseAt(own.Max()).End, inTimbre, block, unison));
            }
        }

        return plan.ToImmutable();
    }

    /// <summary>
    ///     What a source's note strikes besides its line, its power chord, the riff's by its section or its chugs', and its
    ///     voices, a landing's chord or the melody's double stop (<see cref="LineChords" />, <see cref="Chugs" />): a copy in
    ///     unison on an instrument that plays chords, a guitar playing the riff with it, strikes it as its source does, and
    ///     any other, a voice singing the melody's, the bass's, a twin's or a harmony's, plays the line alone.
    /// </summary>
    internal static ImmutableArray<StateKind<int>> SourceKinds { get; } = [CompositionStateKinds.PowerChord, CompositionStateKinds.LineVoices];

    /// <summary>
    ///     The song with its lines doubled as planned (<see cref="Plan" />), each copy made from its source's notes as they
    ///     are after the stages that edit its line, a call and response's rests and a held note among them.
    /// </summary>
    /// <param name="twinRaise">How many octaves the riff and its twin play up where the twin plays, as many as the genre tunes its riff down.</param>
    public static TrackEventStateTimelineMap<StateMap> Copy(
        TrackEventStateTimelineMap<StateMap> song,
        ImmutableArray<DoubledLine> plan,
        IReadOnlyDictionary<int, TrackRole> roles,
        int twinRaise,
        IReadOnlyDictionary<int, IInstrumentTrack> definitions,
        Func<double, Place> placeOf
    )
    {
        var trackOf = roles.TrackOf();
        // the steps of the chords part's shape at a position, from the chord's root, as its note there reads them (Realizer.BandAt);
        // none where it strikes no chord since the change; read only as the steps are, where a note may need them
        var chords = definitions.Single(x => x.Value.Role == TrackRole.Chords);
        var bandAt = Realizer.BandAt(song.TrackTimelineMap[chords.Key], chords.Value, song.CommonStateTimelineMap, placeOf);
        IEnumerable<int> ShapeAt(double position)
        {
            if (bandAt(position) is { } state)
                foreach (var step in Realizer.GetChordNotes(state).Steps)
                    yield return step;
        }

        // a harmony's note off the third its chord leaves out, a sus chord's, as a second voice keeps to the chord the band
        // plays (LinePlacement.OffMissingThird)
        int Harmonised(int scaleStep, double position) => LinePlacement.OffMissingThird(scaleStep, ShapeAt(position));

        // a twin plays over the source's own state, its chords and its bars', having none of its own
        foreach (var (source, target, _, _, _, _, _) in Pairs.Where(x => x.IsTwin))
            if (trackOf.TryGetValue(source, out var sourceTrack) && trackOf.TryGetValue(target, out var targetTrack))
            {
                var twin = EventStateTimelineMap.Create(song.Duration, EventTimeline.Create<StateMap>(song.Duration), song.TrackTimelineMap[sourceTrack].StateTimelineMap);
                song = TrackEventStateTimelineMap.Create(song.Duration, song.TrackTimelineMap.SetItem(targetTrack, twin), song.CommonStateTimelineMap);
            }

        foreach (var doubling in plan)
        {
            var (source, target, _, _, _, isTwin, _) = Pairs[doubling.Pair];
            var (sourceTrack, targetTrack) = (trackOf[source], trackOf[target]);
            var (span, step, from, to, unison) = (doubling.Span, doubling.Step, doubling.From, doubling.To, doubling.Unison);
            var events = song.TrackTimelineMap;
            // an imitation's notes the bars later it plays them, an echo's the beats
            var delay = doubling.Delay.In(span.Meter);
            // in every phrase the doubled part plays, its own kept where a texture rests the doubled part, phrase by phrase
            var phrases = span.Phrases.Select(p => (p.Start, p.End))
                .Where(p => events[sourceTrack].EventTimeline.Any(x => x.IsWithin(p.Start, p.End)))
                .ToArray();
            // the source's note as it sounds, over its part's state, a section's power chords among it
            StateMap StruckAt(TimelineItem<StateMap> note) => Realizer.StateAt(note.Value, note.Position, events[sourceTrack], definitions[sourceTrack], song.CommonStateTimelineMap);
            // but from the doubling part's walk into the next section on, which it plays as its own, as LineFills placed it
            var walk = events[targetTrack].EventTimeline.Where(x => x.IsWithin(span.Start, span.End) && x.Value.GetStateValue(CompositionStateKinds.Walk) > 0)
                .Select(x => x.Position).DefaultIfEmpty(double.MaxValue).Min();
            // nor its first note where its walk from the section before leads into it, the note the walk was aimed at: its last
            // note before the section a walk's, in the bar before it, not one into an earlier section the part rested after
            var barBefore = span.Start - placeOf(span.Start - 1e-9).Meter.BarDuration;
            var walkedInto = events[targetTrack].EventTimeline.LastOrDefault(x => x.Position < span.Start - 1e-9) is { Value: not null } last
                             && last.Value.GetStateValue(CompositionStateKinds.Walk) > 0 && last.Position >= barBefore - 1e-9;
            bool Doubles(double position) => Span.Within(position, from, to) && position < walk - 1e-9 && !(walkedInto && Math.Abs(position - from) < 1e-9)
                                             && phrases.Any(p => Span.Within(position, p.Start, p.End));
            var echoes = Echoes(doubling.Pair, doubling.Delay);
            // a copy in unison striking its source's chords on an instrument that plays them, a voice singing its top note alone
            var strikes = unison.IsSet && InstrumentRoles.PlaysChords(unison.Value.Program);
            // the source's notes in the section alone, so that an imitation's first bar rests, as a canon's answer enters a
            // bar after its leader, rather than playing the section before's last bar; in unison the source's alteration as
            // it is, a chromatic riff's passing note too; a harmony a step away on the scale, off a third its chord leaves
            // out, but a twin's, which keeps its step all the way
            var doubled = events[sourceTrack].EventTimeline
                .Where(x => x.IsWithin(span.Start, span.End) && Doubles(x.Position + delay))
                .Select(x => CopyOf(x.Value, strikes ? StruckAt(x) : null, source,
                    step == 0 || isTwin ? x.Value.GetStateValue(StateKinds.ScaleStep) + step : Harmonised(x.Value.GetStateValue(StateKinds.ScaleStep) + step, x.Position + delay),
                    step == 0 ? x.Value.GetStateValue(StateKinds.Alteration) : 0, doubling.InTimbre,
                    isTwin ? twinRaise : unison.IsSet ? x.Value.GetStateValue(CompositionStateKinds.LineRaise) : 0, unison).ToTimelineItem(x.Position + delay))
                .Select(x => doubling.Block ? x.Value.With(CompositionStateKinds.LineVoices, Math.Max(x.Value.GetStateValue(CompositionStateKinds.LineVoices), BlockVoices)).ToTimelineItem(x.Position) : x);
            if (echoes)
                doubled = Echoing(doubled, delay, events[sourceTrack], definitions[sourceTrack], events[targetTrack], definitions[targetTrack], song.CommonStateTimelineMap);
            else if (doubling.Delay.IsLater)
                doubled = Answering(doubled, events[sourceTrack], definitions[sourceTrack], events[targetTrack], definitions[targetTrack], song.CommonStateTimelineMap);
            var edits = new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>>
            {
                [targetTrack] = notes => EventTimeline.Create(
                    notes.Duration,
                    notes.Where(x => !Doubles(x.Position)).Concat(doubled).OrderBy(x => x.Position)
                )
            };
            // the riff up with its twin, as they play
            if (isTwin && twinRaise > 0)
                edits[sourceTrack] = notes => EventTimeline.Create(notes.Duration,
                    notes.Select(x => Doubles(x.Position) ? x.Value.With(CompositionStateKinds.LineRaise, twinRaise).ToTimelineItem(x.Position) : x));
            song = song.MapTrackEvents(edits);
        }

        return song;
    }

    /// <summary>
    ///     A source's note as a copy of it plays it, before its delay and a block's voices: its stacked notes struck as the
    ///     source sounds them where the copy strikes them, and left out where not (<see cref="SourceKinds" />); on the step and
    ///     with the alteration the copy moves it to; marked as the source's copy, in its sound where the copy plays in it,
    ///     raised as given, and on the instrument a unison copy plays on, unset for any other.
    /// </summary>
    /// <param name="struck">The source's note as it sounds, whose stacked notes the copy strikes; none for a copy that strikes none.</param>
    private static StateMap CopyOf(StateMap note, StateMap? struck, TrackRole source, int scaleStep, int alteration, bool inTimbre, int raise, LayerValue<PartInstrument> unison) =>
        SourceKinds.Aggregate(note.Except(SourceKinds), (copy, kind) => struck is null ? copy : copy.With(kind, struck.GetStateValue(kind)))
            .With(StateKinds.ScaleStep, scaleStep)
            .With(StateKinds.Alteration, alteration)
            .With(CompositionStateKinds.Doubled, (int)source + 1)
            .With(CompositionStateKinds.SoundsAs, inTimbre ? (int)source + 1 : 0)
            .With(CompositionStateKinds.LineRaise, raise)
            .With(CompositionStateKinds.Instrument, unison);

    /// <summary>
    ///     The bass under a riff on a driven guitar, as a band's plays under its guitars: in a section it plays in, every
    ///     phrase the riff plays without it it plays with it, in unison in its own register, as the pair does; but in the
    ///     song's opening, which a riff may start alone, in a section it sits out whole, left to the guitars, a phrase its
    ///     texture leaves it out of, as the riff opening a section alone, a section the twin leads, a lead line the bass plays
    ///     its own under, and a solo's notes, the soloist's line and not the riff's. After the instruments are planned, as it
    ///     reads the program the riff sounds in a section; it draws nothing.
    /// </summary>
    /// <param name="drivenRiff">Whether the riff plays on a driven guitar in a stretch the song plays as a section, from a position in it, a phrase's start.</param>
    /// <param name="twinLeads">Whether an appearance is one its twin leads in, by its place, under which the bass plays its own.</param>
    /// <param name="bassSilent">Whether an appearance's texture leaves the bass out of a phrase, by the appearance's place and the phrase's, as one part alone does.</param>
    public static TrackEventStateTimelineMap<StateMap> UnderDrivenRiff(
        TrackEventStateTimelineMap<StateMap> song,
        IReadOnlyDictionary<int, TrackRole> roles,
        SongMap map,
        Func<Play, double, bool> drivenRiff,
        Func<int, bool> twinLeads,
        Func<int, int, bool> bassSilent
    )
    {
        var trackOf = roles.TrackOf();
        if (!trackOf.TryGetValue(TrackRole.Riff, out var riffTrack) || !trackOf.TryGetValue(TrackRole.Bass, out var bassTrack)
            || !song.TrackTimelineMap.ContainsKey(riffTrack) || !song.TrackTimelineMap.ContainsKey(bassTrack))
            return song;
        var filled = new List<TimelineItem<StateMap>>();
        foreach (var play in map.Plays.Where(x => x.Index > 0 && !twinLeads(x.Index)))
        {
            var (span, index) = (play.Span, play.Index);
            var events = song.TrackTimelineMap;
            TimelineItem<StateMap>[] In(int track, double start, double end) => [..events[track].EventTimeline.Where(x => x.IsWithin(start, end))];
            if (In(bassTrack, span.Start, span.End).Length == 0)
                continue;
            foreach (var (start, end) in span.Phrases.Select(x => (x.Start, x.End)))
                if (In(bassTrack, start, end).Length == 0 && drivenRiff(play, start))
                    filled.AddRange(In(riffTrack, start, end).Where(x => x.Value.GetStateValue(CompositionStateKinds.LineSolo) == 0 && !bassSilent(index, span.PhraseOf(x.Position)))
                        // single notes in its own register, never the twin's raise the riff took nor the octaves it plays in,
                        // as the bass doubling the riff plays it
                        .Select(x => CopyOf(x.Value, null, TrackRole.Riff, x.Value.GetStateValue(StateKinds.ScaleStep), x.Value.GetStateValue(StateKinds.Alteration), false, 0,
                            LayerValue<PartInstrument>.Unset).Except([CompositionStateKinds.Octave]).ToTimelineItem(x.Position)));
        }

        return filled.Count == 0
            ? song
            : song.MapTrackEvents(new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>>
            {
                [bassTrack] = notes => EventTimeline.Create(notes.Duration, notes.Concat(filled).OrderBy(x => x.Position))
            });
    }

    /// <summary>
    ///     The song with a line in octaves by its own part now and then, each part and section from a sequence of its own, by
    ///     the part, apart from the pairs', but a part that doubles or is doubled in the appearance (<see cref="Plan" />) or is
    ///     raised in it (<see cref="OctaveUp" />).
    /// </summary>
    /// <param name="streams">A part's sequence for a section, by the part's place and the section's.</param>
    /// <param name="sound">The song's sound facet, which the octaves lean by.</param>
    /// <param name="energies">Every appearance's energy, by its place, which the octaves lean by too.</param>
    /// <param name="genre">The genre whose chance of the octaves a section draws (<see cref="GenreChoices.Doubling" />).</param>
    public static TrackEventStateTimelineMap<StateMap> Octaves(
        TrackEventStateTimelineMap<StateMap> song,
        ImmutableArray<DoubledLine> plan,
        IReadOnlyDictionary<int, TrackRole> roles,
        SongMap map,
        double sound,
        IReadOnlyList<double> energies,
        Func<int, int, IGenerationContext> streams,
        Genre genre
    )
    {
        var trackOf = roles.TrackOf();
        var doubling = plan.SelectMany(x => new[] { (Track: trackOf[x.Source], x.Index), (Track: trackOf[x.Target], x.Index) }).ToHashSet();
        var traced = new HashSet<(int Track, int Index)>();
        foreach (var (role, place) in OctaveRoles.Select(x => (x, OctavePlaces + (int)x)))
        {
            if (!trackOf.TryGetValue(role, out var track))
                continue;

            foreach (var (span, index) in map.Plays.Select(x => (x.Span, x.Index)))
            {
                var context = streams(place, index);
                var inOctaves = context.TestProbability(SectionEnergy.Tilt(energies[index], OctaveCoupling).Chance(OctaveChance.At(sound, genre.Chance(GenreChoices.Doubling, "octaves")), 1));
                bool Plays() => song.TrackTimelineMap[track].EventTimeline.Any(x => x.IsWithin(span.Start, span.End));
                // nor a line raised there, a melody sung an octave up (OctaveUp), whose octave over it would go shrill
                bool Raised() => song.TrackTimelineMap[track].EventTimeline.Any(x => x.IsWithin(span.Start, span.End) && x.Value.GetStateValue(CompositionStateKinds.LineRaise) > 0);
                if (doubling.Contains((track, index)) || !Plays() || Raised())
                    continue;

                if (traced.Add((track, index)))
                    StateTrace.RecordSection(TracePoints.Octave, track, span.SectionId, $"{role} {inOctaves} {energies[index]:F2}", (index, role, energies[index], inOctaves));
                if (!inOctaves)
                    continue;

                song = song.MapTrackEvents(new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>>
                {
                    [track] = notes => EventTimeline.Create(
                        notes.Duration,
                        notes.Select(x => x.IsWithin(span.Start, span.End)
                            ? x.Value.With(CompositionStateKinds.Octave, 1).ToTimelineItem(x.Position)
                            : x)
                    )
                });
            }
        }

        return song;
    }

    /// <summary>
    ///     An echo's notes, each its source's a delay before, on its source's pitch over the chord it falls on, a step moved
    ///     as far as that chord's root has, and left out where that chord's scale makes no such step, as a borrowed chord's,
    ///     so that an echo repeats its source and stays in its chord's scale; and as loud as its source sounds, less
    ///     <see cref="EchoDrop" />, over the echoing part's own level.
    /// </summary>
    private static IEnumerable<TimelineItem<StateMap>> Echoing(IEnumerable<TimelineItem<StateMap>> notes, double delay, EventStateTimelineMap<StateMap> source, IInstrumentTrack sourcePart,
        EventStateTimelineMap<StateMap> echo, IInstrumentTrack echoPart, StateTimelineMap common)
    {
        foreach (var note in notes)
        {
            var (from, at) = (note.Position - delay, note.Position);
            var heard = Realizer.StateAt(note.Value, from, source, sourcePart, common);
            var step = heard.GetStateValue(StateKinds.ScaleStep);
            var pitch = Realizer.GetChord(heard).Chord.GetPitch(step);
            var over = Realizer.StateAt(note.Value, at, echo, echoPart, common);
            var chord = Realizer.GetChord(over).Chord;
            var moved = step + heard.GetStateValue(StateKinds.ChordRoot) - over.GetStateValue(StateKinds.ChordRoot);
            var steps = new[] { 0, -1, 1 }.Select(x => moved + x).Where(x => chord.GetPitch(x) == pitch).ToArray();
            if (steps.Length == 0)
                continue;
            var layers = Realizer.StateAt(StateMap.Default, at, echo, echoPart, common).GetStateValue(StateKinds.Velocity);
            yield return note.Value.With(StateKinds.ScaleStep, note.Value.GetStateValue(StateKinds.ScaleStep) + steps[0] - step)
                .With(StateKinds.Velocity, heard.GetStateValue(StateKinds.Velocity) - layers + EchoDrop).ToTimelineItem(at);
        }
    }

    /// <summary>
    ///     An imitation's notes over the line they imitate as it plays on: a note a second or a seventh from the leader's
    ///     note sounding there, as the leader's passing note heard a bar later over another chord rubs, moved to the nearest of
    ///     its chord's notes that is neither, and left out where none is, as a canon's answer bends to its leader.
    /// </summary>
    private static IEnumerable<TimelineItem<StateMap>> Answering(IEnumerable<TimelineItem<StateMap>> notes, EventStateTimelineMap<StateMap> leader, IInstrumentTrack leaderPart,
        EventStateTimelineMap<StateMap> follower, IInstrumentTrack followerPart, StateTimelineMap common)
    {
        var leading = leader.EventTimeline.ToArray();
        static bool Rubs(int step, int against) => (step - against).Mod(Scales.StepCount) is 1 or 6;
        foreach (var note in notes)
        {
            var at = Array.FindLastIndex(leading, x => x.Position <= note.Position + 1e-9);
            var heard = Realizer.StateAt(note.Value, note.Position, follower, followerPart, common);
            var own = heard.GetStateValue(StateKinds.ScaleStep);
            // the leader's note as it was struck, while it sounds, held to its end or on to its next, its step counted from the
            // chord it was struck over moved as far as the chord at the follower's note has, as an echo's is
            var struck = at < 0 ? null : Realizer.StateAt(leading[at].Value, leading[at].Position, leader, leaderPart, common);
            var against = struck is null || struck.GetStateValue(StateKinds.HeldDuration) is var held and > 0 && leading[at].Position + held <= note.Position + 1e-9
                ? (int?)null
                : struck.GetStateValue(StateKinds.ScaleStep) + struck.GetStateValue(StateKinds.ChordRoot) - heard.GetStateValue(StateKinds.ChordRoot);
            if (against is not { } other || !Rubs(own, other))
            {
                yield return note;
                continue;
            }

            var chord = Realizer.GetChordNotes(heard).Steps.Select(x => x.Mod(Scales.StepCount)).ToHashSet();
            var moves = new[] { -1, 1, -2, 2 }.Where(x => chord.Contains((own + x).Mod(Scales.StepCount)) && !Rubs(own + x, other)).ToArray();
            if (moves.Length > 0)
                yield return note.Value.With(StateKinds.ScaleStep, note.Value.GetStateValue(StateKinds.ScaleStep) + moves[0]).ToTimelineItem(note.Position);
        }
    }
}

/// <summary>
///     A doubling a section draws (<see cref="LineDoubling.Plan" />): a pair of <see cref="LineDoubling.Pairs" />, by its
///     place, in a stretch the song plays as a section, by the appearance's place and its span, the scale steps the copy plays
///     its source's notes apart, how much later, where the doubling part plays it, from its first note to the end of its last's phrase, whether
///     it plays in the melody's sound and in a block, and the instrument a unison copy plays on, unset for any other.
/// </summary>
internal readonly record struct DoubledLine(int Pair, int Index, SectionSpan Span, int Step, DoublingDelay Delay, double From, double To, bool InTimbre, bool Block, LayerValue<PartInstrument> Unison)
{
    /// <summary>The part whose line is doubled.</summary>
    public TrackRole Source => LineDoubling.Pairs[Pair].Source;

    /// <summary>The part that doubles it.</summary>
    public TrackRole Target => LineDoubling.Pairs[Pair].Target;

    /// <summary>Where a note of the copy at a position plays its source's: as much earlier as the copy plays later.</summary>
    public double Copies(double position) => position - Delay.In(Span.Meter);
}

/// <summary>How much later a doubling plays its source's notes (<see cref="LineDoubling.Pairs" />): whole bars, as a canon's answer enters, and beats more.</summary>
internal readonly record struct DoublingDelay(int Bars, double Beats)
{
    /// <summary>Whether the copy plays later than its source at all.</summary>
    public bool IsLater => Bars > 0 || Beats > 0;

    /// <summary>The delay in beats in a meter.</summary>
    public double In(Meter meter) => Bars * meter.BarDuration + Beats;
}

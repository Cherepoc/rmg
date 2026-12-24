using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;

namespace Rmg.Tests.Scales;

public sealed class ScalesTest
{
    private static IEnumerable<Scale> AllScales => Rmg.Core.Composition.Scales.All;

    [Test]
    public async Task EveryScale_HasSevenAscendingNotesFromTheRootWithinAnOctave()
    {
        foreach (var scale in AllScales)
        {
            await Assert.That(scale.Offsets.Length).IsEqualTo(7);
            await Assert.That(scale.Offsets[0]).IsEqualTo(0);
            await Assert.That(scale.Offsets.Zip(scale.Offsets.Skip(1)).All(x => x.First < x.Second)).IsTrue();
            await Assert.That(scale.Offsets[^1]).IsLessThan(12);
        }
    }

    [Test]
    public async Task AScaleOfOtherThanSevenNotes_IsRefused()
    {
        await Assert.That(() => new Scale("Major pentatonic", [0, 2, 4, 7, 9], new ByConvention(1, 1, 1)) { Description = "" }).Throws<ArgumentException>();
        await Assert.That(() => new Scale("Octatonic", [0, 1, 3, 4, 6, 7, 9, 10], new ByConvention(1, 1, 1)) { Description = "" }).Throws<ArgumentException>();
    }

    [Test]
    public async Task Scales_AreDistinct_AndWeighted()
    {
        await Assert.That(AllScales.Select(x => x.Name).Distinct().Count()).IsEqualTo(AllScales.Count());
        await Assert.That(AllScales.Select(x => string.Join(",", x.Offsets)).Distinct().Count()).IsEqualTo(AllScales.Count());
        await Assert.That(AllScales.All(x => x.Weight.Tuned > 0)).IsTrue();
    }

    [Test]
    [Arguments(0.0)]
    [Arguments(0.5)]
    [Arguments(1.0)]
    public async Task Pick_FollowsTheWeights_AtTheFacet(double unconventionality)
    {
        const int drawCount = 100_000;
        var context = new GenerationContext(1);
        var counts = Enumerable.Range(0, drawCount)
            .Select(_ => Rmg.Core.Composition.Scales.Pick(context, unconventionality, Genre.None))
            .CountBy(x => x)
            .ToDictionary();
        var weightSum = AllScales.Sum(x => x.Weight.At(unconventionality));

        foreach (var scale in AllScales)
            await Assert.That(counts.GetValueOrDefault(scale) / (double)drawCount).IsEqualTo(scale.Weight.At(unconventionality) / weightSum).Within(0.01);
    }

    [Test]
    public async Task Sections_AreInScalesOfTheTable_TheSongsFirstInTheSongsScale()
    {
        var scales = new HashSet<string>();
        for (var seed = 0; seed < 32; seed++)
        {
            var song = TestCorpus.Get(seed);
            var timeline = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.ScaleOffsets);
            var traced = song.Trace.Where(x => x.Point == TracePoints.SectionScale).ToDictionary(x => x.Section, x => ((Scale)x.Value!).Name);

            // every section plays the scale it drew, one of the table's, from its start, an appearance with a mode of its own its own
            foreach (var (span, index) in song.Map.Sections.Select((x, i) => (x, i)))
            {
                var scale = AllScales.SingleOrDefault(x => x.Offsets.SequenceEqual(timeline.GetEffectiveValueAt(span.Start)));
                await Assert.That(scale).IsNotNull();
                await Assert.That(scale!.Name).IsEqualTo(((Scale)song.EntryAt(TracePoints.SectionScale, index)!.Value!).Name).Because($"seed {seed}, appearance {index}");
            }

            // the song's first section in the song's scale
            var (_, songScale) = ((HarmonicUnconventionality, Scale))song.Trace.Single(x => x.Point == TracePoints.SongHarmony).Value!;
            await Assert.That(traced[song.Map.Sections[0].SectionId]).IsEqualTo(songScale.Name).Because($"seed {seed}");
            scales.Add(traced[song.Map.Sections[0].SectionId]);
        }

        // 32 songs reach well beyond minor and major
        await Assert.That(scales.Count).IsGreaterThanOrEqualTo(4);
    }

    [Test]
    public async Task ASectionsScale_IsTheSongs_UnlessItChanges_ToACloseOneMostOften()
    {
        var context = new GenerationContext(1);
        var picks = Enumerable.Range(0, 20_000).Select(_ => Rmg.Core.Composition.Scales.PickSection(context, Rmg.Core.Composition.Scales.NaturalMinor, 0.5, Tilt.None, Tilt.None, Genre.None)).ToArray();
        var changed = picks.Where(x => x != Rmg.Core.Composition.Scales.NaturalMinor).ToArray();

        await Assert.That(changed.Length / (double)picks.Length).IsEqualTo(Rmg.Core.Composition.Scales.SectionChange.Tuned).Within(0.01);
        // a close one most often, the major, three notes away, the likeliest of the others (64% close as tuned)
        await Assert.That(changed.Count(x => x.Distance(Rmg.Core.Composition.Scales.NaturalMinor) == 1)).IsGreaterThan(changed.Length / 2);
    }

    [Test]
    public async Task ASectionsScale_NeverChangesAtThePlainEnd_AndAlwaysAtTheWild_ToAWildOne()
    {
        var context = new GenerationContext(1);
        var minor = Rmg.Core.Composition.Scales.NaturalMinor;
        var plain = Enumerable.Range(0, 2000).Select(_ => Rmg.Core.Composition.Scales.PickSection(context, minor, 0, Tilt.None, Tilt.None, Genre.None)).ToArray();
        var wild = Enumerable.Range(0, 2000).Select(_ => Rmg.Core.Composition.Scales.PickSection(context, minor, 1, Tilt.None, Tilt.None, Genre.None)).ToArray();

        await Assert.That(plain.All(x => x == minor)).IsTrue();
        await Assert.That(wild.All(x => x != minor && x.Weight.Wild > 0)).IsTrue();
    }

    [Test]
    public async Task Brightness_OrdersTheModes_AndDistance_CountsTheNotesThatDiffer()
    {
        string[] modes = ["Lydian", "Major", "Mixolydian", "Dorian", "Natural minor", "Phrygian", "Locrian"];
        string[] order = [..AllScales.Where(x => modes.Contains(x.Name)).OrderByDescending(x => x.Brightness).Select(x => x.Name)];

        await Assert.That(order.SequenceEqual(["Lydian", "Major", "Mixolydian", "Dorian", "Natural minor", "Phrygian", "Locrian"])).IsTrue();
        await Assert.That(Rmg.Core.Composition.Scales.Major.Distance(Rmg.Core.Composition.Scales.NaturalMinor)).IsEqualTo(3);
        await Assert.That(Rmg.Core.Composition.Scales.HarmonicMinor.Distance(Rmg.Core.Composition.Scales.NaturalMinor)).IsEqualTo(1);
    }

    /// <summary>The central rule, over 64 songs; ROADMAP.md lists those it fails on at other offsets of the corpus.</summary>
    [Test]
    public async Task EveryPitchedNote_IsInItsSectionsScaleAndTheKey_WithTheStepsRaisedWhereTheyAre()
    {
        foreach (var seed in Enumerable.Range(0, 64))
            await InItsScale(TestCorpus.Get(seed), $"seed {seed}");
    }

    /// <summary>The central rule over one song: every pitched note in its section's scale and the key, with the steps raised where they are.</summary>
    /// <param name="because">The song, as a failure names it.</param>
    internal static Task InItsScale(CorpusSong corpus, string because) => InItsScale(corpus, because, (_, _) => false);

    /// <summary>The central rule over one song, but for the notes a test keeps from it, by their part and their place as rendered.</summary>
    /// <param name="because">The song, as a failure names it.</param>
    /// <param name="kept">Whether a part's note at a place is kept from the rule, as a known failure older than the test's change.</param>
    internal static async Task InItsScale(CorpusSong corpus, string because, Func<TrackRole, double, bool> kept)
    {
        var song = corpus.Song;
        var common = song.TrackEventStateTimelineMap.CommonStateTimelineMap;
        var offsets = common.GetStateTimeline(StateKinds.ScaleOffsets);
        var keys = common.GetStateTimeline(StateKinds.KeyOffset);
        var alterations = common.GetStateTimeline(StateKinds.ScaleAlterations);
        StepAlterations AlteredAt(double position) => alterations.GetEffectiveValueAt(position) is { IsSet: true } altered ? altered.Value : StepAlterations.None;
        // a chord moved by semitones, a chromatic passing chord, its scale with it
        int KeyAt(double position) => keys.GetEffectiveValueAt(position) + common.GetEffectiveStateMapAt(position).GetStateValue(StateKinds.ChordShift);
        var approaches = common.GetStateTimeline(StateKinds.ChordApproach);
        // a bass note leads into a change of chord in the beat before it
        var changes = corpus.ChordChanges;
        // a section whose melody or riff takes a line scale of its own, whose notes any part may play as a solo or a doubling,
        // wherever the song plays it, an intro quoting it and the ending among them
        var lineScaled = corpus.Trace.Where(x => x.Point == TracePoints.LineScale && (LineScale)x.Value! > LineScale.Pentatonic).Select(x => x.Section).ToHashSet();
        // and a section looping its lines, whose own scale recorded is the one it drew
        lineScaled.UnionWith(corpus.Trace.Where(x => x.Point == TracePoints.LinesFrom && x.Value is int source && lineScaled.Contains(source)).Select(x => x.Section).ToArray());
        var ownLineScales = song.Map!.Plays.Where(x => lineScaled.Contains(x.Span.SectionId)).Select(x => x.Span).ToArray();

        // a pedal's, the bass holding the new key's dominant under the old key's last bar on purpose, however swung
        var pedals = ((ImmutableArray<(double Change, ImmutableArray<double> Chords, KeyChange.Device Device)>)corpus.Trace.Single(x => x.Point == TracePoints.KeyPreparation).Value!)
            .Where(x => x.Device == KeyChange.Device.Pedal).Select(x => (From: x.Chords[0], To: x.Change)).ToArray();

        // the sections that push their changes
        var pushing = corpus.Trace.Where(x => x.Point == TracePoints.Push && (bool)x.Value!).Select(x => x.Section).ToHashSet();
        // wherever the song plays them, a hook intro's and the ending's among them, as the pushes walk the plays
        bool Pushes(double position) => song.Map!.PlayingAt(position)?.Span.SectionId is { } section && pushing.Contains(section);

        var tracks = corpus.Rendered.Tracks.Where(x => !x.IsPercussionInstrument).ToArray();
        // a pinch harmonic, which sounds its string's overtone, the note's octave and fifth, wherever the scale is, as played
        var swing = Render.GetSwing(song);
        var pinched = song.Notes!.Values.SelectMany(x => x).Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Pinch) > 0).Select(x => swing.Apply(x.Position)).ToArray();
        // and a planed stack, a chord's shape moved whole by a soloist or a planing section, leaving the scale on purpose
        var planed = song.Notes!.Values.SelectMany(x => x).Where(x => x.Value.State.GetStateValue(CompositionStateKinds.LinePlanes) > 0).Select(x => swing.Apply(x.Position)).ToArray();

        await Assert.That(tracks.Sum(x => x.NoteTimeline.Count)).IsGreaterThan(0);
        // a note struck again while it sounds, judged where it started
        var realized = song.Notes!.Where(x => song.TrackDefinitions[x.Key] is PitchInstrumentTrack).ToDictionary(x => song.TrackDefinitions[x.Key].Role, x => x.Value);
        foreach (var track in tracks)
        foreach (var rendered in track.NoteTimeline)
        {
            var note = realized.GetValueOrDefault(track.Role)?.Where(x => x.Value.Pitches.Contains(rendered.Value.Offset)
                           && swing.Apply(x.Position) < rendered.Position - 1e-3 && swing.Apply(x.Position + x.Value.Duration) > rendered.Position + 1e-3)
                       .Select(x => (TimelineItem<RenderedNote>?)rendered.Value.ToTimelineItem(swing.Apply(x.Position))).LastOrDefault() ?? rendered;
            // a bass note leading into the next chord by a semitone leaves the scale on purpose: the last before the change,
            // wherever it falls, by how its line leads there, the note's own, the bar's where it has none
            var sounding = realized.GetValueOrDefault(track.Role)?.LastOrDefault(x => swing.Apply(x.Position) <= note.Position + 1e-3);
            var approach = (ChordApproach)(sounding?.Value.State.GetStateValue(CompositionStateKinds.LineApproach) is > 0 and var own ? own : approaches.GetEffectiveValueAt(note.Position));
            var nextChange = changes.Where(x => x > note.Position + 1e-9).DefaultIfEmpty(double.MaxValue).Min();
            // a change a pushing section strikes an eighth early, its arrival there; read from the notes as placed, where the
            // pocket has not yet moved them off the beat, the rendered notes' where none sounds
            var isLastBefore = sounding is { } placed
                ? !realized[track.Role].Any(x => x.Position > placed.Position + 1e-9 && x.Position < nextChange - 1e-9
                                                 && !(Pushes(x.Position) && Math.Abs(x.Position - (nextChange - Rmg.Core.Composition.Pushes.Early)) < 1e-6))
                : !track.NoteTimeline.Any(x => x.Position > note.Position + 1e-9 && x.Position < nextChange - 1e-9
                                               && !(Pushes(x.Position) && Math.Abs(x.Position - (nextChange - Rmg.Core.Composition.Pushes.Early)) < 1e-3));
            var isChromaticApproach = track.Role == TrackRole.Bass && isLastBefore && approach is ChordApproach.HalfStepBelow or ChordApproach.HalfStepAbove;
            // a pedal holding its note over the chords, a key change's or a section's, as it holds it where it starts, the
            // bass's or the pad's where the song has no bass
            var isPedal = track.Role == TrackRole.Bass && pedals.Any(x => note.Position >= x.From - (Pushes(x.From) ? Rmg.Core.Composition.Pushes.Early : 0) - 0.2 && note.Position < x.To)
                          || sounding?.Value.State.GetStateValue(CompositionStateKinds.Pedal) > 0;
            // a line keeping a scale of its own, its ornaments' neighbours in it too
            var ownScale = sounding?.Value.State.GetStateValue(CompositionStateKinds.LineScale) > (int)LineScale.Pentatonic;
            // a solo's run approaching its next note on the beat chromatically, its scale step altered, on purpose (SoloLines)
            var soloApproach = sounding?.Value.State is { } state && state.GetStateValue(CompositionStateKinds.SoloIntensity) > 0 && state.GetStateValue(StateKinds.Alteration) != 0;
            // and a chromatic walk-up's note, a wild song's way into a chord by semitones (LineFills.WalkUps)
            var isChromaticWalk = sounding?.Value.State is { } walked && walked.GetStateValue(CompositionStateKinds.Walk) > 0
                                                                     && (ChordApproach)walked.GetStateValue(CompositionStateKinds.LineApproach) == ChordApproach.ChromaticWalk;
            if (kept(track.Role, note.Position) || isChromaticApproach || isChromaticWalk || isPedal || ownScale || soloApproach || ownLineScales.Any(x => note.Position >= x.Start && note.Position < x.End) || pinched.Any(x => Math.Abs(x - note.Position) < 1e-3) || planed.Any(x => Math.Abs(x - note.Position) < 1e-3))
                continue;

            var scale = Rmg.Core.Composition.Realizer.AlterScaleSteps(offsets.GetEffectiveValueAt(note.Position), AlteredAt(note.Position));
            var key = KeyAt(note.Position);
            var pitchClasses = scale.Select(x => ((x + key) % 12 + 12) % 12).ToHashSet();
            // a track's last note before a change leads into the next chord from its scale, which a key change moves
            if (nextChange < double.MaxValue && isLastBefore)
            {
                var nextScale = Rmg.Core.Composition.Realizer.AlterScaleSteps(offsets.GetEffectiveValueAt(nextChange), AlteredAt(nextChange));
                pitchClasses.UnionWith(nextScale.Select(x => ((x + KeyAt(nextChange)) % 12 + 12) % 12));
            }
            await Assert.That(pitchClasses).Contains(note.Value.Offset % 12).Because($"{because}, {track.Role} at {note.Position}");
        }
    }
}

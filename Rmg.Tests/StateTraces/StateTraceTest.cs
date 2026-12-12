using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;

namespace Rmg.Tests.StateTraces;

public sealed class StateTraceTest
{
    private static readonly HashSet<int> SnareTracks =
    [
        ..new[] { DrumDefinitions.AcousticSnare, DrumDefinitions.ElectricSnare, DrumDefinitions.Clap }
            .Select(DrumGroups.GetTrackNumber)
    ];

    private static readonly string[] Layers =
    [
        "Song", "Section", "Track", "Track role", "Section track", "Drum", "Drum role", "Drum group", "Section drum group",
        "Bar pattern", "Beat", "Note", "Bar", StateContribution.UnlabeledLayer
    ];

    /// <summary>
    ///     Every part's bar patterns traced, in the corpus's first song that plays drums, as a song of another corpus may
    ///     leave them out; failing where none of the first 64 does.
    /// </summary>
    [Test]
    public async Task Trace_RecordsEveryTracksBarPatterns()
    {
        for (var seed = 1; seed <= 64; seed++)
        {
            using var trace = StateTrace.Start();
            var song = SongGenerator.GenerateSong(TestCorpus.SongSeed(seed));
            // every part with notes of its own, a riff's twin playing the riff's and the solo part a solo's, but a pad, whose
            // chords come of the chord changes, not of bar patterns; a drum's where a section's kit has it, as a crash only a
            // fill or a landing strikes plays no pattern
            var kits = trace.Entries.Where(x => x.Point == TracePoints.Kit).SelectMany(x => ((SectionKit)x.Value!).Drums).Select(DrumGroups.GetTrackNumber).ToHashSet();
            var expected = song.TrackDefinitions.Where(x => x.Value.Role.HasNotesOfItsOwn() && x.Value.Role != Rmg.Core.Songs.TrackRole.Pad
                                                            && (!song.IsDrum(x.Key) || kits.Contains(x.Key))).Select(x => x.Key).ToArray();
            if (!expected.Any(song.IsDrum))
                continue;

            var tracks = trace.Entries.Where(x => x.Point == TracePoints.BarPattern).Select(x => x.Track).ToHashSet();
            await Assert.That(trace.Entries.Count).IsGreaterThan(0);
            await Assert.That(tracks.IsSupersetOf(expected)).IsTrue().Because($"seed {seed}, untraced: {string.Join(", ", expected.Except(tracks))}");
            // a bar of its section's pattern, and a place in it, in its section's meter, the song's for an entry of no section
            var meters = song.Map!.Sections.GroupBy(x => x.SectionId).ToDictionary(x => x.Key, x => x.First().Meter);
            await Assert.That(trace.Entries.All(x => x.Bar >= 0 && x.Bar < meters.GetValueOrDefault(x.Section, song.Map.Meter).PatternBarCount)).IsTrue();
            await Assert.That(trace.Entries.All(x => x.Position >= 0 && x.Position < meters.GetValueOrDefault(x.Section, song.Map.Meter).BarDuration)).IsTrue();
            return;
        }

        throw new InvalidOperationException("None of the corpus's first 64 songs plays drums.");
    }

    [Test]
    public async Task ChordPick_IsExplainedBySongSectionAndBar()
    {
        var index = CompositionStateKinds.ChordPool.Index;
        var layers = new HashSet<string>();
        // over a few songs, as a plain song's bars may move none of its picks
        foreach (var seed in Enumerable.Range(1, 8))
        {
            using var trace = StateTrace.Start();
            SongGenerator.GenerateSong(TestCorpus.SongSeed(seed));
            var chordEntries = trace.Entries.Where(x => x.Point == TracePoints.Chord).ToArray();
            await Assert.That(chordEntries.Length).IsGreaterThan(0);
            foreach (var entry in chordEntries)
            {
                var contributions = entry.StateMap.Explain(index);
                layers.UnionWith(contributions.Select(x => x.Layer));

                // the pick adds up from the shared layers alone, and the pool it picks from is there
                await Assert.That(contributions.Sum(x => (int)x.Value)).IsEqualTo(entry.StateMap.GetStateValue(index));
                await Assert.That(entry.StateMap.GetStateValue(CompositionStateKinds.ChordPool.Collection).Length).IsGreaterThan(0);
            }
        }

        // the bar's part is named now, and no track's layer takes part
        await Assert.That(layers.IsSubsetOf(["Song", "Section", "Bar"])).IsTrue();
        await Assert.That(layers).Contains("Bar");
    }

    /// <summary>
    ///     The snare's bar patterns of the corpus's first song that plays a snare, traced, those the test asks for among them,
    ///     as a song of another corpus may play none, or its snare in another role; failing where none of the first 64 does.
    /// </summary>
    private static StateTraceEntry[] SnareBarPatterns(Func<StateTraceEntry, bool>? asked = null)
    {
        for (var index = 1; index <= 64; index++)
        {
            using var trace = StateTrace.Start();
            SongGenerator.GenerateSong(TestCorpus.SongSeed(index));
            var entries = trace.Entries.Where(x => x.Point == TracePoints.BarPattern && SnareTracks.Contains(x.Track) && (asked is null || asked(x))).ToArray();
            if (entries.Length > 0)
                return entries;
        }

        throw new InvalidOperationException("None of the corpus's first 64 songs traced a snare's bar pattern as asked.");
    }

    [Test]
    public async Task SnareBackbeat_IsExplainedByItsLayers()
    {
        var kind = CompositionStateKinds.Rhythm.Phase.Rank;
        // a snare-group drum playing the backbeat there, as a clap may play the ground or a colour, its rank one the layers
        // add up to past 0, the default, which a map does not keep, nor its parts
        bool Backbeat(StateTraceEntry x) => (DrumRole)x.StateMap.GetStateValue(CompositionStateKinds.DrumRole).Value == DrumRole.Backbeat && x.StateMap.GetStateValue(kind) != 0;
        var explained = SnareBarPatterns(Backbeat);
        await Assert.That(explained.Length).IsGreaterThan(0);
        foreach (var entry in explained)
        {
            var contributions = entry.StateMap.Explain(kind);

            // every layer is a known one, and the parts add up to the value
            await Assert.That(contributions.All(x => Layers.Contains(x.Layer))).IsTrue();
            await Assert.That(contributions.Sum(x => (int)x.Value)).IsEqualTo(entry.StateMap.GetStateValue(kind));
        }

        // and the backbeat's +1 is there, from the snare's role, in the bars whose layers above them keep it, as a section
        // moving the phase back to 0 drops it with its parts and a bar's move is then its alone, so that the first song may
        // have none: a song's
        await Assert.That(SnareBarPatterns(x => Backbeat(x) && x.StateMap.Explain(kind).Contains(new StateContribution(DrumRoles.Layer, 1)))).IsNotEmpty();
    }

    [Test]
    public async Task EveryRhythmLayer_ContributesToSomeBarPattern()
    {
        var layers = SnareBarPatterns()
            .SelectMany(x => x.StateMap.Explain(CompositionStateKinds.Rhythm.Phase.RankedOffset))
            .Select(x => x.Layer)
            .ToHashSet();

        // the phase's offset is drawn in every rhythm layer, so each shows up
        await Assert.That(layers.IsSupersetOf([Rmg.Core.Events.Layers.Song, Rmg.Core.Events.Layers.Section, Rmg.Core.Events.Layers.Track, Rmg.Core.Events.Layers.SectionTrack, Rmg.Core.Events.Layers.DrumGroup, Rmg.Core.Events.Layers.SectionDrumGroup, Rmg.Core.Events.Layers.BarPattern])).IsTrue();
    }

    [Test]
    [Arguments(3)]
    [Arguments(4)]
    public async Task ATrace_ChangesNothingInTheSong(int seed)
    {
        static byte[] Midi(int seed)
        {
            var stream = new MemoryStream();
            Rmg.Core.Rendering.Render.RenderSong(SongGenerator.GenerateSong(TestCorpus.SongSeed(seed))).Write(stream, null);
            return stream.ToArray();
        }

        var untraced = Midi(seed);
        byte[] recorded, explained;
        using (StateTrace.Start(explains: false))
            recorded = Midi(seed);
        using (StateTrace.Start())
            explained = Midi(seed);

        await Assert.That(recorded.SequenceEqual(untraced)).IsTrue();
        await Assert.That(explained.SequenceEqual(untraced)).IsTrue();
    }

    [Test]
    public async Task ARecordingTrace_KeepsNoContributions()
    {
        using var trace = StateTrace.Start(explains: false);
        SongGenerator.GenerateSong(TestCorpus.SongSeed(1));

        var entries = trace.Entries.Where(x => x.Point == TracePoints.BarPattern).ToArray();
        await Assert.That(entries.Length).IsGreaterThan(0);
        await Assert.That(entries.All(x => x.StateMap.Explain(CompositionStateKinds.Rhythm.Phase.RankedOffset).IsEmpty)).IsTrue();
    }

    [Test]
    public async Task WithoutTrace_StatesKeepNoContributions()
    {
        var map = new StateMapBuilder("Song", perTrack: false)
            .Add(StateKinds.KeyOffset, 2)
            .ToStateMap(new Rmg.Core.Probabilities.GenerationContext(0))
            .MergeWith(StateMap.FromStates([StateKinds.KeyOffset.CreateState(3)]));

        await Assert.That(map.Explain(StateKinds.KeyOffset).IsEmpty).IsTrue();
    }

    [Test]
    public async Task Trace_AlreadyRunning_ResultsIn_InvalidOperation()
    {
        using var trace = StateTrace.Start();

        await Assert.That(() => StateTrace.Start()).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task DisposedTrace_StopsRecording()
    {
        var trace = StateTrace.Start();
        trace.Dispose();
        SongGenerator.GenerateSong(TestCorpus.SongSeed(1));

        await Assert.That(trace.Entries.Count).IsEqualTo(0);

        // and another can start
        using var next = StateTrace.Start();
        await Assert.That(next.Entries.Count).IsEqualTo(0);
    }
}

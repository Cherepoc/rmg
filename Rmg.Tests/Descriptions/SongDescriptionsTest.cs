using System.Text.Json;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Descriptions;

public sealed class SongDescriptionsTest
{
    private static Rmg.Core.Songs.SongDescription Describe(CorpusSong song) => SongDescriptions.Of(song.Song, song.Rendered, song.Trace);

    [Test]
    public async Task ASong_IsDescribedSectionBySection_AsItsTracePlaysIt()
    {
        foreach (var song in TestCorpus.Stream(32))
        {
            var description = Describe(song);
            var structure = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

            // every section in the order it plays, named by its role, its bars adding up to the song's
            await Assert.That(description.Sections.Select(x => x.Place)).IsEquivalentTo(Enumerable.Range(1, song.Map.Sections.Length), CollectionOrdering.Matching);
            foreach (var (section, span) in description.Sections.Zip(song.Map.Sections))
            {
                var role = structure.Roles[span.SectionId];
                await Assert.That(section.Name.StartsWith(role == SectionRole.Free ? "Section " : role == SectionRole.PreChorus ? "Pre-chorus" : role == SectionRole.PostChorus ? "Post-chorus" : role.ToString())).IsTrue();
                await Assert.That(section.Bars).IsEqualTo(span.BarCount);
                await Assert.That(section.Energy).IsIn(["quiet", "medium", "loud"]);
                await Assert.That(section.TimeSignature is null).IsEqualTo(span.Meter.HasSameBar(song.Map.Meter));
            }

            await Assert.That(description.Bars).IsEqualTo(description.Sections.Sum(x => x.Bars));
            await Assert.That(description.Seconds).IsGreaterThan(0);
            // the parts that play, and every drum it names playing
            await Assert.That(description.Parts.Select(x => x.Role).Distinct().Count()).IsEqualTo(description.Parts.Length);
            await Assert.That(description.Drums is null).IsEqualTo(!song.PlaysDrums);
            await Assert.That(description.Melody is null).IsEqualTo(song.Song.TrackDefinitions.All(x => x.Value.Role != TrackRole.Melody) || song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key].Role == TrackRole.Melody).All(x => x.Value.Count == 0));
        }
    }

    /// <summary>
    ///     A section's chords are its progression's, each named wherever the chords part plays two pitch classes or more for
    ///     it, by the root of a note struck for its change, in a section that pushes its changes as well, whose push an eighth
    ///     early is the change's, not the chord's before it (<see cref="TracePoints.PushedChanges" />).
    /// </summary>
    [Test]
    public async Task ASectionsChords_AreItsProgressions_EveryOneNamed_WhereTheChordsPlay()
    {
        var (named, rooted, rootedPushed) = (0, 0, 0);
        foreach (var song in TestCorpus.Stream(64))
        {
            var description = Describe(song);
            var progressions = song.Trace.Where(x => x.Point == TracePoints.Progression).GroupBy(x => x.Section).ToDictionary(x => x.Key, x => ((System.Collections.Immutable.ImmutableArray<int>)x.First().Value!).Length);
            var rhythms = song.Trace.Where(x => x.Point == TracePoints.HarmonicRhythm).GroupBy(x => x.Section).ToDictionary(x => x.Key, x => (HarmonicRhythm)x.First().Value!);
            var pushes = song.Trace.Where(x => x.Point == TracePoints.PushedChanges).ToDictionary(x => x.Track, x => (System.Collections.Immutable.ImmutableArray<double>)x.Value!);
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            var parts = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key].Role == TrackRole.Chords)
                .Select(x => (Notes: x.Value, Pushed: pushes.GetValueOrDefault(x.Key, []))).ToArray();
            // the notes a part strikes for a chord, from its change, or a push's eighth before it, to the next's, or to its
            // section's end where a cut ends it first
            TimelineItem<RealizedNote>[] StruckFor(double start, double end)
            {
                double From(System.Collections.Immutable.ImmutableArray<double> pushed, double at) => pushed.Any(x => Math.Abs(x - at) < 1e-6) ? at - Pushes.Early : at;
                return [..parts.SelectMany(part => part.Notes.Where(n => n.IsWithin(From(part.Pushed, start), From(part.Pushed, end))))];
            }

            foreach (var (section, span) in description.Sections.Zip(song.Map.Sections))
            {
                await Assert.That(section.Chords.Length).IsEqualTo(progressions.GetValueOrDefault(span.SectionId));
                named += section.Chords.Count(x => x.Name is not null);
                // named wherever the chords part plays two pitch classes or more for it in an appearance of its section
                if (!rhythms.TryGetValue(span.SectionId, out var rhythm))
                    continue;
                for (var i = 0; i < section.Chords.Length; i++)
                {
                    var (at, length) = (rhythm.Changes[i], rhythm.LengthOf(i));
                    var appearances = song.Map.Sections.Where(x => x.SectionId == span.SectionId).Select(x => (Change: x.Start + at, Notes: StruckFor(x.Start + at, Math.Min(x.Start + at + length, x.End))))
                        .Where(x => x.Notes.SelectMany(n => n.Value.Pitches).Select(p => p.Mod(12)).Distinct().Count() >= 2).ToArray();
                    if (appearances.Length > 0)
                        await Assert.That(section.Chords[i].Name).IsNotNull().Because($"seed {song.Seed}, section {span.SectionId}, chord {i}");
                    if (appearances.Length == 0 || section.Chords[i].Name is not { } name)
                        continue;
                    // its root the chord's the part plays there, in the first appearance it plays it in, its section's home and
                    // its moves by semitones among it, where it had been named a step of the tonic's; the note it is read from
                    // struck for the chord's own change, a pushed one's too, not the next one's push
                    var (change, first) = appearances[0];
                    var root = ChordNames.KeyNames[Rmg.Core.Composition.Realizer.GetChord(first[0].Value.State).Chord.Root.Mod(12)];
                    rooted++;
                    var pushed = parts.Any(x => x.Pushed.Any(y => Math.Abs(y - change) < 1e-6));
                    rootedPushed += pushed ? 1 : 0;
                    await Assert.That(name.StartsWith(root) && (name.Length == root.Length || name[root.Length] is not ('♯' or '♭'))).IsTrue()
                        .Because($"seed {song.Seed}, section {span.SectionId}, chord {i}: {name}, played on {root}");
                    // the marks the chord's span holds, its change's and an inner line's steps over it, a cliché's or a
                    // suspension's, which move the chord it names; but the note a silent start holds from the song's first
                    // beat, struck for the chord it is held into, later (SilentStart)
                    if (first[0].Position < 1e-9 && song.Trace.Any(x => x.Point == TracePoints.SilentStart && x.Value is TrackRole.Chords))
                        continue;
                    var end = Math.Min(change + length, song.Map.Sections.First(x => x.IsWithin(change)).End);
                    var marks = common.GetStateTimeline(StateKinds.ChordChange).Where(x => x.Position > change + 1e-6 && x.Position < end - 1e-6)
                        .Select(x => common.GetEffectiveStateMapAt(x.Position).GetStateValue(StateKinds.ChordChange)).Append(common.GetEffectiveStateMapAt(change).GetStateValue(StateKinds.ChordChange)).ToHashSet();
                    await Assert.That(marks).Contains(first[0].Value.State.GetStateValue(StateKinds.ChordChange))
                        .Because($"seed {song.Seed}, section {span.SectionId}, chord {i} at {change}{(pushed ? ", pushed" : "")}: {name}");
                }
            }
        }

        Console.WriteLine($"chords named {named}, by their roots {rooted}, {rootedPushed} of them pushed");
        await Assert.That(named).IsGreaterThan(0);
        await Assert.That(rooted).IsGreaterThan(100);
        // seen 117, 72 and 115 at offsets 0, a million and 20787000000, of 2636, 2601 and 2752 rooted
        await Assert.That(rootedPushed).IsGreaterThan(0);
    }

    /// <summary>
    ///     The loudest appearance is described loud and the quietest quiet, each by its energy as the song plays it, its
    ///     section's stepped by its place, as a last chorus is louder than the first.
    /// </summary>
    [Test]
    public async Task TheLoudestAppearance_IsLoud_AndTheQuietestQuiet()
    {
        var (checkedSongs, apart) = (0, 0);
        foreach (var song in TestCorpus.Stream(32))
        {
            // the appearances' energies as the song's decisions draw them, apart from the trace the description reads; of two
            // the higher loud and the lower quiet
            var energies = SongDecisions.Draw(song.SongSeed, TestCorpus.Overrides(song.SongSeed, Rmg.Core.Composition.SongOverrides.None), false, CancellationToken.None).Energies;
            if (energies.Distinct().Count() < 2)
                continue;

            checkedSongs++;
            var description = Describe(song);
            var (loudest, quietest) = (energies.Max(), energies.Min());
            foreach (var (section, index) in description.Sections.Select((x, i) => (x, i)))
            {
                if (energies[index] == loudest)
                    await Assert.That(section.Energy).IsEqualTo("loud").Because($"seed {song.Seed}, appearance {index}");
                if (energies[index] == quietest)
                    await Assert.That(section.Energy).IsEqualTo("quiet").Because($"seed {song.Seed}, appearance {index}");
            }

            // and appearances of one section told apart where their steps set them apart
            apart += description.Sections.Select((x, i) => (x.Energy, song.Map.Sections[i].SectionId)).GroupBy(x => x.SectionId).Count(x => x.Select(y => y.Energy).Distinct().Count() > 1);
        }

        Console.WriteLine($"{apart} sections described at two levels or more by their appearances");
        await Assert.That(checkedSongs).IsGreaterThan(24);
        // seen 70 and 75 sections at offsets 0 and a million
        await Assert.That(apart).IsGreaterThan(0);
    }

    [Test]
    public async Task TheGeneralMidiNames_AreEveryProgramsOnce()
    {
        await Assert.That(Rmg.Core.Songs.GeneralMidi.Programs.Length).IsEqualTo(128);
        await Assert.That(Rmg.Core.Songs.GeneralMidi.Programs.Distinct().Count()).IsEqualTo(128);
        await Assert.That(Rmg.Core.Songs.GeneralMidi.Programs[0]).IsEqualTo("Acoustic Grand Piano");
        await Assert.That(Rmg.Core.Songs.GeneralMidi.Programs[127]).IsEqualTo("Gunshot");
    }

    [Test]
    public async Task DescribingASong_LeavesItAsItsSeedMakesIt()
    {
        var overrides = TestCorpus.Overrides(TestCorpus.SongSeed(3), Rmg.Core.Composition.SongOverrides.None);
        byte[] Midi()
        {
            using var stream = new MemoryStream();
            Rmg.Core.Midi.Write(Rmg.Core.Rendering.Render.RenderSong(Rmg.Core.Composition.SongGenerator.GenerateSong(TestCorpus.SongSeed(3), overrides)), stream, null);
            return stream.ToArray();
        }

        var before = Midi();
        var described = SongDescriptions.Describe(TestCorpus.SongSeed(3), overrides, Rmg.Core.Rendering.SongMix.None, CancellationToken.None);
        await Assert.That(described.Sections.Length).IsEqualTo(TestCorpus.Get(3).Map.Sections.Length);
        // the song made again after it is described, as it was
        await Assert.That(Midi().SequenceEqual(before)).IsTrue();
    }

    [Test]
    public async Task TheBusiestSection_IsBusy_AndTheSparsestSparse()
    {
        var checkedSongs = 0;
        foreach (var song in TestCorpus.Stream(32))
        {
            // the notes a beat each section plays, counted bar by bar over its bars, a short last one's own length; of two
            // the higher busy and the lower sparse
            var onsets = song.Song.Notes!.Values.SelectMany(x => x.Select(n => n.Position)).ToArray();
            var densities = song.Map.Sections.Select(span => Math.Round(span.Bars.Sum(bar => onsets.Count(x => x >= bar.Start && x < bar.End)) / span.Bars.Sum(bar => bar.End - bar.Start), 9)).ToArray();
            if (densities.Distinct().Count() < 2)
                continue;

            checkedSongs++;
            var description = Describe(song);
            await Assert.That(description.Sections[Array.IndexOf(densities, densities.Max())].Density).IsEqualTo("busy");
            await Assert.That(description.Sections[Array.IndexOf(densities, densities.Min())].Density).IsEqualTo("sparse");
        }

        await Assert.That(checkedSongs).IsGreaterThan(24);
    }

    [Test]
    public async Task ABurst_IsWhereAPartRunsFourNotesEvenly_FasterThan16ths_AndTheSongsFastestRunsAtLeastAsFast()
    {
        var bursts = 0;
        foreach (var song in TestCorpus.Stream(64))
        {
            var description = Describe(song);
            foreach (var (section, span) in description.Sections.Zip(song.Map.Sections))
            {
                // four notes of one part, each the same short gap after the last, the drums' pieces as one part
                var runs = song.Song.TrackDefinitions.Where(x => song.Song.Notes!.ContainsKey(x.Key)).GroupBy(x => x.Value.Role == TrackRole.RiffTwin ? TrackRole.Riff : x.Value.Role)
                    .Select(part => part.SelectMany(x => song.Song.Notes![x.Key].Select(n => n.Position)).Where(x => x >= span.Start && x < span.End).Distinct().Order().ToArray())
                    .Any(on => Enumerable.Range(0, Math.Max(0, on.Length - 3)).Any(i =>
                        on[i + 1] - on[i] < 0.25 - 1e-6 && Math.Abs(on[i + 2] - on[i + 1] - (on[i + 1] - on[i])) < 1e-6 && Math.Abs(on[i + 3] - on[i + 2] - (on[i + 1] - on[i])) < 1e-6));
                await Assert.That(section.Burst is not null).IsEqualTo(runs);
                if (section.Burst is not { } burst)
                    continue;

                bursts++;
                await Assert.That(burst.Section).IsEqualTo(section.Place);
                // its parts those that play, or the drums' fill out of a breakdown, whose drums rest, into the next section
                await Assert.That(burst.Parts.All(x => section.Parts.Contains(x) || x == "drums" && section.Drums == "resting")).IsTrue()
                    .Because($"seed {song.Seed}, section {section.Place}: burst {string.Join(", ", burst.Parts)}, playing {string.Join(", ", section.Parts)}");
                await Assert.That(burst.NotesPerSecond).IsLessThanOrEqualTo(description.Fastest!.NotesPerSecond);
            }
        }

        await Assert.That(bursts).IsGreaterThan(4);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var seed in new[] { 1, 6, 28 })
            Console.WriteLine(JsonSerializer.Serialize(Describe(TestCorpus.Get(seed)), new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        await Task.CompletedTask;
    }
}

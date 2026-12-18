using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.SongGenerators;

public sealed class SongGeneratorScaleTest
{
    private const int SongCount = 128;

    /// <summary>Every section's scale, by its id, as the trace recorded it.</summary>
    private static Dictionary<int, Scale> SectionScales(CorpusSong song) =>
        song.Trace.Where(x => x.Point == TracePoints.SectionScale).ToDictionary(x => x.Section, x => (Scale)x.Value!);

    [Test]
    public async Task EveryChordNote_IsInItsSectionsScale()
    {
        var (outside, checkedNotes) = (0, 0);
        foreach (var song in TestCorpus.Stream(32))
        {
            // every stretch played as a section, an intro played as one and the ending among them, but where the chords solo,
            // their notes a solo's line in a line scale of its own (LineScales)
            foreach (var (index, span, isEnding, _) in song.Map.Plays.Where(x => !(song.Solos.TryGetValue(x.Index, out var solo) && solo.Soloists.Contains(TrackRole.Chords))))
            foreach (var note in song.Song.Notes![song.Song.Track(TrackRole.Chords)].Where(x => x.Position >= span.Start && x.Position < span.End))
            {
                checkedNotes++;
                outside += span.Start < song.Map.Origin - 1e-9 || isEnding ? 1 : 0;
                var state = note.Value.State;
                // the appearance's own scale, a variant's set a mode of its own among them
                var scale = Realizer.AlterScaleSteps(((Scale)song.EntryAt(TracePoints.SectionScale, index)!.Value!).Offsets, state.GetStateValue(StateKinds.ScaleAlterations) is { IsSet: true } altered ? altered.Value : StepAlterations.None);
                foreach (var pitch in note.Value.Pitches)
                    await Assert.That(scale.Contains((pitch - state.GetStateValue(StateKinds.KeyOffset) - state.GetStateValue(StateKinds.ChordShift)).Mod(12))).IsTrue()
                        .Because($"seed {song.Seed} at {note.Position}, {(isEnding ? "the ending" : $"appearance {index}")}");
            }
        }

        Console.WriteLine($"{checkedNotes} chord notes, {outside} of them before the first section or in the ending");
        await Assert.That(outside).IsGreaterThan(0);
    }

    [Test]
    public async Task ASectionNowAndThen_PlaysInAnotherScale_MostlyANeighbour_BrighterTheMoreEnergyItHas()
    {
        var changes = new List<int>();
        // the changes of sections of the scale facet's plain half, where the song's neighbours are allowed; the wild end
        // allows only the stranger scales, rarely a neighbour of the song's
        var plainChanges = new List<int>();
        var brighter = new List<double>();
        var darker = new List<double>();
        var sections = 0;
        // over more songs than the rules, as a few dozen sections of each kind decide the shares
        foreach (var song in TestCorpus.Stream(2 * SongCount))
        {
            var scales = SectionScales(song);
            var energies = song.Trace.Where(x => x.Point == TracePoints.SectionEnergy)
                .ToDictionary(x => x.Section, x => x.StateMap.GetStateValue(CompositionStateKinds.Energy));
            var first = song.Map.Sections[0].SectionId;
            var facets = song.Trace.Where(x => x.Point == TracePoints.SectionUnconventionality).ToDictionary(x => x.Section, x => (Unconventionality)x.Value!);
            foreach (var (id, scale) in scales.Where(x => x.Key != first))
            {
                sections++;
                if (scale == scales[first])
                    continue;
                changes.Add(scale.Distance(scales[first]));
                if (facets[id][Facet.Scale] <= 0.5)
                    plainChanges.Add(scale.Distance(scales[first]));
                // a tie leaning neither way
                if (scale.Brightness != scales[first].Brightness)
                    (scale.Brightness > scales[first].Brightness ? brighter : darker).Add(energies[id]);
            }
        }

        Console.WriteLine($"Energy of the sections that turn brighter {brighter.Average():F2} ({brighter.Count}), darker {darker.Average():F2} ({darker.Count})");
        // seen 0.19 against -0.09 and 0.22 against -0.08, of 63 to 98 sections each, at offsets 0 and a million, over 256
        await Assert.That(brighter.Average()).IsGreaterThan(darker.Average());

        Console.WriteLine($"{changes.Count} of {sections} sections change scale; by notes changed: " +
                          string.Join(", ", changes.GroupBy(x => x).OrderBy(x => x.Key).Select(x => $"{x.Key}: {x.Count()}")));
        Console.WriteLine($"{plainChanges.Count(x => x == 1)} of {plainChanges.Count} plain sections' changes a note");
        // measured over 128 songs 15% to 17% of the sections changing scale, 56% to 76% of the plain ones' changes a note, at
        // offsets 0 and a million; over 256 14% to 17% changing, 71% and 79% of 47 to 52 plain changes a note; its bound well below them
        await Assert.That(changes.Count / (double)sections).IsBetween(0.05, 0.3);
        await Assert.That(plainChanges.Count(x => x == 1)).IsGreaterThan(plainChanges.Count * 35 / 100);
    }
}

using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Bass;

/// <summary>A bass alternating its chord's root and fifth on its strong beats, a country bass's.</summary>
public sealed class AlternatingBassTest
{
    private static Genre With(string preset, double chance) => GenrePresets.With(preset, GenreChoices.AlternatingBass, ("sections", chance));

    /// <summary>
    ///     The bass's strong notes but the first of each chord, in the sections that alternate and in the others, and those
    ///     that alternate: the chord's root or its fifth, the other of the two from the strong note before.
    /// </summary>
    private static (int Alternates, int Strong) Measure(CorpusSong song, bool alternating)
    {
        var sections = song.Trace.Where(t => t.Point == TracePoints.AlternatingBass && (bool)t.Value! == alternating).Select(t => t.Section).ToHashSet();
        var bass = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key].Role == TrackRole.Bass).SelectMany(x => x.Value).ToArray();
        var (alternates, strong) = (0, 0);
        TimelineItem<RealizedNote>? before = null;
        static int? SideOf(TimelineItem<RealizedNote> note)
        {
            var chord = Rmg.Core.Composition.Realizer.GetChord(note.Value.State).Chord;
            var pitch = note.Value.Pitches[0];
            return ((pitch - chord.GetPitch(0)) % 12 + 12) % 12 == 0 ? 0 : ((pitch - chord.GetPitch(4)) % 12 + 12) % 12 == 0 ? 4 : null;
        }

        foreach (var note in bass.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.BeatRank) == 0 && x.Value.Pitches.Length == 1))
        {
            var sameChord = before is { } b && b.Value.State.GetStateValue(StateKinds.ChordChange) == note.Value.State.GetStateValue(StateKinds.ChordChange)
                                            && song.Map.SectionAt(b.Position) == song.Map.SectionAt(note.Position);
            var last = before;
            before = note;
            if (!sameChord || !sections.Contains(song.Map.SectionAt(note.Position)?.SectionId ?? -1))
                continue;
            strong++;
            alternates += SideOf(note) is { } side && SideOf(last!.Value) is { } previous && side != previous ? 1 : 0;
        }

        return (alternates, strong);
    }

    /// <summary>In a section that alternates, the bass's strong notes take its chord's root and fifth by turns far more often than in one that does not.</summary>
    [Test]
    public async Task AnAlternatingBass_TakesItsRootAndFifthByTurns_OnItsStrongNotes()
    {
        (int Alternates, int Strong) Sum(double chance, bool alternating) => TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: With("country", chance))))
            .Select(x => Measure(x, alternating)).Aggregate((0, 0), (a, b) => (a.Item1 + b.Alternates, a.Item2 + b.Strong));
        var (alternates, strong) = Sum(1, true);
        var (plainAlternates, plainStrong) = Sum(0, false);
        Console.WriteLine($"root and fifth by turns on {alternates} of {strong} strong notes after a chord's first, against {plainAlternates} of {plainStrong} where none alternates");
        await Assert.That(strong).IsGreaterThan(50);
        await Assert.That(plainStrong).IsGreaterThan(50);
        // seen at offsets 0 and a million, 64 songs: by turns on 97.2% to 97.6% of the strong notes, against 13.0% to 19.6% where none alternates
        await Assert.That(alternates).IsGreaterThan(strong / 3);
        await Assert.That(alternates / (double)strong).IsGreaterThan(2 * plainAlternates / (double)plainStrong);
    }

    /// <summary>How often the presets' bass takes its chord's root and fifth by turns on a strong note after a chord's first, with the alternating bass and without.</summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var name in new[] { "country", "folk" })
        {
            var songs = TestCorpus.InParallel(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(name))));
            string Share(bool alternating)
            {
                var (alternates, strong) = songs.Select(x => Measure(x, alternating)).Aggregate((0, 0), (a, b) => (a.Item1 + b.Alternates, a.Item2 + b.Strong));
                return $"{alternates / (double)Math.Max(1, strong):P0} of {strong}";
            }

            var share = songs.SelectMany(x => x.Trace.Where(t => t.Point == TracePoints.AlternatingBass)).Average(t => (bool)t.Value! ? 1.0 : 0);
            Console.WriteLine($"{name}: sections alternating {share:P0}; root and fifth by turns on the strong notes after a chord's first there {Share(true)}, elsewhere {Share(false)}");
        }

        await Task.CompletedTask;
    }
}

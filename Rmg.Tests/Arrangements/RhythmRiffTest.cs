using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>The rhythm part playing the riff with it in unison (<see cref="LineDoubling.RhythmChance" />).</summary>
public sealed class RhythmRiffTest
{
    /// <summary>
    ///     A unison copy strikes what its source's note strikes (<see cref="LineDoubling.SourceKinds" />): the rhythm part's
    ///     copy of the riff a power chord wherever the riff's note is one, by its section or its chugs, and the landing's
    ///     voices where the riff lands on a chord.
    /// </summary>
    [Test]
    public async Task AUnisonCopy_StrikesItsSourcesPowerChordAndVoices()
    {
        var genre = GenrePresets.With("metal", GenreChoices.Doubling, ("rhythm", 1));
        var (copies, powerChords, landings) = (0, 0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var notes = song.Song.Notes!;
            if (notes.GetValueOrDefault(song.Track(TrackRole.Rhythm)) is not { } rhythm || notes.GetValueOrDefault(song.Track(TrackRole.Riff)) is not { } riff)
                continue;
            // the riff's own notes, not a solo's the riff plays in its place after the copy is made (Solos)
            var riffAt = riff.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0)
                .GroupBy(x => Math.Round(x.Position, 6)).ToDictionary(x => x.Key, x => x.First().Value.State);
            foreach (var note in rhythm.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == (int)TrackRole.Riff + 1))
            {
                if (!riffAt.TryGetValue(Math.Round(note.Position, 6), out var source))
                    continue;
                copies++;
                var power = source.GetStateValue(CompositionStateKinds.PowerChord) > 0;
                var voices = source.GetStateValue(CompositionStateKinds.LineVoices);
                powerChords += power ? 1 : 0;
                landings += voices > 1 ? 1 : 0;
                await Assert.That(note.Value.State.GetStateValue(CompositionStateKinds.PowerChord) > 0).IsEqualTo(power).Because($"seed {song.Seed} at {note.Position}: the riff's power chord");
                await Assert.That(note.Value.State.GetStateValue(CompositionStateKinds.LineVoices)).IsEqualTo(voices).Because($"seed {song.Seed} at {note.Position}: the riff's voices");
            }
        }

        Console.WriteLine($"{copies} unison copies of the riff's notes, {powerChords} of them power chords, {landings} a landing's chord");
        await Assert.That(powerChords).IsGreaterThan(1000);
        await Assert.That(landings).IsGreaterThan(10);
    }
}

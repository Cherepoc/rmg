using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Songs;

namespace Rmg.Tests.Chords;

/// <summary>A chromatic line inside a held chord: its root voice falling a semitone a quarter, the root, the major seventh, the seventh, the sixth, as the song's state.</summary>
public sealed class InnerLineTest
{
    [Test]
    public async Task ALinesNotes_FallFromTheChordsRoot_ASemitoneAQuarter()
    {
        var lined = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed,
                     new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Chords, 0.8))))))
        foreach (var note in song.Song.Notes![song.Song.Track(TrackRole.Chords)].Where(x => x.Value.State.GetStateValue(CompositionStateKinds.InnerLine) > 0))
        {
            lined++;
            var root = Realizer.GetChord(note.Value.State).Chord.Root.Mod(12);
            var falls = note.Value.State.GetStateValue(CompositionStateKinds.InnerLine);
            // the chord's notes the fallen one, 1 to 3 semitones under its root, where the root was, and the root no more
            var classes = Realizer.GetChordNotes(note.Value.State).Classes;
            await Assert.That(falls is >= 1 and <= 3).IsTrue();
            await Assert.That(classes.Contains((root - falls).Mod(12)) && !classes.Contains(root)).IsTrue()
                .Because($"seed {song.Seed} at {note.Position}: root {root}, falls {falls}, classes {string.Join(",", classes)}");
            // its scale keeping a seventh, the sixth raised onto the line's third note rather than the seventh lowered onto it
            var chord = Realizer.GetChord(note.Value.State).Chord;
            await Assert.That(chord.Root - chord.GetPitch(-1) is 1 or 2).IsTrue().Because($"seed {song.Seed} at {note.Position}: falls {falls}, the step under the root {chord.Root - chord.GetPitch(-1)} under it");
            // and its pitches the chord's, or a broken chord's colour its part lays on it (Arpeggios.Coloured)
            var colour = (ChordColour)note.Value.State.GetStateValue(CompositionStateKinds.Colour).Value;
            var coloured = Arpeggios.Coloured([note.Value.Pitches[0]], note.Value.State, Realizer.GetChord(note.Value.State).Chord.Root, colour).Select(x => x.Mod(12));
            await Assert.That(note.Value.Pitches.All(x => classes.Contains(x.Mod(12)) || coloured.Contains(x.Mod(12)))).IsTrue()
                .Because($"seed {song.Seed} at {note.Position}: pitches {string.Join(",", note.Value.Pitches)}, classes {string.Join(",", classes)}");
        }

        Console.WriteLine($"{lined} chords with a line inside");
        // a floor against the mechanism breaking (87 to 333 at offsets 0, 924000000 and 942000000)
        await Assert.That(lined).IsGreaterThan(10);
    }

    [Test]
    public async Task APlainSong_MovesNoLine()
    {
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed,
                     new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Chords, 0))))))
            await Assert.That(song.Song.Notes!.Values.SelectMany(x => x).All(x => x.Value.State.GetStateValue(CompositionStateKinds.InnerLine) == 0)).IsTrue();
    }
}

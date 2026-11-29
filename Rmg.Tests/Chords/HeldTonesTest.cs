using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Tests.Chords;

/// <summary>Held tones (<see cref="ChordColour.Held" />): the key's steps held over every broken chord, on a clean instrument that dies away.</summary>
public sealed class HeldTonesTest
{
    /// <summary>A genre whose chords break on the instrument given, every section, in the colour given.</summary>
    private static Genre Holding(ChordColour colour, string instrument) => new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
        .Add(GenreChoices.Arpeggio.Name, ImmutableDictionary<string, ByConvention>.Empty.Add(GenreChoices.Name(nameof(ArpeggioPattern.Up)), new ByConvention(1, 1, 1)))
        .Add(GenreChoices.Colour.Name, ImmutableDictionary<string, ByConvention>.Empty.Add(GenreChoices.Name(colour.ToString()), new ByConvention(1, 1, 1)))
        .Add(GenreChoices.Instruments[TrackRole.Chords].Name, ImmutableDictionary<string, ByConvention>.Empty.Add(GenreChoices.Name(instrument), new ByConvention(1, 1, 1))));

    /// <summary>The broken chords' notes, each with its chord's own classes, of the song given.</summary>
    private static (RealizedNote Note, IReadOnlySet<int> Chord)[] Broken(CorpusSong song) =>
    [
        ..song.Song.Notes![song.Song.Track(TrackRole.Chords)]
            .Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Arpeggio).Value != 0 && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0 && x.Value.Pitches.Length == 1)
            .Select(x => (x.Value, Realizer.GetChordNotes(x.Value.State).Classes))
    ];

    /// <summary>A held note, one of the chord's own or the key's steps held, a semitone from a chord's note or not.</summary>
    private static (int Held, int Rubbing) Measure((RealizedNote Note, IReadOnlySet<int> Chord)[] notes)
    {
        var held = notes.Where(x => !x.Chord.Contains(x.Note.Pitches[0].Mod(12))).ToArray();
        return (held.Length, held.Count(x => x.Chord.Any(c => Math.Abs((c - x.Note.Pitches[0]).Mod(12) - 6) == 5)));
    }

    /// <summary>
    ///     The clean guitar's broken notes neither the chord's, nor of its own scale, nor a held step of the key, the key's own
    ///     as the section has it, but a solo's line, which the part may play.
    /// </summary>
    private static string[] OffTheKey(CorpusSong song) =>
    [
        ..song.Song.Notes![song.Song.Track(TrackRole.Chords)].Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Arpeggio).Value != 0
                                                                       && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0)
            .Where(note =>
            {
                var (own, root, chord) = Realizer.GetChord(note.Value.State);
                var scale = note.Value.State.GetStateValue(StateKinds.ScaleOffsets);
                var tonic = note.Value.State.GetStateValue(StateKinds.KeyOffset);
                var key = scale.Select(x => (tonic + x).Mod(12)).Concat(Enumerable.Range(0, own.Length).Select(x => chord.GetPitch(x - root).Mod(12))).ToHashSet();
                var classes = Realizer.GetChordNotes(note.Value.State).Classes;
                return note.Value.Pitches.Any(pitch => !classes.Contains(pitch.Mod(12)) && !key.Contains(pitch.Mod(12)));
            })
            .Select(x => $"seed {song.Seed} at {x.Position}")
    ];

    [Test]
    [Arguments(ChordColour.Held)]
    [Arguments(ChordColour.HeldDark)]
    public async Task HeldTones_RingOverTheBrokenChords_OnACleanGuitar_NeverADrivenOne(ChordColour colour)
    {
        // each seed's four songs made and measured in turn, a clean and a driven guitar in the colour and in none, so that the
        // test holds their counts rather than the songs, some 3 MB each
        var measured = TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
        {
            var clean = TestCorpus.Get(seed, new SongOverrides(Genre: Holding(colour, "Electric Guitar (clean)")));
            var (offTheKey, broken) = (OffTheKey(clean), Broken(clean));
            var (held, rubbing) = Measure(broken);
            var plain = Broken(TestCorpus.Get(seed, new SongOverrides(Genre: Holding(ChordColour.None, "Electric Guitar (clean)"))));
            var driven = Measure(Broken(TestCorpus.Get(seed, new SongOverrides(Genre: Holding(colour, "Distortion Guitar"))))).Held;
            var drivenPlain = Measure(Broken(TestCorpus.Get(seed, new SongOverrides(Genre: Holding(ChordColour.None, "Distortion Guitar"))))).Held;
            return (OffTheKey: offTheKey, Broken: broken.Length, Held: held, Rubbing: rubbing, Plain: plain.Length, PlainHeld: Measure(plain).Held, Driven: driven, DrivenPlain: drivenPlain);
        });

        // every note the chord's, a note of its own scale, or a held step of the key
        var off = measured.SelectMany(x => x.OffTheKey).ToArray();
        await Assert.That(off).IsEmpty().Because(string.Join("; ", off.Take(5)));

        // the notes off the chord against the same songs with no colour, which other devices play a few of
        var (broken, held, rubbing) = (measured.Sum(x => x.Broken), measured.Sum(x => x.Held), measured.Sum(x => x.Rubbing));
        var (share, plainShare) = (held / (double)broken, measured.Sum(x => x.PlainHeld) / (double)measured.Sum(x => x.Plain));
        Console.WriteLine($"{colour}: {share:P1} of {broken} broken notes off the chord, {rubbing} a semitone from a chord's note, against {plainShare:P1} with no colour");
        // measured 16% to 18.5% off the chord against none with no colour, at offsets 0 and a million
        await Assert.That(share).IsGreaterThan(plainShare + 0.08);
        // a driven guitar holds none, its notes off the chord as with no colour
        await Assert.That(measured.Sum(x => x.Driven)).IsEqualTo(measured.Sum(x => x.DrivenPlain));
    }
}

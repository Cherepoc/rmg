using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Tests.Chords;

/// <summary>A part's broken chords let ring (<see cref="Articulations.LetRingChance" />): each note sounding on to its chord's change, its seconds ringing together.</summary>
public sealed class LetRingTest
{
    private static Genre Ringing(double chance) => new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
        .Add(GenreChoices.Arpeggio.Name, ImmutableDictionary<string, ByConvention>.Empty.Add(GenreChoices.Name(nameof(ArpeggioPattern.Up)), new ByConvention(1, 1, 1)))
        .Add(GenreChoices.Articulation.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("letRing", new ByConvention(chance, chance, chance)))
        .Add(GenreChoices.Instruments[TrackRole.Chords].Name, ImmutableDictionary<string, ByConvention>.Empty.Add(GenreChoices.Name("Acoustic Guitar (steel)"), new ByConvention(1, 1, 1))));

    /// <summary>The broken chords' notes sounding over the next, of the songs given, and every one.</summary>
    private static (int Ringing, int Notes) Measure(IEnumerable<CorpusSong> songs)
    {
        var (ringing, all) = (0, 0);
        foreach (var song in songs)
        {
            var notes = song.Song.Notes![song.Song.Track(TrackRole.Chords)].Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Arpeggio).Value != 0).ToArray();
            all += notes.Length;
            ringing += notes.Zip(notes.Skip(1)).Count(x => x.First.Position + x.First.Value.Duration > x.Second.Position + 1e-6);
        }

        return (ringing, all);
    }

    /// <summary>
    ///     The songs' broken chords on an instrument that rings, which ring wherever a chord strikes each of its notes once,
    ///     whatever their part chose: such notes' share, and the share of broken notes sounding over the next.
    /// </summary>
    [Test, Explicit]
    public async Task Report()
    {
        var measured = TestCorpus.Measure(256, song =>
        {
            var changes = song.ChordChanges;
            var (once, over, all) = (0, 0, 0);
            foreach (var (track, definition) in song.Song.TrackDefinitions.Where(x => x.Value.Role.PlaysChords() && x.Value is PitchInstrumentTrack))
            {
                if (!song.Song.Notes!.TryGetValue(track, out var timeline) || !InstrumentTraits.Rings(((PitchInstrumentTrack)definition).InstrumentCode))
                    continue;
                var notes = timeline.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Arpeggio).Value != 0 && x.Value.Pitches.Length == 1).ToArray();
                all += notes.Length;
                over += notes.Zip(notes.Skip(1)).Count(x => x.First.Position + x.First.Value.Duration > x.Second.Position + 1e-6);
                once += notes.GroupBy(x => changes.Count(c => c <= x.Position + 1e-9)).Where(x => x.Select(n => n.Value.Pitches[0]).Distinct().Count() == x.Count()).Sum(x => x.Count());
            }

            return (once, over, all);
        });
        var (o, v, a) = (measured.Sum(x => x.once), measured.Sum(x => x.over), measured.Sum(x => x.all));
        Console.WriteLine($"{a} broken notes on instruments that ring: in chords striking each note once {o / (double)a:P0}, sounding over the next {v / (double)a:P0}");
        await Task.CompletedTask;
    }

    [Test]
    public async Task ABrokenChordLetRing_SoundsOnToItsChange_ABarAtMost_NeverOverItsOwnPitchStruckAgain_OrUnder8thsStruckAgain()
    {
        // the same 64 songs with ringing and without, for the rule and the calibration both
        var songs = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Ringing(1)))).ToArray();
        var unrung = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Ringing(0)))).ToArray();
        var lengthened = 0;
        foreach (var (song, without) in songs.Zip(unrung))
        {
            var changes = song.ChordChanges;
            var track = song.Song.Track(TrackRole.Chords);
            var notes = song.Song.Notes![track].ToArray();
            // but the song's opening chord where a silent start holds it from the first beat into where it was, every other
            // part coming in a bar or more in (SilentStart)
            var opened = notes is [{ Position: < 1e-9 }, ..] && song.Song.Notes.Where(x => x.Key != track)
                .All(x => x.Value.Count == 0 || x.Value[0].Position >= song.Map.MeterAt(0).BarDuration - 1e-9);
            var before = without.Song.Notes![without.Song.Track(TrackRole.Chords)].ToArray();
            await Assert.That(notes.Select(x => x.Position)).IsEquivalentTo(before.Select(x => x.Position), CollectionOrdering.Matching).Because($"seed {song.Seed}");
            for (var i = 0; i + 1 < notes.Length; i++)
            {
                // a note let ring, longer than it was
                var (note, next) = (notes[i], notes[i + 1]);
                if (note.Value.Duration <= before[i].Value.Duration + 1e-9 || i == 0 && opened)
                    continue;
                var because = $"seed {song.Seed} at {note.Position}";
                lengthened++;
                // rung on: its figure an 8th or slower, or its chord's notes each struck once, to its chord's change, a bar at
                // most, its own pitch not struck again
                var (from, to) = (changes.LastOrDefault(x => x <= note.Position + 1e-9, 0), changes.FirstOrDefault(x => x > note.Position + 1e-9, double.MaxValue));
                var chord = notes.Where(x => x.Position >= from - 1e-9 && x.Position < to - 1e-9 && x.Value.Pitches.Length == 1).Select(x => x.Value.Pitches[0]).ToArray();
                await Assert.That(next.Position - note.Position >= Articulations.RingsFrom - 1e-9 || chord.Distinct().Count() == chord.Length).IsTrue().Because(because);
                await Assert.That(note.Position + note.Value.Duration).IsLessThanOrEqualTo(to + 1e-9).Because(because);
                await Assert.That(note.Value.Duration).IsLessThanOrEqualTo(song.Map.MeterAt(note.Position).BarDuration + 1e-9).Because(because);
                await Assert.That(notes.Skip(i + 1).TakeWhile(x => x.Position < note.Position + note.Value.Duration - 1e-9).Any(x => x.Value.Pitches.Contains(note.Value.Pitches[0]))).IsFalse().Because(because);
            }
        }

        // the mechanism's own effect: notes the songs let ring, longer than the same songs play them unrung (seen 6,228 and 8,353 at offsets 0 and a million)
        Console.WriteLine($"{lengthened} broken chords' notes let ring longer than unrung");
        await Assert.That(lengthened).IsGreaterThan(1000);
        // against the same songs with no ringing, over 64, its bound wide (measured: 83% against 73% at offsets 0 and a
        // million, a broken chord's steady pulse sounding on over its next note the more as it is the shorter, from 63%
        // against 42% before it; 79% against 74% since a chord striking each of its notes once, a run's or a split's, rings
        // in both; 80% against 76% and 81% against 76% of some 35,000 notes at offsets 0 and a million)
        var (rung, all) = Measure(songs);
        var plain = Measure(unrung);
        Console.WriteLine($"{rung} of {all} broken chords' notes ringing over the next, against {plain.Ringing} of {plain.Notes} with none rung");
        await Assert.That(rung).IsGreaterThan(plain.Ringing);
    }
}

using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Arrangements;

/// <summary>The counter-melody singing the melody with it in unison (<see cref="LineDoubling.UnisonChance" />), a voice on a pianist's line.</summary>
public sealed class UnisonMelodyTest
{
    /// <summary>Songs of a genre singing the melody in unison wherever it may, with a counter-melody, and harmonising it as often.</summary>
    private static SongOverrides Unison(params (string Option, double Chance)[] more) => new(
        Genre: new Genre(ImmutableDictionary<string, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty.Add(GenreChoices.Doubling.Name,
            new[] { ("unison", 1.0) }.Concat(more).ToImmutableDictionary(x => x.Item1, x => new Rmg.Core.Probabilities.ByConvention(x.Item2, x.Item2, x.Item2)))),
        Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.CounterMelody, true));

    /// <summary>The unison's sections, by their places, as the doubling traces them: the melody into the counter-melody, no step apart.</summary>
    private static IEnumerable<int> UnisonPlaces(CorpusSong song) => song.Trace.Where(x => x.Point == TracePoints.LineDoubling)
        .Select(x => ((int Index, TrackRole Source, TrackRole Target, int Step))x.Value!).Where(x => x is { Source: TrackRole.Melody, Target: TrackRole.CounterMelody, Step: 0 }).Select(x => x.Index);

    /// <summary>
    ///     Every note the counter-melody sings in unison is the melody's at the same place, on the same pitches, on the
    ///     counter-melody's own instrument, not in the melody's sound; and the songs' own sing none.
    /// </summary>
    [Test]
    public async Task AUnison_SingsTheMelodysNotes_OnItsPitches_OnItsOwnInstrument()
    {
        var (sections, notes) = (0, 0);
        var octaves = new Dictionary<int, int>();
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, Unison())))
        {
            var (melodyTrack, counterTrack) = (song.Track(TrackRole.Melody), song.Track(TrackRole.CounterMelody));
            var counterPart = (PitchInstrumentTrack)song.Song.TrackDefinitions[counterTrack];
            var melody = song.Song.Notes![melodyTrack].GroupBy(x => Math.Round(x.Position, 3)).ToDictionary(x => x.Key, x => x.First());
            foreach (var index in UnisonPlaces(song))
            {
                sections++;
                foreach (var span in song.Map.Plays.Where(x => x.Index == index && !x.IsEnding).Select(x => x.Span))
                foreach (var copy in song.Song.Notes![counterTrack].Where(x => x.IsWithin(span.Start, span.End) && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == (int)TrackRole.Melody + 1))
                {
                    var where = $"seed {song.Seed}, section {index}, at {copy.Position}";
                    await Assert.That(melody.TryGetValue(Math.Round(copy.Position, 3), out var of)).IsTrue().Because(where);
                    // the melody's pitch classes, an octave apart where the counter-melody's range places it, its chord's top alone
                    // on an instrument that plays none, a voice singing the line's note
                    var classes = of.Value.Pitches.Select(x => x % 12).ToHashSet();
                    await Assert.That(copy.Value.Pitches.All(x => classes.Contains(x % 12)) && (Rmg.Core.Composition.InstrumentRoles.PlaysChords(counterPart.InstrumentCode) ? copy.Value.Pitches.Length == of.Value.Pitches.Length : copy.Value.Pitches.Length == 1)).IsTrue()
                        .Because($"{where}: {string.Join(" ", copy.Value.Pitches)} against the melody's {string.Join(" ", of.Value.Pitches)}");
octaves[(copy.Value.Pitches.Max() - of.Value.Pitches.Max()) / 12] = octaves.GetValueOrDefault((copy.Value.Pitches.Max() - of.Value.Pitches.Max()) / 12) + 1;
                    // on the counter-melody's own instrument, never in the melody's sound
                    await Assert.That(copy.Value.State.GetStateValue(CompositionStateKinds.SoundsAs)).IsEqualTo(0).Because(where);
                    await Assert.That(copy.Value.State.GetStateValue(CompositionStateKinds.Instrument).Value.Program).IsEqualTo(counterPart.InstrumentCode).Because(where);
                    notes++;
                }
            }
        }

        Console.WriteLine($"{sections} sections sung in unison, {notes} notes, octaves from the melody's {string.Join(", ", octaves.OrderBy(x => x.Key).Select(x => $"{x.Key}: {x.Value}"))}");
        await Assert.That(sections).IsGreaterThan(20);
        await Assert.That(notes).IsGreaterThan(500);
        await Assert.That(TestCorpus.Range(32).Any(x => UnisonPlaces(x).Any())).IsFalse();
    }

    /// <summary>
    ///     A section the counter-melody harmonises it does not sing in unison too, one pair doubling into a part at a time:
    ///     no note it copies from the melody there on the melody's line note's pitch class, and one it sings in unison no harmony's.
    /// </summary>
    [Test]
    public async Task AHarmonisedSection_IsNotSungInUnisonToo()
    {
        var (harmonised, unison) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, Unison(("harmony", 0.5)))))
        {
            var (melodyTrack, counterTrack) = (song.Track(TrackRole.Melody), song.Track(TrackRole.CounterMelody));
            var melody = song.Song.Notes![melodyTrack].GroupBy(x => Math.Round(x.Position, 3)).ToDictionary(x => x.Key, x => x.First());
            foreach (var (index, step) in song.Trace.Where(x => x.Point == TracePoints.LineDoubling).Select(x => ((int Index, TrackRole Source, TrackRole Target, int Step))x.Value!)
                         .Where(x => x is { Source: TrackRole.Melody, Target: TrackRole.CounterMelody }).Select(x => (x.Index, x.Step)))
            {
                var copies = song.Map.Plays.Where(x => x.Index == index && !x.IsEnding).SelectMany(p => song.Song.Notes![counterTrack]
                        .Where(x => x.IsWithin(p.Span.Start, p.Span.End) && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == (int)TrackRole.Melody + 1))
                    .Where(x => melody.ContainsKey(Math.Round(x.Position, 3))).ToArray();
                // the line's note, its chord's top, on the melody's, as a harmony's under a double stop may meet its lower note
                var inUnison = copies.Count(x => (x.Value.Pitches.Max() - melody[Math.Round(x.Position, 3)].Value.Pitches.Max()) % 12 == 0);
                await Assert.That(inUnison).IsEqualTo(step == 0 ? copies.Length : 0).Because($"seed {song.Seed}, section {index}, step {step}: {inUnison} of {copies.Length} in unison");
                harmonised += step == 0 ? 0 : 1;
                unison += step == 0 ? 1 : 0;
            }
        }

        Console.WriteLine($"{harmonised} sections harmonised, {unison} sung in unison");
        await Assert.That(harmonised).IsGreaterThan(10);
        await Assert.That(unison).IsGreaterThan(10);
    }
}

using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>The channel echo (<see cref="LineDoubling.EchoChance" />): the counter-melody playing the melody's line again a little later, quieter, in its sound.</summary>
public sealed class ChannelEchoTest
{
    /// <summary>A preset echoing every section its counter-melody plays in, with a counter-melody.</summary>
    internal static SongOverrides Echoing(string genre, int seed, params (GenreChoice Choice, (string Option, double Chance)[] Options)[] more) => new(
        Genre: GenrePresets.With(genre, [(GenreChoices.Doubling, [("channelEcho", 1)]), ..more]),
        Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.CounterMelody, true));

    /// <summary>The genres that name the echo, a song's by its seed.</summary>
    internal static string GenreOf(int seed) => seed % 2 == 0 ? "chiptune" : "fmGame";

    /// <summary>The counter-melody's notes copied from the melody (<see cref="CompositionStateKinds.Doubled" />).</summary>
    internal static bool IsCopy(TimelineItem<RealizedNote> note) => note.Value.State.GetStateValue(CompositionStateKinds.Doubled) == (int)TrackRole.Melody + 1;

    /// <summary>
    ///     Every note the counter-melody echoes is the melody's note the delay before: the same pitches, the first of each
    ///     section's in the melody's octave too, on an instrument the melody switches to in a section as on its own, quieter, on
    ///     the melody's program; and the songs' own echo nothing.
    /// </summary>
    [Test]
    public async Task AnEcho_IsItsSourcesNote_Later_Quieter_InItsSound()
    {
        var (sections, notes, firsts, switched) = (0, 0, 0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, Echoing(GenreOf(seed), seed))))
        {
            var (melodyTrack, counterTrack) = (song.Track(TrackRole.Melody), song.Track(TrackRole.CounterMelody));
            var (melodyPart, counterPart) = ((PitchInstrumentTrack)song.Song.TrackDefinitions[melodyTrack], (PitchInstrumentTrack)song.Song.TrackDefinitions[counterTrack]);
            var melody = song.Song.Notes![melodyTrack].GroupBy(x => Math.Round(x.Position, 3)).ToDictionary(x => x.Key, x => x.First());
            // but the opening a silent start holds from the song's first beat, the counter-melody's first note moved there (SilentStart)
            var heldOpen = song.Trace.Any(x => x.Point == TracePoints.SilentStart && x.Value is TrackRole held && held == TrackRole.CounterMelody);
            foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.LineEcho))
            {
                var (index, source, beats) = ((int, TrackRole, double))entry.Value!;
                await Assert.That(source).IsEqualTo(TrackRole.Melody);
                sections++;
                foreach (var span in song.Map.Plays.Where(x => x.Index == index && !x.IsEnding).Select(x => x.Span))
                {
                    var echoes = song.Song.Notes![counterTrack].Where(x => x.IsWithin(span.Start, span.End) && IsCopy(x) && !(heldOpen && x.Position < 1e-9)).ToArray();
                    foreach (var (echo, i) in echoes.Select((x, i) => (x, i)))
                    {
                        var where = $"seed {song.Seed} ({GenreOf(song.Seed)}), section {index}, echo at {echo.Position} {beats} beats later";
                        await Assert.That(melody.TryGetValue(Math.Round(echo.Position - beats, 3), out var of)).IsTrue().Because(where);
                        // the same pitches, on an instrument the melody switches to as on its own (InstrumentsOverTime)
                        await Assert.That(echo.Value.Pitches.Order().SequenceEqual(of.Value.Pitches.Order())).IsTrue()
                            .Because($"{where}: {string.Join(" ", echo.Value.Pitches)} against the melody's {string.Join(" ", of.Value.Pitches)}");
                        switched += of.Value.State.GetStateValue(CompositionStateKinds.Instrument) is { IsSet: true } playing && playing.Depth != StateDepths.Note ? 1 : 0;
                        await Assert.That(echo.Value.Velocity).IsLessThan(of.Value.Velocity).Because(where);
                        await Assert.That(InstrumentsOverTime.ProgramOf(echo.Value.State, counterPart.InstrumentCode)).IsEqualTo(InstrumentsOverTime.ProgramOf(of.Value.State, melodyPart.InstrumentCode)).Because(where);
                        notes++;
                        firsts += i == 0 ? 1 : 0;
                    }
                }
            }
        }

        Console.WriteLine($"{sections} sections echoed, {notes} echoed notes, {firsts} of them a section's first, {switched} on an instrument the melody switches to");
        // seen 294 sections, 11640 notes, 294 first notes, 521 of them on an instrument the melody switches to
        await Assert.That(sections).IsGreaterThan(20);
        await Assert.That(firsts).IsGreaterThan(20);
        await Assert.That(TestCorpus.Range(32).Any(x => x.Trace.Any(t => t.Point == TracePoints.LineEcho))).IsFalse();
    }

    /// <summary>
    ///     An echo leaves the song's final chord to the band: nothing copied from the melody starts from the ending's last hit
    ///     on, and the counter-melody strikes there what it strikes in the same song without the echo, a button's and a stop's.
    /// </summary>
    [Test]
    public async Task AnEcho_PlaysNothing_AfterTheLastHit()
    {
        var (endings, echoedBefore) = (0, 0);
        (GenreChoice, (string, double)[]) endingsOf = (GenreChoices.Ending, [("button", 1), ("stop", 1)]);
        foreach (var (song, without) in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => (TestCorpus.Get(seed, Echoing(GenreOf(seed), seed, endingsOf)),
                     TestCorpus.Get(seed, Echoing(GenreOf(seed), seed, endingsOf, (GenreChoices.Doubling, [("channelEcho", 0)]))))))
        {
            if (song.Map.Ending is not { Duration: > 1e-9 } ending || !FormLayers.HasFinalChord(ending.Kind))
                continue;
            var echoed = song.Trace.Where(x => x.Point == TracePoints.LineEcho).Select(x => (((int Index, TrackRole, double))x.Value!).Index).ToHashSet();
            if (song.Song.Notes!.GetValueOrDefault(song.Track(TrackRole.CounterMelody)) is not { } counter || !counter.Any(x => x.Position < ending.Start - 1e-9 && song.Map.PlayingAt(x.Position) is { } play && echoed.Contains(play.Index)))
                continue;
            endings++;
            echoedBefore += counter.Any(x => x.Position < ending.Start - 1e-9 && x.Position >= ending.Start - 2 && IsCopy(x)) ? 1 : 0;
            var where = $"seed {song.Seed} ({GenreOf(song.Seed)}), its {ending.Kind} ending at {ending.Start}";
            await Assert.That(counter.Where(x => x.Position >= ending.Start - 1e-9 && IsCopy(x))).IsEmpty().Because(where);
            await Assert.That(counter.Where(x => x.Position >= ending.Start - 1e-9).Select(x => (Math.Round(x.Position, 3), string.Join(" ", x.Value.Pitches))).ToArray()
                .SequenceEqual(without.Song.Notes![without.Track(TrackRole.CounterMelody)].Where(x => x.Position >= ending.Start - 1e-9).Select(x => (Math.Round(x.Position, 3), string.Join(" ", x.Value.Pitches))))).IsTrue().Because(where);
        }

        Console.WriteLine($"{endings} endings with a final chord after an echoed section, {echoedBefore} with echoed notes in the two beats before");
        // seen 19 of 63
        await Assert.That(echoedBefore).IsGreaterThan(5);
    }

    /// <summary>
    ///     An echo plays nothing where the band stops: in a silent drop's bar before its line and in a stop ending's rest
    ///     before its last hit, its source's notes before them echoed into neither, as the form keeps every pitched part
    ///     silent there once its notes are decided (<see cref="TimelineEdits.Rest" />), a copy's among them.
    /// </summary>
    [Test]
    public async Task AnEcho_PlaysNothing_WhereTheBandStops()
    {
        var (stops, echoedBefore) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, Echoing(GenreOf(seed), seed,
                     (GenreChoices.Drop, [("lifts", 1)]), (GenreChoices.DropKind, [("silent", 1)]), (GenreChoices.Ending, [("stop", 1)])))))
        {
            var echoed = song.Trace.Where(x => x.Point == TracePoints.LineEcho).Select(x => (((int Index, TrackRole, double))x.Value!).Index).ToHashSet();
            if (echoed.Count == 0)
                continue;
            var counter = song.Song.Notes![song.Track(TrackRole.CounterMelody)].ToArray();
            var rests = song.Trace.Where(x => x.Point == TracePoints.Drop).Select(x => (double)x.Value!).Select(line => (From: line - song.Map.BarBefore(line), To: line))
                .Concat(song.Map.Ending is { Kind: EndingKind.Stop, Stop: > 0 } ending ? [(ending.Start - ending.Stop, ending.Start)] : Array.Empty<(double, double)>());
            foreach (var (from, to) in rests)
            {
                // a rest after a section the counter-melody echoes, its notes before it copied from the melody
                if (song.Map.PlayingAt(from) is not { } play || !echoed.Contains(play.Index))
                    continue;
                stops++;
                echoedBefore += counter.Any(x => x.Position < from - 1e-9 && x.Position >= from - 2 && IsCopy(x)) ? 1 : 0;
                await Assert.That(counter.Where(x => x.Position >= from - 1e-9 && x.Position < to - 1e-9)).IsEmpty()
                    .Because($"seed {song.Seed} ({GenreOf(song.Seed)}): the band stops over {from}-{to}");
            }
        }

        Console.WriteLine($"{stops} stops after an echoed section, {echoedBefore} with echoed notes in the two beats before");
        // seen 74 of 84
        await Assert.That(echoedBefore).IsGreaterThan(5);
    }
}

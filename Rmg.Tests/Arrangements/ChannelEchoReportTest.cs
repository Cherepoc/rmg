using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>How much of a genre's songs the channel echo plays (<see cref="LineDoubling.EchoChance" />), the same songs with it and without.</summary>
public sealed class ChannelEchoReportTest
{
    /// <summary>A preset as it is, a counter-melody given to every song, or with its echo taken out.</summary>
    private static SongOverrides Of(string genre, bool echoes)
    {
        var preset = GenrePresets.Genre(genre);
        var doubling = preset.Choices[GenreChoices.Doubling.Name];
        return new SongOverrides(
            Genre: echoes ? preset : preset with { Choices = preset.Choices.SetItem(GenreChoices.Doubling.Name, doubling.SetItem("channelEcho", default(ByConvention))) },
            Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.CounterMelody, true));
    }

    /// <summary>What the echo plays in a genre's songs, against the same songs without it.</summary>
    private sealed record Measured(int Sections, int Playing, int Echoed, Dictionary<double, int> Delays, int Notes, double Loudness, int Sources, int OwnOn, int OwnOff);

    private static Measured Measure(string genre)
    {
        var (sections, playing, echoed, notes, sources, ownOn, ownOff) = (0, 0, 0, 0, 0, 0, 0);
        var (delays, loudness) = (new Dictionary<double, int>(), new List<double>());
        foreach (var (on, off) in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => (TestCorpus.Get(seed, Of(genre, true)), TestCorpus.Get(seed, Of(genre, false)))))
        {
            var (melodyTrack, counterTrack) = (on.Track(TrackRole.Melody), on.Track(TrackRole.CounterMelody));
            // a song whose counter-melody plays no note, as a song's texture may leave it out
            if (!on.Song.Notes!.ContainsKey(counterTrack) || !off.Song.Notes!.ContainsKey(off.Track(TrackRole.CounterMelody)))
                continue;
            var melody = on.Song.Notes![melodyTrack].GroupBy(x => Math.Round(x.Position, 3)).ToDictionary(x => x.Key, x => x.First());
            var plays = on.Map.Plays.Where(x => !x.IsEnding).ToArray();
            sections += plays.Length;
            playing += plays.Count(p => on.Song.Notes![counterTrack].Any(x => x.IsWithin(p.Span.Start, p.Span.End)));
            foreach (var (index, _, beats) in on.Trace.Where(x => x.Point == TracePoints.LineEcho).Select(x => ((int, TrackRole, double))x.Value!))
            {
                echoed++;
                delays[beats] = delays.GetValueOrDefault(beats) + 1;
                foreach (var span in on.Map.Plays.Where(x => x.Index == index && !x.IsEnding).Select(x => x.Span))
                {
                    var echoes = on.Song.Notes![counterTrack].Where(x => x.IsWithin(span.Start, span.End) && ChannelEchoTest.IsCopy(x)).ToArray();
                    notes += echoes.Length;
                    loudness.AddRange(echoes.Where(x => melody.ContainsKey(Math.Round(x.Position - beats, 3)))
                        .Select(x => Render.ToMidiVelocity(x.Value.Velocity) / Render.ToMidiVelocity(melody[Math.Round(x.Position - beats, 3)].Value.Velocity)));
                    // the melody's notes whose echo would fall in the echoed stretch, from the echo's first to its last
                    if (echoes.Length > 0)
                        sources += melody.Values.Count(x => x.Position + beats >= echoes[0].Position - 1e-9 && x.Position + beats <= echoes[^1].Position + 1e-9);
                    ownOn += on.Song.Notes![counterTrack].Count(x => x.IsWithin(span.Start, span.End) && !ChannelEchoTest.IsCopy(x));
                    ownOff += off.Song.Notes![off.Track(TrackRole.CounterMelody)].Count(x => x.IsWithin(span.Start, span.End));
                }
            }
        }

        return new Measured(sections, playing, echoed, delays, notes, loudness.Count == 0 ? double.NaN : loudness.Average(), sources, ownOn, ownOff);
    }

    private static string Describe(string genre, Measured x) =>
        $"{genre}: {x.Echoed} of {x.Playing} sections the counter-melody plays echoed ({x.Sections} in all); delays {string.Join(", ", x.Delays.OrderBy(d => d.Key).Select(d => $"{d.Key} beats {d.Value}"))}; "
        + $"{x.Notes} echoed notes of {x.Sources} melody notes echoing there ({x.Sources - x.Notes} left out); an echo at {x.Loudness:P0} of its source's MIDI velocity; "
        + $"the counter-melody's own notes in those sections {x.OwnOn}, {x.OwnOff} without the echo";

    /// <summary>
    ///     What the echo plays in the genres that name it, every song given a counter-melody, which the genres' own songs have
    ///     in 20% to 60% of them (measured over 64 songs each on 22 November 2026, at offsets 0 and a million): Chiptune's
    ///     counter-melody echoing 97 of 309 and 103 of 350 of the sections it plays (29% to 31%), the 16-bit game's 127 of 288
    ///     and 131 of 324 (39% to 44%); an 8th or a dotted 8th later about evenly, a quarter in 0 to 2 sections; 1% to 2% of
    ///     the melody's notes left out, where a section ends or a chord's scale lacks the note; an echo at 64% of its source's
    ///     MIDI velocity; and the counter-melody's own notes in those sections 3% to 5% of what it plays there without the echo
    ///     (47 of 1556 and 43 of 1217, Chiptune's; 64 of 1967 and 57 of 1335, the 16-bit game's), its walks and its section's
    ///     first notes before the echo joins.
    /// </summary>
    [Test]
    [Explicit]
    [Arguments("chiptune")]
    [Arguments("fmGame")]
    public async Task Report(string genre)
    {
        var measured = Measure(genre);
        Console.WriteLine(Describe(genre, measured));
        await Assert.That(measured.Echoed).IsGreaterThan(0);
    }

    /// <summary>
    ///     Chiptune's counter-melody echoes some of its sections, quieter, and loses its own notes there, against the same songs
    ///     without it (seen at offsets 0 and a million: 29% to 31% of the sections, at 64% of the source's velocity, its own
    ///     notes 47 against 1556 and 43 against 1217).
    /// </summary>
    [Test]
    public async Task Chiptune_EchoesSomeOfItsSections()
    {
        var measured = Measure("chiptune");
        Console.WriteLine(Describe("chiptune", measured));
        var share = measured.Echoed / (double)measured.Playing;
        // seen 29% to 31%
        await Assert.That(share).IsGreaterThan(0.1).And.IsLessThan(0.8);
        // seen 64% to 64%
        await Assert.That(measured.Loudness).IsGreaterThan(0.4).And.IsLessThan(0.95);
        // seen 3% to 4%
        await Assert.That(measured.OwnOn).IsLessThan(measured.OwnOff / 2);
    }
}

using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Forms;

/// <summary>The tempo at a phrase's edges (<see cref="Rubato" />): the opening part alone pushing and broadening its phrases, a section's last bar broadening into the next.</summary>
public sealed class RubatoTest
{
    /// <summary>Film piano with the rubato's chances given, an opening's, a return's and a change's.</summary>
    private static Genre Bending(double openings, double breaths) =>
        GenrePresets.With("filmPiano", GenreChoices.Rubato, ("openings", openings), ("returns", breaths), ("changes", breaths));

    /// <summary>The song's tempo at a place, as its layers make it.</summary>
    private static double TempoAt(CorpusSong song, double at) =>
        song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo).GetEffectiveValueAt(at);

    /// <summary>
    ///     A genre's breath slows a section's last bar under the tempo it starts in and is back at the next section's start,
    ///     the song's tempo there as its sections set it, the same song's with no rubato; and the songs' own bend none.
    /// </summary>
    [Test]
    public async Task ABreath_BroadensASectionsLastBar_AndIsBackInTempoAtTheNext()
    {
        var (songs, lines, breaths) = (0, 0, 0);
        foreach (var (song, steady) in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => (TestCorpus.Get(seed, new SongOverrides(Genre: Bending(0, 1))), TestCorpus.Get(seed, new SongOverrides(Genre: Bending(0, 0))))))
        {
            songs += (bool)song.Trace.Single(x => x.Point == TracePoints.Rubato).Value! ? 1 : 0;
            foreach (var span in song.Map.Sections.Skip(1))
            {
                // back in tempo at every line, as the song without a breath is
                lines++;
                await Assert.That(TempoAt(song, span.Start)).IsEqualTo(TempoAt(steady, span.Start)).Within(1e-9).Because($"seed {song.Seed} at {span.Start}");
                // a bar's last step under the bar's first, where no section's own ramp or tempo moves it
                var bar = song.Map.BarBefore(span.Start);
                if (Math.Abs(TempoAt(steady, span.Start - bar - 1e-6) - TempoAt(steady, span.Start - 1e-6)) > 1e-6)
                    continue;
                breaths++;
                await Assert.That(TempoAt(song, span.Start - 1e-6)).IsLessThan(TempoAt(song, span.Start - bar - 1e-6)).Because($"seed {song.Seed} at {span.Start}");
            }
        }

        Console.WriteLine($"{songs} of 32 songs bending, {breaths} breaths into a section in its own tempo of {lines} lines");
        await Assert.That(breaths).IsGreaterThan(20);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed)))
            await Assert.That((bool)song.Trace.Single(x => x.Point == TracePoints.Rubato).Value!).IsFalse().Because($"seed {song.Seed}");
    }

    /// <summary>
    ///     An opening's part alone, where an intro brings the parts in one by one, pushes each phrase it plays alone and
    ///     broadens its end, against the same song with no rubato, and is back in tempo as the second part comes in; a song
    ///     whose intro brings in no part alone bends none.
    /// </summary>
    [Test]
    public async Task AnOpeningsPartAlone_PushesAndBroadensItsPhrases_AndIsInTempoAtTheSecondEntry()
    {
        var (openings, phrases) = (0, 0);
        foreach (var (song, steady) in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => (TestCorpus.Get(seed, new SongOverrides(Genre: Bending(1, 0))), TestCorpus.Get(seed, new SongOverrides(Genre: Bending(0, 0))))))
        {
            var entries = song.Map.Intro.Kind == IntroKind.Entries ? song.Map.Intro.Entries : [];
            var alone = entries.Length > 1 && entries[1].Entry > 1e-9 && !song.Map.Sections.IsEmpty;
            await Assert.That((bool)song.Trace.Single(x => x.Point == TracePoints.Rubato).Value!).IsEqualTo(alone).Because($"seed {song.Seed}");
            if (!alone)
                continue;
            openings++;
            // the window's phrases before the first section, or the first section's where the band comes in over it
            var span = song.Map.Window ?? song.Map.Sections[0];
            var until = span.Start + entries[1].Entry;
            double Ratio(double at) => TempoAt(song, at) / TempoAt(steady, at);
            await Assert.That(Ratio(until)).IsEqualTo(1).Within(1e-9).Because($"seed {song.Seed} at the second entry, {until}");
            foreach (var (_, start, end) in span.Phrases.Where(x => x.Start < until - 1e-9))
            {
                var to = Math.Min(end, until);
                // a phrase longer than a bar pushed from its start, every one broadened into its end
                if (to - start > span.Meter.BarDuration + 1e-9)
                {
                    phrases++;
                    await Assert.That(Ratio(start + 1e-6)).IsGreaterThan(1).Because($"seed {song.Seed}, the phrase at {start}");
                }

                await Assert.That(Ratio(to - 1e-6)).IsLessThan(1).Because($"seed {song.Seed}, the phrase ending at {to}");
            }
        }

        Console.WriteLine($"{openings} openings of a part alone, {phrases} of their phrases pushed");
        await Assert.That(openings).IsGreaterThan(5);
        await Assert.That(phrases).IsGreaterThan(0);
    }
}

using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Chords;

/// <summary>A broken chord's steady pulse (<see cref="BrokenPulse" />).</summary>
public class BrokenPulseTest
{
    /// <summary>The genres whose chords most often break, on a piano or a guitar, which the report names apart.</summary>
    private static readonly string[] Named = ["ballad", "pop", "lyrical", "filmPiano", "chamber", "country", "jazz", "latin", "rock"];

    /// <summary>A preset's song of a corpus's seed, traced, with the stages named left out.</summary>
    private static CorpusSong Song(int seed, string genre, params string[] skipped)
    {
        using var trace = StateTrace.Start(explains: false);
        var song = SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), new SongOverrides(Genre: GenrePresets.Genre(genre)), skipped.ToHashSet(), CancellationToken.None);
        return new CorpusSong(seed, TestCorpus.SongSeed(seed), song, [..trace.Entries]);
    }

    /// <summary>A program's family, as the report groups them.</summary>
    private static string Family(int program) => program switch { < 8 => "piano", < 16 => "mallets", < 24 => "organ", < 32 => "guitar", >= 80 and < 104 => "synth", _ => "other" };

    /// <summary>
    ///     Every chord a part breaks, by its part and family: its length in beats, whether it plays its pattern whole before
    ///     the next, and whether it plays two notes or fewer; a chord's size the most notes the part plays over one chord
    ///     of the section, three at least.
    /// </summary>
    private static IEnumerable<(string Part, double Beats, bool Whole, bool Two)> Chords(CorpusSong song)
    {
        foreach (var (track, definition) in song.Song.TrackDefinitions.Where(x => x.Value.Role is TrackRole.Chords or TrackRole.Rhythm && x.Value is PitchInstrumentTrack))
        {
            if (song.Absent.Contains(definition.Role) || !song.Song.Notes!.TryGetValue(track, out var all))
                continue;
            var part = $"{definition.Role} {Family(((PitchInstrumentTrack)definition).InstrumentCode)}";
            var arpeggios = song.Trace.Where(x => x.Point == TracePoints.Arpeggio && x.Track == track).ToDictionary(x => x.Section, x => (ArpeggioPattern)x.Value!);
            var notes = all.Where(x => x.Value.Pitches.Length == 1).OrderBy(x => x.Position).ToArray();
            foreach (var span in song.Map.Sections)
            {
                var pattern = arpeggios.GetValueOrDefault(span.SectionId);
                if (pattern is ArpeggioPattern.None or ArpeggioPattern.Roll)
                    continue;
                double[] bounds = [span.Start, ..song.ChordChanges.Where(x => x > span.Start + 1e-6 && x < span.End - 1e-6), span.End];
                var chords = bounds.Zip(bounds.Skip(1), (a, b) => (Beats: b - a, Notes: notes.Count(x => x.Position >= a - 1e-6 && x.Position < b - 1e-6))).Where(x => x.Notes > 0).ToArray();
                if (chords.Length == 0)
                    continue;
                var size = Math.Max(3, bounds.Zip(bounds.Skip(1), (a, b) => notes.Where(x => x.Position >= a - 1e-6 && x.Position < b - 1e-6).Select(x => x.Value.Pitches[0]).Distinct().Count()).Max());
                var cycle = BrokenPulse.Cycle(pattern, size);
                foreach (var (beats, count) in chords)
                    yield return (part, beats, count >= cycle, count <= 2);
            }
        }
    }

    [Test, Explicit]
    public async Task Report()
    {
        string[] genres = [..GenrePresets.All.Select(x => x.Id)];
        var measured = genres.AsParallel().Select(genre => (genre, songs: Enumerable.Range(0, 32).Select(seed =>
            (on: Chords(Song(seed, genre)).ToArray(), off: Chords(Song(seed, genre, "Broken pulse")).ToArray(), pulses: Song(seed, genre).Trace.Where(x => x.Point == TracePoints.BrokenPulse).Select(x => (double)x.Value!).ToArray())).ToArray())).ToArray();

        static string Shares((string Part, double Beats, bool Whole, bool Two)[] chords) =>
            chords.Length == 0 ? "none" : $"whole {chords.Where(x => x.Whole).Sum(x => x.Beats) / chords.Sum(x => x.Beats):P0}, two or fewer {chords.Where(x => x.Two).Sum(x => x.Beats) / chords.Sum(x => x.Beats):P0}";

        var on = measured.SelectMany(x => x.songs.SelectMany(s => s.on)).ToArray();
        var off = measured.SelectMany(x => x.songs.SelectMany(s => s.off)).ToArray();
        foreach (var part in on.Select(x => x.Part).Concat(off.Select(x => x.Part)).Distinct().Order())
            Console.WriteLine($"{part,-16} {Shares([..off.Where(x => x.Part == part)])}  →  {Shares([..on.Where(x => x.Part == part)])}");
        foreach (var (genre, songs) in measured.Where(x => Named.Contains(x.genre)))
            foreach (var part in songs.SelectMany(s => s.on).Select(x => x.Part).Distinct().Where(x => x.EndsWith("piano") || x.EndsWith("guitar")).Order())
                Console.WriteLine($"{genre,-10} {part,-16} {Shares([..songs.SelectMany(s => s.off).Where(x => x.Part == part)])}  →  {Shares([..songs.SelectMany(s => s.on).Where(x => x.Part == part)])}");
        var pulses = measured.SelectMany(x => x.songs.SelectMany(s => s.pulses)).ToArray();
        Console.WriteLine($"sections given a pulse: {pulses.Length} in {measured.Sum(x => x.songs.Length)} songs, {string.Join(", ", pulses.GroupBy(x => x).OrderBy(x => x.Key).Select(x => $"{x.Key} beats {x.Count()}"))}");
        await Task.CompletedTask;
    }

    /// <summary>A pulse is never faster than a hand plays at its section's tempo, and each of its meter's groups holds it whole.</summary>
    [Test]
    public async Task APulseIsNoFasterThanAHandAndFitsItsMeter()
    {
        var sections = 0;
        foreach (var genre in new[] { "ballad", "lyrical", "filmPiano", "pop", "country", "rock" })
            foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre)))))
            {
                var tempo = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo);
                foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.BrokenPulse))
                {
                    var pulse = (double)entry.Value!;
                    var index = Array.FindIndex(song.Map.Sections.ToArray(), x => x.SectionId == entry.Section);
                    var span = song.Map.Sections[index];
                    // a solo's part plays its solo instead, as the solos lay it later
                    if (song.Solos.ContainsKey(index))
                        continue;
                    sections++;
                    await Assert.That(Meter.BeatsPerSecond(tempo.GetEffectiveValueAt(span.Start)) / pulse).IsLessThanOrEqualTo(BrokenPulse.MostPerSecond + 1e-6)
                        .Because($"{genre} seed {song.Seed}, track {entry.Track} at {span.Start}");
                    await Assert.That(span.Meter.Pairs(pulse)).IsTrue().Because($"{genre} seed {song.Seed}, track {entry.Track} at {span.Start}: a pulse of {pulse} in {span.Meter}");
                }
            }

        Console.WriteLine($"sections given a pulse: {sections}");
        // seen in 219 and 220 sections of 192 songs, at two offsets
        await Assert.That(sections).IsGreaterThan(60);
    }
}

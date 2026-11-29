using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>A pitched part left alone in a phrase played at a leading part's level (<see cref="VelocityLayers.LoneLift" />).</summary>
public sealed class LonePartTest
{
    /// <summary>
    ///     A part under the melody's level lifted to it, the pad's bed the most, and a leading part not at all, the levels as a
    ///     genre sets them: its melody set down and its pad up lifting the pad less, and a part set above the melody none.
    /// </summary>
    [Test]
    public async Task ALonePart_IsLiftedToTheMelodysLevel_AsItsGenreSetsThem()
    {
        foreach (var role in new[] { TrackRole.Pad, TrackRole.Chords, TrackRole.CounterMelody, TrackRole.Riff, TrackRole.Rhythm })
            await Assert.That(VelocityLayers.GetLevel(role) + VelocityLayers.LoneLift(role, Genre.None)).IsEqualTo(VelocityLayers.GetLevel(TrackRole.Melody)).Within(1e-9).Because($"{role}");
        await Assert.That(VelocityLayers.LoneLift(TrackRole.Melody, Genre.None)).IsEqualTo(0);
        await Assert.That(VelocityLayers.LoneLift(TrackRole.Bass, Genre.None)).IsEqualTo(0);
        var levelled = Genre.Read(new Dictionary<string, IReadOnlyDictionary<string, Rmg.Core.Probabilities.ByConvention>>
            { ["levels"] = new Dictionary<string, Rmg.Core.Probabilities.ByConvention> { ["melody"] = new(0.3, 0.3, 0.3), ["pad"] = new(0.7, 0.7, 0.7), ["riff"] = new(1, 1, 1) } }, out var error);
        await Assert.That(levelled).IsNotNull().Because(error ?? "");
        // the pad still under the melody set down, lifted to it; the chords above it already, not lifted
        await Assert.That(VelocityLayers.Level(TrackRole.Pad, levelled!) + VelocityLayers.LoneLift(TrackRole.Pad, levelled!)).IsEqualTo(VelocityLayers.Level(TrackRole.Melody, levelled!)).Within(1e-9);
        await Assert.That(VelocityLayers.LoneLift(TrackRole.Chords, levelled!)).IsEqualTo(0);
        await Assert.That(VelocityLayers.LoneLift(TrackRole.Pad, levelled!)).IsLessThan(VelocityLayers.LoneLift(TrackRole.Pad, Genre.None));
        await Assert.That(VelocityLayers.LoneLift(TrackRole.Riff, levelled!)).IsEqualTo(0);
    }

    /// <summary>
    ///     Every phrase of the songs' appearances in which one pitched part alone plays notes, the drums none, as it is heard:
    ///     the part's average MIDI velocity there, each note's sum as the render maps it, and its average in the appearance's
    ///     phrases it shares with another part.
    /// </summary>
    private static (TrackRole Role, double Alone, double Shared)[] LonePhrases(CorpusSong song, Genre genre)
    {
        var lone = new List<(TrackRole, double, double)>();
        foreach (var span in song.PlayedSpans)
        {
            var phrases = span.Phrases.ToArray();
            var notes = phrases.Select(p => song.Song.Notes!.Select(x => (Role: song.Song.TrackDefinitions[x.Key].Role, Notes: x.Value.Where(n => n.Position >= p.Start - 1e-9 && n.Position < p.End - 1e-9).ToArray()))
                .Where(x => x.Notes.Length > 0).GroupBy(x => x.Role).ToDictionary(x => x.Key, x => x.SelectMany(y => y.Notes).Select(n => Rmg.Core.Rendering.Render.ToMidiVelocity(n.Value.Velocity)).ToArray())).ToArray();
            for (var phrase = 0; phrase < phrases.Length; phrase++)
            {
                if (notes[phrase].Keys.ToArray() is not [var alone] || alone == TrackRole.Drum || VelocityLayers.LoneLift(alone, genre) <= 0)
                    continue;
                double[] shared = [..notes.Where(x => x.Count > 1 && x.ContainsKey(alone)).SelectMany(x => x[alone])];
                if (shared.Length > 0)
                    lone.Add((alone, notes[phrase][alone].Average(), shared.Average()));
            }
        }

        return [..lone];
    }

    /// <summary>
    ///     A part left alone in a phrase plays louder there than where it shares the appearance's phrases, in the genres that
    ///     build their sections up: a calibration, as an appearance's energy and its dynamics move the part too.
    /// </summary>
    [Test]
    public async Task APartLeftAlone_PlaysLouderThanWhereItHasCompany()
    {
        var lone = new[] { "trance", "postRock", "ambient" }.SelectMany(genre => TestCorpus.InParallel(Enumerable.Range(0, 64), seed => LonePhrases(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre))), GenrePresets.Genre(genre)))).SelectMany(x => x).ToArray();
        var louder = lone.Count(x => x.Alone > x.Shared) / (double)Math.Max(1, lone.Length);
        Console.WriteLine($"{lone.Length} phrases with a pitched part alone, {louder:P0} of them louder than its phrases with company, by {lone.Select(x => x.Alone - x.Shared).DefaultIfEmpty(0).Average() * 127:F1} MIDI velocity on average");
        await Assert.That(lone.Length).IsGreaterThan(20);
        // seen 77% and 75% louder, by 4.1 and 3.7 MIDI velocity, of 331 and 354 phrases at offsets 0 and a million
        await Assert.That(louder).IsGreaterThan(0.5);
    }

    /// <summary>How loud the parts left alone in a phrase play, by role, against the song's melody, in the genres that build their sections up.</summary>
    [Test]
    [Explicit]
    [Arguments("trance")]
    [Arguments("postRock")]
    [Arguments("ambient")]
    public async Task Report(string genre)
    {
        var lone = new Dictionary<TrackRole, List<double>>();
        var melody = new List<double>();
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre)))))
        {
            var roles = song.Song.TrackDefinitions.Values.Select(x => x.Role).ToHashSet();
            if (roles.Contains(TrackRole.Melody))
                melody.AddRange(song.Notes(song.Track(TrackRole.Melody)).Select(x => x.Value.Velocity));
            foreach (var span in song.PlayedSpans)
            {
                var (_, _, silent, _) = song.Texture(span);
                var phrases = span.Phrases.ToArray();
                for (var phrase = 0; phrase < phrases.Length; phrase++)
                    if (roles.Except(song.Resting(span)).Except(phrase < silent.Length ? silent[phrase] : []).ToArray() is [var alone] && alone != TrackRole.Drum)
                        foreach (var (track, _) in song.Song.TrackDefinitions.Where(x => x.Value.Role == alone))
                            (lone.TryGetValue(alone, out var list) ? list : lone[alone] = []).AddRange(song.Notes(track)
                                .Where(x => x.Position >= phrases[phrase].Start - 1e-9 && x.Position < phrases[phrase].End - 1e-9).Select(x => x.Value.Velocity));
            }
        }

        static string Median(List<double> values) => values.Count == 0 ? "-" : $"{values.Order().ElementAt(values.Count / 2) * 127:F0}";
        Console.WriteLine($"{genre}: the melody's median velocity {Median(melody)}; a lone part's: {string.Join(", ", lone.OrderByDescending(x => x.Value.Count).Select(x => $"{x.Key} {Median(x.Value)} ({x.Value.Count})"))}");
        await Task.CompletedTask;
    }
}

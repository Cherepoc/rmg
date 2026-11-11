using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Tests.Bass;

/// <summary>
///     How an alternating bass is heard (<see cref="SectionGenerator.AlternatingBassChance" />), "the root and the fifth on
///     its strong beats": in the sections that alternate, the share of the chords with a bass note whose bass strikes both
///     the root and the fifth on its strong beats, by the chord's length, with the same sections of the same songs not
///     alternating.
/// </summary>
public sealed class AlternatingBassReportTest
{
    private static Genre Alternating(double chance) => new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
        .Add(GenreChoices.AlternatingBass.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("sections", new ByConvention(chance, chance, chance))));

    /// <summary>
    ///     The chords of the sections where the song's bass alternates, by their length in bars (a half, one, two, other),
    ///     each with the strong notes the bass strikes, the chords with any bass note and those striking both the root and the
    ///     fifth there.
    /// </summary>
    private static Dictionary<string, (int Chords, int Both, int OnBeats, int Strongs)> Measure(CorpusSong song, ISet<int> sections)
    {
        var result = new Dictionary<string, (int, int, int, int)>();
        if (song.Absent.Contains(TrackRole.Bass) || !song.Song.Notes!.TryGetValue(song.Track(TrackRole.Bass), out var timeline))
            return result;
        var bass = timeline.ToArray();
        var changes = song.ChordChanges;
        foreach (var span in song.PlayedSpans.Where(x => sections.Contains(x.SectionId)))
        {
            var starts = changes.Where(x => x >= span.Start - 1e-6 && x < span.End - 1e-6).ToArray();
            for (var i = 0; i < starts.Length; i++)
            {
                var (from, to) = (starts[i], i + 1 < starts.Length ? Math.Min(starts[i + 1], span.End) : span.End);
                var notes = bass.Where(x => x.Position > from - 1e-6 && x.Position < to - 1e-6 && x.Value.Pitches.Length == 1).ToArray();
                if (notes.Length == 0)
                    continue;
                var bars = (to - from) / span.Meter.BarDuration;
                var key = Math.Abs(bars - 0.5) < 1e-6 ? "half bar" : Math.Abs(bars - 1) < 1e-6 ? "one bar" : Math.Abs(bars - 2) < 1e-6 ? "two bars" : "other";
                var strong = notes.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.BeatRank) == 0).ToArray();
                var classes = strong.Select(x => (Chord: Realizer.GetChord(x.Value.State).Chord, Pitch: x.Value.Pitches[0])).ToArray();
                var root = classes.Any(x => ((x.Pitch - x.Chord.GetPitch(0)) % 12 + 12) % 12 == 0);
                var fifth = classes.Any(x => ((x.Pitch - x.Chord.GetPitch(4)) % 12 + 12) % 12 == 0);
                // and on the meter's groups, its strong beats as a player counts them, 1 and 3 in 4/4, whatever its pattern's ranks
                var groups = notes.Where(x => song.Map.PlaceOf(x.Position) is var at && at.Meter.Levels[1].Any(g => Math.Abs(g.Start / 4.0 - at.Beat) < 1e-6))
                    .Select(x => (Chord: Realizer.GetChord(x.Value.State).Chord, Pitch: x.Value.Pitches[0])).ToArray();
                var onBeats = groups.Any(x => ((x.Pitch - x.Chord.GetPitch(0)) % 12 + 12) % 12 == 0) && groups.Any(x => ((x.Pitch - x.Chord.GetPitch(4)) % 12 + 12) % 12 == 0);
                var (chords, both, beats, strongs) = result.GetValueOrDefault(key);
                result[key] = (chords + 1, both + (root && fifth ? 1 : 0), beats + (onBeats ? 1 : 0), strongs + strong.Length);
            }
        }

        return result;
    }

    /// <summary>The presets whose bass alternates, each over its own sections that alternate, as the genre plays them.</summary>
    [Test]
    [Explicit]
    public async Task Presets()
    {
        foreach (var preset in new[] { "country", "bluegrass", "folk", "celtic", "bossa" })
        {
            var genre = Rmg.Tests.Genres.GenrePresets.Genre(preset);
            var songs = TestCorpus.InParallel(Enumerable.Range(0, 128), seed =>
            {
                var song = TestCorpus.Get(seed, new SongOverrides(Genre: genre));
                return Measure(song, song.Trace.Where(t => t.Point == TracePoints.AlternatingBass && (bool)t.Value!).Select(t => t.Section).ToHashSet());
            });
            var parts = new[] { "one bar", "two bars" }.Select(k => (k, Chords: songs.Sum(x => x.GetValueOrDefault(k).Chords), OnBeats: songs.Sum(x => x.GetValueOrDefault(k).OnBeats))).ToArray();
            Console.WriteLine($"{preset}: root and fifth on the meter's beats, " + string.Join(", ", parts.Select(x => $"{x.k} {x.OnBeats} of {x.Chords} ({x.OnBeats / (double)Math.Max(1, x.Chords):P1})")));
        }

        await Task.CompletedTask;
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var songs = TestCorpus.InParallel(Enumerable.Range(0, 256), seed =>
        {
            var on = TestCorpus.Get(seed, new SongOverrides(Genre: Alternating(1)));
            var off = TestCorpus.Get(seed, new SongOverrides(Genre: Alternating(0)));
            var sections = on.Trace.Where(t => t.Point == TracePoints.AlternatingBass && (bool)t.Value!).Select(t => t.Section).ToHashSet();
            return (On: Measure(on, sections), Off: Measure(off, sections), Sections: sections.Count);
        });
        foreach (var (name, pick) in new (string, Func<(Dictionary<string, (int Chords, int Both, int OnBeats, int Strongs)> On, Dictionary<string, (int Chords, int Both, int OnBeats, int Strongs)> Off, int Sections), Dictionary<string, (int Chords, int Both, int OnBeats, int Strongs)>>)[]
                 { ("alternating", x => x.On), ("not alternating, the same sections", x => x.Off) })
        {
            var parts = new[] { "half bar", "one bar", "two bars", "other" }.Select(k => (k, Chords: songs.Sum(x => pick(x).GetValueOrDefault(k).Chords), Both: songs.Sum(x => pick(x).GetValueOrDefault(k).Both),
                OnBeats: songs.Sum(x => pick(x).GetValueOrDefault(k).OnBeats), Strongs: songs.Sum(x => pick(x).GetValueOrDefault(k).Strongs))).ToArray();
            var (chords, both) = (parts.Sum(x => x.Chords), parts.Sum(x => x.Both));
            Console.WriteLine($"{name}: {songs.Sum(x => x.Sections)} sections in {songs.Count(x => x.Sections > 0)} songs, root and fifth on the strong beats in {both} of {chords} chords with a bass note ({both / (double)Math.Max(1, chords):P1}); "
                              + string.Join(", ", parts.Select(x => $"{x.k} {x.Both} of {x.Chords} ({x.Both / (double)Math.Max(1, x.Chords):P1}, on the meter's beats {x.OnBeats / (double)Math.Max(1, x.Chords):P1}, {x.Strongs / (double)Math.Max(1, x.Chords):F1} rank-0 notes a chord)")));
        }

        await Task.CompletedTask;
    }
}

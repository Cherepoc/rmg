using Rmg.Core.Composition;
using Rmg.Core.Songs;

namespace Rmg.Tests.Genres;

/// <summary>
///     How much a genre's pitched parts sound as a beat's loop does or as a band's song does, over its songs' sections, as
///     the owner heard Hip-hop's and IDM's parts "too musical" (8 December 2026): how many parts play in a bar, how many
///     notes the chords strike at once and how many chords a section plays, how many pitches the melody takes and how far
///     it ranges, and how often each part's bar is played again exactly, its notes and their times, or its rhythm alone.
/// </summary>
public sealed class LoopnessReportTest
{
    private const int SongCount = 64;

    /// <summary>The parts whose bars are compared, each its role's track.</summary>
    private static readonly TrackRole[] Compared = [TrackRole.Chords, TrackRole.Melody, TrackRole.Bass, TrackRole.Pad, TrackRole.CounterMelody, TrackRole.Riff];

    /// <summary>The loops a bar may repeat, in bars: the bar before, a two-bar loop's and a four-bar loop's.</summary>
    private static readonly int[] Periods = [1, 2, 4];

    /// <summary>
    ///     Each genre's measures over the same seeds, the loop-made genres beside those that play songs (measured over 64 on 8
    ///     December 2026: Hip-hop's chords repeating a bar 93% of their bars, its melody 79%, 1.4 chords in 8 bars, 3.1 notes a
    ///     chord, 3.1 parts a bar; Trap's 94%, 77%, 1.3, 3.3 and 3.2; IDM's 69%, 45%, 3.2, 2.1 and 3.1; Pop's 74%, 60%, 3.3, 2.3
    ///     and 4.0); IDM retuned on 12 December 2026, its sections looped and now and then on one chord, its chords changing
    ///     every bar the rarer and its melody on a hook, 73%, 60%, 2.7, 2.2 and 3.0, short of a loop's 2 chords and 70% of its
    ///     melody's bars, its broken chords' bars counted apart, as a bar breaking a chord plays part of it, about 0.4 of the 2.7).
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var id in (string[])["hipHop", "trap", "idm", "electronic", "techno", "pop", "soul", "rock"])
            Console.WriteLine($"{id}: {Measure(new SongOverrides(Genre: GenrePresets.Genre(id)))}");
        await Assert.That(SongCount).IsGreaterThan(0);
    }

    /// <summary>The measures of the songs of one genre, given as the songs' overrides.</summary>
    internal static string Measure(SongOverrides overrides)
    {
        var repeats = Compared.ToDictionary(x => x, _ => (Notes: 0, Rhythm: 0, Bars: 0));
        var (bars, parts, chordNotes, chordStrikes, sections, chordSets) = (0, 0, 0, 0, 0, 0.0);
        var (melodies, range, windows, pitchClasses, steps, repeated) = (0, 0, 0, 0, 0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed => TestCorpus.Get(seed, overrides)))
        {
            var tracks = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack)
                .ToDictionary(x => song.Song.TrackDefinitions[x.Key].Role, x => x.Value.ToArray());
            foreach (var span in song.PlayedSpans)
            {
                var bar = span.Meter.BarDuration;
                var count = (int)Math.Floor(span.Duration / bar + 1e-6);
                if (count < 4)
                    continue;
                sections++;
                double Start(int b) => span.Start + b * bar;
                // a bar's notes, each at its time in the bar with its pitches, and its rhythm, the times alone
                var played = tracks.ToDictionary(x => x.Key, x => Enumerable.Range(0, count)
                    .Select(b => x.Value.Where(n => n.Position >= Start(b) - 1e-6 && n.Position < Start(b) + bar - 1e-6).ToArray()).ToArray());
                static string Notes(IEnumerable<Rmg.Core.Events.TimelineItem<RealizedNote>> notes, double start) =>
                    string.Join(";", notes.Select(x => $"{x.Position - start:F3}:{string.Join(",", x.Value.Pitches.Order())}"));
                static string Rhythm(IEnumerable<Rmg.Core.Events.TimelineItem<RealizedNote>> notes, double start) =>
                    string.Join(";", notes.Select(x => $"{x.Position - start:F3}"));
                for (var b = 0; b < count; b++)
                {
                    bars++;
                    parts += played.Values.Count(x => x[b].Length > 0);
                }

                foreach (var role in Compared.Where(played.ContainsKey))
                {
                    var notes = Enumerable.Range(0, count).Select(b => Notes(played[role][b], Start(b))).ToArray();
                    var rhythm = Enumerable.Range(0, count).Select(b => Rhythm(played[role][b], Start(b))).ToArray();
                    for (var b = Periods.Max(); b < count; b++)
                    {
                        if (notes[b].Length == 0)
                            continue;
                        var (n, r, all) = repeats[role];
                        repeats[role] = (n + (Periods.Any(p => notes[b] == notes[b - p]) ? 1 : 0), r + (Periods.Any(p => rhythm[b] == rhythm[b - p]) ? 1 : 0), all + 1);
                    }
                }

                if (played.TryGetValue(TrackRole.Chords, out var chords))
                {
                    chordStrikes += chords.Sum(x => x.Length);
                    chordNotes += chords.Sum(x => x.Sum(n => n.Value.Pitches.Length));
                    // the chords a section plays, as the pitch classes each bar's notes take, in 8 bars
                    chordSets += chords.Where(x => x.Length > 0).Select(x => string.Join(",", x.SelectMany(n => n.Value.Pitches).Select(p => p % 12).Distinct().Order())).Distinct().Count() * 8.0 / count;
                }

                if (played.TryGetValue(TrackRole.Melody, out var melody) && melody.SelectMany(x => x).ToArray() is { Length: > 4 } line)
                {
                    melodies++;
                    var pitches = line.SelectMany(x => x.Value.Pitches).ToArray();
                    range += pitches.Max() - pitches.Min();
                    for (var w = 0; w + 4 <= count; w += 4)
                        if (melody[w..(w + 4)].SelectMany(x => x).SelectMany(x => x.Value.Pitches).Select(p => p % 12).Distinct().Count() is > 0 and var classes)
                            (windows, pitchClasses) = (windows + 1, pitchClasses + classes);
                    for (var i = 1; i < line.Length; i++)
                        (steps, repeated) = (steps + 1, repeated + (line[i].Value.Pitches[0] == line[i - 1].Value.Pitches[0] ? 1 : 0));
                }
            }
        }

        return $"{(double)parts / bars:F2} parts a bar, {(double)chordNotes / Math.Max(1, chordStrikes):F2} notes a chord, {chordSets / sections:F2} chords in 8 bars; " +
                          $"the melody {(double)pitchClasses / Math.Max(1, windows):F2} pitch classes in 4 bars, {(double)range / Math.Max(1, melodies):F1} semitones a section, {100.0 * repeated / Math.Max(1, steps):F0}% repeated notes; " +
                          "a bar played again (notes/rhythm): " + string.Join(", ", Compared.Where(x => repeats[x].Bars > 0)
                              .Select(x => $"{x} {100.0 * repeats[x].Notes / repeats[x].Bars:F0}/{100.0 * repeats[x].Rhythm / repeats[x].Bars:F0}%"));
    }
}

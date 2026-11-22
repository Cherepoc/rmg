using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Bass;

/// <summary>
///     The bass's figure drawn apart under a solo over the band, a walk the likelier under the soloist than in the
///     section's other appearances, so that a head in two opens into a walk (<see cref="Figures.SoloWalkOdds" />).
/// </summary>
public sealed class SoloWalkTest
{
    private const int Count = 64;

    /// <summary>The genres whose bass's pool names the walk and plays solos.</summary>
    internal static readonly string[] Walking = ["jazz", "country", "bluegrass", "ska"];

    /// <summary>Each appearance's figures as the song plays them, by its place: its own under a solo where it plays one apart, its section's elsewhere.</summary>
    internal static ImmutableDictionary<FigurePlayer, string>[] FiguresOf(CorpusSong song)
    {
        var sections = song.Trace.Where(x => x.Point == TracePoints.Figures).ToDictionary(x => x.Section, x => (ImmutableDictionary<FigurePlayer, string>)x.Value!);
        var apart = song.Trace.Where(x => x.Point == TracePoints.FiguresUnderSolo).Select(x => ((int Index, ImmutableDictionary<FigurePlayer, string> Figures))x.Value!)
            .ToDictionary(x => x.Index, x => x.Figures);
        return [..song.Map.Sections.Select((span, index) => apart.GetValueOrDefault(index) ?? sections.GetValueOrDefault(span.SectionId, ImmutableDictionary<FigurePlayer, string>.Empty))];
    }

    /// <summary>The appearances whose bass plays under a pitched solo, by their places, its bass not among the soloists.</summary>
    internal static HashSet<int> UnderSolo(CorpusSong song) =>
        [..song.Solos.Where(x => !x.Value.IsDrumSolo && !x.Value.Soloists.Contains(TrackRole.Bass)).Select(x => x.Key)];

    /// <summary>
    ///     The share of the bass's notes in an appearance on its bars' 2 and 4, which a walk strikes and the halves never; its
    ///     last bar left out, where a fill or a cadence may take it.
    /// </summary>
    private static double OnTwoAndFour(CorpusSong song, SectionSpan span)
    {
        var notes = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Bass))?.Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.LastBar - 1e-9).ToArray() ?? [];
        return notes.Length == 0 ? 0 : notes.Count(x => (x.Position - span.Start).Mod(span.Meter.BarDuration) is var beat && (Math.Abs(beat - 1) < 1e-6 || Math.Abs(beat - 3) < 1e-6)) / (double)notes.Length;
    }

    /// <summary>
    ///     A section whose head plays its bass in two and whose solo walks: the bass under the solo, as the notes play it,
    ///     strikes on 2 and 4 oftener than in the head, a quarter on every beat against the halves on 1 and 3 (Jazz of the halves and
    ///     the walk alike and no stop time, at the plain end of its feel, where the halves are struck exactly).
    /// </summary>
    [Test]
    public async Task AHeadInTwo_OpensIntoAWalk_UnderTheSoloist()
    {
        // no stop time, whose bars the band strikes rather than plays
        var genre = GenrePresets.With("jazz", (GenreChoices.Figures[FigurePlayer.Bass], [("halves", 1), ("walk", 1)]), (GenreChoices.StopTime, [("sections", 0), ("returns", 0)]));
        var pairs = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 2 * Count), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre, Facets: TestCorpus.FacetsOf((Facet.Feel, 0))))))
        {
            var figures = FiguresOf(song);
            var underSolo = UnderSolo(song);
            var spans = song.Map.Sections;
            for (var solo = 0; solo < spans.Length; solo++)
            {
                if (!underSolo.Contains(solo) || figures[solo].GetValueOrDefault(FigurePlayer.Bass) != "walk" || spans[solo].Meter.BarDuration != 4)
                    continue;
                for (var head = 0; head < spans.Length; head++)
                {
                    if (underSolo.Contains(head) || song.Solos.ContainsKey(head) || spans[head].SectionId != spans[solo].SectionId || figures[head].GetValueOrDefault(FigurePlayer.Bass) != "halves")
                        continue;
                    pairs++;
                    var (walked, halved) = (OnTwoAndFour(song, spans[solo]), OnTwoAndFour(song, spans[head]));
                    await Assert.That(walked).IsGreaterThan(halved).Because($"seed {song.Seed}: the solo at {solo} {walked:P0} of its notes on 2 and 4, its head at {head} {halved:P0}");
                }
            }
        }

        Console.WriteLine($"{pairs} heads in two whose solo walks");
        await Assert.That(pairs).IsGreaterThan(5);
    }

    /// <summary>
    ///     A walk under a solo strikes every pulse of a bar it is laid in, as the notes play it: every bar of an appearance
    ///     under a solo whose bass walks, but its last, where a fill or a cadence may take it; a bar the bass plays no note in,
    ///     resting for its texture or laid out for the drums' turn of a solo trading with them, where the walk is not laid;
    ///     and a bar the bass's own walk into a change of section reaches, its last notes before the line and a half step
    ///     leading in before them taken by it (<see cref="LineFills" />) (Jazz of the halves and the walk, no stop time, at
    ///     the plain end of its feel).
    /// </summary>
    [Test]
    public async Task AWalkUnderASolo_StrikesEveryPulseOfItsBars()
    {
        var genre = GenrePresets.With("jazz", (GenreChoices.Figures[FigurePlayer.Bass], [("halves", 1), ("walk", 1)]), (GenreChoices.StopTime, [("sections", 0), ("returns", 0)]));
        var walk = Figures.Of(FigurePlayer.Bass, "walk")!;
        var (bars, failures) = (0, new List<string>());
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 2 * Count), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre, Facets: TestCorpus.FacetsOf((Facet.Feel, 0))))))
        {
            var figures = FiguresOf(song);
            var bass = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Bass))?.ToArray() ?? [];
            // the bass's walks into a change of section with the drums' run, which take its last notes before the line, and the
            // note before them where it leads in by a half step, giving way to the walk (LineFills)
            var fills = song.Trace.Where(t => t.Point == TracePoints.LineFill && t.Track == song.Song.Track(TrackRole.Bass)).Select(t => ((double Line, double[] At))t.Value!).ToArray();
            foreach (var index in UnderSolo(song).Where(x => figures[x].GetValueOrDefault(FigurePlayer.Bass) == "walk"))
            {
                var span = song.Map.Sections[index];
                var solo = song.Solos[index];
                for (var b = 0; b < span.BarCount - 1; b++)
                {
                    var (bar, end) = span.Bar(b);
                    var notes = bass.Where(x => x.Position >= bar - 1e-9 && x.Position < end - 1e-9).Select(x => x.Position - bar).ToArray();
                    if (notes.Length == 0 || solo.TradesWithDrums && solo.Soloists[solo.TurnAt(span, bar)] == TrackRole.Drum
                        || fills.Any(f => f.Line > bar + 1e-9 && f.At.Min() < end + span.Meter.BarDuration / span.Meter.Pulses.Length - 1e-9))
                        continue;
                    bars++;
                    var missing = walk.StepsIn(span.Meter).Where(p => !notes.Any(x => Math.Abs(x - p) < 1e-6)).ToArray();
                    if (missing.Length > 0)
                        failures.Add($"seed {song.Seed} appearance {index} bar {b} at {bar}: {string.Join(" ", notes.Select(x => $"{x:F2}"))}, missing {string.Join(" ", missing)}");
                }
            }
        }

        Console.WriteLine($"{bars} bars of a walk under a solo, {failures.Count} missing a pulse");
        foreach (var failure in failures.Take(30))
            Console.WriteLine(failure);
        await Assert.That(bars).IsGreaterThan(100);
        await Assert.That(failures).IsEmpty();
    }

    /// <summary>
    ///     A section running its figures across its bar lines, which keeps only a figure that follows, keeps it under a solo
    ///     too: the walk drawn there, which it cannot play, never takes away the bass's figure with the kick, and a solo
    ///     playing one of its own there plays one that follows (Jazz of the kick's figure and the walk, every section in a
    ///     polymeter).
    /// </summary>
    [Test]
    public async Task APolymeterSectionUnderASolo_KeepsTheSectionsFigure()
    {
        var genre = GenrePresets.With("jazz", (GenreChoices.Figures[FigurePlayer.Bass], [("withKick", 1), ("walk", 1)]), (GenreChoices.Polymeter, [("sections", 1)]));
        var (solos, withKick) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, Count), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var figures = FiguresOf(song);
            var sections = song.Trace.Where(x => x.Point == TracePoints.Figures).ToDictionary(x => x.Section, x => (ImmutableDictionary<FigurePlayer, string>)x.Value!);
            foreach (var index in UnderSolo(song).Where(x => song.PolymeterPlans.ContainsKey(song.Map.Sections[x].SectionId)))
            {
                solos++;
                var own = sections.GetValueOrDefault(song.Map.Sections[index].SectionId)?.GetValueOrDefault(FigurePlayer.Bass);
                withKick += own == "withKick" ? 1 : 0;
                // the solo's figure one that follows too, the kick's, where its draw is one
                var under = figures[index].GetValueOrDefault(FigurePlayer.Bass);
                if (own is not null)
                    await Assert.That(under).IsEqualTo(own).Because($"seed {song.Seed} appearance {index}");
                else if (under is not null)
                    await Assert.That(Figures.Of(FigurePlayer.Bass, under)!.Follows).IsNotNull().Because($"seed {song.Seed} appearance {index}");
            }
        }

        Console.WriteLine($"{solos} solos over a polymeter, {withKick} of their sections' bass with the kick");
        await Assert.That(withKick).IsGreaterThan(5);
    }

    /// <summary>
    ///     A calibration: in the sections played both as a solo and not, the share of the solos' appearances whose bass walks
    ///     against the same sections' other appearances, which are what the solos would have played without the lean (Jazz).
    /// </summary>
    [Test]
    public async Task UnderASolo_TheBassWalks_FarOftenerThanInTheSameSectionsHeads()
    {
        var (solos, soloWalks, heads, headWalks) = Paired(TestCorpus.Streamed(Enumerable.Range(0, 2 * Count), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("jazz")))));
        var (under, apart) = (soloWalks / (double)Math.Max(1, solos), headWalks / (double)Math.Max(1, heads));
        Console.WriteLine($"Jazz: walking under {solos} solos {under:P0}, in {heads} heads of the same sections {apart:P0}");
        await Assert.That(solos).IsGreaterThan(10);
        // seen over 128 songs 97% against 61% and 92% against 70%, 36 and 22 points over, at offsets 0 and a million
        await Assert.That(under).IsGreaterThan(apart + 0.1);
    }

    /// <summary>The appearances of the sections played both under a solo and not, and of each how many walk.</summary>
    internal static (int Solos, int SoloWalks, int Heads, int HeadWalks) Paired(IEnumerable<CorpusSong> songs)
    {
        var (solos, soloWalks, heads, headWalks) = (0, 0, 0, 0);
        foreach (var song in songs)
        {
            var figures = FiguresOf(song);
            var underSolo = UnderSolo(song);
            var spans = song.Map.Sections;
            var both = spans.Select((x, i) => (x.SectionId, i)).GroupBy(x => x.SectionId)
                .Where(g => g.Any(x => underSolo.Contains(x.i)) && g.Any(x => !song.Solos.ContainsKey(x.i))).SelectMany(g => g.Select(x => x.i));
            foreach (var index in both)
            {
                var walks = figures[index].GetValueOrDefault(FigurePlayer.Bass) == "walk" ? 1 : 0;
                if (underSolo.Contains(index))
                    (solos, soloWalks) = (solos + 1, soloWalks + walks);
                else if (!song.Solos.ContainsKey(index))
                    (heads, headWalks) = (heads + 1, headWalks + walks);
            }
        }

        return (solos, soloWalks, heads, headWalks);
    }

    /// <summary>
    ///     For each genre whose bass walks, its songs as drawn: the share of the appearances under a solo whose bass walks
    ///     and of the others, and over the sections played both ways, the solos' share against their heads', the same
    ///     sections with the lean and as they would play without it.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var id in Walking)
        {
            var songs = TestCorpus.InParallel(Enumerable.Range(0, 96), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(id))));
            var (under, underWalks, others, otherWalks) = (0, 0, 0, 0);
            foreach (var song in songs)
            {
                var figures = FiguresOf(song);
                var underSolo = UnderSolo(song);
                for (var index = 0; index < figures.Length; index++)
                {
                    var walks = figures[index].GetValueOrDefault(FigurePlayer.Bass) == "walk" ? 1 : 0;
                    if (underSolo.Contains(index))
                        (under, underWalks) = (under + 1, underWalks + walks);
                    else if (!song.Solos.ContainsKey(index))
                        (others, otherWalks) = (others + 1, otherWalks + walks);
                }
            }

            // the appearances in four, where a walk is the bass's to choose rather than the chords' waltz shared with it
            var kinds = songs.SelectMany(song => FiguresOf(song).Select((f, i) => (Figure: f.GetValueOrDefault(FigurePlayer.Bass, "own"), i, song))
                .Where(x => x.song.Map.Sections[x.i].Meter.Groups.Sum() == 16).Select(x => (Under: UnderSolo(x.song).Contains(x.i), Solo: x.song.Solos.ContainsKey(x.i), x.Figure))).ToArray();
            string InFour(bool under) => $"{kinds.Count(x => x.Under == under && (under || !x.Solo) && x.Figure == "walk") / (double)Math.Max(1, kinds.Count(x => x.Under == under && (under || !x.Solo))):P0}";
            Console.WriteLine($"{id}: in four, walking under solos {InFour(true)}, in other appearances {InFour(false)}; under solos in four by figure: "
                              + string.Join(", ", kinds.Where(x => x.Under).GroupBy(x => x.Figure).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}")));
            var (solos, soloWalks, heads, headWalks) = Paired(songs);
            Console.WriteLine($"{id}: songs with a solo over the bass {songs.Count(x => UnderSolo(x).Count > 0)} of 96; walking under {under} solos {underWalks / (double)Math.Max(1, under):P0}, "
                              + $"in {others} other appearances {otherWalks / (double)Math.Max(1, others):P0}; sections played both ways: under {solos} solos {soloWalks / (double)Math.Max(1, solos):P0}, "
                              + $"in their {heads} heads {headWalks / (double)Math.Max(1, heads):P0}");
        }

        await Task.CompletedTask;
    }
}

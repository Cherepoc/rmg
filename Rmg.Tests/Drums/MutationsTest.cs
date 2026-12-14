using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Drums;

/// <summary>A groove that mutates (<see cref="Mutations" />): its edits kept, the groove straying as a section goes on.</summary>
public sealed class MutationsTest
{
    /// <summary>Every drum hit of a section's bar, by its track and its place in the bar, in 32nds, a short last bar cut at the section's end.</summary>
    private static HashSet<(int, int)> Bar(Song song, SectionSpan span, int bar)
    {
        var (start, end) = span.Bar(bar);
        return
        [
            ..song.Notes!.Where(x => song.TrackDefinitions[x.Key].Role == TrackRole.Drum).SelectMany(x => x.Value
                .Where(n => n.Position >= start - 1e-9 && n.Position < end - 1e-9)
                .Select(n => (x.Key, (int)Math.Round((n.Position - start) / 0.125))))
        ];
    }

    /// <summary>
    ///     A rule: the songs' own groove, in no genre, never mutates, even at the groove's wild end, mutation being a genre's
    ///     choice alone (<see cref="Mutations.SongChance" />): the song never drawn to mutate, and no section edited.
    /// </summary>
    [Test]
    public async Task TheSongsOwnGroove_NeverMutates_EvenAtTheWildEnd()
    {
        var (songs, sections) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Groove, 1))))).Where(x => x.PlaysDrums))
        {
            songs++;
            await Assert.That((bool)song.Trace.Single(x => x.Point == TracePoints.MutatingSong).Value!).IsFalse().Because($"seed {song.Seed}");
            foreach (var (index, made) in song.Trace.Where(x => x.Point == TracePoints.Mutations).Select(x => ((int, int))x.Value!))
            {
                await Assert.That(made).IsEqualTo(0).Because($"seed {song.Seed}, section {index}");
                sections++;
            }
        }

        await Assert.That(songs).IsGreaterThan(10);
        await Assert.That(sections).IsGreaterThan(10);
    }

    /// <summary>The plainest IDM song's groove, its facet supplied at 0, never mutating, its song's chance none there (<see cref="Mutations.SongChance" />).</summary>
    [Test]
    public async Task ThePlainestSong_NeverMutates()
    {
        var sections = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16),
                     seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("idm"), Facets: TestCorpus.FacetsOf((Facet.Groove, 0))))))
        foreach (var (index, made) in song.Trace.Where(x => x.Point == TracePoints.Mutations).Select(x => ((int, int))x.Value!))
        {
            await Assert.That(made).IsEqualTo(0).Because($"seed {song.Seed}, section {index}");
            sections++;
        }

        await Assert.That(sections).IsGreaterThan(10);
    }

    /// <summary>
    ///     IDM's songs mutating against the same songs without: a polymeter's drums left as they are, and where the anchors
    ///     are kept, every bar's downbeat kick the song without struck.
    /// </summary>
    [Test]
    public async Task AMutatingGroove_LeavesAPolymeter_AndKeepsItsAnchorsBelowTheWildEnd()
    {
        var (mutated, kept, polymeters) = (0, 0, 0);
        var kicks = DrumGroups.Kick.Tracks.ToHashSet();
        foreach (var seed in Enumerable.Range(0, 64))
        {
            var genre = GenrePresets.Genre("idm");
            var with = TestCorpus.Get(seed, new SongOverrides(Genre: genre));
            var without = SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), TestCorpus.Overrides(TestCorpus.SongSeed(seed), new SongOverrides(Genre: genre)), System.Collections.Immutable.ImmutableHashSet.Create("Mutations"), (_, _) => { }, CancellationToken.None);
            var edits = with.Trace.Where(x => x.Point == TracePoints.Mutations).Select(x => (((int Index, int Made))x.Value!)).ToDictionary(x => x.Index, x => x.Made);
            var figured = with.Trace.Where(x => x.Point == TracePoints.Figures && ((System.Collections.ICollection)x.Value!).Count > 0).Select(x => x.Section).ToHashSet();
            var polymetric = ((System.Collections.IDictionary)with.Trace.Single(x => x.Point == TracePoints.Polymeter).Value!).Keys.Cast<int>().ToHashSet();
            foreach (var (span, index) in with.Map.Sections.Select((x, i) => (x, i)))
            {
                // the drums' notes in the section's bars after its first, as the stage edits them, with and without it
                (int, double)[] Drums(Song song, Func<int, bool> which) => [..song.Notes!.Where(x => song.TrackDefinitions[x.Key].Role == TrackRole.Drum && which(x.Key))
                    .SelectMany(x => x.Value.Where(n => n.Position >= span.Start + span.Meter.BarDuration - 1e-9 && n.Position < span.End - 1e-9).Select(n => (x.Key, Math.Round(n.Position, 6))))
                    .Order()];
                // a polymeter's drums as they were, whatever the section's edits
                if (polymetric.Contains(span.SectionId))
                {
                    polymeters++;
                    await Assert.That(Drums(with.Song, _ => true)).IsEquivalentTo(Drums(without, _ => true), CollectionOrdering.Matching).Because($"seed {seed} at {span.Start}");
                }

                if (edits.GetValueOrDefault(index) == 0)
                    continue;
                mutated++;
                // a downbeat kick of the song without kept, where the section keeps its anchors every time, its groove at the
                // middle or plainer (Mutations.KeepsAnchors)
                var groove = ((Unconventionality)with.Trace.First(x => x.Point == TracePoints.SectionUnconventionality && x.Section == span.SectionId).Value!).Facets[Facet.Groove];
                if (!figured.Contains(span.SectionId) && groove <= 0.5)
                {
                    var bars = Enumerable.Range(1, span.BarCount - 1).Select(bar => Math.Round(span.Start + bar * span.Meter.BarDuration, 6)).ToHashSet();
                    var downbeats = Drums(without, kicks.Contains).Where(x => bars.Contains(x.Item2)).Select(x => x.Item2).ToHashSet();
                    var still = Drums(with.Song, kicks.Contains).Select(x => x.Item2).ToHashSet();
                    kept += downbeats.Count;
                    await Assert.That(downbeats.All(still.Contains)).IsTrue().Because($"seed {seed} at {span.Start}");
                }
            }
        }

        Console.WriteLine($"{mutated} sections mutated, {polymeters} polymetric");
        await Assert.That(mutated).IsGreaterThan(10);
        await Assert.That(kept).IsGreaterThan(0);
        await Assert.That(polymeters).IsGreaterThan(0);
    }

    /// <summary>
    ///     How much a mutating groove is heard, in the same songs with the stage and without: the songs and sections that
    ///     mutate, their edits, and a bar's hits unlike its section's first bar's, struck in one and not the other, by the bar's place, a phrase's last bar,
    ///     which its fill plays, left out; over every section, and over the sections that mutate alone, as the song and the section drew.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        int[] places = [1, 2, 5, 9, 13];
        foreach (var name in new[] { "idm", "dnb", "techno", "trap", "rock" })
        {
            var genre = GenrePresets.Genre(name);
            var pairs = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => (With: TestCorpus.Get(seed, new SongOverrides(Genre: genre)),
                Without: SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), TestCorpus.Overrides(TestCorpus.SongSeed(seed), new SongOverrides(Genre: genre)), System.Collections.Immutable.ImmutableHashSet.Create("Mutations"),
                    (_, _) => { }, CancellationToken.None)));
            var (songs, sections, edited, edits) = (0, 0, 0, 0);
            var unlike = places.ToDictionary(x => x, _ => (With: new List<double>(), Without: new List<double>(), Edited: new List<double>(), EditedWithout: new List<double>()));
            foreach (var (with, without) in pairs)
            {
                var made = with.Trace.Where(t => t.Point == TracePoints.Mutations).Select(t => ((int Index, int Made))t.Value!).ToDictionary(x => x.Index, x => x.Made);
                // the song's decision and its sections', as drawn, a section mutating whether or not it finds edits to make
                songs += with.Trace.Any(t => t.Point == TracePoints.MutatingSong && (bool)t.Value!) ? 1 : 0;
                var mutating = with.Trace.Where(t => t.Point == TracePoints.MutatingSection && (bool)t.Value!).Select(t => t.Section).ToHashSet();
                foreach (var (span, index) in with.Map.Sections.Select((x, i) => (x, i)))
                {
                    sections++;
                    var editing = mutating.Contains(span.SectionId);
                    edited += editing ? 1 : 0;
                    edits += made.GetValueOrDefault(index);
                    foreach (var bar in places.Where(x => x < span.BarCount && (x + 1) % span.Meter.PhraseBars != 0))
                    foreach (var (song, list, editedList) in new[] { (with.Song, unlike[bar].With, unlike[bar].Edited), (without, unlike[bar].Without, unlike[bar].EditedWithout) })
                    {
                        var (first, hits) = (Bar(song, span, 0), Bar(song, span, bar));
                        var both = hits.Union(first).Count();
                        if (both == 0)
                            continue;
                        // the hits either bar strikes and the other not, as a share of both's, a drop as heard as a hit added
                        var share = (hits.Count(x => !first.Contains(x)) + first.Count(x => !hits.Contains(x))) / (double)both;
                        list.Add(share);
                        if (editing)
                            editedList.Add(share);
                    }
                }
            }

            static string Of(List<double> x) => x.Count == 0 ? "-" : $"{x.Average():P0}";
            Console.WriteLine($"{name}: songs mutating {songs / 64.0:P0}, appearances of mutating sections {edited / (double)sections:P0}, {edits / (double)Math.Max(1, edited):F1} edits each; " +
                              $"hits unlike the first bar's, with / without, by bar {string.Join(", ", places.Select(x => $"{x + 1}: {Of(unlike[x].With)} / {Of(unlike[x].Without)}"))}; " +
                              $"in the mutating sections {string.Join(", ", places.Select(x => $"{x + 1}: {Of(unlike[x].Edited)} / {Of(unlike[x].EditedWithout)}"))}");
        }

        await Task.CompletedTask;
    }
}

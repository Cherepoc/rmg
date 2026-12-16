using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;

namespace Rmg.Tests.Descriptions;

public sealed class SongViewTest
{
    /// <summary>
    ///     A song's view lays its appearances end to end from its intro to its ending, each over its own bars, every bar's
    ///     start in order, and names the parts with notes in each, the song's own section by its key.
    /// </summary>
    [Test]
    public async Task ASongsView_LaysItsAppearancesEndToEnd_OverTheirBars_WithThePartsThatPlay()
    {
        foreach (var song in TestCorpus.Stream(64))
        {
            var view = SongViews.Make(song.Song, song.Rendered, song.Trace, song.VariantTrace);
            var appearances = view.Appearances;

            await Assert.That(appearances.Length).IsEqualTo(song.Map.Sections.Length);
            await Assert.That(appearances[0].Start).IsEqualTo(view.Intro.End).Within(1e-6);
            await Assert.That(appearances[^1].End).IsEqualTo(view.Ending.Start).Within(1e-6);
            for (var i = 0; i < appearances.Length; i++)
            {
                var appearance = appearances[i];
                await Assert.That(appearance.Section).IsEqualTo(view.Form.KeyOf(appearance.Id).Value);
                await Assert.That(view.Bars[appearance.FirstBar]).IsEqualTo(appearance.Start).Within(1e-6);
                if (i + 1 < appearances.Length)
                {
                    await Assert.That(appearances[i + 1].Start).IsEqualTo(appearance.End).Within(1e-6);
                    await Assert.That(appearances[i + 1].FirstBar).IsEqualTo(appearance.FirstBar + appearance.BarCount);
                }
                var span = song.Map.Sections[i];
                var playing = song.Song.Notes!.Where(x => x.Value.Any(n => span.IsWithin(n.Position))).Select(x => song.Song.TrackDefinitions[x.Key].Role).Distinct();
                await Assert.That(appearance.Plays).IsEquivalentTo(playing);
            }
            await Assert.That(view.Bars).IsInOrder();
        }
    }

    /// <summary>
    ///     A song's view gives every part that plays in an appearance, the drums among them, its bar patterns, a letter each
    ///     bar, the first bar's the first pattern, and every appearance of a section the same over the bars they share; and
    ///     none to a part that does not play there or rests there.
    /// </summary>
    [Test]
    public async Task ASongsView_GivesEveryPartItsLetters_ABarEach_EveryAppearanceOfASectionAlike()
    {
        var (lettered, played) = (0, 0);
        foreach (var song in TestCorpus.Stream(64))
        {
            var view = SongViews.Make(song.Song, song.Rendered, song.Trace, song.VariantTrace);
            foreach (var (appearance, index) in view.Appearances.Select((x, i) => (x, i)))
            {
                foreach (var part in appearance.Plays)
                {
                    played++;
                    if (!appearance.Letters.TryGetValue(part, out var letters))
                        continue;
                    lettered++;
                    await Assert.That(letters.Length).IsEqualTo(appearance.BarCount);
                    await Assert.That(letters[0]).IsEqualTo(0);
                    // an appearance with edits of its own plays its own variant's (ASongsView_ShowsAnAppearanceWithEditsOfItsOwn_AsItsVariantPlays)
                    if (song.Variants.Contains(index))
                        continue;
                    var other = view.Appearances.Where((x, i) => x.Id == appearance.Id && x.Letters.ContainsKey(part) && !song.Variants.Contains(i)).First().Letters[part];
                    await Assert.That(letters.Take(other.Length).SequenceEqual(other.Take(letters.Length))).IsTrue().Because($"seed {song.Seed}, {part} in {appearance.Id}");
                }
                if (appearance.Plays.Contains(TrackRole.Drum) && !song.Resting(song.Map.Sections[index]).Contains(TrackRole.Drum))
                    await Assert.That(appearance.Letters.ContainsKey(TrackRole.Drum)).IsTrue().Because($"seed {song.Seed}, {appearance.Id}");
                // and none to a part with no note there, nor to one the appearance rests, whose notes there are another's, a fill
                // into the next section, which have no pattern there to take
                await Assert.That(appearance.Letters.Keys.Except(appearance.Plays)).IsEmpty().Because($"seed {song.Seed}, {appearance.Id}");
                await Assert.That(appearance.Letters.Keys.Intersect(song.Resting(song.Map.Sections[index]))).IsEmpty().Because($"seed {song.Seed}, {appearance.Id}");
            }
        }
        Console.WriteLine($"{lettered} of {played} parts' appearances lettered");
        // every part but those with no patterns of their own, a soloist's and a riser's
        await Assert.That(lettered).IsGreaterThan(played * 3 / 4);
    }

    /// <summary>
    ///     A song's view shows an appearance with edits of its own as its own variant of its section plays: its bar patterns
    ///     and its figures its variant's, as the trace records them apart (<see cref="StateTrace.VariantEntries" />), and the
    ///     section's other appearances as the section plays; a section's take on its last appearance, measured where the
    ///     variant shows otherwise than the section.
    /// </summary>
    [Test]
    public async Task ASongsView_ShowsAnAppearanceWithEditsOfItsOwn_AsItsVariantPlays()
    {
        var (otherwise, songs) = (0, 0);
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
            var identities = (ImmutableArray<(int Ordinal, int Copy)>)song.Trace.Single(x => x.Point == TracePoints.AppearanceIdentities).Value!;
            var spans = song.Map.Sections;
            if (spans.GroupBy(x => x.SectionId).Where(x => x.Count() > 1).OrderByDescending(x => x.Count()).ThenBy(x => x.Key).FirstOrDefault() is not { } repeated)
                continue;
            var at = Enumerable.Range(0, spans.Length).Last(i => spans[i].SectionId == repeated.Key);
            var take = new Take(form.KeyOf(repeated.Key), null, 1, null) { Appearance = new Appearance(identities[at].Ordinal, identities[at].Copy) };
            var taken = TestCorpus.Get(song.Seed, song.Overrides with
            {
                Takes = [..(song.Overrides.Takes ?? []).Where(x => (x.Section, x.Appearance) != (take.Section, take.Appearance)), take]
            });
            await Assert.That(taken.Variants.Contains(at)).IsTrue().Because($"seed {song.Seed}");
            var view = SongViews.Make(taken.Song, taken.Rendered, taken.Trace, taken.VariantTrace);
            songs++;
            foreach (var (appearance, index) in view.Appearances.Select((x, i) => (x, i)))
            {
                // its figures, by their choices' names, and every part's bar patterns, as it plays them
                foreach (var (player, figure) in taken.FiguresAt(index))
                    await Assert.That(appearance.Chosen.GetValueOrDefault(GenreChoices.Figures[player].Name)).IsEqualTo(figure).Because($"seed {song.Seed}, appearance {index}");
                foreach (var (part, letters) in appearance.Letters)
                {
                    var track = part == TrackRole.Drum ? FillGenerator.DrumsTrace : taken.Song.Track(part == TrackRole.RiffTwin ? TrackRole.Riff : part);
                    var pattern = (ImmutableArray<int>)taken.EntryAt(TracePoints.BarLetters, index, track)!.Value!;
                    await Assert.That(letters.SequenceEqual(Enumerable.Range(0, letters.Length).Select(bar => pattern[bar % pattern.Length]))).IsTrue()
                        .Because($"seed {song.Seed}, {part} in appearance {index}");
                }
            }
            // the variant against the section as its first appearance plays it
            var (own, first) = (view.Appearances[at], view.Appearances[Enumerable.Range(0, at).First(i => spans[i].SectionId == repeated.Key && !taken.Variants.Contains(i))]);
            var isOtherwise = !own.Chosen.OrderBy(x => x.Key).SequenceEqual(first.Chosen.OrderBy(x => x.Key))
                              || own.Letters.Any(x => !first.Letters.TryGetValue(x.Key, out var letters) || !letters.Take(x.Value.Length).SequenceEqual(x.Value.Take(letters.Length)));
            otherwise += isOtherwise ? 1 : 0;
        }
        Console.WriteLine($"{otherwise} of {songs} songs' views show a section's last appearance with a take of its own otherwise than its first");
        // seen 62 of 64, 61 of 64 in the edited corpus
        await Assert.That(otherwise).IsGreaterThan(songs / 2);
    }
}

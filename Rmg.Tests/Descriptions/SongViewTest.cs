using Rmg.Core.Composition;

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
            var view = SongViews.Make(song.Song, song.Rendered, song.Trace);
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
    ///     bar, the first bar's the first pattern, and every appearance of a section the same over the bars they share.
    /// </summary>
    [Test]
    public async Task ASongsView_GivesEveryPartItsLetters_ABarEach_EveryAppearanceOfASectionAlike()
    {
        var (lettered, played) = (0, 0);
        foreach (var song in TestCorpus.Stream(64))
        {
            var view = SongViews.Make(song.Song, song.Rendered, song.Trace);
            foreach (var appearance in view.Appearances)
            {
                foreach (var part in appearance.Plays)
                {
                    played++;
                    if (!appearance.Letters.TryGetValue(part, out var letters))
                        continue;
                    lettered++;
                    await Assert.That(letters.Length).IsEqualTo(appearance.BarCount);
                    await Assert.That(letters[0]).IsEqualTo(0);
                    var other = view.Appearances.First(x => x.Id == appearance.Id && x.Letters.ContainsKey(part)).Letters[part];
                    await Assert.That(letters.Take(other.Length).SequenceEqual(other.Take(letters.Length))).IsTrue().Because($"seed {song.Seed}, {part} in {appearance.Id}");
                }
                if (appearance.Plays.Contains(TrackRole.Drum))
                    await Assert.That(appearance.Letters.ContainsKey(TrackRole.Drum)).IsTrue();
            }
        }
        Console.WriteLine($"{lettered} of {played} parts' appearances lettered");
        // every part but those with no patterns of their own, a soloist's and a riser's
        await Assert.That(lettered).IsGreaterThan(played * 3 / 4);
    }
}

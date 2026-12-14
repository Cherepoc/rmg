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
}

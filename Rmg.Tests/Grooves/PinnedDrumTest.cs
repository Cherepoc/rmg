using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Grooves;

/// <summary>A pinned drum: every bar of every section playing the rhythm its song gives it, a four on the floor's kick.</summary>
public sealed class PinnedDrumTest
{
    [Test]
    public async Task APinnedDrum_PlaysItsSongsRhythmSettings_InEveryBar()
    {
        var pinnedBars = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("electronic")))))
        foreach (var (track, definition) in song.Song.TrackDefinitions.Where(x => x.Value.StateMap.GetStateValue(CompositionStateKinds.Pinned) > 0))
        {
            var given = definition.StateMap.Subset(DrumRoles.PinnedKinds);
            foreach (var bar in song.Trace.Where(x => x.Point == TracePoints.BarPattern && x.Track == track))
            {
                pinnedBars++;
                foreach (var kind in DrumRoles.PinnedKinds)
                    await Assert.That(bar.StateMap.Subset([kind]).Equals(given.Subset([kind]))).IsTrue().Because($"{kind}");
            }
        }

        await Assert.That(pinnedBars).IsGreaterThan(100);
    }

    /// <summary>
    ///     A rule: a pinned part's feel is its song's or its section's, no bar's change of its own, as it plays its figure every
    ///     bar alike, but a drum's on a lead's feel, which plays its lead's: Rock's pinned ground and backbeat at the wildest
    ///     feel, whose bars change their feel the most.
    /// </summary>
    [Test]
    public async Task APinnedPart_TakesNoBarsChangeOfFeel()
    {
        var (pinnedBars, changed) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("rock"), Facets: TestCorpus.FacetsOf((Facet.Feel, 1))))))
        {
            var pinned = song.Song.TrackDefinitions.Where(x => x.Value.StateMap.GetStateValue(CompositionStateKinds.Pinned) > 0).Select(x => x.Key).ToHashSet();
            // but a drum on its lead's feel, bound to it or colouring its role, which plays its lead's tuplet
            var onALead = song.Trace.Where(x => x.Point == TracePoints.FeelLeads).SelectMany(x => ((System.Collections.Immutable.ImmutableDictionary<int, int>)x.Value!).Keys.Select(track => (x.Section, track))).ToHashSet();
            foreach (var bar in song.Trace.Where(x => x.Point == TracePoints.BarPattern && !onALead.Contains((x.Section, x.Track))))
            {
                var own = bar.StateMap.GetStateValue(CompositionStateKinds.Rhythm.Feel).Depth == StateDepths.BarPattern;
                if (!pinned.Contains(bar.Track))
                {
                    changed += own ? 1 : 0;
                    continue;
                }
                pinnedBars++;
                await Assert.That(own).IsFalse().Because($"seed {song.Seed}, track {bar.Track}, section {bar.Section}");
            }
        }

        Console.WriteLine($"{pinnedBars} pinned bars; {changed} other bars in a feel of their own");
        await Assert.That(pinnedBars).IsGreaterThan(100);
        await Assert.That(changed).IsGreaterThan(0);
    }
}

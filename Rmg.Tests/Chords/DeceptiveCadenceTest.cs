using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Chords;

/// <summary>
///     The deceptive cadence (<see cref="Core.Composition.Progressions.DeceptiveRun" />): a section's pass that starts on
///     the sixth rather than home after a pass ending on V, and its last pass that one played again from home to close; the
///     rule that every V–vi it plays is followed by its V–I, and how often the genres that name it play it.
/// </summary>
public sealed class DeceptiveCadenceTest
{
    private const int SongCount = 64;

    /// <summary>
    ///     The songs a genre's share is measured on, twice the rule's, as a genre's sections deceive by their songs, a few of
    ///     whose progression facets decide 64 songs' share: Cinematic piano's 10% at offset 0 and 9% at a million, but 2% at
    ///     20805000000.
    /// </summary>
    private const int GenreSongCount = 128;

    /// <summary>The genres that name it.</summary>
    private static readonly string[] Named = ["chamber", "orchestral", "filmPiano", "symphonic", "ballad", "pop", "soul"];

    /// <summary>
    ///     Every deceptive cadence as the song plays it, in every appearance of its section played in full: the chord before
    ///     the sixth on V of the home the pass after it starts on, the sixth a third below that home, a major or minor triad
    ///     of the section's scale, every note the chords strike over it in the scale but a push of the next chord and an inner
    ///     line's step, and the pass after it, the section's last, ending on V and starting home, a V–I; and some played.
    /// </summary>
    [Test]
    public async Task EveryDeceptiveCadence_IsFollowedByItsCadenceHome()
    {
        var (played, same, compared) = (0, 0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed => TestCorpus.Get(seed, new SongOverrides(Genre: TestCorpus.Always(GenreChoices.DeceptiveCadence, "sections")))))
        {
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            var keyChanges = ((ImmutableArray<KeyChange>)song.Trace.Single(x => x.Point == TracePoints.KeyChange).Value!).Select(x => x.Position).ToArray();
            var chordsTrack = song.Song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Chords).Select(x => x.Key).ToArray();
            // each appearance's as it plays it, its own variant's or its section's
            foreach (var (span, index) in song.Map.Sections.Select((x, i) => (x, i)))
            {
                if (song.EntryAt(TracePoints.DeceptiveCadence, index)?.Value is not DeceptiveCadence deceptive)
                    continue;
                var pattern = span.Meter.PatternDuration;
                var (sixth, closing) = (span.Start + deceptive.Pass * pattern, span.Start + (deceptive.Pass + 1) * pattern);
                await Assert.That(span.Duration).IsGreaterThanOrEqualTo((deceptive.Pass + 2) * pattern - span.Meter.BarDuration).Because($"seed {song.Seed}, section {span.SectionId}");
                // and in one key, neither pass's start changing it (KeyChange)
                await Assert.That(keyChanges.Where(k => Math.Abs(k - sixth) < 1e-6 || Math.Abs(k - closing) < 1e-6)).IsEmpty().Because($"seed {song.Seed}, section {span.SectionId}");
                // the melody of the pass after it the pass played again, its rhythm as it was but where a later stage moves it
                if (song.Song.Notes!.TryGetValue(song.Track(TrackRole.Melody), out var melodyNotes))
                {
                    var first = melodyNotes.Where(x => x.IsWithin(sixth, sixth + pattern * 0.75)).Select(x => Math.Round(x.Position - sixth, 3)).ToArray();
                    var second = melodyNotes.Where(x => x.IsWithin(closing, closing + pattern * 0.75)).Select(x => Math.Round(x.Position - closing, 3)).ToArray();
                    same += first.SequenceEqual(second) ? 1 : 0;
                    compared++;
                }
                played++;
                var because = $"seed {song.Seed}, section {span.SectionId} at {sixth}";
                var (_, home, _) = Realizer.GetChord(common.GetEffectiveStateMapAt(closing));
                int Degree(double at) => (Realizer.GetChord(common.GetEffectiveStateMapAt(at)).RootIndex - home).Mod(7);
                await Assert.That((Degree(sixth - 1e-6), Degree(sixth), Degree(closing - 1e-6))).IsEqualTo((4, 5, 4)).Because(because);
                // the sixth on the section's home, which its parts' state adds to the progression's roots
                var state = common.GetEffectiveStateMapAt(sixth);
                var offsets = state.GetStateValue(StateKinds.ScaleOffsets);
                var root = (int)song.EntryAt(TracePoints.SectionHome, index)!.Value! + state.GetStateValue(StateKinds.ChordRoot);
                int Above(int steps) => (offsets[(root + steps).Mod(7)] - offsets[root.Mod(7)]).Mod(12);
                await Assert.That((Above(2), Above(4))).IsIn((4, 7), (3, 7)).Because($"{because}: {string.Join(" ", offsets)} from step {root}");
                var scale = state.GetStateValue(StateKinds.ScaleOffsets).Select(x => (x + state.GetStateValue(StateKinds.KeyOffset)).Mod(12)).ToHashSet();
                await Assert.That(state.GetStateValue(StateKinds.ScaleAlterations) is { IsSet: true } own && own.Value != StepAlterations.None).IsFalse().Because(because);
                // up to an 8th before its end, where a push strikes the next chord early (Pushes.Early), and but an inner line's
                // step, a chromatic voice through the chord
                foreach (var note in chordsTrack.SelectMany(x => song.Song.Notes![x])
                             .Where(x => x.IsWithin(sixth, sixth + deceptive.End - Pushes.Early) && x.Value.State.GetStateValue(CompositionStateKinds.InnerLine) == 0))
                    await Assert.That(note.Value.Pitches.All(x => scale.Contains(x.Mod(12)))).IsTrue().Because($"{because}, the chords' {string.Join(" ", note.Value.Pitches)} at {note.Position}");
            }
        }

        Console.WriteLine($"{played} deceptive cadences played; the melody alike in {same} of {compared}");
        await Assert.That(played).IsGreaterThan(SongCount / 4);
        // a calibration against the replay breaking, as a later stage moves some of its notes (seen 143 of
        // 147 and 176 of 182 at offsets 0 and a million)
        await Assert.That(same).IsGreaterThan(compared / 2);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var genre in Named)
        {
            Measure(genre, GenrePresets.Genre(genre));
            Measure($"{genre} without it", Without(genre));
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     A genre's sections that deceive, of all of them, and the V–vi heard where a pass of a section ends on V and the
    ///     next starts, of those, by the chords' roots as the song plays them; and the bars the songs add.
    /// </summary>
    private static (double Deceived, double Heard) Measure(string label, Genre genre)
    {
        var (sections, deceived, ends, sixths, bars) = (0, 0, 0, 0, 0.0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, GenreSongCount), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.DeceptiveCadence))
            {
                sections++;
                deceived += entry.Value is null ? 0 : 1;
            }

            foreach (var span in song.PlayedSpans)
            {
                if (song.Trace.FirstOrDefault(x => x.Point == TracePoints.DeceptiveCadence && x.Section == span.SectionId && x.Value is not null) is not null)
                    bars += span.Meter.PatternBarCount / (double)GenreSongCount;
                foreach (var pass in span.Patterns.Skip(1))
                {
                    var (_, at, _) = pass;
                    var (_, before, _) = Realizer.GetChord(common.GetEffectiveStateMapAt(at - 1e-6));
                    var (_, after, _) = Realizer.GetChord(common.GetEffectiveStateMapAt(at));
                    // home as the pass's first chord, every pass's but a deceiving one's, before which the V lies a fifth above
                    var (_, first, _) = Realizer.GetChord(common.GetEffectiveStateMapAt(span.Start));
                    if ((before - first).Mod(7) != 4)
                        continue;
                    ends++;
                    sixths += (after - first).Mod(7) == 5 ? 1 : 0;
                }
            }
        }

        var (share, heard) = (deceived / (double)Math.Max(1, sections), sixths / (double)Math.Max(1, ends));
        Console.WriteLine($"{label}: {sections} sections, {share:P0} deceiving; V–vi at {heard:P0} of {ends} passes ending on V into another; {bars:F1} bars a song more");
        return (share, heard);
    }

    /// <summary>The genre without the deceptive cadence, the songs' own never: the same songs with it out.</summary>
    private static Genre Without(string id)
    {
        var on = GenrePresets.Genre(id);
        return on with { Choices = on.Choices.Remove(GenreChoices.DeceptiveCadence.Name) };
    }

    /// <summary>
    ///     A calibration: the concert genres' sections deceive now and then, and their V–vi is heard more often than in the
    ///     same songs without it (the targets in <see cref="Report" />).
    /// </summary>
    [Test]
    [Arguments("chamber")]
    [Arguments("filmPiano")]
    public async Task TheDeceptiveCadence_PlaysInItsGenres(string genre)
    {
        var (deceived, heard) = Measure(genre, GenrePresets.Genre(genre));
        var (_, without) = Measure($"{genre} without it", Without(genre));
        // seen 11% of Chamber's sections and 8% of Cinematic piano's, 64 songs each (22 November 2026); of 128, 12% and 8% at
        // offset 0, 8% and 6% at 20805000000, whose first 64 songs' Cinematic piano deceived in 2% (18 December 2026)
        await Assert.That(deceived).IsGreaterThan(0.03).Because(genre);
        // seen V–vi at 6% and 5% of their passes ending on V into another, against none without it
        await Assert.That(heard).IsGreaterThan(without).Because(genre);
    }
}

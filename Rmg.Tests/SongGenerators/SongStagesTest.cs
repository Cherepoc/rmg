using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.SongGenerators;

/// <summary>The song's stages after it is put together (<see cref="SongStages" />): their order, each recorded, and one left out.</summary>
public sealed class SongStagesTest
{
    /// <summary>The song of a seed with the stages given left out, and what its trace recorded of the stages.</summary>
    private static (Song Song, (string Name, ImmutableSortedDictionary<int, int> Counts)[] Stages) Generate(int seed, params string[] skipped)
    {
        using var trace = StateTrace.Start(explains: false);
        var song = SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), SongOverrides.None, skipped.ToImmutableHashSet(), (_, _) => { }, CancellationToken.None);
        return (song, [..trace.Entries.Where(x => x.Point == TracePoints.SongStage).Select(x => ((string, ImmutableSortedDictionary<int, int>))x.Value!)]);
    }

    [Test]
    public async Task EveryStage_PlaysInItsOrder_EachRecorded()
    {
        var (_, stages) = Generate(1);

        await Assert.That(stages.Select(x => x.Name)).IsEquivalentTo(SongStages.All.Select(x => x.Name), CollectionOrdering.Matching);
    }

    [Test]
    public async Task AStageLeftOut_LeavesWhatTheOthersMakeAsItWas()
    {
        // the cues before a bigger section are the drums' alone: every other part's notes are as they were without them, and
        // the drums' changed by them in some song
        var cued = 0;
        foreach (var seed in Enumerable.Range(0, 8))
        {
            var (with, _) = Generate(seed);
            var (without, stages) = Generate(seed, "Lift cues");
            await Assert.That(stages.Select(x => x.Name)).DoesNotContain("Lift cues");
            cued += with.Notes!.Where(x => with.TrackDefinitions[x.Key].Role == TrackRole.Drum)
                .Any(x => !x.Value.Select(n => (n.Position, string.Join(",", n.Value.Pitches))).SequenceEqual(without.Notes![x.Key].Select(n => (n.Position, string.Join(",", n.Value.Pitches))))) ? 1 : 0;
            foreach (var (track, notes) in with.Notes!.Where(x => with.TrackDefinitions[x.Key].Role != TrackRole.Drum))
                await Assert.That(without.Notes![track].Select(x => (x.Position, x.Value.Duration, string.Join(",", x.Value.Pitches))))
                    .IsEquivalentTo(notes.Select(x => (x.Position, x.Value.Duration, string.Join(",", x.Value.Pitches))), CollectionOrdering.Matching).Because($"seed {seed}, track {track}");
        }

        await Assert.That(cued).IsGreaterThan(0);
    }

    /// <summary>
    ///     What is wrong with the song of a seed, the stages given left out, after each stage: an event outside the song or
    ///     out of order, a note no MIDI plays; and a stage left out recorded all the same.
    /// </summary>
    private static List<string> Problems(int seed, params string[] skipped)
    {
        var found = new List<string>();
        using var trace = StateTrace.Start(explains: false);
        SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), SongOverrides.None, skipped.ToImmutableHashSet(), (stage, draft) =>
        {
            var duration = draft.Timeline.Duration;
            foreach (var (track, events) in draft.Timeline.TrackTimelineMap)
            {
                var positions = events.EventTimeline.Select(x => x.Position).ToArray();
                if (positions.Any(x => x < -1e-9 || x > duration + 1e-9))
                    found.Add($"seed {seed}, after {stage}: track {track} has an event outside the song");
                if (positions.Zip(positions.Skip(1)).Any(x => x.Second < x.First - 1e-9))
                    found.Add($"seed {seed}, after {stage}: track {track} has its events out of order");
            }
            foreach (var (track, notes) in draft.Notes ?? ImmutableSortedDictionary<int, EventTimeline<RealizedNote>>.Empty)
                if (notes.Any(x => x.Value.Duration <= 0 || x.Value.Pitches.Any(p => p is < 0 or > 127)))
                    found.Add($"seed {seed}, after {stage}: track {track} has a note no MIDI plays");
        }, CancellationToken.None);
        found.AddRange(trace.Entries.Where(x => x.Point == TracePoints.SongStage).Select(x => (((string Name, ImmutableSortedDictionary<int, int>))x.Value!).Name)
            .Where(skipped.Contains).Select(x => $"seed {seed}: {x} left out but recorded"));
        return found;
    }

    [Test]
    public async Task EveryStage_LeavesTheSongWhole_ItsEventsWithinIt_InOrder_ItsNotesPlayable()
    {
        var problems = TestCorpus.InParallel(Enumerable.Range(0, 32), seed => Problems(seed)).SelectMany(x => x).ToArray();

        await Assert.That(problems).IsEmpty();
    }

    /// <summary>
    ///     A rule: every stage a song may leave out, as a listening question's song without its device does, left out alone
    ///     leaves a song made whole and playable, as the stages after it read what it would have written, and the stage
    ///     unrecorded; over a few songs each.
    /// </summary>
    [Test]
    public async Task EverySkippableStage_LeftOut_LeavesTheSongWhole()
    {
        var cases = SongGenerator.SkippableStages.SelectMany(stage => Enumerable.Range(0, 4).Select(seed => (Stage: stage, Seed: seed))).ToArray();
        var problems = TestCorpus.InParallel(Enumerable.Range(0, cases.Length), i =>
        {
            try
            {
                return Problems(cases[i].Seed, cases[i].Stage);
            }
            catch (Exception exception)
            {
                return [$"seed {cases[i].Seed}, {cases[i].Stage} left out: {exception.GetType().Name} {exception.Message}"];
            }
        }).SelectMany(x => x).ToArray();

        Console.WriteLine($"{SongGenerator.SkippableStages.Length} stages left out in turn, over 4 songs each");
        await Assert.That(problems).IsEmpty().Because(string.Join("; ", problems.Take(5)));
    }

    [Test]
    public async Task AStageAnotherReads_MayNotBeLeftOut()
    {
        await Assert.That(() => Generate(1, "Fills")).Throws<ArgumentException>();
        await Assert.That(() => Generate(1, "No such stage")).Throws<ArgumentException>();
    }

    /// <summary>How many events or notes each stage adds or takes away, over the corpus, as its tracks have them after it.</summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        var changes = TestCorpus.Measure(64, song =>
        {
            var stages = song.Trace.Where(x => x.Point == TracePoints.SongStage).Select(x => ((string Name, ImmutableSortedDictionary<int, int> Counts))x.Value!).ToArray();
            // a stage's change against the one before it, the first's against nothing, the notes realized against the events
            return stages.Select((x, i) => (x.Name, Added: x.Counts.Sum(c => Math.Max(0, c.Value - (i > 0 ? stages[i - 1].Counts.GetValueOrDefault(c.Key) : 0))),
                Removed: i > 0 ? stages[i - 1].Counts.Sum(c => Math.Max(0, c.Value - x.Counts.GetValueOrDefault(c.Key))) : 0)).ToArray();
        });
        foreach (var stage in SongStages.All)
        {
            var of = changes.SelectMany(x => x).Where(x => x.Name == stage.Name).ToArray();
            Console.WriteLine($"{stage.Name}: {of.Average(x => x.Added):0} added, {of.Average(x => x.Removed):0} taken away a song");
        }

        await Task.CompletedTask;
    }
}

using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Rendering;

namespace Rmg.Tests.Fills;

public sealed class FillTest
{
    private static readonly int[] Crashes = [..DrumDefinitions.Cymbal.ArticulationCodes];

    private static StateMap Velocity(double velocity) => StateMap.FromStates([StateKinds.Velocity.CreateState(velocity)]);

    private static EventTimeline<StateMap> Hits(params double[] positions) =>
        EventTimeline.Create(8, positions.Select(x => Velocity(0).ToTimelineItem(x)));

    [Test]
    public async Task RemoveSpan_TakesOutTheEventsFromItsStartUpToItsEnd()
    {
        var timeline = Hits(0, 1, 2, 3, 4).RemoveSpan(1, 3);

        await Assert.That(timeline.Select(x => x.Position).ToArray()).IsEquivalentTo([0.0, 3.0, 4.0], CollectionOrdering.Matching);
        await Assert.That(timeline.Duration).IsEqualTo(8);
    }

    [Test]
    public async Task MapTrackEvents_KeepsTheState_AndStartsATrackItDoesNotHave()
    {
        var stateMap = Velocity(0.5);
        var song = TrackEventStateTimelineMap.Create(
            8,
            [new KeyValuePair<int, EventStateTimelineMap<StateMap>>(1, Hits(0, 4).ToEventStateTimelineMap(stateMap))],
            StateTimelineMap.Create(8)
        );

        var mapped = song.MapTrackEvents(
            new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>>
            {
                [1] = x => x.RemoveSpan(4, 8),
                [2] = x => EventTimeline.Merge([x, Hits(2)])
            }
        );

        await Assert.That(mapped.TrackTimelineMap[1].EventTimeline.Count).IsEqualTo(1);
        await Assert.That(mapped.TrackTimelineMap[1].GetEffectiveStateMapAt(6).GetStateValue(StateKinds.Velocity)).IsEqualTo(0.5);
        await Assert.That(mapped.TrackTimelineMap[2].EventTimeline.Single().Position).IsEqualTo(2);
    }

    [Test]
    public async Task Edits_ClearSpans_AndAHitTakesThePlaceOfTheTracksNoteThere()
    {
        var song = TrackEventStateTimelineMap.Create(
            8,
            [new KeyValuePair<int, EventStateTimelineMap<StateMap>>(1, Hits(0, 2, 3, 4).ToEventStateTimelineMap(StateMap.Default))],
            StateTimelineMap.Create(8)
        );
        var edits = new TimelineEdits(new GenerationContext(1), Meter.FourFour, null);

        edits.Clear(1, 2, 3.5);
        edits.Hit(1, 4, 0.8, 2, 0, HitKind.Fill);
        var events = edits.ApplyTo(song).TrackTimelineMap[1].EventTimeline;

        await Assert.That(events.Select(x => x.Position).ToArray()).IsEquivalentTo([0.0, 4.0], CollectionOrdering.Matching);
        await Assert.That(events[1].Value.GetStateValue(StateKinds.Velocity)).IsEqualTo(0.8);
        await Assert.That(events[1].Value.GetStateValue(StateKinds.ArticulationIndex)).IsEqualTo(2);
    }

    [Test]
    public async Task IdleDrums_KeepTheSectionsState()
    {
        // the toms play in few sections, but have the drums' state in all of them
        var checkedSongs = 0;
        for (var seed = 0; seed < 8; seed++)
        {
            var song = TestCorpus.Get(seed).Song;
            // a percussion song has no toms
            if (!song.TrackEventStateTimelineMap.TrackTimelineMap.TryGetValue(DrumGroups.GetTrackNumber(DrumDefinitions.Tom), out var toms))
                continue;

            checkedSongs++;
            foreach (var span in song.Map!.Sections)
                await Assert.That(toms.GetEffectiveStateMapAt(span.Start).GetStateValue(StateKinds.Velocity)).IsNotEqualTo(0);
        }

        await Assert.That(checkedSongs).IsGreaterThan(0);
    }

    [Test]
    public async Task EveryLine_RecordsItsFillDecision()
    {
        for (var seed = 0; seed < 8; seed++)
        {
            var song = TestCorpus.Get(seed);
            var decisions = song.Trace.Where(x => x.Point == TracePoints.FillDecision).ToArray();

            var expected = song.FillLines().Length;
            await Assert.That(decisions.Length).IsEqualTo(expected).Because($"seed {seed}");
            await Assert.That(decisions.All(x => x.Track == FillGenerator.DrumsTrace && (x.Bar + 1) % song.MeterOf(x.Section).PhraseBars == 0)).IsTrue();
        }
    }

    /// <summary>In twelve bars, the fills at a phrase's end within the pattern against those at the pattern's: how many fill, and how long.</summary>
    [Test]
    [Explicit]
    public async Task Fills_InTwelveBars_ByLine()
    {
        var (inner, outer) = (new List<FillDecision>(), new List<FillDecision>());
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: TestCorpus.PhrasesOnly(3)))))
        {
            var decisions = song.Trace.Where(x => x.Point == TracePoints.FillDecision).Select(x => (FillDecision)x.Value!).ToArray();
            var lines = song.FillLines();
            // a decision for every line, paired in order
            await Assert.That(decisions.Length).IsEqualTo(lines.Length).Because($"seed {song.Seed}");
            for (var i = 0; i < lines.Length; i++)
            {
                // a pattern's end: a section's start or end, a cut section's among them, or a play of its pattern's start
                var line = lines[i];
                var span = song.Map.Sections.LastOrDefault(x => x.Start < line - 1e-9);
                var endsPattern = span is null || song.Map.Sections.Any(x => Math.Abs(x.Start - line) < 1e-9 || Math.Abs(x.End - line) < 1e-9)
                                               || span.Patterns.Any(x => Math.Abs(x.Start - line) < 1e-9);
                (endsPattern ? outer : inner).Add(decisions[i]);
            }
        }

        string Said(List<FillDecision> x) => $"{x.Count} lines, {100.0 * x.Count(d => d.Span > 0) / x.Count:0}% fill, {x.Where(d => d.Span > 0).Select(d => d.Span).DefaultIfEmpty(0).Average():0.00} beats long";
        Console.WriteLine($"a phrase's end within the pattern: {Said(inner)}; a pattern's end or a section's: {Said(outer)}");
        await Task.CompletedTask;
    }

    [Test]
    public async Task EarlyLandings_ComeBeforeTheLine()
    {
        var early = 0;
        for (var seed = 0; seed < 64; seed++)
        {
            var landings = new List<StateTraceEntry>();
            var song = TestCorpus.Get(seed);
            foreach (var entry in song.Trace)
            {
                if (entry.Point == TracePoints.Fill && entry.Value is HitKind.Landing)
                    landings.Add(entry);
                if (entry.Point != TracePoints.FillDecision)
                    continue;

                if (entry.Value is FillDecision { IsEarly: true } decision && landings.Count > 0)
                {
                    early++;
                    // in the last bar before the line, where the fill is, an early landing drawn only for a fill with a span: its
                    // length the fill's start in it and the span
                    var bar = entry.Position + decision.Span;
                    await Assert.That(landings.All(x => x.Bar == entry.Bar && x.Position > bar - 1)).IsTrue().Because($"seed {seed}");
                }

                landings.Clear();
            }
        }

        await Assert.That(early).IsGreaterThan(0);
    }

    [Test]
    public async Task SectionChanges_MostlyLandOnACrashAndAKick()
    {
        int changes = 0, crashes = 0, kicks = 0, downbeats = 0, otherCrashes = 0;
        for (var seed = 0; seed < 256; seed++)
        {
            var corpusSong = TestCorpus.Get(seed);
            if (!corpusSong.PlaysDrums)
                continue;

            var song = corpusSong.Song;
            var drums = corpusSong.Drums;
            // the sections of percussion only land on the percussion
            var percussionOnly = corpusSong.Trace.Where(x => x.Point == TracePoints.PercussionOnly).ToDictionary(x => x.Section, x => (bool)x.Value!);
            // the bars of the sections in their meters, after the first, up to the ending's, which lands every time, but the
            // ending's two
            var bars = corpusSong.Map.Sections
                .SelectMany(span => span.Bars.Select(x => x.Start))
                .Skip(1)
                .Where(x => x < song.Duration - 2 * corpusSong.Map.MeterAt(x).BarDuration);
            foreach (var position in bars)
            {
                var hits = drums.Where(x => x.Position.IsEqualToByEpsilon(position)).Select(x => x.Value.Offset).ToArray();
                // nor does a section whose drums rest, which no fill leads into, nor one a build brings its drums in late in
                if (corpusSong.Map.Sections.Select((x, i) => (x, i)).Any(x => x.x.Start.IsEqualToByEpsilon(position) && (percussionOnly[x.x.SectionId] || !corpusSong.HasDrums(x.x) || corpusSong.DrumsFrom(x.i) > 0)))
                    continue;
                if (corpusSong.Map.Sections.Any(x => x.Start.IsEqualToByEpsilon(position)))
                {
                    changes++;
                    if (hits.Any(Crashes.Contains))
                        crashes++;
                    if (hits.Any(x => x is 35 or 36))
                        kicks++;
                }
                else
                {
                    downbeats++;
                    if (hits.Any(Crashes.Contains))
                        otherCrashes++;
                }
            }
        }

        Console.WriteLine($"changes on a crash {crashes / (double)changes:P1}, on a kick {kicks / (double)changes:P1}; other downbeats on a crash {otherCrashes / (double)downbeats:P1}");
        // over 256 songs, as 128 gave 16% of the other downbeats on a crash at 20792000000: measured 68.6% to 69.8% on a crash,
        // 94.3% to 95.6% on a kick, 10.6% to 13.2% of the other downbeats on a crash, at offsets 0, 20789000000 and 20792000000
        await Assert.That(crashes / (double)changes).IsBetween(0.5, 0.8);
        // the wildest songs' changes into a meter of their own land on a kick a little less often
        await Assert.That(kicks / (double)changes).IsGreaterThan(0.88);
        // a section of more energy grooves on the crash more often, on its downbeats
        await Assert.That(otherCrashes / (double)downbeats).IsLessThan(0.15);
    }
}

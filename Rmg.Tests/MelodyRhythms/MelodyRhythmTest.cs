using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;

namespace Rmg.Tests.MelodyRhythms;

public sealed class MelodyRhythmTest
{

    private static EventTimeline<StateMap> CreateBar(params double[] positions)
    {
        return EventTimeline.Create(
            4,
            positions.Select((x, i) => StateMap.FromStates([StateKinds.Velocity.CreateState(i + 1.0)]).ToTimelineItem(x))
        );
    }

    [Test]
    public async Task EndPhrase_LeavesOutTheNotesFromTheEnd_AndHoldsTheLastUntilTheRest()
    {
        var ended = LinePattern.EndPhrase(CreateBar(0, 1, 1.5, 2, 3), 2, 4);

        await Assert.That(ended.Select(x => x.Position).ToArray()).IsEquivalentTo([0.0, 1.0, 1.5], CollectionOrdering.Matching);
        await Assert.That(ended[2].Value.GetStateValue(StateKinds.HeldDuration)).IsEqualTo(4 - MelodyLayers.PhraseEndRest - 1.5);
        // only the last note is held
        await Assert.That(ended[1].Value.GetStateValue(StateKinds.HeldDuration)).IsEqualTo(0);
        await Assert.That(ended[2].Value.GetStateValue(StateKinds.Velocity)).IsEqualTo(3);
    }

    /// <summary>A phrase ends as far into a bar of another length as into a bar of four: a 12/8 bar's second end at its half, on its third dotted beat.</summary>
    [Test]
    public async Task EndPhrase_EndsAsFarIntoABarOfAnyLength()
    {
        var bar = EventTimeline.Create(6, new[] { 0, 1.5, 3, 4.5 }.Select((x, i) => StateMap.FromStates([StateKinds.Velocity.CreateState(i + 1.0)]).ToTimelineItem(x)));
        var ended = LinePattern.EndPhrase(bar, 2, 6);

        await Assert.That(ended.Select(x => x.Position).ToArray()).IsEquivalentTo([0.0, 1.5], CollectionOrdering.Matching);
        await Assert.That(ended[1].Value.GetStateValue(StateKinds.HeldDuration)).IsEqualTo(6 - MelodyLayers.PhraseEndRest - 1.5);
    }

    [Test]
    public async Task EndPhrase_WithNoNoteBeforeTheEnd_HoldsTheFirst()
    {
        var ended = LinePattern.EndPhrase(CreateBar(1.5, 2.5), 1, 4);

        await Assert.That(ended.Select(x => x.Position).ToArray()).IsEquivalentTo([1.5], CollectionOrdering.Matching);
        await Assert.That(ended[0].Value.GetStateValue(StateKinds.HeldDuration)).IsEqualTo(4 - MelodyLayers.PhraseEndRest - 1.5);
    }

    [Test]
    public async Task EndPhrase_LeavesTheBar_WithNoEndOrNoNoteBeforeTheRest()
    {
        var bar = CreateBar(0, 2);
        var late = CreateBar(3, 3.5);

        await Assert.That(LinePattern.EndPhrase(bar, 0, 4)).IsSameReferenceAs(bar);
        await Assert.That(LinePattern.EndPhrase(late, 1, 4)).IsSameReferenceAs(late);
    }

    [Test]
    [Arguments(0.0)]
    [Arguments(0.5)]
    [Arguments(1.0)]
    public async Task Busyness_MovesTheFullness_AndSpeedsUpMoreOften_TheBusierItIs(double value)
    {
        var busyness = new MelodyBusyness(value);
        var context = new GenerationContext(1);
        var stateMaps = Enumerable.Range(0, 4_000)
            .Select(_ => busyness.AddTo(new StateMapBuilder("Test", perTrack: false), Tilt.None).ToStateMap(context))
            .ToArray();

        var fullness = stateMaps[0].GetStateValue(CompositionStateKinds.Rhythm.Fullness);
        var speedUpShare = stateMaps.Count(x => x.GetStateValue(CompositionStateKinds.Rhythm.Period.Power) == -1) / (double)stateMaps.Length;

        await Assert.That(fullness).IsEqualTo(MelodyBusyness.Fullness + (value - 0.5) * 2 * MelodyBusyness.FullnessRange).Within(1e-9);
        await Assert.That(speedUpShare)
            .IsEqualTo(MelodyBusyness.MinSpeedUpChance + value * (1 - MelodyBusyness.MinSpeedUpChance))
            .Within(0.03);
    }

    [Test]
    public async Task Songs_SpreadOverTheRange_AroundTheMiddle()
    {
        var context = new GenerationContext(1);
        var values = Enumerable.Range(0, 20_000).Select(_ => MelodyBusyness.Generate(context).Value).Order().ToArray();

        var (low, high) = (values[values.Length / 10], values[values.Length * 9 / 10]);
        Console.WriteLine($"busyness's 10th percentile {low:F2}, its 90th {high:F2}");
        await Assert.That(values[values.Length / 2]).IsEqualTo(0.5).Within(0.03);
        await Assert.That(values.All(x => x is >= 0 and <= 1)).IsTrue();
        // spread over the range, not held at the middle
        await Assert.That(low).IsLessThan(0.35);
        await Assert.That(high).IsGreaterThan(0.65);
    }

    /// <summary>The melody without its ornaments, a note in octaves once, by its own pitch, which comes first.</summary>
    private static TimelineItem<RenderedNote>[] RenderUnornamentedMelody(int seed) => RenderUnornamentedMelody(TestCorpus.Get(seed));

    /// <summary>A song's melody as rendered without its ornaments, a note at each place, from a song made once.</summary>
    private static TimelineItem<RenderedNote>[] RenderUnornamentedMelody(CorpusSong song) =>
        [..Render.RenderSong(TestCorpus.Unornamented(song.Song))
            .Tracks.First(x => x.Role == TrackRole.Melody && !x.IsDouble)
            .NoteTimeline.GroupBy(x => x.Position).Select(x => x.First())];

    [Test]
    public async Task Melody_PlaysOneNoteAtATime()
    {
        var pairs = 0;
        for (var seed = 0; seed < 32; seed++)
        {
            var melody = RenderUnornamentedMelody(seed);
            for (var i = 1; i < melody.Length; i++)
                await Assert.That(melody[i - 1].Position + melody[i - 1].Value.Duration).IsLessThanOrEqualTo(melody[i].Position + 1e-9);
            pairs += Math.Max(0, melody.Length - 1);
        }

        await Assert.That(pairs).IsGreaterThan(1000);
    }

    [Test]
    public async Task Phrases_OftenEndWithAHeldNote_AndMostlyARest()
    {
        var counts = TestCorpus.InParallel(Enumerable.Range(0, 256), seed =>
        {
            int phrases = 0, held = 0, rested = 0;
            // the song made once, as the capped suite keeps none
            var song = TestCorpus.Get(seed);
            var melody = RenderUnornamentedMelody(song);
            var map = song.Map;
            // a walk into a section is the next phrase's pickup, not this one's end (LineFills), however swung
            var track = song.Track(TrackRole.Melody);
            var walks = song.Trace.Where(x => x.Point == TracePoints.LineFill && x.Track == track)
                .SelectMany(x => (((double, double[]))x.Value!).Item2).ToArray();
            melody = [..melody.Where(x => !walks.Any(w => Math.Abs(x.Position - w) < 0.2))];
            // a phrase is a section's pattern, so its last bar ends at every pattern's end in its section's meter, a short
            // last bar's at the section's end
            var ends = map.Sections.SelectMany(x => Enumerable.Range(1, (int)Math.Ceiling(x.Duration / x.Meter.PatternDuration - 1e-9)).Select(p => (End: Math.Min(x.Start + p * x.Meter.PatternDuration, x.End), Meter: x.Start + p * x.Meter.PatternDuration > x.End + 1e-9 ? map.MeterAt(x.End - 1e-6) : x.Meter)));
            foreach (var (end, meter) in ends)
            {
                var last = melody.Where(x => x.Position < end && x.Position >= end - meter.BarDuration).ToArray();
                if (last.Length == 0)
                    continue;

                phrases++;
                var note = last[^1];
                if (note.Value.Duration >= meter.BarDuration / 2)
                    held++;
                if (end - (note.Position + note.Value.Duration) >= MelodyLayers.PhraseEndRest - 1e-9)
                    rested++;
            }

            return (phrases, held, rested);
        });
        var (phrases, held, rested) = (counts.Sum(x => x.phrases), counts.Sum(x => x.held), counts.Sum(x => x.rested));

        // a fifth of the phrases run on into the next, and a phrase ending late holds its note a short while: about half
        // end on a held note, a calibration's bound well under it
        Console.WriteLine($"of {phrases} phrases, {held / (double)phrases:P1} end on a held note, {rested / (double)phrases:P1} with a rest");
        // seen over three corpora: 51% to 55% held, 77% to 79% with a rest
        await Assert.That(held / (double)phrases).IsGreaterThan(0.4);
        await Assert.That(rested / (double)phrases).IsGreaterThan(0.7);
    }

    [Test]
    public async Task Melody_IsBusierThanANoteOrTwoABar()
    {
        // the melody's notes in the sections over their bars, each section's in its own meter
        var notesPerBar = TestCorpus.Measure(128, song =>
            {
                var melody = song.Song.Notes![song.Track(TrackRole.Melody)];
                return song.Map.Sections.Sum(x => melody.Count(n => n.IsWithin(x.Start, x.End))) / (double)song.Map.Sections.Sum(x => x.BarCount);
            }
        );
        Console.WriteLine($"notes a bar: {notesPerBar.Min():F1} to {notesPerBar.Max():F1}, {notesPerBar.Average():F1} on the average");

        // seen 3.4 at offset 0 and 3.1 at 6700000000 (over 64 songs 3.5 and 2.9)
        await Assert.That(notesPerBar.Average()).IsGreaterThan(2.5);
        // and songs differ: some sparse, some busy
        await Assert.That(notesPerBar.Min()).IsLessThan(2.5);
        await Assert.That(notesPerBar.Max()).IsGreaterThan(5);
    }

    [Test]
    public async Task APhrasesContour_RisesToItsPeak_AndFallsFromIt()
    {
        var context = new Rmg.Core.Probabilities.GenerationContext(1);
        var peaks = new List<int>();
        var waves = 0;
        for (var i = 0; i < 2_000; i++)
        {
            var contour = MelodyLayers.GenerateContour(context, context, 0.5, Meter.DefaultPhraseBars);
            await Assert.That(contour.Max()).IsEqualTo(MelodyLayers.PeakRegister);

            // a wave: the shape of half the phrase, twice, its peak and its low bar taking turns
            if (contour[0].IsEqualToByEpsilon(contour[2]) && contour[1].IsEqualToByEpsilon(contour[3]))
            {
                waves++;
                await Assert.That(contour[0]).IsNotEqualTo(contour[1]);
                continue;
            }

            var peak = contour.IndexOf(contour.Max());
            peaks.Add(peak);
            for (var bar = 1; bar < contour.Length; bar++)
                await Assert.That(bar <= peak ? contour[bar] > contour[bar - 1] : contour[bar] < contour[bar - 1]).IsTrue();
        }

        // an arch most often, peaking in the third bar, and now and then a wave
        await Assert.That(peaks.GroupBy(x => x).MaxBy(x => x.Count())!.Key).IsEqualTo(2);
        await Assert.That(waves / 2_000.0).IsBetween(0.15, 0.25);
    }

    [Test]
    public async Task APlainSection_WavesLessOften_AndAWildOneMore()
    {
        var context = new Rmg.Core.Probabilities.GenerationContext(1);

        double WaveShare(double unconventionality) => Enumerable.Range(0, 2_000)
            .Select(_ => MelodyLayers.GenerateContour(context, context, unconventionality, Meter.DefaultPhraseBars))
            .Count(x => x[0].IsEqualToByEpsilon(x[2]) && x[1].IsEqualToByEpsilon(x[3])) / 2_000.0;

        // a rule at the plain end, whose wave weighs nothing; a calibration at the wild, about half the contours waving there
        await Assert.That(WaveShare(0)).IsEqualTo(0);
        await Assert.That(WaveShare(1)).IsGreaterThan(0.4);
    }
}

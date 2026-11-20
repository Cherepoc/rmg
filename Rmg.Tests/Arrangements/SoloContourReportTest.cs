using Rmg.Core.Composition;
using Rmg.Core.Songs;

namespace Rmg.Tests.Arrangements;

/// <summary>
///     The shape of a solo's line, from the plainest melody facet to the wildest: how often it turns, its long straight
///     walks, its arches, three steps or more up and back down by step, and where they are, the pauses that cut a run or a
///     lick off from the next, how its time is shared between runs, held notes and pauses, and how much of its range it
///     uses; the solos of one soloist of their own, over the songs of a solo in a form.
/// </summary>
public sealed class SoloContourReportTest
{
    private const int Count = 128;

    /// <summary>How many moves one way by step make a long straight walk: eight notes of a scale.</summary>
    private const int Walk = 7;

    /// <summary>The widest move a step is, in semitones, harmonic minor's augmented second.</summary>
    private const int Step = 3;

    [Test]
    [Explicit]
    [Arguments(0.0)]
    [Arguments(0.5)]
    [Arguments(1.0)]
    public async Task Contour_ByMelodyFacet(double melody)
    {
        var (beats, bars, moves, turns, walks, walkNotes, runNotes) = (0.0, 0.0, 0, 0, 0, 0, 0);
        var (pauses, splitting, runBeats, heldBeats, pauseBeats) = (0, 0, 0.0, 0.0, 0.0);
        var (spans, phraseSpans, phrases) = (0.0, 0.0, 0);
        var (rise, rises, above, heard) = (0.0, 0, 0, 0);
        var (slowNotes, runs, paused, thrice) = (0, 0, 0, 0);
        var arches = new Dictionary<string, int> { ["in one gesture"] = 0, ["between gestures"] = 0, ["across phrases"] = 0 };
        var solos = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, Count), seed => TestCorpus.Get(seed, new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Form, 1), (Facet.Melody, melody))))))
        foreach (var (index, isOwn, plan) in song.Trace.Where(x => x.Point == TracePoints.SoloGestures).Select(x => ((int Index, bool IsOwn, SoloLines.Segment[] Plan))x.Value!))
        {
            var solo = song.Solos[index];
            if (!isOwn || solo.Soloists.Length != 1 || plan.Length == 0)
                continue;
            var role = solo.Soloists[0];
            // the line as heard, its top note at every onset
            var notes = song.Song.Notes!.Single(x => song.Song.TrackDefinitions[x.Key].Role == role).Value
                .Where(x => x.Position >= plan[0].Start - 1e-9 && x.Position < plan[^1].End - 1e-9)
                .GroupBy(x => Math.Round(x.Position, 6)).Select(x => (Position: x.Key, Pitch: x.Max(n => n.Value.Pitches.Max()))).OrderBy(x => x.Position).ToArray();
            if (notes.Length < 3)
                continue;
            solos++;
            SoloLines.Segment SegmentAt(double position) => plan.Last(s => s.Start <= position + 1e-6);
            var duration = plan[^1].End - plan[0].Start;
            beats += duration;
            // in the bars of the section it solos in, which may have a meter of its own
            bars += duration / song.Map.Sections[index].Meter.BarDuration;
            spans += notes.Max(x => x.Pitch) - notes.Min(x => x.Pitch);
            foreach (var phrase in notes.GroupBy(x => SegmentAt(x.Position).Phrase))
                (phraseSpans, phrases) = (phraseSpans + phrase.Max(x => x.Pitch) - phrase.Min(x => x.Pitch), phrases + 1);
            // the climb: the climax's phrase, the most intense, against the first, by their mean pitches
            var climax = plan.MaxBy(x => x.Intensity)!.Phrase;
            var (firstNotes, climaxNotes) = (notes.Where(x => SegmentAt(x.Position).Phrase == plan[0].Phrase).ToArray(), notes.Where(x => SegmentAt(x.Position).Phrase == climax).ToArray());
            if (climax != plan[0].Phrase && firstNotes.Length > 0 && climaxNotes.Length > 0)
                (rise, rises) = (rise + climaxNotes.Average(x => x.Pitch) - firstNotes.Average(x => x.Pitch), rises + 1);
            var instrumentTop = Rmg.Core.Composition.Registers.RangeOf((Rmg.Core.Songs.PitchInstrumentTrack)song.Song.TrackDefinitions[song.Track(role)]).High;
            (above, heard) = (above + notes.Count(x => x.Pitch > instrumentTop), heard + notes.Length);

            // the time in each gesture, and the pauses in a phrase, not after its release, between two runs or licks
            runBeats += plan.Where(x => x.Gesture is SoloGesture.Run or SoloGesture.Lick).Sum(x => x.End - x.Start);
            heldBeats += plan.Where(x => x.Gesture == SoloGesture.Held).Sum(x => x.End - x.Start);
            pauseBeats += plan.Where(x => x.Gesture == SoloGesture.Pause).Sum(x => x.End - x.Start);
            for (var i = 1; i + 1 < plan.Length; i++)
                if (plan[i].Gesture == SoloGesture.Pause && plan[i - 1].Phrase == plan[i].Phrase && plan[i + 1].Phrase == plan[i].Phrase && !plan[i - 1].IsRelease)
                {
                    pauses++;
                    if (plan[i - 1].Gesture is SoloGesture.Run or SoloGesture.Lick && plan[i + 1].Gesture is SoloGesture.Run or SoloGesture.Lick)
                        splitting++;
                }

            runNotes += notes.Count(x => SegmentAt(x.Position).Gesture == SoloGesture.Run);
            // a run's note struck a third time running, as a line held at its range's edge would
            thrice += Enumerable.Range(2, Math.Max(0, notes.Length - 2)).Count(i => notes[i].Pitch == notes[i - 1].Pitch && notes[i].Pitch == notes[i - 2].Pitch
                && Enumerable.Range(i - 2, 3).All(j => SegmentAt(notes[j].Position).Gesture == SoloGesture.Run));
            // the slow runs, 8ths or triplets, and the runs, a run going on counted once, a pause cutting one off from what follows
            slowNotes += notes.Count(x => SegmentAt(x.Position) is { Gesture: SoloGesture.Run, Speed: <= 3 });
            for (var i = 0; i < plan.Length; i++)
                if (plan[i].Gesture == SoloGesture.Run && (i + 1 == plan.Length || !plan[i + 1].GoesOn))
                    (runs, paused) = (runs + 1, paused + (i + 1 < plan.Length && plan[i + 1] is { Gesture: SoloGesture.Pause } after && after.Phrase == plan[i].Phrase ? 1 : 0));
            // the moves, a repeated note none; a turn where one goes the other way from the one before
            var signs = Enumerable.Range(1, notes.Length - 1).Where(i => notes[i].Pitch != notes[i - 1].Pitch).Select(i => (Index: i, Sign: Math.Sign(notes[i].Pitch - notes[i - 1].Pitch))).ToArray();
            moves += signs.Length;
            turns += signs.Zip(signs.Skip(1)).Count(x => x.First.Sign != x.Second.Sign);

            // the straight walks: as many moves one way by step running, a repeated note breaking them
            bool IsStep(int i) => i > 0 && notes[i].Pitch != notes[i - 1].Pitch && Math.Abs(notes[i].Pitch - notes[i - 1].Pitch) <= Step;
            for (var i = 1; i < notes.Length;)
            {
                var j = i;
                while (j < notes.Length && IsStep(j) && Math.Sign(notes[j].Pitch - notes[j - 1].Pitch) == Math.Sign(notes[i].Pitch - notes[i - 1].Pitch))
                    j++;
                if (j - i >= Walk)
                    (walks, walkNotes) = (walks + 1, walkNotes + j - i + 1);
                i = Math.Max(j, i + 1);
            }

            // the arches: three steps or more one way to a note and two or more back by step
            for (var k = 3; k + 2 < notes.Length; k++)
            {
                var up = Math.Sign(notes[k].Pitch - notes[k - 1].Pitch);
                if (up == 0 || !Enumerable.Range(k - 2, 3).All(j => IsStep(j) && Math.Sign(notes[j].Pitch - notes[j - 1].Pitch) == up)
                    || !Enumerable.Range(k + 1, 2).All(j => IsStep(j) && Math.Sign(notes[j].Pitch - notes[j - 1].Pitch) == -up))
                    continue;
                var (climb, back) = (SegmentAt(notes[k - 3].Position), SegmentAt(notes[k + 2].Position));
                var where = climb.Phrase != back.Phrase ? "across phrases" : climb == back ? "in one gesture" : "between gestures";
                arches[where]++;
            }
        }

        Console.WriteLine($"melody facet {melody}: {solos} solos, {bars:0} bars");
        Console.WriteLine($"  turns {turns / beats:0.00} a beat, {100.0 * turns / moves:0}% of moves");
        Console.WriteLine($"  long straight walks ({Walk + 1} notes or more by step one way) {walks / bars:0.00} a bar, {100.0 * walkNotes / Math.Max(1, runNotes):0}% of run notes");
        Console.WriteLine($"  arches {arches.Values.Sum() / bars:0.00} a bar: {string.Join(", ", arches.Select(x => $"{x.Key} {x.Value / bars:0.00}"))}");
        Console.WriteLine($"  pauses in a phrase {pauses / bars:0.00} a bar, {splitting / bars:0.00} a bar between two runs or licks");
        Console.WriteLine($"  run notes struck a third time running {100.0 * thrice / Math.Max(1, runNotes):0.00}%");
        Console.WriteLine($"  slow runs (8ths or triplets) {100.0 * slowNotes / Math.Max(1, runNotes):0}% of run notes; {100.0 * paused / Math.Max(1, runs):0}% of {runs} runs followed by a pause in their phrase");
        Console.WriteLine($"  time: runs and licks {100 * runBeats / beats:0}%, held {100 * heldBeats / beats:0}%, pauses {100 * pauseBeats / beats:0}%");
        Console.WriteLine($"  range: a solo's {spans / solos:0.0} semitones, a phrase's {phraseSpans / phrases:0.0}; the climax's phrase {rise / Math.Max(1, rises):+0.0;-0.0} semitones over the first; {100.0 * above / heard:0.0}% of notes past the instrument's top");
        await Assert.That(solos).IsGreaterThan(0);
    }
}

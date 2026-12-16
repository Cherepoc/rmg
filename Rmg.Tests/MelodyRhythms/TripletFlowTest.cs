using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.MelodyRhythms;

/// <summary>
///     The triplet flow (<see cref="MelodyLayers.Triplets" />): a section's melody singing one bar of its pattern in
///     triplets, three notes to a beat, a rapper's flow; the rule that its notes keep to the bar's triplets, none across its
///     bar, and that a copy of the melody plays them as the melody does.
/// </summary>
public sealed class TripletFlowTest
{
    private const int SongCount = 64;

    /// <summary>
    ///     In every pass of a section whose melody sings a bar in triplets, the hook intro's among them, the melody's own
    ///     notes starting in the bar, not an ornament's, a solo's nor a walk's into the next section, which takes the bar's
    ///     last beats after the line is made (<see cref="LineFills" />), start on a third of a beat counted from the bar's
    ///     own start, so that no triplet runs across the bar into the next; and a part doubling the melody there, not an
    ///     echo, plays its notes where the melody does. In middling songs and the plainest, every section in triplets (measured
    ///     over 64 and 16: 1574 bars, two thirds of their notes off the straight 8ths, 896 doubled).
    /// </summary>
    [Test]
    public async Task EveryTripletBar_KeepsToItsTriplets_AndItsCopiesWithIt()
    {
        var always = TestCorpus.Always(GenreChoices.Sung, "triplets");
        var (bars, notes, offStraight, doubled) = (0, 0, 0, 0);
        foreach (var (slice, overrides) in new[] { ("middling", new SongOverrides(Genre: always)), ("plainest", new SongOverrides(Base: 0, Genre: always)) })
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, slice == "plainest" ? SongCount / 4 : SongCount), seed => TestCorpus.Get(seed, overrides)))
        {
            if (song.Song.Notes!.GetValueOrDefault(song.Track(TrackRole.Melody)) is not { } melodyTrack)
                continue;
            var melody = melodyTrack.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Ornament).IsDefaultOrEmpty && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0
                                                && x.Value.State.GetStateValue(CompositionStateKinds.Walk) == 0).ToArray();
            // the parts doubling the melody note for note, not those echoing it later, by appearance
            var echoes = song.Trace.Where(x => x.Point == TracePoints.LineEcho).Select(x => (x.Track, (((int Index, TrackRole, double))x.Value!).Index)).ToHashSet();
            var copies = song.Song.Notes!.Where(x => x.Key != song.Track(TrackRole.Melody))
                .SelectMany(x => x.Value.Where(n => n.Value.State.GetStateValue(CompositionStateKinds.Doubled) == (int)TrackRole.Melody + 1).Select(n => (Track: x.Key, Note: n))).ToArray();
            // each stretch's triplet bar as the appearance it plays as has it, its own variant's or its section's
            foreach (var (index, span, tripletBar) in song.Map.Plays.Where(x => !x.IsEnding).Select(x => (x.Index, x.Span, Bar: (int?)song.EntryAt(TracePoints.TripletFlow, x.Index)?.Value))
                         .Where(x => x.Bar is not null).Select(x => (x.Index, x.Span, x.Bar!.Value)))
            for (var pattern = span.Start; pattern < span.End - 1e-9; pattern += span.Meter.PatternDuration)
            {
                var start = pattern + tripletBar * span.Meter.BarDuration;
                var end = Math.Min(start + span.Meter.BarDuration, span.End);
                if (start >= span.End - 1e-9)
                    continue;
                var because = $"{slice} seed {song.Seed}, section {span.SectionId}, bar at {start}";
                var played = melody.Where(x => x.Position >= start - 1e-6 && x.Position < end - 1e-6).ToArray();
                bars++;
                if (bars == 1)
                    Console.WriteLine($"{because}: {string.Join(" ", played.Select(x => $"{x.Position - start:F2}"))}");
                foreach (var note in played)
                {
                    notes++;
                    var thirds = (note.Position - start) * 3;
                    await Assert.That(Math.Abs(thirds - Math.Round(thirds))).IsLessThan(1e-4).Because($"{because}: a note at {note.Position}");
                    if (Math.Abs((note.Position - start) * 2 - Math.Round((note.Position - start) * 2)) > 1e-4)
                        offStraight++;
                }
                // the melody's every note there, an ornamented one's too, which its copy plays plain
                var onsets = melodyTrack.Where(x => x.Position >= start - 1e-6 && x.Position < end - 1e-6).Select(x => Math.Round(x.Position, 4)).ToHashSet();
                foreach (var (track, copy) in copies.Where(x => x.Note.Position >= start - 1e-6 && x.Note.Position < end - 1e-6 && !echoes.Contains((x.Track, index))))
                {
                    doubled++;
                    await Assert.That(onsets).Contains(Math.Round(copy.Position, 4)).Because($"{because}: track {track}'s copy at {copy.Position}");
                }
            }
        }

        Console.WriteLine($"{bars} triplet bars, {notes} notes, {offStraight} off the straight 8ths, {doubled} doubled");
        await Assert.That(bars).IsGreaterThan(SongCount);
        await Assert.That(offStraight).IsGreaterThan(notes / 4);
    }

    /// <summary>
    ///     No section sings a bar in triplets in a feel other than straight, its own or the song's, as a melody in triplets or
    ///     another tuplet already sings across the beat and a bar of triplets is not heard apart (Trap's seed 2 in round 27, its
    ///     every section in triplets); in wild songs, where the feel changes often and the meter still holds triplets, so that
    ///     sections in another feel that could sing them are met and drawn none.
    /// </summary>
    [Test]
    public async Task ABarInTriplets_IsSungOnlyInAStraightFeel()
    {
        var overrides = new SongOverrides(Base: 0.8, Genre: TestCorpus.Always(GenreChoices.Sung, "triplets"));
        var (straight, other) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed => TestCorpus.Get(seed, overrides)))
        {
            var songFeel = (int)song.Trace.First(x => x.Point == TracePoints.Feel && x.Track == StateTrace.SongTrack).Value!;
            var feels = song.Trace.Where(x => x.Point == TracePoints.Feel && x.Track == SectionGenerator.SectionTrace).GroupBy(x => x.Section).ToDictionary(x => x.Key, x => (int)x.First().Value!);
            var meters = song.Map.Sections.GroupBy(x => x.SectionId).ToDictionary(x => x.Key, x => x.First().Meter);
            foreach (var flow in song.Trace.Where(x => x.Point == TracePoints.TripletFlow && MelodyLayers.HoldsTriplets(meters[x.Section])))
            {
                var feel = feels.GetValueOrDefault(flow.Section, songFeel);
                if (feel == Feels.Straight)
                    straight++;
                else
                {
                    other++;
                    await Assert.That(flow.Value).IsNull().Because($"seed {song.Seed}, section {flow.Section} in feel {feel}");
                }
            }
        }

        Console.WriteLine($"{straight} sections holding triplets in a straight feel, {other} in another");
        await Assert.That(other).IsGreaterThan(0);
    }
}

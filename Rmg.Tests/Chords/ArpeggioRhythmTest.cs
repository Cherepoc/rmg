using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Chords;

/// <summary>A broken chord's rhythm under each chord, a run up it let ring or its notes split between its start and its end (<see cref="ArpeggioRhythm" />, <see cref="BrokenPulse" />).</summary>
public sealed class ArpeggioRhythmTest
{
    /// <summary>
    ///     Every chord of a section a part runs or splits in, its pass laid: its broken notes, where its chord starts and
    ///     ends, its section's rhythm and its bar's length.
    /// </summary>
    private static IEnumerable<(ArpeggioRhythm Rhythm, double From, double To, Core.Events.TimelineItem<RealizedNote>[] Notes, int Seed, double Bar)> Chords(CorpusSong song)
    {
        var laid = song.Trace.Where(x => x.Point == TracePoints.BrokenPulse).Select(x => (x.Track, x.Section)).ToHashSet();
        foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.ArpeggioRhythm && laid.Contains((x.Track, x.Section))))
        {
            if (!song.Song.Notes!.TryGetValue(entry.Track, out var all))
                continue;
            var rhythm = (ArpeggioRhythm)entry.Value!;
            foreach (var (span, index) in song.Map.Sections.Select((x, i) => (x, i)).Where(x => x.x.SectionId == entry.Section))
            {
                // a solo's part plays its solo instead, as the solos lay it later
                if (song.Solos.ContainsKey(index))
                    continue;
                double[] bounds = [span.Start, ..song.ChordChanges.Where(x => x > span.Start + 1e-6 && x < span.End - 1e-6), span.End];
                foreach (var (from, to) in bounds.Zip(bounds.Skip(1)))
                {
                    var notes = all.Where(x => x.Position >= from - 1e-6 && x.Position < to - 1e-6 && x.Value.Pitches.Length == 1
                                               && x.Value.State.GetStateValue(CompositionStateKinds.Arpeggio).Value != 0).ToArray();
                    if (notes.Length > 0)
                        yield return (rhythm, from, to, notes, song.Seed, span.Meter.BarDuration);
                }
            }
        }
    }

    private static CorpusSong[] Ballads(int count) => TestCorpus.InParallel(Enumerable.Range(0, count), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("ballad"))));

    /// <summary>A ballad of a corpus's seed, traced, with the stages named left out.</summary>
    private static CorpusSong Ballad(int seed, params string[] skipped)
    {
        using var trace = Core.Events.StateTrace.Start(explains: false);
        var song = SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), new SongOverrides(Genre: GenrePresets.Genre("ballad")), skipped.ToHashSet(), CancellationToken.None);
        return new CorpusSong(seed, TestCorpus.SongSeed(seed), song, [..trace.Entries]);
    }

    /// <summary>
    ///     A rule: a run's notes begin at its chord's start, its first in the chord's first half; and a calibration: a pass
    ///     strikes each of its chord's notes once as the broken pulse lays it, its notes repeating a pitch, which the
    ///     articulations leave out, as a voicing gives fewer notes than it was laid for, few (measured over 64 ballads with
    ///     the articulations and without: 521 chords run or split, see the printed share).
    /// </summary>
    [Test]
    public async Task ARun_BeginsAtItsChordsStart_AndAPassStrikesItsNotesOnce()
    {
        var chords = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Chords(Ballad(seed)).ToArray()).SelectMany(x => x).ToArray();
        foreach (var (rhythm, from, to, notes, seed, _) in chords.Where(x => x.Rhythm == ArpeggioRhythm.Run && x.Notes.Length > 1))
            await Assert.That(notes[0].Position).IsLessThan(from + 1e-6 + (to - from) / 2).Because($"seed {seed} at {from}");

        // the same songs' passes as laid, before the articulations leave a repeated pitch out
        var laid = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Chords(Ballad(seed, "Articulation")).ToArray()).SelectMany(x => x)
            .Select(x => x.Notes.Where(n => n.Value.State.GetStateValue(CompositionStateKinds.ArpeggioPass) != 0).Select(n => n.Value.Pitches[0]).ToArray()).ToArray();
        var (notesLaid, repeats) = (laid.Sum(x => x.Length), laid.Sum(x => x.Length - x.Distinct().Count()));

        Console.WriteLine($"{chords.Length} chords run or split, {chords.Count(x => x.Rhythm == ArpeggioRhythm.Run)} run; of {notesLaid} notes laid in passes, {repeats / (double)Math.Max(1, notesLaid):P1} repeating a pitch, left out");
        await Assert.That(chords.Length).IsGreaterThan(50);
        await Assert.That(repeats / (double)Math.Max(1, notesLaid)).IsLessThan(0.1);
    }

    /// <summary>
    ///     A calibration, and the report: of the chords a part runs up, those whose run ends past their middle, and the
    ///     notes of runs and splits sounding to their chord's change, let ring (measured over 64 ballads and 128 songs: 560
    ///     chords run, 69% past their middle, a chord twice the section's usual length's run ending before it; 100% ringing).
    /// </summary>
    [Test]
    public async Task ARun_EndsPastItsChordsMiddle_AndRings()
    {
        var chords = Ballads(64).Concat(TestCorpus.Stream(128)).SelectMany(Chords).ToArray();
        var runs = chords.Where(x => x.Rhythm == ArpeggioRhythm.Run && x.Notes.Length > 1).ToArray();
        var past = runs.Count(x => x.Notes[^1].Position >= x.From + (x.To - x.From) / 2 - 1e-6) / (double)Math.Max(1, runs.Length);
        var notes = chords.SelectMany(x => x.Notes.Select(n => (n, x.To, x.Bar))).ToArray();
        var ringing = notes.Count(x => x.n.Position + x.n.Value.Duration >= Math.Min(x.To, x.n.Position + x.Bar) - 0.26) / (double)Math.Max(1, notes.Length);

        Console.WriteLine($"{runs.Length} chords run, {past:P0} past their middle; {chords.Length - runs.Length} split or a note alone; {notes.Length} notes, {ringing:P0} sounding to their change or near it");
        await Assert.That(runs.Length).IsGreaterThan(30);
        // seen 81% and 86% past their middle, 100% and 99% ringing, at offsets 0 and a million
        await Assert.That(past).IsGreaterThan(0.5);
        await Assert.That(ringing).IsGreaterThan(0.5);
    }
}

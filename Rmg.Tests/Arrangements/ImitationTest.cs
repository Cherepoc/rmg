using Rmg.Core.Events;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>Imitation (<see cref="LineDoubling.ImitationChance" />): the counter-melody taking the melody's phrase a bar later.</summary>
public sealed class ImitationTest
{
    /// <summary>
    ///     In a section Chamber's counter-melody imitates, its notes start where the melody's did a bar before, none in the
    ///     section's first bar; the songs' own imitate nothing.
    /// </summary>
    [Test]
    public async Task AnImitation_PlaysTheMelodysRhythmABarLater()
    {
        var genre = GenrePresets.With("chamber", GenreChoices.Doubling, ("imitation", 1));
        var (sections, matched, notes) = (0, 0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.Imitation))
        {
            sections++;
            var (index, _, bars) = ((int, TrackRole, int))entry.Value!;
            // every stretch played as the appearance, by its place among the song's plays, an intro of entries' window
            // as the first section among them, as the stage imitates them
            foreach (var span in song.Map.Plays.Where(x => x.Index == index && !x.IsEnding).Select(x => x.Span))
            {
                var bar = bars * span.Meter.BarDuration;
                var melody = song.Song.Notes![song.Track(TrackRole.Melody)].Where(x => x.Position >= span.Start && x.Position < span.End).Select(x => Math.Round(x.Position, 3)).ToHashSet();
                // and none in the section's first bars, before its leader's first bar is answered, not the section before's tail
                await Assert.That(song.Song.Notes![song.Track(TrackRole.CounterMelody)].Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.Start + bar - 1e-9
                                                                                               && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) > 0)).IsEmpty()
                    .Because($"seed {song.Seed}, section {index}");
                foreach (var note in song.Song.Notes![song.Track(TrackRole.CounterMelody)].Where(x => x.Position >= span.Start + bar && x.Position < span.End - 1e-9
                                                                                                    && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) > 0))
                {
                    notes++;
                    matched += melody.Contains(Math.Round(note.Position - bar, 3)) ? 1 : 0;
                }
            }
        }

        Console.WriteLine($"{sections} sections imitating, {matched} of {notes} notes a bar after the melody's");
        await Assert.That(sections).IsGreaterThan(5);
        // seen 100% of some 12,000 notes at offsets 0 and a million
        await Assert.That(matched / (double)notes).IsGreaterThan(0.8);
        await Assert.That(TestCorpus.Range(32).Any(x => x.Trace.Any(t => t.Point == TracePoints.Imitation))).IsFalse();
    }

    /// <summary>
    ///     An imitation's notes rub against the melody playing on, a second or a seventh from its note, seldom: the melody's
    ///     passing notes heard a bar later over another chord bend to its chord.
    /// </summary>
    [Test]
    public async Task AnImitation_SeldomRubsAgainstTheMelody()
    {
        var genre = GenrePresets.With("chamber", GenreChoices.Doubling, ("imitation", 1));
        var (notes, rubbing) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            // the appearances imitated, by their places, which a section's other appearances need not be
            var imitated = song.Trace.Where(x => x.Point == TracePoints.Imitation).Select(x => (((int Index, TrackRole, int))x.Value!).Index).ToHashSet();
            if (imitated.Count == 0)
                continue;
            var melody = song.Song.Notes![song.Track(TrackRole.Melody)].ToArray();
            foreach (var note in song.Song.Notes![song.Track(TrackRole.CounterMelody)].Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Doubled) > 0
                                                                                                && song.Map.PlayingAt(x.Position) is { } play && imitated.Contains(play.Index)))
            {
                var at = Array.FindLastIndex(melody, x => x.Position <= note.Position + 1e-9);
                if (at < 0 || melody[at].Position + melody[at].Value.Duration <= note.Position + 1e-9)
                    continue;
                notes++;
                rubbing += ((melody[at].Value.Pitches[0] - note.Value.Pitches[0]) % 12 + 12) % 12 is 1 or 2 or 10 or 11 ? 1 : 0;
            }
        }

        // against the mechanism breaking (measured: 1.6% to 2.3% of the notes at offsets 0 and a million, 16% to 18% before they bent)
        Console.WriteLine($"{rubbing} of {notes} imitated notes a second or a seventh from the melody's");
        await Assert.That(notes).IsGreaterThan(500);
        await Assert.That(rubbing / (double)notes).IsLessThan(0.08);
    }

    /// <summary>
    ///     An imitated note rests where its source rests a delay before: a calling verse's melody resting in its phrases'
    ///     second halves, the counter-melody imitating it plays nothing of them a bar later, its copy made from the melody
    ///     as call and response left it.
    /// </summary>
    [Test]
    public async Task AnImitation_RestsWhereItsSourceRestedABarBefore()
    {
        var genre = GenrePresets.With("blues", (GenreChoices.CallAndResponse, [("sections", 1)]), (GenreChoices.Doubling, [("imitation", 1)]));
        var (rests, copies) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var calling = song.Trace.Where(t => t.Point == TracePoints.CallAndResponse && (bool)t.Value!).Select(t => t.Section).ToHashSet();
            var imitated = song.Trace.Where(x => x.Point == TracePoints.Imitation).Select(x => (((int Index, TrackRole, int Bars))x.Value!)).ToArray();
            if (imitated.Length == 0)
                continue;
            var notes = song.Song.Notes!;
            static bool Sounds(TimelineItem<RealizedNote> note) => note.Value.State.GetStateValue(CompositionStateKinds.Walk) == 0;
            var melody = notes[song.Track(TrackRole.Melody)];
            var counter = notes[song.Track(TrackRole.CounterMelody)].Where(x => Sounds(x) && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == (int)TrackRole.Melody + 1).ToArray();
            foreach (var (index, _, bars) in imitated)
            foreach (var span in song.Map.Plays.Where(x => x.Index == index && !x.IsEnding && calling.Contains(x.Span.SectionId)).Select(x => x.Span))
            {
                var delay = bars * span.Meter.BarDuration;
                // a phrase's second half the melody rests in, but for its walk
                foreach (var (_, start, end) in span.Phrases)
                {
                    var half = start + span.Meter.PhraseBars / 2 * span.Meter.BarDuration;
                    if (melody.Any(x => Sounds(x) && x.IsWithin(half, end)) || !melody.Any(x => x.IsWithin(start, half)))
                        continue;
                    rests++;
                    // within the appearance, as the stage copies nothing of it into the next, which may double the melody itself
                    var late = counter.Where(x => x.Position >= half + delay - 1e-9 && x.Position < Math.Min(end + delay, span.End) - 1e-9).ToArray();
                    copies += late.Length;
                    await Assert.That(late).IsEmpty().Because($"seed {song.Seed}, section {index} at {half}: the melody rests, its imitation plays at {string.Join(" ", late.Select(x => x.Position))}");
                }
            }
        }

        Console.WriteLine($"{rests} halves the melody rests in under an imitation, {copies} imitated notes in them a bar later");
        await Assert.That(rests).IsGreaterThan(10);
    }
}

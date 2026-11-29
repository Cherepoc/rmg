using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>Call and response (<see cref="CallAndResponse" />): a verse's melody singing its phrases' first halves, a part answering in their second.</summary>
public sealed class CallAndResponseTest
{
    [Test]
    public async Task ACalledPhrase_IsAlwaysAnswered_ByTheRiffOrTheCounterMelody_RestingInItsFirstHalf()
    {
        var (phrases, cut, byCounter) = (0, 0, 0);
        var blues = GenrePresets.Genre("blues");
        // the same songs never calling, whose melody sings where the calling song's was cut
        var never = new Genre(blues.Choices.SetItem(GenreChoices.CallAndResponse.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("sections", new ByConvention(0, 0, 0))));
        foreach (var (song, uncut) in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => (TestCorpus.Get(seed, new SongOverrides(Genre: blues)), TestCorpus.Get(seed, new SongOverrides(Genre: never)))))
        {
            var calling = song.Trace.Where(t => t.Point == TracePoints.CallAndResponse && (bool)t.Value!).Select(t => t.Section).ToHashSet();
            var notes = song.Song.Notes!;
            var melody = notes[song.Track(TrackRole.Melody)];
            var answerers = new[] { TrackRole.Riff, TrackRole.CounterMelody }.Select(x => notes.GetValueOrDefault(song.Track(x))).ToArray();
            // every stretch played as a calling verse, an intro of entries' window played as the verse it opens among them, as
            // the stage walks them
            foreach (var span in song.PlayedSpans.Where(x => calling.Contains(x.SectionId) && !song.IsSolo(x)))
            foreach (var (_, start, end) in span.Phrases)
            {
                phrases++;
                var half = start + span.Meter.PhraseBars / 2 * span.Meter.BarDuration;
                // a phrase cut, its melody singing in the second half in the song never calling and not in this one, but its
                // walk into the next section
                bool Late(Rmg.Core.Events.EventTimeline<RealizedNote> line) =>
                    line.Any(x => x.IsWithin(half, end) && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0 && x.Value.State.GetStateValue(CompositionStateKinds.Walk) == 0);
                if (Late(melody) || !Late(uncut.Song.Notes![uncut.Track(TrackRole.Melody)]))
                    continue;
                cut++;
                // answered by the first part playing in its second half, which rests in the first, but for a song's first
                // note, which a song otherwise silent brings in on its first beat (SilentStart)
                var answerer = answerers.FirstOrDefault(x => x?.Any(n => n.IsWithin(half, end)) == true);
                await Assert.That(answerer).IsNotNull().Because($"seed {song.Seed} at {start}: {string.Join(" ", notes.Where(x => x.Value.Any(n => n.IsWithin(half, end))).Select(x => song.Song.TrackDefinitions[x.Key].Role))}; intro {song.Map.Intro.Kind} origin {song.Origin}; riff {notes.GetValueOrDefault(song.Track(TrackRole.Riff))?.Count}, counter {notes.GetValueOrDefault(song.Track(TrackRole.CounterMelody))?.Count}");
                await Assert.That(answerer!.Count(x => x.IsWithin(start, half) && x.Position > 1e-9)).IsEqualTo(0).Because($"seed {song.Seed} at {start}");
                byCounter += answerer == answerers[1] ? 1 : 0;
            }
        }

        Console.WriteLine($"{phrases} phrases of calling verses: {cut} cut and answered, {byCounter} by the counter-melody");
        // seen 143 of 353 and 162 of 363 phrases at offsets 0 and a million
        await Assert.That(cut).IsGreaterThan(10);
    }

    /// <summary>
    ///     A counter-melody doubling the melody in a calling appearance answers none of it, as the doubling planned it: a part
    ///     playing another's line has no answer of its own, so a phrase there is cut only where the riff answers it. Chamber,
    ///     which plays no riff, cuts none, and Chamber given a riff cuts those its riff answers.
    /// </summary>
    [Test]
    public async Task APartDoublingTheMelody_AnswersNoneOfIt()
    {
        var calls = GenrePresets.With("chamber", (GenreChoices.CallAndResponse, [("sections", 1)]), (GenreChoices.Doubling, [("harmony", 1)]));
        var never = GenrePresets.With("chamber", (GenreChoices.CallAndResponse, [("sections", 0)]), (GenreChoices.Doubling, [("harmony", 1)]));
        var withRiff = ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.Riff, true).Add(TrackRole.CounterMelody, true);
        foreach (var parts in new[] { null, withRiff })
        {
            var (appearances, phrases) = (0, 0);
            foreach (var (song, uncut) in TestCorpus.Streamed(Enumerable.Range(0, 64),
                         seed => (TestCorpus.Get(seed, new SongOverrides(Genre: calls, Parts: parts)), TestCorpus.Get(seed, new SongOverrides(Genre: never, Parts: parts)))))
            {
                var calling = song.Trace.Where(t => t.Point == TracePoints.CallAndResponse && (bool)t.Value!).Select(t => t.Section).ToHashSet();
                var notes = song.Song.Notes!;
                if (notes.GetValueOrDefault(song.Track(TrackRole.CounterMelody)) is not { } counter)
                    continue;
                var riff = notes.GetValueOrDefault(song.Track(TrackRole.Riff));
                foreach (var span in song.PlayedSpans.Where(x => calling.Contains(x.SectionId) && !song.IsSolo(x)))
                {
                    // the counter-melody playing the melody's line there, its copy of it
                    if (!counter.Any(x => x.IsWithin(span.Start, span.End) && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == (int)TrackRole.Melody + 1))
                        continue;
                    appearances++;
                    foreach (var (_, start, end) in span.Phrases)
                    {
                        var half = start + span.Meter.PhraseBars / 2 * span.Meter.BarDuration;
                        bool Late(Rmg.Core.Events.EventTimeline<RealizedNote> line) =>
                            line.Any(x => x.IsWithin(half, end) && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0 && x.Value.State.GetStateValue(CompositionStateKinds.Walk) == 0);
                        if (Late(notes[song.Track(TrackRole.Melody)]) || !Late(uncut.Song.Notes![uncut.Track(TrackRole.Melody)]))
                            continue;
                        phrases++;
                        await Assert.That(riff?.Any(x => x.IsWithin(half, end)) == true).IsTrue().Because($"seed {song.Seed} at {start}: a phrase cut with no riff to answer it");
                    }
                }
            }

            Console.WriteLine($"{(parts is null ? "Chamber" : "Chamber with a riff")}: {appearances} calling appearances whose counter-melody doubles the melody, {phrases} phrases of them cut");
            await Assert.That(appearances).IsGreaterThan(10);
            // seen 1,657 and 1,487 phrases cut with a riff, none without one, at offsets 0 and a million
            if (parts is not null)
                await Assert.That(phrases).IsGreaterThan(0);
        }
    }
}

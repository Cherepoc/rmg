using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Chords;

/// <summary>
///     A passing chord: the next chord's dominant, the next a semitone above or below, its tritone substitute or a
///     half-diminished chord a semitone below it, over the second half of a chord a bar long, never in a plain song.
/// </summary>
public sealed class PassingChordTest
{
    /// <summary>
    ///     Every section's chords as it records them, and an appearance's that plays a variant of its own: where they start,
    ///     their roots, and which of them pass.
    /// </summary>
    private static IEnumerable<(HarmonicRhythm Rhythm, ImmutableArray<int> Progression)> Sections(CorpusSong song)
    {
        // joined by their section, or their appearance, as each records its own
        static IEnumerable<(HarmonicRhythm, ImmutableArray<int>)> Joined<T>(IEnumerable<StateTraceEntry> trace, Func<StateTraceEntry, T> by) where T : notnull
        {
            var progressions = trace.Where(x => x.Point == TracePoints.Progression).GroupBy(by).ToDictionary(x => x.Key, x => (ImmutableArray<int>)x.Last().Value!);
            return trace.Where(x => x.Point == TracePoints.HarmonicRhythm).GroupBy(by).Select(x => ((HarmonicRhythm)x.Last().Value!, progressions[x.Key]));
        }

        return Joined(song.Trace, x => x.Section).Concat(Joined(song.VariantTrace, x => x.Appearance!.Value));
    }

    [Test]
    public async Task APassingChord_IsTheNextsDominant_OrTheNextASemitoneAway_HalfwayThroughAChordABarLong()
    {
        var passing = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("jazz")))))
        foreach (var (rhythm, progression) in Sections(song))
        {
            await Assert.That(progression.Length).IsEqualTo(rhythm.Count);
            foreach (var at in rhythm.Passing)
            {
                passing++;
                var chord = rhythm.Changes.IndexOf(at);
                await Assert.That(((progression[chord] - progression[chord + 1] - 4) % 7 + 7) % 7 == 0 || progression[chord] == progression[chord + 1]).IsTrue();
                var length = rhythm.LengthOf(chord - 1) + rhythm.LengthOf(chord);
                await Assert.That(length).IsGreaterThanOrEqualTo(rhythm.Meter.BarDuration - 1e-9);
                // on the group's start nearest the chord's middle
                await Assert.That(at).IsEqualTo(rhythm.Meter.NearestGroupStart(rhythm.Changes[chord - 1] + length / 2)).Within(1e-9);
            }
        }

        await Assert.That(passing).IsGreaterThan(10);
    }

    [Test]
    public async Task AChromaticPassingChord_SoundsTheNextASemitoneAboveOrBelow_AHalfDiminishedOneOnlyBelow()
    {
        var wild = new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Progression, 0.9)), Genre: GenrePresets.Genre("jazz"));
        var (above, below) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, wild)))
        {
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            // a chord as a pitched note struck where it starts has it, its section's home among its state; none where none is
            var struck = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack).SelectMany(x => x.Value)
                .GroupBy(x => Math.Round(x.Position, 6)).ToDictionary(x => x.Key, x => x.First().Value.State);
            ChordContext? Chord(double position) => struck.TryGetValue(Math.Round(position, 6), out var state) ? Rmg.Core.Composition.Realizer.GetChord(state).Chord : null;
            // but where a section planes, its chords moved apart by semitones of their own, as each appearance plays it
            var changes = song.ChordChanges;
            for (var i = 0; i + 1 < changes.Length; i++)
            {
                var shift = common.GetEffectiveStateMapAt(changes[i]).GetStateValue(Rmg.Core.Events.StateKinds.ChordShift);
                // an intro planing as the section it plays as does
                if (shift is not (1 or -1) || song.Map.PlayingAt(changes[i]) is { } play && song.EntryAt(TracePoints.Planing, play.Index)?.Value is not null)
                    continue;
                // and an intro's last, a quote cut off before the chord it passes to, the first section starting over
                if (changes[i] < song.Map.Origin - 1e-9 && changes[i + 1] >= song.Map.Origin - 1e-9)
                    continue;
                if (Chord(changes[i]) is not { } chord || Chord(changes[i + 1]) is not { } next)
                    continue;
                (above, below) = shift == 1 ? (above + 1, below) : (above, below + 1);
                await Assert.That(((chord.GetPitch(0) - next.GetPitch(0)) % 12 + 12) % 12).IsEqualTo((shift % 12 + 12) % 12).Because($"seed {song.Seed} at {changes[i]}");
                // a diminished fifth over its root a semitone below alone, the half-diminished's, where the next has none; a
                // chromatic chord moving a half-diminished one has it too, from above
                static bool Diminished(ChordContext x) => ((x.GetPitch(4) - x.GetPitch(0)) % 12 + 12) % 12 == 6;
                if (Diminished(chord) && !Diminished(next))
                    await Assert.That(shift).IsEqualTo(-1).Because($"seed {song.Seed} at {changes[i]}");
            }
        }

        Console.WriteLine($"passing a semitone above {above}, below {below}");
        // seen 457 to 1219 above and 189 to 336 below over 64 songs (offsets 0, 20793000000 and 20794000000, the last 3 below
        // over 16)
        await Assert.That(above).IsGreaterThan(5);
        await Assert.That(below).IsGreaterThan(5);
    }

    [Test]
    public async Task ThePlainestSongs_PassNoChord()
    {
        var plain = new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Progression, 0)), Genre: GenrePresets.Genre("jazz"));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, plain)))
            await Assert.That(Sections(song).All(x => x.Rhythm.Passing.IsEmpty)).IsTrue();
    }
}

using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;

namespace Rmg.Tests.Chords;

/// <summary>
///     How often the sections' chords change: the spans drawn, by the sections' energy, and how often a pitched note sounds
///     on across a change of chord, playing over the new chord what it chose for the old.
/// </summary>
public sealed class HarmonicRhythmReportTest
{
    [Test]
    public async Task EverySection_ChangesItsChordsWhereItsSpanSays()
    {
        foreach (var song in TestCorpus.Stream(16))
        {
            var bars = song.Trace.Concat(song.VariantTrace).Where(x => x.Point == TracePoints.HarmonicRhythm).Select(x => ((HarmonicRhythm)x.Value!).Bars).ToArray();
            await Assert.That(bars.All(x => x is 0.5 or 1 or 2)).IsTrue();

            // every change on the start of a group of its section's meter
            var changes = song.ChordChanges;
            await Assert.That(changes.All(x => Math.Abs(song.Map.MeterAt(x).NearestGroupStart(song.Map.BeatInBar(x)) - song.Map.BeatInBar(x)) < 1e-9)).IsTrue().Because($"seed {song.Seed}");

            var gaps = changes.Zip(changes.Skip(1), (a, b) => b - a).ToArray();
            await Assert.That(gaps.All(x => x > 0)).IsTrue();

            // and its pattern's chord at every span drawn from each of its patterns' starts, passing chords between, the
            // chord's number from its pattern's first, 1; a section's first chord going on from an intro made of it, as one
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            // each appearance's as it plays it, its own variant's or its section's
            foreach (var (span, index) in song.Map.Sections.Select((x, i) => (x, i)))
            {
                var rhythm = (HarmonicRhythm)song.EntriesAt(TracePoints.HarmonicRhythm, index).Last().Value!;
                foreach (var pattern in span.Patterns)
                foreach (var change in rhythm.Changes.Where(x => pattern.Start + x < pattern.End - 1e-9))
                    await Assert.That(common.GetEffectiveStateMapAt(pattern.Start + change).GetStateValue(StateKinds.ChordChange)).IsEqualTo(rhythm.Changes.IndexOf(change) + 1)
                        .Because($"seed {song.Seed} at {pattern.Start + change}");
            }
        }
    }

    [Test]
    public async Task TheChordsAndTheBass_StrikeMostChanges_InTheirRange()
    {
        var (played, struck) = (0, 0);
        foreach (var song in TestCorpus.Stream(64))
        foreach (var track in new[] { song.Track(TrackRole.Chords), song.Track(TrackRole.Bass) })
        {
            var notes = song.Song.Notes![track];
            // each note's range as it is played, an instrument's its section switches it to, raised by the octaves a solo of its
            // plays up (CompositionStateKinds.LineRaise)
            foreach (var note in notes)
            {
                var (low, high) = TestCorpus.RangeAsPlayed(song, track, note);
                var raise = note.Value.State.GetStateValue(CompositionStateKinds.LineRaise) * 12;
                await Assert.That(note.Value.Pitches.All(p => p >= low + raise - 12 && p <= high + raise + 12)).IsTrue()
                    .Because($"seed {song.Seed}, track {track} at {note.Position}: {string.Join(" ", note.Value.Pitches)} in {low}-{high}");
            }

            var onsets = notes.Select(x => Math.Round(x.Position, 6)).ToHashSet();
            var through = song.ChordChanges.Where(x => x > notes[0].Position && x < notes[^1].Position).ToArray();
            (played, struck) = (played + through.Length, struck + through.Count(x => onsets.Contains(Math.Round(x, 6))));
        }

        Console.WriteLine($"changes struck {struck / (double)played:P1}");
        // seen 79% to 80% over three corpora's 64 songs
        await Assert.That(struck / (double)played).IsGreaterThan(0.7);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var sections = new List<(double Span, double Energy)>();
        // the progressions of four chords or more, and those holding their home over the first two
        var (longer, heldHome) = (0, 0);
        var notes = new Dictionary<int, (int All, int Crossing)>();
        var struckChanges = new Dictionary<int, (int All, int Struck)>();
        foreach (var song in TestCorpus.Stream(256))
        {
            var energies = song.Trace.Where(x => x.Point == TracePoints.SectionEnergy)
                .ToDictionary(x => x.Section, x => ((SectionEnergyTrace)x.Value!).Energy);
            sections.AddRange(song.Trace.Where(x => x.Point == TracePoints.HarmonicRhythm)
                .Select(x => (((HarmonicRhythm)x.Value!).Bars, energies[x.Section])));

            foreach (var progression in song.Trace.Where(x => x.Point == TracePoints.Progression).Select(x => (ImmutableArray<int>)x.Value!).Where(x => x.Length >= 4))
            {
                longer++;
                heldHome += progression[1] == progression[0] ? 1 : 0;
            }

            var changes = song.ChordChanges;
            foreach (var track in new[] { song.Track(TrackRole.Chords), song.Track(TrackRole.Bass) })
            {
                var onsets = song.Song.Notes![track].Select(x => Math.Round(x.Position, 6)).ToHashSet();
                // the changes the track plays through, from its first note to its last
                var played = changes.Where(x => x > song.Song.Notes[track][0].Position && x < song.Song.Notes[track][^1].Position).ToArray();
                var (all, struck) = struckChanges.GetValueOrDefault(track);
                struckChanges[track] = (all + played.Length, struck + played.Count(x => onsets.Contains(Math.Round(x, 6))));
            }
            foreach (var track in new[] { song.Track(TrackRole.Chords), song.Track(TrackRole.Bass), song.Track(TrackRole.Melody) })
            foreach (var note in song.Song.Notes![track])
            {
                var end = note.Position + note.Value.Duration;
                var (all, crossing) = notes.GetValueOrDefault(track);
                notes[track] = (all + 1, crossing + (changes.Any(x => x > note.Position + 1e-9 && x < end - 1e-9) ? 1 : 0));
            }
        }

        foreach (var span in sections.GroupBy(x => x.Span).OrderBy(x => x.Key))
            Console.WriteLine($"span {span.Key}: {span.Count()} sections ({span.Count() / (double)sections.Count:P0}), energy {span.Average(x => x.Energy):F2} on average");
        Console.WriteLine($"of {longer} progressions of four chords or more, {heldHome / (double)longer:P1} holding the home over the first two");
        foreach (var (track, (all, struck)) in struckChanges)
            Console.WriteLine($"track {track} strikes {struck / (double)all:P1} of {all} changes of chord it plays through");
        foreach (var (track, (all, crossing)) in notes)
            Console.WriteLine($"track {track}'s notes sounding across a change: {crossing / (double)all:P1} of {all}");
        await Task.CompletedTask;
    }
}

using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Rendering;

/// <summary>A riff in power chords: every note with its perfect fifth over it, whatever the scale, and no twin.</summary>
public sealed class PowerChordRiffTest
{
    [Test]
    public async Task ARiffInPowerChords_PlaysItsFifthOverEveryNote_AndNoTwin()
    {
        int notes = 0, fifths = 0, twinNotes = 0, sections = 0, landings = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("rock")))))
        {
            // a section that neither chugs nor drones, whose riff plays in power chords throughout (Chugs for one that chugs; one
            // that drones plays single notes over its open string, seeds 15, 19, 25, 39, 44, 62 and 63 at offset 20805000000)
            var held = song.Trace.Where(x => x.Point is TracePoints.Chugs or TracePoints.Drone && (bool)x.Value!).Select(x => x.Section).ToHashSet();
            var power = song.Trace.Where(x => x.Point == TracePoints.RiffPowerChords && (bool)x.Value! && !held.Contains(x.Section)).Select(x => x.Section).ToHashSet();
            foreach (var span in song.Map.Sections.Where(x => power.Contains(x.SectionId)))
            {
                sections++;
                var riff = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Riff))?.Where(x => x.Position >= span.Start && x.Position < span.End).ToArray() ?? [];
                foreach (var note in riff)
                {
                    notes++;
                    // a fifth by its pitch classes, over its root or an octave down under it
                    fifths += note.Value.Pitches.Any(p => note.Value.Pitches.Any(q => ((q - p) % 12 + 12) % 12 == 7)) ? 1 : 0;
                    // a rule: a note in power chords landing on a chord a power chord, its own note's fifth in it, as a guitar hits one with the crash
                    if (note.Value.State.GetStateValue(CompositionStateKinds.LineVoices) > 1 && note.Value.State.GetStateValue(CompositionStateKinds.PowerChord) > 0)
                    {
                        landings++;
                        await Assert.That(note.Value.Pitches.Contains(note.Value.Pitches[0] + 7) || note.Value.Pitches.Contains(note.Value.Pitches[0] - 5)).IsTrue()
                            .Because($"seed {song.Seed} at {note.Position}: {string.Join(",", note.Value.Pitches)}");
                    }
                }
                twinNotes += song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.RiffTwin))?.Count(x => x.Position >= span.Start && x.Position < span.End) ?? 0;
            }
        }

        Console.WriteLine($"the riff's fifth over {fifths} of {notes} notes in {sections} sections in power chords, {landings} landings on a chord");
        await Assert.That(sections).IsGreaterThan(5);
        await Assert.That(landings).IsGreaterThan(10);
        // a note at the top of its range taking its fifth an octave down, its landing on a chord a power chord too
        // (LineChords.Riff), a fifth told by its pitch classes: 96% over these songs at offsets 0 and a million with a droning
        // section's single notes among them, every note without them (8,001 at offset 0 and 6,457 at 20805000000)
        await Assert.That(fifths).IsEqualTo(notes);
        await Assert.That(twinNotes).IsEqualTo(0);
    }

    [Test]
    public async Task AChuggingRiff_SitsOnItsPedal_ItsAccentsFree_InChordsWhereItIsSlow_AndOnItsAccentsWhereItIsFast()
    {
        int pedal = 0, weak = 0, slowNotes = 0, slowChords = 0, fastOffAccents = 0, fastChordsOffAccents = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("djent")))))
        {
            var chugs = song.Trace.Where(x => x.Point == TracePoints.Chugs && (bool)x.Value!).Select(x => x.Section).ToHashSet();
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            foreach (var span in song.Map.Sections.Where(x => chugs.Contains(x.SectionId) && !song.IsSolo(x)))
            {
                var riff = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Riff))?.Where(x => x.Position >= span.Start && x.Position < span.End).ToArray() ?? [];
                if (riff.Length == 0)
                    continue;
                // its notes a beat over the patterns it plays in, as a texture may rest it in others
                var patterns = Enumerable.Range(0, (int)Math.Ceiling(span.Duration / span.Meter.PatternDuration - 1e-9))
                    .Select(p => (Start: span.Start + p * span.Meter.PatternDuration, End: Math.Min(span.Start + (p + 1) * span.Meter.PatternDuration, span.End)))
                    .Where(p => riff.Any(x => x.Position >= p.Start - 1e-9 && x.Position < p.End - 1e-9)).ToArray();
                var fast = riff.Length / patterns.Sum(p => p.End - p.Start) >= Chugs.FastNotes;
                foreach (var note in riff)
                {
                    var accent = note.Value.State.GetStateValue(CompositionStateKinds.BeatRank) == 0;
                    var chord = note.Value.Pitches.Length > 1;
                    if (!accent)
                    {
                        weak++;
                        var root = Realizer.GetChord(common.GetEffectiveStateMapAt(note.Position)).Chord.Root;
                        pedal += ((note.Value.Pitches.Min() - root) % 12 + 12) % 12 == 0 ? 1 : 0;
                    }
                    if (!fast)
                        (slowNotes, slowChords) = (slowNotes + 1, slowChords + (chord ? 1 : 0));
                    else if (!accent)
                        (fastOffAccents, fastChordsOffAccents) = (fastOffAccents + 1, fastChordsOffAccents + (chord ? 1 : 0));
                }
            }
        }

        Console.WriteLine($"off the accents on the pedal {pedal / (double)weak:P0}; slow notes in chords {slowChords / (double)Math.Max(1, slowNotes):P0} of {slowNotes}; fast notes off the accents in chords {fastChordsOffAccents / (double)Math.Max(1, fastOffAccents):P0} of {fastOffAccents}");
        await Assert.That(slowNotes).IsGreaterThan(50);
        await Assert.That(fastOffAccents).IsGreaterThan(50);
        // the pedal its share, the rest by its scale; a slow chug's every note a chord, but where the range has no room; a
        // fast one's single notes off its accents (measured: the pedal 59% to 68%, slow
        // notes in chords 87%, fast ones off the accents 1% to 2%, at offsets 0 and a million)
        await Assert.That(pedal / (double)weak).IsBetween(0.5, 0.85);
        await Assert.That(slowChords / (double)Math.Max(1, slowNotes)).IsGreaterThan(0.75);
        await Assert.That(fastChordsOffAccents / (double)Math.Max(1, fastOffAccents)).IsLessThan(0.1);
    }
}

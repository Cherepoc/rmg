using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;

namespace Rmg.Tests.Arrangements;

public sealed class RhythmPartTest
{
    // the songs with a rhythm part that plays: one whose patterns came out empty where its sections let it play has no notes
    private static bool Plays(CorpusSong song) => !song.Absent.Contains(TrackRole.Rhythm) && song.Song.Notes!.ContainsKey(song.Song.Track(TrackRole.Rhythm));

    [Test]
    public async Task TheRhythmPart_PlaysTheChordsInASoundOfItsOwn_AsTheChordsPlayThem()
    {
        var songs = TestCorpus.Range(64).Select(TestCorpus.Unchosen).Where(Plays).ToArray();
        var (checkedChords, together, driven) = (0, 0, 0);
        foreach (var song in songs)
        {
            var rhythm = (PitchInstrumentTrack)song.Song.TrackDefinitions[song.Song.Track(TrackRole.Rhythm)];
            var chords = (PitchInstrumentTrack)song.Song.TrackDefinitions[song.Song.Track(TrackRole.Chords)];
            await Assert.That(rhythm.InstrumentCode).IsNotEqualTo(chords.InstrumentCode);
            // and wherever the two strike together, in the program each plays there, as a section may switch a part's; but
            // in a heavy section's louder appearances, which drive every clean guitar to one program, the chords' and the
            // rhythm part's alike (SectionForm.Draw)
            var heavy = song.Trace.Single(t => t.Point == TracePoints.HeavyAppearances).Value is System.Collections.Immutable.ImmutableArray<int> indices ? indices.ToHashSet() : [];
            var chordsAt = song.Song.Notes![song.Song.Track(TrackRole.Chords)].ToLookup(x => Math.Round(x.Position, 6), x => InstrumentsOverTime.ProgramOf(x.Value.State, chords.InstrumentCode));
            foreach (var note in song.Song.Notes![song.Song.Track(TrackRole.Rhythm)].Where(x => chordsAt.Contains(Math.Round(x.Position, 6))))
            {
                var program = InstrumentsOverTime.ProgramOf(note.Value.State, rhythm.InstrumentCode);
                together++;
                if (song.Map.PlayingAt(note.Position) is { Index: var index } && heavy.Contains(index) && SectionForm.HeavyPrograms.Contains(program))
                {
                    driven += chordsAt[Math.Round(note.Position, 6)].Contains(program) ? 1 : 0;
                    continue;
                }

                await Assert.That(chordsAt[Math.Round(note.Position, 6)]).DoesNotContain(program).Because($"seed {song.Seed} at {note.Position}: both on {program}");
            }

            // whole chords, but where broken or soloing, of the chord's notes, a power chord's fifth too
            var whole = song.Song.Notes![song.Song.Track(TrackRole.Rhythm)]
                .Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Arpeggio).Value == 0 && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0)
                .ToArray();
            await Assert.That(whole.All(x => x.Value.Pitches.Distinct().Count() >= 2)).IsTrue().Because($"seed {song.Seed}");
            foreach (var note in whole)
            {
                var (sounding, _, classes) = Realizer.GetChordNotes(note.Value.State);
                await Assert.That(note.Value.Pitches.All(x => classes.Contains(x.Mod(12)) || (x - sounding.Root).Mod(12) == 7)).IsTrue()
                    .Because($"seed {song.Seed} at {note.Position}: {string.Join(",", note.Value.Pitches)} of {string.Join(",", classes)}");
            }
            checkedChords += whole.Length;
        }

        Console.WriteLine($"{together} rhythm notes struck with the chords, {driven} of them in one driven program with them in a heavy section");
        await Assert.That(songs.Length).IsGreaterThan(10);
        await Assert.That(checkedChords).IsGreaterThan(100);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        // how many songs have it, and in them how many notes a bar it and the chords strike where both play
        var songs = TestCorpus.Range(256);
        var with = songs.Where(Plays).ToArray();
        double PerBar(CorpusSong song, int track) => song.Notes(track).Select(x => x.Position).Distinct().Count() / (song.Map.Sections[^1].End / song.Map.Meter.BarDuration);
        var rhythm = with.Average(x => PerBar(x, x.Track(TrackRole.Rhythm)));
        var chords = with.Average(x => PerBar(x, x.Track(TrackRole.Chords)));
        var programs = with.GroupBy(x => ((PitchInstrumentTrack)x.Song.TrackDefinitions[x.Song.Track(TrackRole.Rhythm)]).InstrumentCode).OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {x.Count()}");
        Console.WriteLine($"  {with.Length} of {songs.Length} songs have a rhythm part; strikes a bar {rhythm:F2} against the chords' {chords:F2}; programs {string.Join(", ", programs)}");
        await Task.CompletedTask;
    }
}

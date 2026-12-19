using Rmg.Core.Composition;
using Rmg.Core.Songs;

namespace Rmg.Tests.Rendering;

/// <summary>
///     A guitar's strum: its chords' strings struck one after another, down on every beat and up off it, in a stroke's time,
///     a full chord's up stroke missing its lowest string; and a piano's roll, upward.
/// </summary>
public sealed class StrumTest
{
    [Test]
    public async Task AGuitarsChord_IsStruckString_ByString_DownOnTheBeat_UpOffIt()
    {
        int strummed = 0, down = 0, rolled = 0, thinned = 0;
        var strokes = new List<(double Length, string Where)>();
        foreach (var song in TestCorpus.Stream(64))
        foreach (var (track, notes) in song.Song.Notes!)
        {
            if (song.Song.TrackDefinitions[track] is not PitchInstrumentTrack part)
                continue;
            var rendered = song.Rendered.Tracks.Where(x => !x.IsPercussionInstrument && !x.IsDouble && x.Role == part.Role).SelectMany(x => x.NoteTimeline).ToArray();
            int Program(RealizedNote note) => InstrumentsOverTime.ProgramOf(note.State, part.InstrumentCode);
            double FromBeat(double position)
            {
                var inBar = song.Map.BeatInBar(position);
                return inBar - song.Map.MeterAt(position).Pulses.Last(x => x <= inBar + 1e-9);
            }

            // the strumming grid, each appearance's, the shortest step between the part's own chords there or from a beat to
            // one, not a walk's into a change, a 16th at the finest
            var grids = notes.Where(x => x.Value.Pitches.Length > 1 && x.Value.State.GetStateValue(CompositionStateKinds.Walk) == 0)
                .GroupBy(x => song.Map.PlayingAt(x.Position)?.Index ?? -1, x => x.Position)
                .ToDictionary(x => x.Key, x => Math.Max(0.25, x.Zip(x.Skip(1), (a, b) => b - a).Concat(x.Select(FromBeat)).Where(d => d > 1e-6).DefaultIfEmpty(0.5).Min()));
            (double Position, double Strum)? previous = null;
            foreach (var note in notes.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Strum) != 0))
            {
                // a roll, upward, on a held chord, an instrument's that rolls rather than strums
                if (!InstrumentTraits.Has(Program(note.Value), InstrumentTrait.Strums))
                {
                    rolled++;
                    await Assert.That(note.Value.State.GetStateValue(CompositionStateKinds.Strum)).IsGreaterThan(0);
                    await Assert.That(note.Value.Duration).IsGreaterThanOrEqualTo(1 - 1e-9);
                    continue;
                }

                var strum = note.Value.State.GetStateValue(CompositionStateKinds.Strum);
                strummed++;
                down += strum > 0 ? 1 : 0;
                // down on every beat, a compound one's too, counted from the beat, and down and up in turn on the strumming grid
                // within the beat: a chord a step after another the other way
                var beat = FromBeat(note.Position);
                var grid = grids.GetValueOrDefault(song.Map.PlayingAt(note.Position)?.Index ?? -1, 0.5);
                if (beat < 1e-6)
                    await Assert.That(strum).IsGreaterThan(0).Because($"seed {song.Seed}, {part.Role} at {note.Position}");
                else if (previous is { } last && Math.Abs(note.Position - last.Position - grid) < 1e-6 && last.Position >= note.Position - beat - 1e-6)
                    await Assert.That(strum > 0).IsNotEqualTo(last.Strum > 0).Because($"seed {song.Seed}, {part.Role} at {note.Position} after {last.Position}, grid {grid}");
                previous = (note.Position, strum);
                // its strings in order from the stroke's first, the last a whole stroke after it
                var strings = rendered.Where(x => Math.Abs(x.Position - Swing(song.Song).Apply(note.Position)) < 1e-6 && note.Value.Pitches.Contains(x.Value.Offset))
                    .OrderBy(x => x.Value.Shift).Select(x => x.Value).ToArray();
                // a full chord's up stroke missing its lowest string
                var struck = strum < 0 && note.Value.Pitches.Length >= Rmg.Core.Rendering.Render.UpStrokeFullest ? note.Value.Pitches.Order().Skip(1).ToArray() : note.Value.Pitches.ToArray();
                if (strum < 0 && note.Value.Pitches.Length >= Rmg.Core.Rendering.Render.UpStrokeFullest)
                {
                    thinned++;
                    await Assert.That(strings.Any(x => x.Offset == note.Value.Pitches.Min() && note.Value.Pitches.Count(p => p == x.Offset) == 1)).IsFalse();
                }
                if (strings.Select(x => x.Offset).Distinct().Count() != struck.Distinct().Count())
                    continue;
                var pitches = strings.Select(x => x.Offset).ToArray();
                await Assert.That(pitches).IsEquivalentTo(strum > 0 ? pitches.Order() : pitches.OrderDescending(), CollectionOrdering.Matching);
                strokes.Add((strings[^1].Shift - strings[0].Shift, $"seed {song.Seed}, {part.Role} at {note.Position}, pitches {string.Join(",", note.Value.Pitches)}"));
            }
        }

        await Assert.That(strummed).IsGreaterThan(500);
        await Assert.That(rolled).IsGreaterThan(8);
        await Assert.That(thinned).IsGreaterThan(20);
        Console.WriteLine($"{down} of {strummed} strummed chords struck down ({down / (double)strummed:P1})");
        await Assert.That(down / (double)strummed).IsBetween(0.3, 0.95);
        // most strokes' strings found and checked, the order and the time of each
        await Assert.That(strokes.Count).IsGreaterThan(strummed / 2);
        await Assert.That(strokes.Where(x => x.Length is not (> 0 and < 0.2)).Select(x => $"{x.Where}: {x.Length}")).IsEmpty();
    }

    private static Swing Swing(Song song) => Rmg.Core.Rendering.Render.GetSwing(song);

    /// <summary>A piano's roll on a chord held a beat or more, in Disco's songs too, which roll and stab, a stab never rolled.</summary>
    [Test]
    public async Task APianosRoll_IsOnAChordHeldABeat_NeverOnAStab()
    {
        var rolled = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre("disco")))))
        foreach (var (track, notes) in song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack))
        foreach (var note in notes.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Strum) != 0
                                              && !InstrumentTraits.Has(InstrumentsOverTime.ProgramOf(x.Value.State, ((PitchInstrumentTrack)song.Song.TrackDefinitions[track]).InstrumentCode), InstrumentTrait.Strums)))
        {
            rolled++;
            await Assert.That(note.Value.Duration).IsGreaterThanOrEqualTo(1 - 1e-9).Because($"seed {song.Seed}, track {track} at {note.Position}");
        }

        await Assert.That(rolled).IsGreaterThan(0);
    }
}

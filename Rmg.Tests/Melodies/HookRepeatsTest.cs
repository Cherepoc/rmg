using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Melodies;

/// <summary>
///     A hooked melody's repeated bars (<c>LinePattern.Hook</c>): each note its letter's first bar's, the same note of its
///     figure, held over the same root, over another bent a semitone or a step to fit, or moved along the scale as far as the
///     root moved where the section's hook moves (<see cref="CompositionStateKinds.LineHookMoves" />); a note placed anew
///     where none fits.
/// </summary>
public sealed class HookRepeatsTest
{
    /// <summary>A repeated hook bar's note against its source, the same note of its letter's first bar.</summary>
    private readonly record struct Repeat(bool OtherRoot, bool Moves, int Pitch, int Source, int Aim);

    /// <summary>
    ///     Every repeated hook bar's note of a song's melody against its source, in every stretch the song plays as a section,
    ///     but a note landing on its chord or approaching the next, which the hook leaves to the landing and the approach.
    /// </summary>
    private static Repeat[] Repeats(CorpusSong song)
    {
        if (!song.Song.Notes!.TryGetValue(song.Track(TrackRole.Melody), out var timeline))
            return [];
        var notes = timeline.ToArray();
        var at = notes.Select((x, i) => (Position: Math.Round(x.Position, 6), i)).GroupBy(x => x.Position).ToDictionary(x => x.Key, x => x.First().i);
        int Change(int i) => notes[i].Value.State.GetStateValue(StateKinds.ChordChange);
        bool Left(int i) => i > 0 && Change(i - 1) != Change(i) && (ChordArrival)notes[i].Value.State.GetStateValue(CompositionStateKinds.LineLanding) != ChordArrival.Free
                            || i + 1 < notes.Length && Change(i + 1) != Change(i);
        var firsts = new Dictionary<(double Pattern, int Letter), int>();
        var repeats = new List<Repeat>();
        for (var i = 0; i < notes.Length; i++)
        {
            var state = notes[i].Value.State;
            var letter = state.GetStateValue(CompositionStateKinds.LineHookBar);
            if (letter == 0 || notes[i].Value.Pitches.Length != 1 || song.Map.PlayingAt(notes[i].Position) is not { Span: var span })
                continue;
            var position = notes[i].Position;
            var (index, pattern, _) = span.PatternAt(position);
            var bar = span.BarOf(position) - index * span.Meter.PatternBarCount;
            if (!firsts.TryGetValue((pattern, letter), out var first))
            {
                firsts[(pattern, letter)] = bar;
                continue;
            }

            if (bar == first || Left(i)
                || !at.TryGetValue(Math.Round(position - (bar - first) * span.Meter.BarDuration, 6), out var source)
                || notes[source].Value.State.GetStateValue(CompositionStateKinds.NoteKey) != state.GetStateValue(CompositionStateKinds.NoteKey)
                || notes[source].Value.Pitches.Length != 1)
                continue;
            var (root, sourceRoot) = (Realizer.GetChord(state).Chord.Root, Realizer.GetChord(notes[source].Value.State).Chord.Root);
            var pitch = notes[source].Value.Pitches[0];
            repeats.Add(new Repeat((root - sourceRoot).Mod(12) != 0, state.GetStateValue(CompositionStateKinds.LineHookMoves) > 0, notes[i].Value.Pitches[0], pitch,
                pitch + ((root - sourceRoot + 6).Mod(12) - 6)));
        }

        return [..repeats];
    }

    private static Genre Hooked(bool moves) => moves
        ? TestCorpus.Always(GenreChoices.Hook, "choruses", "sections", "moves")
        : TestCorpus.Always(GenreChoices.Hook, "choruses", "sections");

    /// <summary>A rule: the plainest songs hook their choruses but never move a hook's repeats, its chance none at the plain end.</summary>
    [Test]
    public async Task ThePlainestSongs_HookTheirChoruses_NeverMovingTheirRepeats()
    {
        var (hooked, moved) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Melody, 0))))))
        {
            hooked += song.Trace.Count(x => x.Point == TracePoints.MelodyHook && (bool)x.Value!);
            moved += song.Trace.Count(x => x.Point == TracePoints.MelodyHookMoves && (bool)x.Value!);
            await Assert.That(song.Song.Notes!.Values.SelectMany(x => x).Any(x => x.Value.State.GetStateValue(CompositionStateKinds.LineHookMoves) > 0)).IsFalse().Because($"seed {song.Seed}");
        }

        await Assert.That(hooked).IsGreaterThan(10);
        await Assert.That(moved).IsEqualTo(0);
    }

    /// <summary>
    ///     A calibration of the hook's repeats, every section hooked: over the same root the first's own pitch, over another
    ///     within a step of it, or, where the hook moves, of the first moved as far as the root, most of them, the rest
    ///     placed anew where none fits; and moving, the same songs, the repeats over another root nearer the first moved than
    ///     the first itself.
    /// </summary>
    [Test]
    public async Task AHooksRepeat_HoldsTheFirstsNote_BendsItAStepAtMost_OrMovesItWithTheRoot()
    {
        Repeat[] Of(bool moves) => [..TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Repeats(TestCorpus.Get(seed, new SongOverrides(Genre: Hooked(moves))))).SelectMany(x => x)];
        var (held, moving) = (Of(false), Of(true));
        static double Share(IReadOnlyCollection<Repeat> repeats, Func<Repeat, bool> keeps) => repeats.Count(keeps) / (double)Math.Max(1, repeats.Count);
        var same = held.Where(x => !x.OtherRoot).ToArray();
        var other = held.Where(x => x is { OtherRoot: true, Moves: false }).ToArray();
        var moved = moving.Where(x => x is { OtherRoot: true, Moves: true }).ToArray();
        var (kept, bent, near, followed) = (Share(same, x => x.Pitch == x.Source), Share(other, x => Math.Abs(x.Pitch - x.Source) <= 2),
            Share(moved, x => Math.Abs(x.Pitch - x.Aim) <= 2 || Math.Abs(x.Pitch - x.Source) <= 2), Share(moved, x => Math.Abs(x.Pitch - x.Aim) < Math.Abs(x.Pitch - x.Source)));
        var unmoved = Share(other, x => Math.Abs(x.Pitch - x.Aim) < Math.Abs(x.Pitch - x.Source));
        Console.WriteLine($"a hook's repeated notes: over the same root {same.Length}, the first's pitch {kept:P1}; over another, held {other.Length}, within a step of the first {bent:P1}, " +
                          $"nearer the first moved {unmoved:P1}; moving {moved.Length}, within a step of the first moved or the first {near:P1}, nearer the first moved {followed:P1}");
        await Assert.That(same.Length).IsGreaterThan(200);
        await Assert.That(other.Length).IsGreaterThan(100);
        await Assert.That(moved.Length).IsGreaterThan(100);
        // seen at offsets 0 and a million: kept 90.1% and 76.4%, bent within a step 97.9% and 96.8%, near 91.5% and 94.2%,
        // following the moved first 72.1% and 75.7% against 8.2% and 4.4% held
        await Assert.That(kept).IsGreaterThan(0.6);
        await Assert.That(bent).IsGreaterThan(0.85);
        await Assert.That(near).IsGreaterThan(0.8);
        await Assert.That(followed).IsGreaterThan(unmoved + 0.4);
    }
}

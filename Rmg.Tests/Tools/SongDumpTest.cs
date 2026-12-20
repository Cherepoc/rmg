using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Tools;

/// <summary>
///     A diagnosis's printout of one song of the corpus, in place of a test written for it: its parts' notes over a window
///     with each note's states, and with stages left out beside them, to find which stage changed a note.
/// </summary>
public sealed class SongDumpTest
{
    /// <summary>
    ///     <c>RMG_DUMP_SEED</c> the corpus's seed (at <c>RMG_CORPUS_OFFSET</c>); <c>RMG_DUMP_FROM</c> and <c>RMG_DUMP_TO</c>
    ///     the window in beats, the whole song where unset; <c>RMG_DUMP_ROLES</c> the parts printed, comma-separated
    ///     <see cref="TrackRole" /> names, every part where unset; <c>RMG_DUMP_PARTS</c> parts the song is made with;
    ///     <c>RMG_DUMP_GENRE</c> a preset's id; <c>RMG_DUMP_STATES</c> the states printed beside each note, comma-separated
    ///     kinds' names without their <c>Composition</c>, such as <c>Bend,Doubled,LineSolo</c>, none where unset;
    ///     <c>RMG_DUMP_SKIP</c> stages (<see cref="SongStages" />' names) the song is made again without, printed after it.
    ///     <c>RMG_DUMP_SEED=51 RMG_DUMP_FROM=220 RMG_DUMP_TO=228 RMG_DUMP_SKIP=Expression RMG_DUMP_STATES=Bend,Doubled ./test.sh --treenode-filter "/*/*/SongDumpTest/*" --output detailed</c>
    /// </summary>
    [Test]
    [Explicit]
    public async Task Dump()
    {
        static string? Env(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } x ? x : null;
        static TrackRole[] Roles(string? names) => names?.Split(',').Select(Enum.Parse<TrackRole>).ToArray() ?? [];
        var seed = int.Parse(Env("RMG_DUMP_SEED") ?? throw new InvalidOperationException("RMG_DUMP_SEED names the song."));
        var (from, to) = (double.Parse(Env("RMG_DUMP_FROM") ?? "-1e9"), double.Parse(Env("RMG_DUMP_TO") ?? "1e9"));
        var printed = Roles(Env("RMG_DUMP_ROLES"));
        var states = Env("RMG_DUMP_STATES")?.Split(',').ToHashSet() ?? [];
        static string Short(string kind) => kind.StartsWith("Composition") ? kind["Composition".Length..] : kind;
        var overrides = new SongOverrides(Genre: Env("RMG_DUMP_GENRE") is { } genre ? GenrePresets.Genre(genre) : null,
            Parts: Roles(Env("RMG_DUMP_PARTS")) is { Length: > 0 } parts ? parts.ToImmutableDictionary(x => x, _ => true) : null);
        var song = TestCorpus.Get(seed, overrides);
        Print("as made", song);
        if (Env("RMG_DUMP_SKIP") is { } skipped)
            Print($"without {skipped}", TestCorpus.Skipping(seed, overrides, skipped.Split(',')));

        void Print(string title, CorpusSong made)
        {
            Console.WriteLine($"== seed {seed}, {title}");
            foreach (var play in made.Map.Plays.Where(x => x.Span.End > from && x.Span.Start < to))
                Console.WriteLine($"   section {play.Span.SectionId} at {play.Index}: {play.Span.Start} to {play.Span.End}, own {play.IsOwn}, ending {play.IsEnding}");
            foreach (var (track, notes) in made.Song.Notes!)
            {
                var role = made.Song.TrackDefinitions[track].Role;
                if (printed.Length > 0 && !printed.Contains(role))
                    continue;
                foreach (var note in notes.Where(x => x.Position >= from - 1e-9 && x.Position < to - 1e-9))
                    Console.WriteLine($"{track} {role} {note.Position:0.###} d{note.Value.Duration:0.###} [{string.Join(",", note.Value.Pitches)}] v{note.Value.Velocity:0.##} "
                                      + string.Join(" ", note.Value.State.States.Where(x => states.Contains(Short(x.Kind.Name))).Select(x => $"{Short(x.Kind.Name)}={x.Value}")));
            }
        }

        await Task.CompletedTask;
    }
}

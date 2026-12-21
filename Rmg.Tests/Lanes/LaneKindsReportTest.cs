using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Lanes;

/// <summary>
///     Where every kind of state lives in the songs, which confirms its class (<see cref="LaneKinds" />) and a lane's
///     landing: per kind, on how many songs the song's common timeline, a part's timeline or the notes carry it off its
///     default, its changes per song, for a lane the share of parts whose notes carry it, and every stage that writes it,
///     a stage writing a kind where the kind's values, over every timeline and along every part's notes, differ from the
///     stage's before: along the notes as they change, not where, so that a stage moving notes or taking some out writes
///     nothing, and realizing the notes writes only what no timeline carried; and every lane's share of songs and of parts
///     where it plays by its predicate, as the editor is served it (<see cref="LaneViews" />).
/// </summary>
public sealed class LaneKindsReportTest
{
    private const int Songs = 64;

    /// <summary>Where the stage before the first is: the song put together as planned, which the first stage is observed after.</summary>
    private const string FirstStage = "assembly or Key changes";

    /// <summary>A kind's values over a timeline or a part's notes: their hash, how often they change, and whether any is off the default.</summary>
    private readonly record struct Stat(int Hash, int Changes, bool Carried);

    /// <summary>A kind's values over the whole song after a stage, by where they are.</summary>
    private sealed class Where
    {
        public int SongHash, PartHash, NotesHash, Changes;
        public bool OnSong, OnPart, OnNotes;
        public bool Carried => OnSong || OnPart || OnNotes;
        public int Timelines => HashCode.Combine(SongHash, PartHash);
    }

    /// <summary>What one song says of a kind.</summary>
    private sealed record SongKind(bool OnSong, bool OnPart, bool OnNotes, int Changes, ImmutableArray<string> Writers, int Parts, int PartsCarrying);

    // a piece's stats kept by the piece, so that a timeline or a part's notes a stage left as they were is not read again
    private readonly ConditionalWeakTable<object, Dictionary<IStateKind, Stat>> _cache = new();

    private Dictionary<IStateKind, Stat> OfTimelines(StateTimelineMap map) =>
        _cache.GetValue(map, _ =>
        {
            var stats = new Dictionary<IStateKind, Stat>();
            foreach (var timeline in map.StateTimelines.Where(x => !x.IsDefault))
            {
                var (hash, changes, carried, before) = (0, 0, false, timeline.StateKind.DefaultState);
                foreach (var position in timeline.Positions)
                {
                    var state = timeline.GetEffectiveStateAt(position);
                    hash = HashCode.Combine(hash, position, state.IsDefault ? 0 : state.GetHashCode());
                    changes += state.Equals(before) ? 0 : 1;
                    carried |= !state.IsDefault;
                    before = state;
                }

                stats[timeline.StateKind] = new Stat(hash, changes, carried);
            }

            return stats;
        });

    private Dictionary<IStateKind, Stat> OfNotes(object key, IEnumerable<StateMap> notes) =>
        _cache.GetValue(key, _ =>
        {
            var stats = new Dictionary<IStateKind, Stat>();
            var last = new Dictionary<IStateKind, IState>();
            var seen = new HashSet<IStateKind>();
            foreach (var map in notes)
            {
                seen.Clear();
                foreach (var state in map.States)
                {
                    seen.Add(state.Kind);
                    var stat = stats.GetValueOrDefault(state.Kind);
                    var before = last.GetValueOrDefault(state.Kind) ?? state.Kind.DefaultState;
                    // the values as they change along the notes, not where: a note moved, or one taken out of a run of the
                    // same value, writes nothing
                    var changed = !state.Equals(before);
                    stats[state.Kind] = new Stat(
                        changed ? HashCode.Combine(stat.Hash, state.IsDefault ? 0 : state.GetHashCode()) : stat.Hash,
                        stat.Changes + (changed ? 1 : 0),
                        stat.Carried || !state.IsDefault);
                    last[state.Kind] = state;
                }

                // a kind a note leaves out is at its default there
                foreach (var (kind, _) in last.Where(x => !seen.Contains(x.Key) && !x.Value.IsDefault).ToArray())
                {
                    stats[kind] = stats[kind] with { Hash = HashCode.Combine(stats[kind].Hash, 0), Changes = stats[kind].Changes + 1 };
                    last[kind] = kind.DefaultState;
                }
            }

            return stats;
        });

    /// <summary>Every kind's values over the draft: its common timeline, every part's timeline and its notes, its events' states before they are realized.</summary>
    private Dictionary<IStateKind, Where> Read(SongDraft draft)
    {
        var where = new Dictionary<IStateKind, Where>();
        Where Of(IStateKind kind) => where.TryGetValue(kind, out var x) ? x : where[kind] = new Where();

        foreach (var (kind, stat) in OfTimelines(draft.Timeline.CommonStateTimelineMap))
        {
            var x = Of(kind);
            (x.SongHash, x.Changes, x.OnSong) = (stat.Hash, x.Changes + stat.Changes, stat.Carried);
        }

        foreach (var (track, part) in draft.Timeline.TrackTimelineMap)
        {
            foreach (var (kind, stat) in OfTimelines(part.StateTimelineMap))
            {
                var x = Of(kind);
                (x.PartHash, x.Changes, x.OnPart) = (HashCode.Combine(x.PartHash, track, stat.Hash), x.Changes + stat.Changes, x.OnPart || stat.Carried);
            }

            var notes = draft.Notes?.GetValueOrDefault(track);
            var stats = notes is not null
                ? OfNotes(notes, notes.Select(n => n.Value.State))
                : OfNotes(part.EventTimeline, part.EventTimeline.Select(n => n.Value));
            foreach (var (kind, stat) in stats)
            {
                var x = Of(kind);
                (x.NotesHash, x.Changes, x.OnNotes) = (HashCode.Combine(x.NotesHash, track, stat.Hash), x.Changes + stat.Changes, x.OnNotes || stat.Carried);
            }
        }

        return where;
    }

    private SongKind[] Measure(int seed, IStateKind[] kinds)
    {
        var index = kinds.Select((x, i) => (x, i)).ToDictionary(x => x.x, x => x.i);
        var (onSong, onPart, onNotes) = (new bool[kinds.Length], new bool[kinds.Length], new bool[kinds.Length]);
        var changes = new int[kinds.Length];
        var writers = kinds.Select(_ => new List<string>()).ToArray();
        var (timelines, notes) = (new int[kinds.Length], new int[kinds.Length]);
        var first = true;
        SongDraft? last = null;
        SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), SongOverrides.None, ImmutableHashSet<string>.Empty, (stage, draft) =>
        {
            var read = Read(draft);
            // the notes realized carry every timeline's values, which realizing them writes on no timeline
            var realizing = last is { Notes: null } && draft.Notes is not null;
            for (var i = 0; i < kinds.Length; i++)
            {
                var x = read.GetValueOrDefault(kinds[i]);
                var (timeline, note) = (x?.Timelines ?? 0, x?.NotesHash ?? 0);
                var written = timeline != timelines[i] || note != notes[i] && !(realizing && x is { OnSong: true } or { OnPart: true });
                if (written && (x?.Carried == true || !first))
                    writers[i].Add(first ? FirstStage : stage);
                (timelines[i], notes[i]) = (timeline, note);
                if (x is not { Carried: true })
                    continue;
                (onSong[i], onPart[i], onNotes[i]) = (onSong[i] || x.OnSong, onPart[i] || x.OnPart, onNotes[i] || x.OnNotes);
                // the changes as the last stage to carry it leaves them
                changes[i] = x.Changes;
            }

            first = false;
            last = draft;
        }, CancellationToken.None);

        // the parts whose notes carry each kind, as the song is played
        var parts = last!.Notes!.Where(x => x.Value.Count > 0).ToArray();
        var carrying = new int[kinds.Length];
        foreach (var (_, played) in parts)
            foreach (var kind in played.SelectMany(x => x.Value.State.States).Where(x => !x.IsDefault).Select(x => x.Kind).Distinct())
                if (index.TryGetValue(kind, out var i))
                    carrying[i]++;

        return [..kinds.Select((_, i) => new SongKind(onSong[i], onPart[i], onNotes[i], changes[i], [..writers[i]], parts.Length, carrying[i]))];
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var made = LaneKindsTest.Made();
        // in the classes' order, each class's kinds in the registry's, any kind not classed last
        var kinds = LaneKinds.All
            .OrderBy(x => x.Class)
            .Select(x => made.Single(k => k.Name == x.Name))
            .Concat(made.Where(x => LaneKinds.Of(x) is null))
            .ToArray();
        var stageOrder = SongStages.All.Select((x, i) => (x.Name, i)).ToDictionary(x => x.Name, x => x.i);
        stageOrder[FirstStage] = -1;

        var songs = TestCorpus.InParallel(Enumerable.Range(0, Songs), seed => new LaneKindsReportTest().Measure(seed, kinds));

        Console.WriteLine($"{kinds.Length} kinds made, over {Songs} songs; by class:");
        foreach (var group in kinds.GroupBy(x => LaneKinds.Of(x)?.Class.ToString() ?? "not classed"))
            Console.WriteLine($"  {group.Key}: {group.Count()}");
        Console.WriteLine();
        Console.WriteLine("each class's kinds: kind | aggregation | scope | songs on the song's timeline / a part's / notes / notes only | changes per song | parts carrying (lanes) | stages writing it (songs)");

        string? current = null;
        for (var i = 0; i < kinds.Length; i++)
        {
            var kind = kinds[i];
            var row = LaneKinds.Of(kind);
            if ((row?.Class.ToString() ?? "not classed") is var heading && heading != current)
            {
                current = heading;
                Console.WriteLine();
                Console.WriteLine($"== {heading}");
            }

            var of = songs.Select(x => x[i]).ToArray();
            var (song, part, notes) = (of.Count(x => x.OnSong), of.Count(x => x.OnPart), of.Count(x => x.OnNotes));
            var notesOnly = of.Count(x => x.OnNotes && !x.OnSong && !x.OnPart);
            var changes = of.Average(x => x.Changes);
            var share = row?.Class == LaneClass.Lane
                ? $"{of.Sum(x => x.PartsCarrying)}/{of.Sum(x => x.Parts)} ({100.0 * of.Sum(x => x.PartsCarrying) / Math.Max(1, of.Sum(x => x.Parts)):F0}%)"
                : "";
            var writers = of.SelectMany(x => x.Writers).GroupBy(x => x).OrderBy(x => stageOrder[x.Key]).Select(x => $"{x.Key} ({x.Count()})");
            var name = kind.Name.StartsWith("Composition") && kind.Name != "Composition" ? kind.Name["Composition".Length..] : kind.Name;
            Console.WriteLine($"{name} | {kind.Aggregation} | {kind.Scope}{(kind.IsShared ? ", shared" : "")} | {song}/{part}/{notes}/{notesOnly} | {changes:F1} | {share} | {string.Join(", ", writers)}");
        }

        // every lane where it plays by its predicate, as the editor is served it (LaneViews): the songs that play it, the song's
        // swing only where the song swings pairs, and a part's lane the parts it is served on among those of the parts it is for
        var lanes = TestCorpus.Measure(Songs, song =>
        {
            var served = LaneViews.Of(song.Song, song.Rendered, SongViews.BarsOf(song.Map).Bars);
            var parts = LaneViews.Parts(song.Song);
            return LaneEntries.All.Select(entry =>
            {
                var playing = served.Count(x => x.Name == entry.Name && !(entry.Plays == LanePlays.SwingsPairs && x.ReadOnly is not null));
                return (Plays: playing > 0, Parts: entry.Owner == LaneOwner.Part ? playing : 0, For: entry.Owner == LaneOwner.Part ? parts.Count(p => !entry.NotFor.Contains(p.Role)) : 0);
            }).ToArray();
        });
        Console.WriteLine();
        Console.WriteLine($"each lane where it plays, by its predicate, over {Songs} songs: lane | kind | plays | songs | parts among those it is for");
        foreach (var (entry, i) in LaneEntries.All.Select((x, i) => (x, i)))
        {
            var (playing, parts, of) = (lanes.Count(x => x[i].Plays), lanes.Sum(x => x[i].Parts), lanes.Sum(x => x[i].For));
            var share = entry.Owner == LaneOwner.Part ? $"{parts}/{of} ({100.0 * parts / Math.Max(1, of):F0}%)" : "";
            Console.WriteLine($"{entry.Name}{(entry.IsLane ? "" : " (read-only)")} | {entry.Kind.Name} | {entry.Plays} | {playing}/{Songs} ({100.0 * playing / Songs:F0}%) | {share}");
        }

        await Task.CompletedTask;
    }
}

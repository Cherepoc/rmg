using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Drums;

/// <summary>
///     What the song holds (<see cref="SongDraft.Holds" />), its stages' stretches, a drop's build, its stop time and where
///     the form stops a part, kept out of by the stages that name its kind: the notes a stage adds or moves never in a
///     stretch it keeps out of.
/// </summary>
public sealed class HoldsTest
{
    /// <summary>
    ///     The stages that add or move notes, the kinds each keeps out of, as the stage names them, whether it plays the
    ///     drums alone, and whether it keeps out of a part's own stretch or of the stretch on any track, as an answer to the
    ///     melody keeps out of the answerer's answer whichever part it is.
    /// </summary>
    private static readonly (string Stage, Hold Kinds, bool Drums, bool OwnTrack)[] Adders =
    [
        ("Figures", Figures.KeepsOutOf, true, true),
        ("Mutations", Mutations.KeepsOutOf, true, true),
        ("Ghosts", Ghosts.KeepsOutOf, true, true),
        ("Hat rolls", HatRolls.KeepsOutOf, true, true),
        ("Drum ornaments", DrumOrnaments.KeepsOutOf, true, true),
        ("Articulation", Articulations.PicksOutOf, false, true),
        ("Surf drops", SurfDrops.KeepsOutOf, false, true),
        ("Solo answers", SoloAnswers.KeepsOutOf, false, false),
        ("Stop time", StopTime.KeepsOutOf, false, true)
    ];

    /// <summary>The genres whose songs play the stages: grooves, drum devices, a surf drop and a blues band's calls and answers.</summary>
    private static readonly string[] Genres = ["funk", "hipHop", "dnb", "reggae", "surf", "trap", "metal", "blues"];

    /// <summary>
    ///     A track's events after a stage, its notes once realized, its states before; a stage that ornaments notes rather
    ///     than adding them, the drum ornaments', by the notes it ornaments, whose grace strokes the render plays.
    /// </summary>
    private static double[] Positions(SongDraft draft, int track, string stage) =>
        draft.Notes is { } notes
            ? notes.TryGetValue(track, out var timeline)
                ? [..timeline.Where(x => stage != "Drum ornaments" || !x.Value.State.GetStateValue(CompositionStateKinds.Ornament).IsDefaultOrEmpty).Select(x => Math.Round(x.Position, 6))]
                : []
            : draft.Timeline.TrackTimelineMap.TryGetValue(track, out var map) ? [..map.EventTimeline.Select(x => Math.Round(x.Position, 6))] : [];

    /// <summary>Every stage's added notes in a genre's song, and those in a stretch the stage keeps out of.</summary>
    private static (Dictionary<string, int> Added, List<string> Within) Added(string genre, int seed)
    {
        var overrides = new SongOverrides(Genre: GenrePresets.Genre(genre));
        var song = SongDecisions.Draw(TestCorpus.SongSeed(seed), overrides, false, CancellationToken.None);
        var drafts = new Dictionary<string, SongDraft>();
        string? last = null;
        SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), overrides, ImmutableHashSet<string>.Empty, (stage, draft) =>
        {
            if (last is not null && Adders.Any(x => x.Stage == stage))
                drafts[stage + " before"] = drafts[last];
            drafts[stage] = draft;
            last = stage;
        }, CancellationToken.None);
        var (added, within) = (Adders.ToDictionary(x => x.Stage, _ => 0), new List<string>());
        foreach (var (stage, kinds, drums, ownTrack) in Adders)
        {
            var (before, after) = (drafts[stage + " before"], drafts[stage]);
            var holds = after.Holds(song);
            foreach (var track in song.Tracks.Definitions.Keys.Where(x => !drums || song.Tracks.Definitions[x].Role == TrackRole.Drum))
            {
                var had = Positions(before, track, stage).ToHashSet();
                foreach (var position in Positions(after, track, stage).Where(x => !had.Contains(x)))
                {
                    added[stage]++;
                    if (holds.Of(kinds, ownTrack ? track : null).Any(x => position >= x.Start + 1e-9 && position < x.End - 1e-9))
                        within.Add($"{genre} seed {seed}, {stage} at {position} on track {track}");
                }
            }
        }

        return (added, within);
    }

    /// <summary>A note a stage adds is never in a stretch it keeps out of, and every stage adds some in the genres' songs, so that none of the rule's stages is checked on nothing.</summary>
    [Test]
    public async Task ANoteAStageAdds_IsNeverInAStretchItKeepsOutOf()
    {
        var songs = TestCorpus.InParallel(Enumerable.Range(0, Genres.Length * 16), i => Added(Genres[i / 16], i % 16));

        await Assert.That(songs.SelectMany(x => x.Within)).IsEmpty();
        var added = Adders.ToDictionary(x => x.Stage, x => songs.Sum(s => s.Added[x.Stage]));
        Console.WriteLine(string.Join(", ", added.Select(x => $"{x.Key} {x.Value}")));
        await Assert.That(added.Where(x => x.Value == 0).Select(x => x.Key)).IsEmpty();
    }
}

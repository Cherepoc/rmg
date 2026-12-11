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
        ("Walk-ups", LineFills.KeepsOutOf, false, true),
        ("Broken pulse", BrokenPulse.KeepsOutOf, false, true),
        ("Mutations", Mutations.KeepsOutOf, true, true),
        ("Ghosts", Ghosts.KeepsOutOf, true, true),
        ("Hat rolls", HatRolls.KeepsOutOf, true, true),
        ("Drum ornaments", DrumOrnaments.KeepsOutOf, true, true),
        ("Articulation", Articulations.PicksOutOf, false, true),
        ("Surf drops", SurfDrops.KeepsOutOf, false, true),
        ("Solo answers", SoloAnswers.KeepsOutOf, false, false),
        ("Stop time", StopTime.KeepsOutOf, false, true),
        ("Pushes", Pushes.KeepsOutOf, false, true),
        ("Drum marks", DrumMarks.KeepsOutOf, true, true),
        ("Doubled lines", LineDoubling.KeepsOutOf, false, false)
    ];

    /// <summary>
    ///     The genres whose songs play the stages: grooves, drum devices, a surf drop, a blues band's calls and answers, a bluegrass bass's walk-ups, a jazz
    ///     band's pushes and cadenzas, and a line held through its rests, a roll and a tremolo's build beside stop time and
    ///     ensemble hits, a ballad's broken chords in a steady pulse, and an orchestra's drums marking the form.
    /// </summary>
    private static readonly string[] Genres = ["funk", "hipHop", "dnb", "reggae", "surf", "trap", "metal", "blues", "jazz", "blackMetal", "bluegrass", "postRock", "ballad", "orchestral"];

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

    /// <summary>Every stage's added notes in a genre's song, and those in a stretch the stage keeps out of, each stage's checked as it is made, so that only the draft before it is kept.</summary>
    private static (Dictionary<string, int> Added, List<string> Within) Added(string genre, int seed)
    {
        var overrides = new SongOverrides(Genre: GenrePresets.Genre(genre));
        var song = SongDecisions.Draw(TestCorpus.SongSeed(seed), overrides, false, CancellationToken.None);
        var (added, within) = (Adders.ToDictionary(x => x.Stage, _ => 0), new List<string>());
        SongDraft? before = null;
        SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), overrides, ImmutableHashSet<string>.Empty, (stage, after) =>
        {
            if (before is not null && Adders.FirstOrDefault(x => x.Stage == stage) is { Stage: not null } adder)
            {
                var holds = after.Holds(song);
                foreach (var track in song.Tracks.Definitions.Keys.Where(x => !adder.Drums || song.Tracks.Definitions[x].Role == TrackRole.Drum))
                {
                    var had = Positions(before, track, stage).ToHashSet();
                    foreach (var position in Positions(after, track, stage).Where(x => !had.Contains(x)))
                    {
                        added[stage]++;
                        if (holds.Of(adder.Kinds, adder.OwnTrack ? track : null).Any(x => position >= x.Start + 1e-9 && position < x.End - 1e-9))
                            within.Add($"{genre} seed {seed}, {stage} at {position} on track {track}");
                    }
                }
            }

            // and a note articulation holds or lets ring never sounding further into a stretch a part is held silent in, stop
            // time's or a stop the form makes, a stop's hit kept to what it was
            if (stage == "Articulation" && before?.Notes is { } was && after.Notes is { } now)
            {
                var holds = after.Holds(song);
                foreach (var (track, timeline) in now.Where(x => was.ContainsKey(x.Key)))
                {
                    var ends = was[track].GroupBy(x => Math.Round(x.Position, 6)).ToDictionary(x => x.Key, x => x.Max(n => n.Position + n.Value.Duration));
                    // a note joined to the next by its slur, which may close its gap over stop time's hits, as the line sings
                    var slurredInto = timeline.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Legato) > 0).Select(x => Math.Round(x.Position, 6)).ToHashSet();
                    foreach (var note in timeline.Where(x => ends.ContainsKey(Math.Round(x.Position, 6)) && Rings(x.Value)))
                        if (ends[Math.Round(note.Position, 6)] is var end && note.Position + note.Value.Duration > end + 1e-6
                            && !slurredInto.Contains(Math.Round(note.Position + note.Value.Duration, 6))
                            && holds.Meets(Articulations.RingsOutOf, end, note.Position + note.Value.Duration, track))
                            within.Add($"{genre} seed {seed}, Articulation held the note at {note.Position} on track {track} from {end} to {note.Position + note.Value.Duration} into a stretch held silent");
                }
            }

            before = after;
        }, CancellationToken.None);

        return (added, within);
    }

    /// <summary>
    ///     Whether articulation holds a note on or lets it ring past where its part played it: a line held through its rests, a
    ///     broken chord let ring, a rolled chord; not a line's slur, which joins a note to the next it sings, a melody over stop
    ///     time's hits too.
    /// </summary>
    private static bool Rings(RealizedNote note) =>
        note.State.GetStateValue(CompositionStateKinds.Articulation).Value.Articulates is var articulates
        && (articulates.HasFlag(PartArticulation.Holds) || articulates.HasFlag(PartArticulation.LetsRing))
        || note.State.GetStateValue(CompositionStateKinds.Arpeggio).Value == (int)ArpeggioPattern.Roll;

    /// <summary>
    ///     A note a stage adds is never in a stretch it keeps out of, nor one articulation holds lengthened into a stretch held
    ///     silent, and every stage adds some in the genres' songs, so that none of the rule's stages is checked on nothing.
    /// </summary>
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

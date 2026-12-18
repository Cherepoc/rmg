using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>Pushes, the band's changes an eighth early, a stage of the song after it is put together (<see cref="SongStages" />).</summary>
internal static class Pushes
{
    /// <summary>The chance a section pushes its chord changes, by its groove facet: never in the plainest songs, and as often in the wildest as in a middling one; a genre's where it names it.</summary>
    public static ByConvention Chance { get; } = new(0, 0.08, 0.08);

    /// <summary>How early a push plays its change, in beats: an eighth.</summary>
    public const double Early = 0.5;

    /// <summary>
    ///     Which sections push their changes, as their appearances play them (<see cref="SectionVariant" />), each a section's
    ///     decision from a sequence of its own, by its groove facet, a genre's (<see cref="SongDecisions.Pushing" />).
    /// </summary>
    /// <remarks>
    ///     Each as the editor sets the variant (<see cref="SongSets.Push" />), in place of what it drew, recorded with it: where
    ///     the variant runs a polymeter, whose cycle runs across the changes, they stay on the bar, the rule recorded, unset as
    ///     its polymeter would play with none set; and the appearances of it a solo plays in, the rule recorded where a solo
    ///     plays every one of them, and each kept out by its rule, told rather than recorded, where the others push.
    /// </remarks>
    /// <param name="polymeters">What each section drew and played of its polymeter (<see cref="SongDraft.PolymeterValues" />), none where the polymeters were left out.</param>
    internal static ImmutableDictionary<SectionVariant, HeldDevice> Pushing(SongDecisions song, ImmutableDictionary<SectionVariant, SectionValueTrace> polymeters)
    {
        // a variant's appearances, by their places, as their own spans play, the ending's final chord the ending's
        var own = song.Form.Map.Plays.Where(x => x.IsOwn && !x.IsEnding).ToLookup(x => song.VariantAt(x.Index));
        return song.Variants.ToImmutableDictionary(variant => variant, variant =>
        {
            var drawn = song.Stream(SongStream.Pushes, variant).TestProbability(Chance.At(song.SectionOf(variant).Facets[Facet.Groove], song.Genre.Chance(GenreChoices.Push, "sections")));
            // its polymeter as it plays, or would with none set
            bool Cycles(bool unset) => polymeters.TryGetValue(variant, out var cycle) && (unset ? cycle.Drawn : cycle.Used).Value == 1;
            int[] soloed = [..own[variant].Where(x => song.Solos.ContainsKey(x.Index)).Select(x => x.Index)];
            var everyOne = soloed.Length > 0 && soloed.Length == own[variant].Count();
            using (song.Recording(variant))
                return new HeldDevice(song.SetsOf(variant).Switch(SongSets.Push, "changes", variant.Id, song.KeyOf(variant.Id), null, drawn,
                        (x, unset) => x && (Cycles(unset) || everyOne) ? (false, StageRule.Excludes) : (x, null)),
                    everyOne ? ImmutableDictionary<int, StageRule>.Empty : soloed.ToImmutableDictionary(x => x, _ => StageRule.Excludes));
        });
    }

    /// <summary>What a pushing section's stretch keeps out of: a solo, a polymeter, whose cycle runs across the changes, and the ending's final chord.</summary>
    internal const Hold KeepsOutOf = Hold.Solo | Hold.Polymeter | Hold.Final;

    /// <summary>
    ///     Pushes: in a pushing section, every chord change on a bar's first beat but the section's first played an eighth
    ///     early by the band's harmony, as an anticipation: a part's notes there moved ahead and held to where they ended, a
    ///     bar at most, what they sound over in the eighth before taken out, where the part played the bar before; the kick
    ///     and the crash pushing with it, the other drums keeping time under it and the lines going on; never in a solo, in stop time or in the
    ///     ending's final chord. A section's decision, from a
    ///     sequence of its own; the changes each part pushes traced by its track (<see cref="TracePoints.PushedChanges" />),
    ///     which the song's description names a chord by.
    /// </summary>
    /// <summary>
    ///     The changes the band pushes: in a pushing section, every chord change on a bar's first beat but the section's
    ///     first, each with its bar's length and its play; which a walk-up keeps out of, as the bass would walk
    ///     on into a beat the band has left (<see cref="SongStages.WalkUps" />).
    /// </summary>
    internal static (double At, double BarDuration, int Index)[] Changes(SongDecisions song, SongDraft draft)
    {
        // but in a solo, in a polymeter, whose cycle runs across the changes, and in stop time and out of it, whose hits stay
        // on the bar
        var changes = draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).ToArray();
        // nor into a kick-out, where the kick and the bass leave the change they would push
        var holds = draft.Holds(song);
        var pushing = song.Pushing(draft.PolymeterValues);
        // every stretch the song plays as a section, an intro's window as its section, but the ending's final chord, which the
        // band strikes together where it lands, a cadenza's last chord among it
        return
        [
            ..song.Form.Map.Plays.Where(x => pushing[song.VariantAt(x.Index)].Plays && !holds.Meets(KeepsOutOf, x.Span.Start, x.Span.End))
                .SelectMany(play => changes.Where(x => play.Span.Bars.Skip(1).Any(bar => Math.Abs(bar.Start - x) < 1e-6))
                    .Select(x => (At: x, play.Span.Meter.BarDuration, play.Index)))
                .Where(x => !holds.At(Hold.Stop, x.At) && !holds.At(Hold.Stop, x.At - 1e-6) && !holds.Meets(Hold.KickOut, x.At - Early, x.At))
        ];
    }

    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var pushing = song.Pushing(draft.PolymeterValues);
        // recorded as an appearance's own where it is its variant (StateTraceEntry.Appearance)
        foreach (var variant in song.Variants)
            using (song.Recording(variant))
                StateTrace.RecordSection(TracePoints.Push, SectionGenerator.SectionTrace, variant.Id, $"{pushing[variant].Plays}", pushing[variant].Plays);
        var pushes = Changes(song, draft);
        if (pushes.Length == 0)
            return draft;

        var notes = SongStages.NotesOf(draft);
        var result = notes.ToBuilder();
        // the kicks together, and the crash, each with the drums doubling or accenting it in a pushing section, push with the
        // band where they played the bar before, their notes on a pushed change struck an eighth early, the kick as its notes
        // in that bar sound, the others as themselves, where none strikes there already; only drums keeping time, as drums
        // that only mark the form mark it where it moves
        var kicks = DrumGroups.Kick.Tracks.Where(notes.ContainsKey).ToArray();
        var crash = DrumGroups.GetTrackNumber(DrumDefinitions.Cymbal);
        // a push's drums: the crash, or the kicks, and the drums its own section binds to them, not another pushing section's,
        // but one a figure of the appearance is laid on, which plays the figure rather than its lead, a timbale's cáscara
        int[] GroupOf(int index, bool lands)
        {
            int[] leads = lands ? [crash] : kicks;
            var section = song.SectionAt(index);
            return [..leads, ..section.Bindings.Where(x => leads.Contains(x.Value)).Select(x => x.Key).Distinct().Except(leads).Where(notes.ContainsKey)
                .Where(x => !Figures.PlaysOn(draft.FiguresAt(song, index), x, section))];
        }
        foreach (var lands in song.DrumJob == DrumJob.Groove ? notes.ContainsKey(crash) ? new[] { false, true } : [false] : [])
        {
            // the kicks where they played the bar before, the crash wherever it strikes the change, a fill's landing too, so
            // that the landing goes with the band
            var own = pushes.Select(x => (x.At, Group: GroupOf(x.Index, lands), x.BarDuration))
                .Where(x => x.Group.Any(t => lands ? notes[t].Any(n => Math.Abs(n.Position - x.At) < 1e-6) : notes[t].Any(n => n.IsWithin(x.At - x.BarDuration, x.At))))
                .ToArray();
            (double At, int[] Group, double BarDuration)? On(int track, double position) =>
                own.Where(x => Math.Abs(x.At - position) < 1e-6 && x.Group.Contains(track)).Select(x => ((double, int[], double)?)x).FirstOrDefault();
            bool Early((double At, int[] Group, double BarDuration) push) => push.Group.Any(t => notes[t].Any(n => Math.Abs(n.Position - (push.At - Pushes.Early)) < 1e-6));
            // the bar's own sound, a groove's note's, not a fill's or an accent's, which name their own
            static bool Grooves(RealizedNote note) => note.State.GetStateValue(StateKinds.ArticulationIndex) == 0 && note.State.GetStateValue(StateKinds.DrumStroke).Depth < StateDepths.Note;
            foreach (var track in own.SelectMany(x => x.Group).Distinct())
            {
                var timeline = notes[track];
                var isKick = kicks.Contains(track);
                result[track] = EventTimeline.Create(timeline.Duration, timeline
                    .Where(note => !(On(track, note.Position) is { } push && Early(push)))
                    .Select(note => On(track, note.Position) is { } push
                        ? (isKick && timeline.LastOrDefault(n => n.IsWithin(push.At - push.BarDuration, push.At) && Grooves(n.Value)).Value is { } before
                                ? note.Value with { Pitches = before.Pitches }
                                : note.Value)
                            .ToTimelineItem(note.Position - Pushes.Early)
                        : note)
                    .OrderBy(x => x.Position));
            }
        }

        foreach (var (track, timeline) in notes)
        {
            // the other drums keep time under the push, and the lines go on
            if (song.Tracks.Definitions[track].Role is var role && (role.Sings() || role == TrackRole.Drum))
                continue;
            // a part pushes a change where it played in the bar before, not where it comes in, and strikes the change, not
            // where it ties over it or anticipates it already
            var pushed = pushes.Where(x => timeline.Any(n => n.IsWithin(x.At - x.BarDuration, x.At))
                                           && timeline.Any(n => Math.Abs(n.Position - x.At) < 1e-6)).ToArray();
            var own = pushed.Select(x => x.At).ToArray();
            if (own.Length > 0)
                StateTrace.Record(TracePoints.PushedChanges, track, 0, 0, StateMap.Default, 0, string.Join(", ", own), own.ToImmutableArray());
            // the bar of the push a note strikes, which it is held for at most
            double? BarOf(double position) => pushed.Where(x => Math.Abs(x.At - position) < 1e-6).Select(x => (double?)x.BarDuration).FirstOrDefault();
            bool Before(double position) => own.Any(x => position > x - Early - 1e-6 && position < x - 1e-6);
            result[track] = EventTimeline.Create(timeline.Duration, timeline
                .Where(note => !Before(note.Position))
                .Select(note => BarOf(note.Position) is { } bar ? (note.Value with { Duration = Math.Min(note.Value.Duration + Early, bar) }).ToTimelineItem(note.Position - Early) : note)
                .Select(note => own.FirstOrDefault(x => note.Position < x - Early - 1e-6 && note.Position + note.Value.Duration > x - Early + 1e-6) is var cut && cut > 0
                    ? (note.Value with { Duration = cut - Early - note.Position }).ToTimelineItem(note.Position)
                    : note)
                .OrderBy(x => x.Position));
        }

        return draft with { Notes = result.ToImmutable() };
    }
}

/// <summary>
///     What a section's device decided once for its variant drew and played (<see cref="SongSets.Switch" />), and the
///     appearances of it that play it otherwise by a rule of their own, by their places among the song's sections, where
///     others play it: a solo's or a polymeter's push, ensemble hits with no louder section after them.
/// </summary>
internal sealed record HeldDevice(SectionValueTrace Value, ImmutableDictionary<int, StageRule> Held)
{
    /// <summary>Whether the variant plays it, but where an appearance's own rule holds it.</summary>
    public bool Plays => Value.Used.Value == 1;

    /// <summary>Whether the variant would play it with no value set, but where an appearance's own rule holds it.</summary>
    public bool Drew => Value.Drawn.Value == 1;
}

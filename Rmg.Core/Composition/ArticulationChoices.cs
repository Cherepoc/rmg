using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     How a part plays its notes where it is (<see cref="CompositionStateKinds.Articulation" />): its articulations, and the
///     finest step it tremolo-picks its notes at, in beats, the tempo's hand coarsening it, 0 where it picks none; and where it
///     builds into a louder appearance, picking faster each quarter of its bar, the step it starts at, the one it picked at
///     before or an 8th, 0 where it builds none; and where it builds into a drop, the bar before the drop, its build struck on
///     the snare roll's grid up to it rather than faster each quarter, 0 elsewhere (<see cref="Articulations.Tremolo" />,
///     <see cref="FormLayers.RollBars" />).
/// </summary>
public readonly record struct ArticulationChoice(PartArticulation Articulates, double TremoloStep, double BuildFrom, double BuildTo);

/// <summary>The articulations a part plays its notes with where it is (<see cref="ArticulationChoice" />).</summary>
[Flags]
public enum PartArticulation
{
    None = 0,

    /// <summary>A piano's held chords rolled upward.</summary>
    Rolls = 1,

    /// <summary>A 16th chain's notes between the 8ths muted, dead notes.</summary>
    DeadNotes = 2,

    /// <summary>The chords struck short, stabs.</summary>
    Stabs = 4,

    /// <summary>A line's steps slurred.</summary>
    Slurs = 8,

    /// <summary>Broken chords let ring.</summary>
    LetsRing = 16,

    /// <summary>Whole chords cycled at a sound chip's frame rate.</summary>
    Frames = 32,

    /// <summary>A line's notes held to its next, no rest between them in a phrase (<see cref="Articulations.Held" />).</summary>
    Holds = 64
}

internal static partial class Articulations
{
    /// <summary>
    ///     Every part's articulations chosen as its track's state along the song, which <see cref="Apply" /> plays once the
    ///     notes are realized (<see cref="CompositionStateKinds.Articulation" />), and the song's stroke across a guitar's
    ///     strings (<see cref="CompositionStateKinds.Stroke" />): a piano's held chords rolled, a bass's, a
    ///     riff's or a rhythm part's 16th chains muted between the 8ths, the chords struck short, a line's steps slurred, but
    ///     the bass's, broken chords let ring, and in a calm or a plucked section always (SectionForm), and whole chords cycled at the
    ///     frame rate, each a genre's or the songs' own by the sound facet, every part from a sequence of its own, and a note
    ///     doubling another's line as its source plays it, a twin's as its riff's; and a riff's, a rhythm part's or a lead's notes tremolo-picked in an appearance
    ///     that picks them, a genre's, at a step of its speed, both leaning by the appearance's energy, each appearance and
    ///     part from a sequence of its own, never in a calm section; and a looping part's notes gated along its section's course
    ///     (<see cref="SectionCourses.Gate" />). Each appearance plays a part's articulations, its tremolo and its build as the
    ///     editor sets them there in place of what the part drew (<see cref="SongSets.Articulations" />, <see cref="SongSets.Tremolos" />),
    ///     every draw made as it was, an intro's window and a hook intro as the appearance they play, and what it drew and played
    ///     recorded where the song plays the part, as the rules play them: none of it where the part rests throughout
    ///     (<see cref="StageRule.Absent" />), a calm or a plucked section's broken chords ringing and
    ///     a calm one picking and building none (<see cref="StageRule.Calm" />), and a build only into a louder appearance where its
    ///     instrument and steps can (<see cref="StageRule.Requires" />, its cause recorded).
    /// </summary>
    internal static SongDraft Choose(SongDecisions song, SongDraft draft)
    {
        var duration = draft.Timeline.Duration;
        var tempo = draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo);
        var stroke = StrokeFrom + (StrokeTo - StrokeFrom) * song.Stream(SongStream.Strum).GenerateDouble();
        Play[] plays = [..song.Form.Map.Plays];
        bool Calm(int index) => song.SectionAt(index).Form.Kind == SectionFormKind.Calm;
        // a section whose form breaks its chords slowly, a calm one's guitar or a plucked one's strings, which ring
        bool Breaks(int index) => song.SectionAt(index).Form.Breaker is not null;
        bool Draws(SongStream stream, long key, ByConvention chance, string option) =>
            song.Stream(stream, key).TestProbability(chance.At(song.Facets[Facet.Sound], song.Genre.Chance(GenreChoices.Articulation, option)));
        // the steps the song's tremolo picks at, a measured picker's 8th and 16th or a fast one's 16th, sextuplet and 32nd
        var fast = song.Stream(SongStream.Tremolo).Pick(ByConvention.Weigh(Speeds, song.Facets[Facet.Sound], song.Genre.Pool<TremoloSpeed>(GenreChoices.TremoloSpeed))) == TremoloSpeed.Fast;
        ImmutableArray<double> steps = fast ? [..TremoloSteps.Skip(MeasuredSteps - 1)] : [..TremoloSteps.Take(MeasuredSteps)];
        // and whether a picked line is carried through its rests, from a sequence of its own
        var through = song.Stream(SongStream.TremoloThrough).TestProbability(TremoloThroughChance.At(song.Facets[Facet.Sound], song.Genre.Chance(GenreChoices.Articulation, "tremoloThrough")));
        // the bars a build into a drop is played over, the snare roll's (FormLayers.BuildOf), where the appearance after it drops,
        // whether the snare rolls there or not, as a djent band's guitars build into a drop with no roll under them
        (double From, double To)? DropBuild(int index) =>
            song.DropsInto(index)
                ? FormLayers.BuildOf(song.Form.Map, song.Form.Map.Sections[index + 1].Start, song.Form.Map.Sections[index].Meter.BarDuration)
                : null;
        double BeatsPerSecond(double position) => Meter.BeatsPerSecond(tempo.GetEffectiveValueAt(position));
        // whether a part's build is played where it builds, on an instrument a build strikes again, the variant it articulates
        // in too
        bool PlaysBuild(int track, Play play, double position) =>
            draft.ProgramAt(track, play, position) is var (program, variant) && Articulations.Stutters(program) && (variant is not { } other || Articulations.Stutters(other));
        double BuildStart(int index) => DropBuild(index) is var (from, _) ? from : song.Form.Map.Sections[index].LastBar;
        // a build only where the part's instrument plays it (PlaysBuild) and can pick two steps faster than it starts at, from
        // the step it picks, or an 8th, to the finest of the song's steps at the tempo of its last bar, or into a drop on the
        // roll's grid over the bars it holds, each no quicker than the hand where a hand plays it (ByHand)
        bool CanBuild(int index, double picks, int track)
        {
            if (!PlaysBuild(track, song.Form.Map.PlayOf(index), BuildStart(index)))
                return false;
            var byHand = ByHand(draft.ProgramAt(track, song.Form.Map.PlayOf(index), BuildStart(index)).Program);
            if (DropBuild(index) is var (_, to))
                return FormLayers.RollBars(song.Form.Map, to).Select(x => BuildStep(x.Step, BeatsPerSecond(x.Start), byHand)).Distinct().Count() >= BuildSteps + 1;
            return StepsUp(picks > 0 ? picks : TremoloSteps[0], steps[^1], BeatsPerSecond(song.Form.Map.Sections[index].LastBar), byHand) >= BuildSteps;
        }
        // and whether a part builds into a louder appearance, its last bar before it picked faster and faster, or into a drop its
        // build's bars on the roll's grid, from a sequence of its own and the part's, by the section's sound facet, a genre's;
        // never out of a calm section or into the ending
        bool Builds(int index, int track) => song.AppearanceStream(SongStream.TremoloBuild, index, track)
            .TestProbability(TremoloBuildChance.At(song.SectionAt(index).Facets[Facet.Sound], song.Genre.Chance(GenreChoices.Articulation, "tremoloBuild")));
        // why a part builds none out of an appearance where it would, picking at a step: none out of a calm section, nor into the
        // ending or an appearance no louder, nor where its instrument or its steps cannot (CanBuild); its cause in words
        (StageRule Rule, string? Cause)? Unbuilt(int index, double picks, int track) =>
            Calm(index) ? (StageRule.Calm, null)
            : index + 1 >= song.Form.Map.Sections.Length ? (StageRule.Requires, "the song ends after it, with no section to build into")
            : !song.LiftsInto(index) ? (StageRule.Requires, "the next section is no louder")
            : !CanBuild(index, picks, track)
                ? (StageRule.Requires, PlaysBuild(track, song.Form.Map.PlayOf(index), BuildStart(index))
                    ? "its picking cannot climb two steps faster at the tempo there"
                    : $"{Instrument(draft.ProgramAt(track, song.Form.Map.PlayOf(index), BuildStart(index)).Program)} is not struck again: a build plays nothing on it")
            : null;
        // an instrument as the words name it, with its article
        static string Instrument(int program) => GeneralMidi.Programs[program].ToLowerInvariant() is var name && "aeiou".Contains(name[0]) ? $"an {name}" : $"a {name}";
        // an appearance's step and whether it picks: the likelier and the finer the more energy it has, as far as its section's
        // rhythm follows it, from a sequence of its own and the part's
        (bool Picks, double Step) Step(int index, int track)
        {
            var section = song.SectionAt(index);
            var context = song.AppearanceStream(SongStream.Tremolo, index, track);
            var tilt = SectionEnergy.Tilt(song.Energies[index], section.Rhythm.Coupling);
            var picks = context.TestProbability(tilt.Chance(TremoloChance.At(section.Facets[Facet.Sound], song.Genre.Chance(GenreChoices.Articulation, "tremolo")), TremoloLean));
            var step = context.Pick(tilt.Weigh(steps.Select(x => new Weighted<double>(1, x)), x => TremoloLean * (steps.Length == 1 ? 0 : 2.0 * steps.IndexOf(x) / (steps.Length - 1) - 1)));
            return (picks, step);
        }
        // what each appearance drew and played of a part's sound the editor sets (SongSets.Articulations, SongSets.Tremolos), and
        // why a build set on plays none
        var decided = new Dictionary<(int, string, string?), SectionValueTrace>();
        var causes = new Dictionary<(SectionVariant, string, string?, int?), string>();
        // an appearance's switch as the editor sets it in place of what the part drew, recorded; as drawn, by the rules, where
        // the part has no entry of its own
        bool Decide(Settable? entry, string option, int index, bool drawn, Func<bool, bool, (bool, StageRule?)> rule)
        {
            if (entry is null)
                return rule(drawn, true).Item1;
            var (id, sets) = (song.Played[index], song.Sets.At(song.AppearancesAt[index]));
            return (decided[(index, entry.Name, option)] = sets.Switch(entry, option, id, song.KeyOf(id), index, drawn, rule)).Used.Value == 1;
        }

        var tracks = draft.Timeline.TrackTimelineMap.ToBuilder();
        // every part's choice in each stretch it plays as a section, which a doubled note of its line plays too
        var choices = new Dictionary<TrackRole, (Func<double, ArticulationChoice> At, Func<double, ArticulationChoice> Plain)>();
        foreach (var (track, definition) in song.Tracks.Definitions)
        {
            if (definition is not PitchInstrumentTrack { Role: var role })
                continue;
            var articulates = PartArticulation.None;
            if (Draws(SongStream.Roll, track, RollChance, "roll"))
                articulates |= PartArticulation.Rolls;
            // its 16th chains' notes between the 8ths muted; a solo's its soloist's own (Soloist.Ghosts)
            if (Allows(role, "deadNotes") && Draws(SongStream.DeadNotes, track, DeadNoteChance, "deadNotes"))
                articulates |= PartArticulation.DeadNotes;
            // the chords struck short, the chords' and the rhythm part's, a skank's chop
            if (Allows(role, "stabs") && Draws(SongStream.Stabs, track, StabChance, "stabs"))
                articulates |= PartArticulation.Stabs;
            if (Allows(role, "legato") && Draws(SongStream.Legato, track, LegatoChance, "legato"))
                articulates |= PartArticulation.Slurs;
            if (Allows(role, "letRing") && Draws(SongStream.LetRing, track, LetRingChance, "letRing"))
                articulates |= PartArticulation.LetsRing;
            // the chords cycled, its own sequence drawn for every part that holds chords
            if (Allows(role, "frames") && Draws(SongStream.FrameArpeggio, track, FrameChance, "frames"))
                articulates |= PartArticulation.Frames;
            // the part's own entries of its sound where the song plays the part, none for the riff's twin, which plays as the
            // riff, nor the soloist
            var (articulation, tremolo) = song.Playing.ContainsKey(track) ? (SongSets.Articulations.GetValueOrDefault(role), SongSets.Tremolos.GetValueOrDefault(role)) : default;
            // an appearance the part rests throughout, as it plays or would unset, which plays none of its sound, told where the
            // part has entries of its own
            bool Rests(int index, bool unset) => articulation is not null && SongStages.PartRests(song, draft, role, index, unset);
            // each appearance's articulations: the part's own, as the editor sets them there, and the chords' broken chords let ring
            // in a calm or a plucked section whatever the part draws or is set
            var at = Enumerable.Range(0, song.Form.Map.Sections.Length).Select(index =>
            {
                var own = articulates;
                foreach (var (option, flag) in Flags.Where(x => Allows(role, x.Option)))
                {
                    var rings = flag == PartArticulation.LetsRing && Breaks(index);
                    own = Decide(articulation, option, index, articulates.HasFlag(flag),
                        (on, unset) => on && Rests(index, unset) ? (false, StageRule.Absent) : !on && rings && !Rests(index, unset) ? (true, StageRule.Calm) : (on, null))
                        ? own | flag
                        : own & ~flag;
                }
                return own;
            }).ToArray();
            // the step each appearance picks at, none where it picks none, as the editor sets it, never in a calm section, whose
            // guitars ring their broken chords
            var drawnSteps = Allows(role, "tremolo") ? Enumerable.Range(0, song.Form.Map.Sections.Length).Select(index => Step(index, track)).ToArray() : [];
            var picking = drawnSteps.Select((x, index) => (Index: index, Drawn: x))
                .ToDictionary(x => x.Index, x => Decide(tremolo, "picked", x.Index, x.Drawn.Picks,
                    (on, unset) => on && Rests(x.Index, unset) ? (false, StageRule.Absent) : on && Calm(x.Index) ? (false, StageRule.Calm) : (on, null)) ? x.Drawn.Step : 0);
            // a build where the part can (CanBuild), a line's or a part's chords, as the editor sets it, from the step it picks
            // as it plays, or would unset; drawn for every appearance first
            var building = Allows(role, "tremoloBuild")
                ? Enumerable.Range(0, song.Form.Map.Sections.Length).Select(index => (Index: index, Drawn: Builds(index, track))).ToArray()
                    .ToDictionary(x => x.Index, x => Decide(tremolo, "built", x.Index, x.Drawn, (on, unset) =>
                        on && Rests(x.Index, unset) ? (false, StageRule.Absent)
                        : on && Unbuilt(x.Index, unset ? PickedUnset(x.Index) : picking.GetValueOrDefault(x.Index), track) is var (rule, _) ? (false, rule)
                        : (on, null)))
                : [];
            // and why a build, set or offered, would play none from the step the part picks at, in words, where the part
            // has an entry of its own (SectionValueRuleTable.CauseOf)
            if (tremolo is not null)
                foreach (var index in building.Keys)
                    if (Unbuilt(index, picking.GetValueOrDefault(index), track) is (StageRule.Requires, { } cause))
                        causes[(song.VariantAt(index), tremolo.Name, "built", index)] = cause;
            // the step an appearance picks at with nothing set, which a build would start from
            double PickedUnset(int index) => drawnSteps.Length > index && drawnSteps[index] is var (picks, step) && picks && !Calm(index) ? step : 0;
            if (tracks.ContainsKey(track))
                foreach (var (index, step) in picking.Where(x => x.Value > 0))
                    StateTrace.RecordSection(TracePoints.Tremolo, track, song.Form.Map.Sections[index].SectionId, $"{step:F3}", (index, step));
            // and a line it picks held through its rests, where the song carries its tremolo through them; but none in an
            // ending's final chord, which the band strikes once; outside the sections the part's own, which a note's own choice
            // is over
            ArticulationChoice In(Play? play)
            {
                var step = play is { Index: var index, IsEnding: var ending } && !(ending && FormLayers.HasFinalChord(song.Form.Map.Ending.Kind)) ? picking.GetValueOrDefault(index) : 0;
                var own = play is { Index: var played } ? at[played] : articulates;
                return new ArticulationChoice(through && step > 0 ? own | PartArticulation.Holds : own, step, 0, 0);
            }
            // a section's own stretch's last bar where the part builds out of it, held through and picked from the step it
            // picked at, or an 8th, to the finest of the song's steps; or into a drop, its build's bars
            (double From, double To, ArticulationChoice Choice)? Built(Play play) =>
                play.IsOwn && building.GetValueOrDefault(play.Index) && In(play) is var own
                    ? DropBuild(play.Index) is var (from, to)
                        ? (from, to, new ArticulationChoice(own.Articulates | PartArticulation.Holds, steps[^1], FormLayers.BuildRollStart, to))
                        : (play.Span.LastBar, play.Span.End, new ArticulationChoice(own.Articulates | PartArticulation.Holds, steps[^1], own.TremoloStep > 0 ? own.TremoloStep : TremoloSteps[0], 0))
                    : null;
            ArticulationChoice At(double position) => song.Form.Map.PlayingAt(position) is { } play
                ? Built(play) is var (from, to, built) && position >= from - 1e-9 && position < to - 1e-9 ? built : In(play)
                : In(null);
            if (tracks.ContainsKey(track))
                foreach (var (index, _) in building.Where(x => x.Value))
                    StateTrace.RecordSection(TracePoints.TremoloBuild, track, song.Form.Map.Sections[index].SectionId, $"{index}", index);
            choices.TryAdd(role, (At, position => In(song.Form.Map.PlayingAt(position))));
            var state = StateTimelineMap.Create(duration, [Along(duration, plays, In, Built)]);
            // on the part's track, which every stage before the notes has made where the part plays, a soloist's from the
            // melody's state among them (Solos), so that its notes take the part's own; a part with no notes plays none
            if (!state.IsDefault && tracks.TryGetValue(track, out var existing))
                tracks[track] = existing.MergeStateTimelineMap(state);
        }

        // and a note doubling another part's line as its source plays it there, a note's own choice over its part's: a twin as
        // its riff, a harmony as the melody, the bass with the riff, each as its instrument can (Apply), and a later copy, an
        // imitation's or an echo's, as its source played the note it copies; but its source's build only where its own
        // instrument plays one, the source's choice without it elsewhere
        var trackOf = song.Playing.TrackOf();
        // and a note that keeps its own instrument whatever its part plays there, a soloist's where its part's instrument is not
        // set or a section form's, but under a choice point (InstrumentsOverTime.Keeps), a build only where that instrument
        // plays one, the part's choice without it elsewhere
        InstrumentStretch StretchAt(int track, double position) => song.Form.Map.PlayingAt(position) is { } play && draft.Planned.TryGetValue(track, out var plan) ? plan[play.Index].At(play, position) : default;
        bool BuildsOn(int track, StateMap note, double position) => InstrumentsOverTime.Keeps(note, StretchAt(track, position))
            ? Articulations.Stutters(InstrumentsOverTime.ProgramOf(note, ((PitchInstrumentTrack)song.Tracks.Definitions[track]).InstrumentCode))
            : song.Form.Map.PlayingAt(position) is not { } play || PlaysBuild(track, play, position);
        foreach (var (track, map) in tracks.ToArray())
            if (song.Tracks.Definitions.GetValueOrDefault(track) is PitchInstrumentTrack { Role: var role }
                && map.EventTimeline.Any(x => x.Value.GetStateValue(CompositionStateKinds.Doubled) > 0 || InstrumentsOverTime.Keeps(x.Value, StretchAt(track, x.Position))))
                tracks[track] = map.WithEvents(map.EventTimeline.MapValues((position, note) =>
                    note.GetStateValue(CompositionStateKinds.Doubled) is var source and > 0 && choices.TryGetValue((TrackRole)(source - 1), out var of)
                        && (draft.LaterCopyOf(trackOf, track, position, note) is { } copy ? copy.Copies(position) : position) is var played
                        ? note.With(CompositionStateKinds.Articulation, new LayerValue<ArticulationChoice>(StateDepths.Note,
                            of.At(played) is { BuildFrom: > 0 } && !BuildsOn(track, note, position) ? of.Plain(played) : of.At(played)))
                        : choices.TryGetValue(role, out var own) && own.At(position) is { BuildFrom: > 0 } && !BuildsOn(track, note, position)
                            ? note.With(CompositionStateKinds.Articulation, new LayerValue<ArticulationChoice>(StateDepths.Note, own.Plain(position)))
                            : note));

        // and a looping part's notes as long as its section's course has them, its gate (SectionCourses.Gate)
        return SectionCourses.Gate(song, draft with
        {
            Timeline = TrackEventStateTimelineMap.Create(duration, tracks.ToImmutable(), draft.Timeline.CommonStateTimelineMap)
                .MergeStateMap(StateMap.FromStates([CompositionStateKinds.Stroke.CreateState(stroke)])),
            AppearanceDevices = draft.AppearanceDevices.SetItems(decided),
            DeviceCauses = draft.DeviceCauses.SetItems(causes)
        });
    }

    /// <summary>
    ///     A part's choice along the song, its track's: in each stretch it plays as a section (<see cref="SongMap.Plays" />)
    ///     the section's, and elsewhere, in an intro of its own, the part's own; a change only where it changes.
    /// </summary>
    /// <param name="choice">The part's choice in a stretch it plays as a section, by the stretch, or none, elsewhere.</param>
    /// <param name="last">Where a stretch plays a choice of its own toward its end, from and to, and the choice, a build's; none where it plays its own.</param>
    private static StateTimeline<LayerValue<ArticulationChoice>> Along(double duration, IReadOnlyList<Play> plays, Func<Play?, ArticulationChoice> choice,
        Func<Play, (double From, double To, ArticulationChoice Choice)?> last)
    {
        // the part's own from the start, and again after a stretch no other follows, past the ending
        var at = new SortedDictionary<double, ArticulationChoice> { [0] = choice(null) };
        foreach (var play in plays.Where(x => plays.All(y => Math.Abs(y.Span.Start - x.Span.End) > 1e-9)))
            at[play.Span.End] = choice(null);
        foreach (var play in plays)
            at[play.Span.Start] = choice(play);
        foreach (var play in plays)
            if (last(play) is var (from, to, built))
            {
                at[from] = built;
                // the stretch's own again after it, before a drop the bar the band rests or plays filtered
                if (to < play.Span.End - 1e-9)
                    at[to] = choice(play);
            }
        var items = new List<TimelineItem<LayerValue<ArticulationChoice>>>();
        foreach (var (position, state) in at.Where(x => x.Key < duration - 1e-9))
            if (items.Count == 0 || items[^1].Value.Value != state)
                items.Add(new LayerValue<ArticulationChoice>(StateDepths.Track, state).ToTimelineItem(position));
        return StateTimeline.Create(duration, CompositionStateKinds.Articulation, items);
    }
}

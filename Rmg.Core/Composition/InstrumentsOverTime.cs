using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>How fast a tremolo picks (<see cref="Articulations.Speeds" />).</summary>
public enum TremoloSpeed
{
    /// <summary>In measured 16ths.</summary>
    Measured,

    /// <summary>As fast as the hand plays evenly.</summary>
    Fast
}

/// <summary>How a part's instrument plays its articulation in a section.</summary>
public enum ArticulationMode
{
    /// <summary>Its own sound throughout.</summary>
    None,

    /// <summary>A variant of it in some bars, such as a bar of muted guitar.</summary>
    Bars,

    /// <summary>A variant of it on its accented notes, such as a bass slapped on its accents.</summary>
    Accents
}

/// <summary>
///     A part's instrument over the song, which only its program number changes, the notes as they are: a section switches
///     a part to another instrument of its role now and then, as a chorus's strings take over from a verse's piano, and a
///     part plays a variant of its instrument, an articulation General MIDI has as an instrument of its own, in some bars or
///     on its accents, as a bass is slapped or a guitar muted. By the sound facet: the plainest songs play every part in
///     its own sound throughout, the wildest switch every part in every section and articulate every way alike.
/// </summary>
internal static class InstrumentsOverTime
{
    /// <summary>The program a note plays: one it switches to, kept as its General MIDI number + 1, or the part's own where none.</summary>
    public static int ProgramOf(StateMap state, int own) => state.GetStateValue(CompositionStateKinds.Program) is var stated and > 0 ? stated - 1 : own;

    /// <summary>A program switched to as the state keeps it (<see cref="CompositionStateKinds.Program" />), which <see cref="ProgramOf" /> reads.</summary>
    public static int Stated(int program) => program + 1;

    /// <summary>
    ///     Whether a note keeps its program whatever its part switches to: a note in a section's form, calm or heavy
    ///     (<see cref="SectionForm" />), and a soloist's, which plays its solo on the instrument its line was planned for, but
    ///     where its part's instrument is set there otherwise than drawn, which its solo plays too; and neither where a choice
    ///     point gives its part its instrument, which plays over the form's and the solo's.
    /// </summary>
    /// <param name="stretch">The stretch of its part's instrument the note plays in.</param>
    internal static bool Keeps(StateMap note, InstrumentStretch stretch) =>
        !stretch.Pointed && (note.GetStateValue(CompositionStateKinds.Program) != 0 || !stretch.Set && note.GetStateValue(CompositionStateKinds.LineSolo) != 0);

    /// <summary>Whether a note sounds in the program its part switches to: neither kept (<see cref="Keeps" />) nor in another part's sound, which takes that part's.</summary>
    private static bool Takes(StateMap note, InstrumentStretch stretch) => !Keeps(note, stretch) && note.GetStateValue(CompositionStateKinds.SoundsAs) == 0;

    /// <summary>
    ///     The chance a section switches a part to another instrument of its role, with no lean, the songs' in a louder section
    ///     and in a quieter one alike; a genre's each way (<see cref="GenreChoices.InstrumentSwitches" />).
    /// </summary>
    public static ByConvention SwitchChance { get; } = new(0, 0.015, 1);

    /// <summary>
    ///     The chance a switch keeps to the instrument's family, the same player's other sound, rather than hand the part to
    ///     another of its role's: the plainer, the likelier, as a chorus's strings taking over from a verse's piano is the
    ///     wilder.
    /// </summary>
    public static ByConvention FamilyChance { get; } = new(1, 0.6, 0.2);

    /// <summary>
    ///     The instruments one player moves between, by General MIDI's groups of eight, split where a group holds other
    ///     players or sounds: the guitarist's acoustic, clean and driven guitars, the basses acoustic, electric and synth, the
    ///     organs and the reed organs, the strings held and bowed; an instrument in none is a family of its own.
    /// </summary>
    public static ImmutableArray<ImmutableHashSet<int>> Families { get; } =
    [
        [0, 1, 2, 3], [4, 5, 7], [8, 9, 10, 11, 12, 13, 14, 15], [16, 17, 18], [20, 21, 22, 23], [24, 25, 26, 27, 28, 29, 30, 31],
        [32, 43], [33, 34, 35, 36, 37], [38, 39], [40, 41, 42, 44, 45, 48, 49, 50, 51], [52, 53, 54], [56, 57, 58, 59, 60, 61, 62, 63],
        [64, 65, 66, 67], [68, 69, 70, 71], [72, 73, 74, 75, 76, 77, 78, 79], [80, 81, 82, 83, 84, 85, 86, 87], [88, 89, 90, 91, 92, 93, 94, 95],
        [96, 97, 98, 99, 100, 101, 102, 103], [104, 105, 106, 107, 108], [109, 111]
    ];

    /// <summary>The instruments of a program's family, itself alone where it has none.</summary>
    public static ImmutableHashSet<int> FamilyOf(int program) => Families.FirstOrDefault(x => x.Contains(program)) ?? [program];

    /// <summary>How a section's part plays its instrument's other articulation, and how likely, a genre's pool of them (<see cref="GenreChoices.ArticulationModes" />).</summary>
    public static ImmutableArray<(ArticulationMode Mode, ByConvention Weight)> Modes { get; } =
    [
        (ArticulationMode.None, new ByConvention(1, 0.93, 1)),
        (ArticulationMode.Bars, new ByConvention(0, 0.04, 1)),
        (ArticulationMode.Accents, new ByConvention(0, 0.03, 1))
    ];

    /// <summary>How the page names a way of articulating.</summary>
    public static string LabelOf(ArticulationMode mode) => mode switch
    {
        ArticulationMode.None => "The same sound throughout",
        ArticulationMode.Bars => "A variant in a bar now and then",
        ArticulationMode.Accents => "A variant on its accents",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null)
    };

    /// <summary>The chance a bar plays the variant, where a section articulates by bars.</summary>
    public const double BarChance = 0.5;

    /// <summary>
    ///     The share of a part's notes in a section, the most accented by their beats (<see cref="BeatAccent.Of" />), that count
    ///     as its accents: those accented more than the note at that share, so that a part playing every note alike, a chug,
    ///     has none, and a bar loud as a whole or the lift into a louder section, which move every note of them alike, none
    ///     the more.
    /// </summary>
    public const double AccentShare = 0.25;

    /// <summary>
    ///     The variants of an instrument, as General MIDI has them, each one the same player's on the same rig: a finger or
    ///     picked bass slapped or picked, a muted guitar's line ringing clean, strings in tremolo or pizzicato, a muted
    ///     trumpet; a driven guitar none, its pinch harmonics a held note's highlight (<see cref="Expression.Pinches" />),
    ///     and a clean guitar none, whose mute is its dead notes' (<see cref="Articulations" />), never a bar of its chords.
    /// </summary>
    public static ImmutableDictionary<int, ImmutableArray<int>> Variants { get; } = new Dictionary<int, ImmutableArray<int>>
    {
        [33] = [36, 37, 34],
        [34] = [33, 36],
        [28] = [27],
        [40] = [44, 45],
        [41] = [44, 45],
        [42] = [44, 45],
        [48] = [44, 45],
        [49] = [44, 45],
        [56] = [59]
    }.ToImmutableDictionary();

    /// <summary>
    ///     The programs a part's own instrument sounds on, itself first, then its colours, which are no switch: its variants
    ///     (<see cref="Variants" />), a clean or a jazz guitar's dead notes on the muted guitar (<see cref="Articulations.MutedProgram" />)
    ///     and a driven guitar's pinches on the harmonics (<see cref="Expression.Pinches" />); a mixer's instrument plays every
    ///     one of them, the song's switches as they are (<see cref="Rendering.Render" />).
    /// </summary>
    public static ImmutableArray<int> OwnSounds(int program) =>
    [
        ..new[] { program }.Concat(Variants.GetValueOrDefault(program, []))
            .Concat(Articulations.MutedProgram.Contains(program) ? [Articulations.MutedGuitar] : [])
            .Concat(Expression.Pinches(program) ? [Expression.GuitarHarmonics] : [])
            .Distinct()
    ];

    /// <summary>The instruments of a role, which a section switches a part among.</summary>
    internal static InstrumentRole? RoleOf(TrackRole role) => role switch
    {
        TrackRole.Chords => InstrumentRoles.Chords,
        TrackRole.Melody => InstrumentRoles.Melody,
        TrackRole.Bass => InstrumentRoles.Bass,
        TrackRole.Pad => InstrumentRoles.Pad,
        TrackRole.CounterMelody => InstrumentRoles.CounterMelody,
        TrackRole.Riff or TrackRole.RiffTwin => InstrumentRoles.Riff,
        TrackRole.Rhythm => InstrumentRoles.Rhythm,
        TrackRole.Solo => InstrumentRoles.Solo,
        _ => null
    };

    /// <summary>
    ///     An instrument's weight in a genre's pool of a part's instruments at the sound facet, drawn alike at every
    ///     conventionality as the songs draw them (<see cref="ByConvention.Within{T}" />); none where the genre names none.
    /// </summary>
    public static Func<RoleInstrument, double>? PoolOf(TrackRole part, double sound, Genre genre) =>
        genre.Pool<RoleInstrument>(GenreChoices.Instruments[part], x => GenreChoices.Name(x.Name)) is { } pool && RoleOf(part) is { } role
            ? ByConvention.Within(role.Everything, sound, pool)
            : null;

    /// <summary>
    ///     The instruments a part's switch weighs, at their ends: a genre's pool of the part's, every instrument it keeps, or
    ///     where it names none the role's own, as they are weighed (<see cref="PoolOf" />, <see cref="InstrumentRole.Own" />).
    /// </summary>
    private static (RoleInstrument Option, ByConvention Weight)[] EndsOf(TrackRole part, InstrumentRole role, Genre genre) =>
        genre.Pool<RoleInstrument>(GenreChoices.Instruments[part], x => GenreChoices.Name(x.Name)) is { } pool
            ? ByConvention.Ends(role.Everything, pool)
            : ByConvention.Ends(role.Instruments, x => x.Weight);

    /// <summary>
    ///     Every pitched part's instrument in each of the song's appearances, by its track and the appearance's place, before
    ///     its notes are realized, which they are within its range (<see cref="Realizer" />): switched now and then, by the
    ///     section's sound facet, within its family or to another of the role's, and its articulation's variant, each section
    ///     and part drawing from a sequence of its own, an appearance as its section's every time, so that a chorus comes back
    ///     in the instrument it switched to.
    /// </summary>
    /// <param name="sound">Every section's sound facet, by its place among the song's sections.</param>
    /// <param name="energy">
    ///     Every section's energy against the song's, by its place, its section's in every appearance, a variant's its own: a
    ///     switch likelier the farther it is from the song's than the song's appearances are on the average, and unlikelier the
    ///     nearer, to a louder instrument in a louder section and a softer one in a quieter (<see cref="SectionEnergy.MoveChance" />,
    ///     <see cref="SectionEnergy.Moves{T}" />).
    /// </param>
    /// <param name="meanDistance">How far the song's appearances stray from its energy on the average (<see cref="SectionEnergy.MeanDistance" />), which a switch's chance leans from, so that a song switches where its energy strays the most, about as often as the chance has it.</param>
    /// <param name="streams">A part's sequence in a section, by the section and the part's track, a riff's twin's its riff's.</param>
    /// <param name="families">A part's draw of whether a switch keeps to its family, by the section and the part's track.</param>
    /// <param name="genre">
    ///     The genre whose pools of the roles' instruments a switch keeps to, and an articulation too, a variant, where the
    ///     pool leaves it out; one the role never lists is the instrument's own.
    /// </param>
    /// <param name="held">
    ///     The programs an appearance's form holds its parts to, by the appearance's place and the parts' tracks, a heavy
    ///     section's tremolo strings (<see cref="SectionForm.Programs" />), which its notes keep whatever the plan has
    ///     (<see cref="Keeps" />): a part keeping apart from one held there keeps apart from the form's program, and a part
    ///     one held there keeps apart from does too, as the held part cannot move.
    /// </param>
    /// <param name="given">
    ///     The program the editor sets a part in an appearance, by the appearance's place and the part's role, the riff's twin
    ///     the riff's (<see cref="SongSets.Instruments" />), which it plays in place of the one it would, every draw made as it
    ///     was, its articulation's variant and bars drawn for it; none where none is set.
    /// </param>
    /// <param name="modes">
    ///     How the editor sets a part to play its variant in an appearance, by the appearance's place and the part's role, the
    ///     riff's twin the riff's (<see cref="SongSets.ArticulationModes" />), in place of the one it draws, every draw made as it
    ///     was; none where none is set.
    /// </param>
    public static ImmutableDictionary<int, ImmutableArray<SectionInstrument>> Plan(
        ImmutableSortedDictionary<int, IInstrumentTrack> definitions,
        SongMap map,
        IReadOnlyList<double> sound,
        IReadOnlyList<double> energy,
        double meanDistance,
        Func<int, int, IGenerationContext> streams,
        Func<int, int, IGenerationContext> families,
        Genre genre,
        IReadOnlySet<int> playing,
        Func<int, IReadOnlyDictionary<int, int>> held,
        Func<int, TrackRole, int?> given,
        Func<int, TrackRole, ArticulationMode?> modes
    )
    {
        // a part planned after those it keeps apart from, its switch in a section to none of theirs there, and a part
        // whose own instrument one of them switches to switching itself, a twin's as its riff's
        var pitchedTracks = definitions.Where(x => x.Value is PitchInstrumentTrack).ToDictionary(x => x.Key, x => (PitchInstrumentTrack)x.Value);
        var plans = new Dictionary<int, ImmutableArray<SectionInstrument>>();
        foreach (var track in pitchedTracks.Keys)
            PlanOf(track);
        return plans.ToImmutableDictionary();

        ImmutableArray<SectionInstrument> PlanOf(int track)
        {
            if (plans.TryGetValue(track, out var planned))
                return planned;
            var pitched = pitchedTracks[track];
            var role = RoleOf(pitched.Role) ?? throw new InvalidOperationException($"The {pitched.Role} part has no instruments to switch among.");
            var ends = EndsOf(pitched.Role.Source(), role, genre);
            // but the parts the song leaves out, whose plans no one hears
            int[] apartFrom = [..InstrumentRoles.Apart.GetValueOrDefault(pitched.Role.Source(), []).SelectMany(r => pitchedTracks.Where(x => x.Value.Role == r && playing.Contains(x.Key)).Select(x => x.Key))];
            var apart = apartFrom.Select(x => (Track: x, Plan: PlanOf(x))).ToArray();
            // and the parts that keep apart from it, where a form holds them
            int[] apartTo = [..pitchedTracks.Where(x => playing.Contains(x.Key) && InstrumentRoles.Apart.GetValueOrDefault(x.Value.Role.Source(), []).Contains(pitched.Role.Source())).Select(x => x.Key)];
            return plans[track] = [..map.Sections.Select((span, index) =>
            {
                var pool = PoolOf(pitched.Role.Source(), sound[index], genre);
                // but its pool's favourite (InstrumentRole.Apart), and the variant one of them articulates in, a cello's bars in
                // tremolo, which the part keeps apart from too, or the program its form holds it to there; and the program a
                // form holds a part keeping apart from it to
                var holds = held(index);
                int[] played =
                [
                    ..apart.Select(x => holds.TryGetValue(x.Track, out var program) ? program : x.Plan[index].Program),
                    ..apart.Where(x => !holds.ContainsKey(x.Track) && x.Plan[index].Mode != ArticulationMode.None && !x.Plan[index].Variants.IsEmpty).Select(x => x.Plan[index].Variant),
                    ..apartTo.Where(holds.ContainsKey).Select(x => holds[x])
                ];
                var others = role.Apart(pool, genre.Gives(GenreChoices.Instruments[pitched.Role.Source()]), played);
                var context = streams(span.SectionId, track);
                // by the section's energy against the song's, the farther the likelier, as far as its sound follows it, and a part
                // whose own one of them plays there switching too
                var (own, coupling) = (pitched.InstrumentCode, SectionEnergy.Coupling(sound[index]));
                var chance = SwitchChance.At(sound[index], genre.Chance(GenreChoices.InstrumentSwitches, energy[index] >= 0 ? "louder" : "quieter"));
                var forced = others.Contains(own);
                var switches = context.TestProbability(SectionEnergy.MoveChance(chance, energy[index], meanDistance, coupling)) | forced;
                // each instrument leaned by the energy times its loudness over the part's own, and one going no way the energy goes
                // never at the plain end (Moves), but where the part must leave its own
                double Lean(RoleInstrument instrument) => InstrumentTraits.LoudnessOf(instrument.Program) - InstrumentTraits.LoudnessOf(own);
                var weights = (forced
                        ? SectionEnergy.Tilt(energy[index], coupling).Weigh(ByConvention.Weigh(ends, sound[index]), Lean)
                        : SectionEnergy.Moves(ends.Select(x => (x.Option, x.Weight, Lean(x.Option))), role.Everything.First(x => x.Program == own), energy[index], coupling, sound[index]))
                    .ToDictionary(x => x.Value, x => x.Weight);
                double Weight(RoleInstrument instrument) => weights.GetValueOrDefault(instrument);
                // within the family where it keeps to it and the role has another of it, or to any other of the role's, its own
                // where none is left
                var keeps = families(span.SectionId, track).TestProbability(FamilyChance.At(sound[index]));
                var family = FamilyOf(own);
                var kin = role.Of(pool).Where(x => x.Program != own && !others.Contains(x.Program) && family.Contains(x.Program) && Weight(x) > 0).ToArray();
                // and another left only where it is none of theirs, but where the part must leave its own
                var any = role.Of(pool).Any(x => x.Program != own && (forced || !others.Contains(x.Program)) && Weight(x) > 0);
                var switched = keeps && kin.Length > 0 ? context.Pick([..kin.Select(x => new Weighted<RoleInstrument>(Weight(x), x))]).Program
                    : any ? role.Pick(context, role.Of(pool), Weight, pool is not null, [own, ..others]).Program
                    : context.Pick([new Weighted<int>(1, own)]);
                // or the one set, a twin's its riff's, the parts planned after it keeping apart from it
                var set = given(index, pitched.Role.Source());
                var program = set ?? (switches ? switched : own);
                var mode = context.Pick(ByConvention.Weigh(Modes, sound[index], genre.Pool<ArticulationMode>(GenreChoices.ArticulationModes)));
                mode = modes(index, pitched.Role.Source()) ?? mode;
                // a variant the genre's pool of the part leaves out, a slapped bass in a metal band's, never plays, drawn all the
                // same; one the role never lists, a guitar's muted strings or a violin's pizzicato, is the player's own; and one
                // the parts it keeps apart from play there, the melody's strings in tremolo, never drawn, a pool's favourite among
                // them, as a variant is a colour of the part's own and never what the pool gives it
                ImmutableArray<int> drawnVariants = [..Variants.GetValueOrDefault(program, []).Where(x => !played.Contains(x))];
                var drawnVariant = drawnVariants.IsEmpty ? program : drawnVariants[context.GenerateInt(0, drawnVariants.Length)];
                var leftOut = pool is not null && role.Instruments.FirstOrDefault(x => x.Program == drawnVariant) is { } listed && !(Weight(listed) > 0);
                var (variants, variant) = leftOut ? (ImmutableArray<int>.Empty, program) : (drawnVariants, drawnVariant);
                ImmutableArray<bool> bars = [..Enumerable.Range(0, span.BarCount).Select(_ => context.TestProbability(BarChance))];
                // a set switching wherever it is not the part's own, a drawn switch as drawn, its own where nothing else is left
                return new SectionInstrument(set is { } setTo ? setTo != own : switches, forced && set is null, program, mode, variants, variant, bars)
                    { Set = set is { } setOn && setOn != (switches ? switched : own) };
            })];
        }
    }

    /// <summary>
    ///     A part's instrument along the song as its track's state, where it switches: in each stretch it plays as a section the
    ///     instrument it plays there and its octaves on it, unset where it plays its own and outside the sections; and from each
    ///     choice point of the appearance on its instrument, its own too, a part's own in the section, deeper than its section's
    ///     form, the ending as the last section ends.
    /// </summary>
    public static StateTimeline<LayerValue<PartInstrument>> StateOf(ImmutableArray<SectionInstrument> sections, PitchInstrumentTrack part, SongMap map, double duration, Genre genre)
    {
        LayerValue<PartInstrument> On(InstrumentStretch stretch)
        {
            var isOwn = stretch.Program == part.InstrumentCode;
            if (isOwn && !stretch.Pointed)
                return LayerValue<PartInstrument>.Unset;
            var fitted = isOwn ? part : Registers.WithinInstrument(part, stretch.Program, genre);
            return new LayerValue<PartInstrument>(stretch.Pointed ? StateDepths.SectionTrack : StateDepths.Track, new PartInstrument(stretch.Program, fitted.MinOctaveOffset, fitted.MaxOctaveOffset));
        }
        Play[] plays = [..map.Plays];
        var at = new SortedDictionary<double, LayerValue<PartInstrument>> { [0] = LayerValue<PartInstrument>.Unset };
        foreach (var play in plays.Where(x => plays.All(y => Math.Abs(y.Span.Start - x.Span.End) > 1e-9)))
            at[play.Span.End] = LayerValue<PartInstrument>.Unset;
        foreach (var play in plays)
        {
            at[play.Span.Start] = On(sections[play.Index].At(play, play.Span.Start));
            foreach (var position in sections[play.Index].Points.Select(x => play.Span.Start + x.Beats).Where(x => !play.IsEnding && x < play.Span.End - TimelineItem.Tolerance))
                at[position] = On(sections[play.Index].At(play, position));
        }
        var items = new List<TimelineItem<LayerValue<PartInstrument>>>();
        foreach (var (position, state) in at.Where(x => x.Key < duration - 1e-9))
            if (items.Count == 0 || items[^1].Value != state)
                items.Add(state.ToTimelineItem(position));
        return StateTimeline.Create(duration, CompositionStateKinds.Instrument, items);
    }

    /// <summary>
    ///     The song's notes with every pitched part's instrument over the song on them (<see cref="CompositionStateKinds.Program" />),
    ///     as planned (<see cref="Plan" />), its articulation's variant on the bars or the accents it plays them on, and as its
    ///     choice points have it from each on, plain; so that the program changes at the first note struck from there, one
    ///     sounding into it ringing on in its own sound.
    /// </summary>
    /// <param name="copied">
    ///     Where a note of a track in another part's sound plays the note it copies, as much earlier as a later copy, an
    ///     echo, plays it; its own position for a copy in time.
    /// </param>
    public static ImmutableSortedDictionary<int, EventTimeline<RealizedNote>> Apply(
        ImmutableSortedDictionary<int, EventTimeline<RealizedNote>> notes,
        ImmutableSortedDictionary<int, IInstrumentTrack> definitions,
        SongMap map,
        ImmutableDictionary<int, ImmutableArray<SectionInstrument>> plan,
        Func<int, TimelineItem<RealizedNote>, double> copied
    )
    {
        var result = notes.ToBuilder();
        foreach (var (track, definition) in definitions.Where(x => x.Value is PitchInstrumentTrack && notes.ContainsKey(x.Key)))
        {
            var pitched = (PitchInstrumentTrack)definition;
            var programs = new Dictionary<int, (int Program, InstrumentStretch In)>();
            foreach (var (span, index) in map.Sections.Select((x, i) => (x, i)))
            {
                var planned = plan[track][index];
                var (switches, forced, program, mode, variants, variant, bars) = planned;
                // the notes it plays, an intro made of it and the ending after the last among them, so that the final chord is
                // played on the instrument the song ended in
                var inSpan = notes[track].Select((x, i) => (Note: x, Index: i, Play: map.PlayingAt(x.Position))).Where(x => x.Play?.Index == index)
                    .Select(x => (x.Note, x.Index, Play: x.Play!.Value, In: planned.At(x.Play.Value, x.Note.Position))).ToArray();
                var accent = inSpan.Length == 0 ? double.MaxValue : inSpan.Select(x => BeatAccent.Of(x.Note.Value.State)).OrderDescending().ElementAt((int)(inSpan.Length * AccentShare));
                // traced where a note of the section takes it, none where the part rests, every note keeps its own or its points
                // give it another throughout
                if ((switches || mode != ArticulationMode.None && !variants.IsEmpty) && inSpan.Any(x => !x.In.Pointed && Takes(x.Note.Value.State, x.In)))
                {
                    StateTrace.RecordSection(TracePoints.InstrumentOverTime, track, span.SectionId, $"{program} {mode} {variant}", (index, pitched.Role, program, variants.IsEmpty ? ArticulationMode.None : mode, variant));
                    if (forced)
                        StateTrace.RecordSection(TracePoints.InstrumentSwitchForced, track, span.SectionId, "forced", index);
                }
                foreach (var (note, i, play, stretch) in inSpan)
                {
                    // the ending on its last bar's, the final chord as the song ended
                    var bar = play.IsEnding ? bars.Length - 1 : Math.Clamp(play.Span.BarOf(note.Position), 0, bars.Length - 1);
                    var articulated = !stretch.Pointed && !variants.IsEmpty && mode switch
                    {
                        ArticulationMode.Bars => bars[bar],
                        ArticulationMode.Accents => BeatAccent.Of(note.Value.State) > accent + 1e-9,
                        _ => false
                    };
                    programs[i] = (articulated ? variant : stretch.Program, stretch);
                }
            }

            if (programs.Values.All(x => x.Program == pitched.InstrumentCode && !x.In.Pointed))
                continue;

            result[track] = EventTimeline.Create(
                notes[track].Duration,
                // but a note in a section's form, calm or heavy (SectionForm), which keeps it, and a soloist's, which plays its
                // solo on the instrument its line was planned for, its own, but where its instrument is set; a choice point's its
                // part's own too, over its form's
                notes[track].Select((x, i) => programs.TryGetValue(i, out var played) && (played.In.Pointed || played.Program != pitched.InstrumentCode) && !Keeps(x.Value.State, played.In)
                    ? (x.Value with { State = x.Value.State.With(CompositionStateKinds.Program, Stated(played.Program)) }).ToTimelineItem(x.Position)
                    : x)
            );
        }

        // a note in another part's sound, as twin leads are, in the program that part plays the note it copies on, an echo's
        // the note it echoes, its own notes' or its own
        var playing = definitions.Where(x => x.Value is PitchInstrumentTrack).ToDictionary(x => x.Value.Role, x => x.Key);
        foreach (var (track, timeline) in result.ToArray())
        {
            if (!timeline.Any(x => x.Value.State.GetStateValue(CompositionStateKinds.SoundsAs) > 0))
                continue;

            result[track] = EventTimeline.Create(timeline.Duration, timeline.Select(x =>
            {
                var role = (TrackRole)(x.Value.State.GetStateValue(CompositionStateKinds.SoundsAs) - 1);
                if (role < 0 || !playing.TryGetValue(role, out var other) || !result.TryGetValue(other, out var notes))
                    return x;

                var at = copied(track, x);
                var near = notes.LastOrDefault(n => n.Position <= at + 1e-9, notes.FirstOrDefault());
                var program = ProgramOf(near.Value?.State ?? StateMap.Default, ((PitchInstrumentTrack)definitions[other]).InstrumentCode);
                return (x.Value with { State = x.Value.State.With(CompositionStateKinds.Program, Stated(program)) }).ToTimelineItem(x.Position);
            }));
        }

        return result.ToImmutable();
    }
}

/// <summary>
///     A part's instrument in an appearance (<see cref="InstrumentsOverTime.Plan" />): whether it switched, drawn, its own where
///     nothing else is left, or set another than its own, and whether it had to as a part it keeps apart from plays its own there, the instrument it plays, how it
///     plays its articulation's variant, the variants it has, the one it plays, and the bars it plays it in.
/// </summary>
public sealed record SectionInstrument(bool Switches, bool Forced, int Program, ArticulationMode Mode, ImmutableArray<int> Variants, int Variant, ImmutableArray<bool> Bars)
{
    /// <summary>
    ///     Whether the part's instrument is set in the appearance otherwise than it would play unset, its solo there playing it
    ///     too (<see cref="InstrumentsOverTime.Keeps" />), and a set at what it would play changing nothing.
    /// </summary>
    public bool Set { get; init; }

    /// <summary>
    ///     The choice points the part plays in the appearance over what is planned (<see cref="LanePoints.Chosen" />), in order, each
    ///     from its place to the next, the last to the appearance's end; none for the plan's throughout.
    /// </summary>
    public ImmutableArray<InstrumentPoint> Points { get; init; } = [];

    /// <summary>
    ///     The stretch of the part's instrument in force at a position of a play of the appearance (<see cref="SongMap.Plays" />),
    ///     placed against the play's own start, so that an intro of its bars plays its points as it does, and the ending what is in
    ///     force at its end: the last point's at or before it, or as planned before the first and from one of the appearance's own.
    /// </summary>
    public InstrumentStretch At(Play play, double position) => Points.LastOrDefault(x => x.Beats <= play.BeatsAt(position) + TimelineItem.Tolerance) is { } point
        ? new InstrumentStretch(point.Beats, point.Program ?? Program, point.Program is not null || Set, point.Program is not null)
        : new InstrumentStretch(0, Program, Set, false);
}

/// <summary>A choice point of a part's instrument in an appearance, how many beats into it and its program; none for the appearance's own, what is planned there (<see cref="SectionInstrument.Points" />).</summary>
public sealed record InstrumentPoint(double Beats, int? Program);

/// <summary>
///     A stretch of an appearance a part plays on one instrument (<see cref="SectionInstrument.At" />): how many beats into the
///     appearance it starts, the instrument, whether it is set otherwise than drawn, which its solo plays too, and whether a
///     choice point gives it, which plays plain, with no variant, over its form's.
/// </summary>
public readonly record struct InstrumentStretch(double From, int Program, bool Set, bool Pointed);

/// <summary>
///     A part's instrument in an appearance as the editor may set it (<see cref="SongSets.Instruments" />): the program it would
///     play with none set, the one it starts on, and why a set plays otherwise, a choice point giving it one from the start
///     (<see cref="StageRule.Points" />) or its appearance's form holding the part to one (<see cref="StageRule.Held" />),
///     recorded wherever they do; and the entries of another part's whose set there
///     moves it, its instrument's or its variant's (<see cref="SongSets.Instruments" />, <see cref="SongSets.ArticulationModes" />),
///     as it keeps apart from that part, or from a part that does, playing another instrument than it would without that one set.
/// </summary>
/// <param name="Own">The program the appearance would start on without its choice points, its set's or its own, which a point back to the appearance's own plays.</param>
public sealed record PartProgram(int Drawn, int Used, int Own, StageRule? Rule, ImmutableArray<string> MovedBy);

/// <summary>An instrument a part switches to, and the part's octaves on it (<see cref="CompositionStateKinds.Instrument" />).</summary>
public readonly record struct PartInstrument(int Program, int MinOctave, int MaxOctave);

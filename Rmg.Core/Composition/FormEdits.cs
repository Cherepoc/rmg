using System.Collections.Immutable;
using System.Globalization;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A form edit drawn, as the editor's user might make one, for the songs the tests and the edited songs' fingerprint
///     make edited (<see cref="GivenForm" />): one appearance dropped, moved, or played again after itself; and a take of
///     one appearance of a section that plays more than once, its section's or a part's, so that an edited song plays a
///     variant of a section (<see cref="Take.Appearance" />); and a take of another kind, a section's chords or who plays,
///     a part's across the song or the drums' fill into a section (<see cref="DrawOtherTake" />); and a value set a section,
///     for every appearance or one (<see cref="DrawSet" />); and now and then a lane's point list (<see cref="DrawPoints" />), one
///     in a bracket (<see cref="DrawBracketPoints" />), a part's instrument changed along an appearance (<see cref="DrawChoices" />), a part's effect switched (<see cref="DrawEffects" />) and a part's line's
///     value set (<see cref="DrawLaneSet" />).
/// </summary>
public static class FormEdits
{
    /// <summary>The stream a song's form edit is drawn from, by its seed, apart from every stream of the song's.</summary>
    private const long EditStream = 0x45646974;

    /// <summary>
    ///     A song's overrides with a form edit drawn on the form its trace records, from its seed, its plays' lean kept, and a
    ///     take of one appearance drawn after it (<see cref="DrawTake" />) and a take of another kind after that
    ///     (<see cref="DrawOtherTake" />) and a value set a section after those (<see cref="DrawSet" />), and the lanes' point lists
    ///     and the parts' instruments along an appearance from streams of their own (<see cref="DrawPoints" />, <see cref="DrawChoices" />), as the editor asks for them; the song made with them is the song
    ///     edited.
    /// </summary>
    public static SongOverrides Edit(ulong seed, SongOverrides overrides, IReadOnlyList<StateTraceEntry> trace)
    {
        var form = (SongStructure)trace.First(x => x.Point == TracePoints.SongForm).Value!;
        var (lean, _) = ((double, bool))trace.First(x => x.Point == TracePoints.PlaysLean).Value!;
        var context = new GenerationContext(Seeds.Derive(seed, EditStream));
        var given = Draw(context, form);
        var take = DrawTake(context, form);
        var other = DrawOtherTake(context, form, take);
        var set = DrawSet(context, form, ChordsOf(trace), DrumRolesOf(trace));
        // the other left out where the song is given a take at its address already, and the set where it is given a set there
        var taken = overrides.Takes ?? [];
        var others = taken.Any(x => (x.Section, x.Part, x.Letter, x.Concern, x.Fill, x.Appearance) == (other.Section, other.Part, other.Letter, other.Concern, other.Fill, other.Appearance))
            ? []
            : new[] { other };
        var sets = overrides.Sets ?? [];
        var drawn = sets.Any(x => SongSets.AddressOf(x) == SongSets.AddressOf(set)) ? [] : new[] { set };
        // and the lanes' point lists of the song and the parts it plays, each lane's from a stream of its own, those at an address
        // given one left out
        var absent = ((IEnumerable<TrackRole>)trace.First(x => x.Point == TracePoints.SongParts).Value!).ToHashSet();
        var ends = (SongEnds)trace.First(x => x.Point == TracePoints.SongEnds).Value!;
        // the swing's where the song swings pairs, as its lane takes none elsewhere
        ImmutableArray<(LaneEntry, TrackRole?)> lanes = [..PointLanes([..SongParts.All.Except(absent)], ((Swing)trace.First(x => x.Point == TracePoints.Swing).Value!).Delay > 0)];
        var points = DrawPoints(seed, form, lanes).Concat(DrawBracketPoints(seed, lanes, ends))
            .Where(x => !sets.Any(given => SongSets.AddressOf(given) == SongSets.AddressOf(x)));
        // and the parts' instruments chosen along an appearance, each part's from a stream of its own, those at an address given one
        // left out
        var choices = DrawChoices(seed, form, [..SongParts.All.Except(absent)]).Where(x => !sets.Any(given => SongSets.AddressOf(given) == SongSets.AddressOf(x)));
        // and the parts' effects switched, each part's from a stream of its own, those at an address given one left out
        var effects = DrawEffects(seed, form, [..SongParts.All.Except(absent)]).Where(x => !sets.Any(given => SongSets.AddressOf(given) == SongSets.AddressOf(x)));
        // and the parts' lines' values, each entry's from a stream of its own, those at an address given one left out
        var lines = DrawLaneSet(seed, form, [..SongParts.All.Except(absent)]).Where(x => !sets.Any(given => SongSets.AddressOf(given) == SongSets.AddressOf(x)));
        return overrides with
        {
            Form = given, PlaysLean = lean, Takes = [..taken, ..(take is null ? (Take[])[] : [take]), ..others], Sets = [..sets, ..drawn, ..points, ..choices, ..effects, ..lines]
        };
    }

    /// <summary>The stream a song's lines' values are set from, by its seed, each entry's keyed from it (<see cref="DrawLaneSet" />).</summary>
    private const long LaneSetStream = 0x4C616E65536574;

    /// <summary>The chance a part's line's value is set, as a user now and then sets a line very stepwise or its accents flat.</summary>
    private const double LaneSetChance = 1.0 / 16;

    /// <summary>
    ///     A value set of each of the parts' lines' values for the parts the song plays (<see cref="SongSets.LineValues" />), at its
    ///     chance, each entry's from a stream of its own, keyed by its name, its part's in it, so that an entry added or a part
    ///     the song plays or leaves out leaves the others' as they were: a quarter's step from its least to its most, on a section
    ///     the traced form plays, for every appearance of it or one of the traced form's, as a value set is (<see cref="DrawSet" />).
    /// </summary>
    /// <param name="parts">The parts the song plays, as its trace records them.</param>
    public static IEnumerable<Set> DrawLaneSet(ulong seed, SongStructure form, IReadOnlyCollection<TrackRole> parts) =>
        SongSets.LineValues.Where(x => parts.Contains(x.Part!.Value)).Select(x =>
        {
            var context = new GenerationContext(Seeds.Derive(seed, x.Name.Aggregate(LaneSetStream, (key, c) => Seeds.Key(key, c))));
            if (!context.TestProbability(LaneSetChance))
                return null;
            int[] ids = [..form.SectionIds.Distinct()];
            var id = ids[context.GenerateInt(0, ids.Length)];
            Appearance? appearance = context.GenerateInt(0, 2) == 0 ? null : new Appearance(context.GenerateInt(0, form.SectionIds.Count(s => s == id)), 0);
            return new Set(form.KeyOf(id), x.Name, null, x.Min + (x.Max - x.Min) * context.GenerateInt(0, 5) / 4.0) { Appearance = appearance };
        }).OfType<Set>();

    /// <summary>The stream a song's effects are switched from, by its seed, each part's keyed from it (<see cref="DrawEffects" />).</summary>
    private const long EffectStream = 0x456666656374;

    /// <summary>The chance a part's effect is switched, and the chance it is switched on rather than off, as a user mostly asks for one the song does not play.</summary>
    private const double EffectChance = 1.0 / 16, EffectOnChance = 0.75;

    /// <summary>
    ///     An effect switched for each part the song plays that has effects (<see cref="SongSets.Effects" />), at its chance, each
    ///     part's from a stream of its own, keyed by its role, so that a part the song plays or leaves out leaves the others'
    ///     as they were: one effect, on or off, on a section the traced form plays, for every appearance of it or one of the
    ///     traced form's, as a value set is (<see cref="DrawSet" />).
    /// </summary>
    /// <param name="parts">The parts the song plays, as its trace records them.</param>
    public static IEnumerable<Set> DrawEffects(ulong seed, SongStructure form, IReadOnlyCollection<TrackRole> parts) =>
        SongSets.Effects.OrderBy(x => x.Key).Where(x => parts.Contains(x.Key)).Select(x =>
        {
            var context = new GenerationContext(Seeds.Derive(seed, Seeds.Key(EffectStream, (long)x.Key + 1)));
            if (!context.TestProbability(EffectChance))
                return null;
            int[] ids = [..form.SectionIds.Distinct()];
            var id = ids[context.GenerateInt(0, ids.Length)];
            Appearance? appearance = context.GenerateInt(0, 2) == 0 ? null : new Appearance(context.GenerateInt(0, form.SectionIds.Count(s => s == id)), 0);
            var option = x.Value.Options[context.GenerateInt(0, x.Value.Options.Length)];
            return new Set(form.KeyOf(id), x.Value.Name, option, context.TestProbability(EffectOnChance) ? 1 : 0) { Appearance = appearance };
        }).OfType<Set>();

    /// <summary>The stream a song's point lists are drawn from, by its seed, each lane's and part's keyed from it (<see cref="DrawPoint" />).</summary>
    private const long PointStream = 0x506F696E7473;

    /// <summary>The chance a song's lane is drawn a point list, and a part's lane of each part it is for, as a song is given a few lists of its many lanes.</summary>
    private const double SongLaneChance = 0.25, PartLaneChance = 1.0 / 32;

    /// <summary>
    ///     A point list drawn for each lane given, the song's and each part's (<see cref="PointLanes" />), each
    ///     from a stream of its own, keyed by the lane's name and its part, so that a lane that starts taking points, or a part the
    ///     song plays or leaves out, leaves the others' lists as they were.
    /// </summary>
    public static IEnumerable<Set> DrawPoints(ulong seed, SongStructure form, IEnumerable<(LaneEntry Lane, TrackRole? Part)> lanes) =>
        lanes.Select(x => DrawPoint(new GenerationContext(Seeds.Derive(seed, PointKey(x.Lane, x.Part))), form, x.Lane, x.Part)).OfType<Set>();

    /// <summary>
    ///     The lists drawn for each lane given in a bracket (<see cref="Bracket" />), the song's and each part's
    ///     (<see cref="PointLanes" />), each from a stream of its own, keyed by the lane's name and its part apart from its lists of the
    ///     appearances (<see cref="DrawPoints" />), so that those are drawn as they were.
    /// </summary>
    /// <param name="ends">The song's intro and ending, as its trace records them, whose brackets a list is drawn into.</param>
    public static IEnumerable<Set> DrawBracketPoints(ulong seed, IEnumerable<(LaneEntry Lane, TrackRole? Part)> lanes, SongEnds ends) =>
        lanes.Select(x => DrawBracketPoint(new GenerationContext(Seeds.Derive(seed, Seeds.Key(BracketStream, PointKey(x.Lane, x.Part)))), ends, x.Lane, x.Part))
            .OfType<Set>();

    /// <summary>The lanes that take points in a song, the song's, the swing's where it swings pairs, and each part's it is for of those it plays, but the riff twin's lanes of its line.</summary>
    /// <param name="parts">The parts the song plays, as its trace records them.</param>
    /// <param name="swingsPairs">Whether the song swings pairs, as its trace records its swing.</param>
    private static IEnumerable<(LaneEntry Lane, TrackRole? Part)> PointLanes(IReadOnlyCollection<TrackRole> parts, bool swingsPairs) =>
        LaneEntries.All.Where(x => x.Adjustment is not null && (swingsPairs || x.Plays != LanePlays.SwingsPairs))
            .SelectMany(lane => lane.Owner == LaneOwner.Song
                ? [(lane, (TrackRole?)null)]
                : parts.Where(x => !lane.NotFor.Contains(x) && LaneEntries.ReadOnlyOn(lane, x) is null).Select(x => (lane, (TrackRole?)x)));

    /// <summary>The stream a song's lists of choices are drawn from, by its seed, each lane's and part's keyed from it (<see cref="DrawChoices" />).</summary>
    private const long ChoiceStream = 0x43686F696365;

    /// <summary>The chance a part's lane of choices is drawn a list, and the chance a point of it returns to the appearance's own, as a user now and then hands a part to another instrument for some bars and back.</summary>
    private const double ChoiceChance = 1.0 / 16, OwnChoiceChance = 0.25;

    /// <summary>
    ///     A list of choices drawn for each lane of them (<see cref="LaneEntries.Choices" />) and each part it is for of those the
    ///     song plays, at its chance, each from a stream of its own, keyed by the lane's name and the part's role, so that every
    ///     other draw is as it was: on a section the traced form plays, for every appearance of it or one of the traced form's, one
    ///     to three points placed as <see cref="DrawPoint" />'s are, each an option of the lane's on the part or the appearance's own.
    /// </summary>
    /// <param name="parts">The parts the song plays, as its trace records them.</param>
    public static IEnumerable<Set> DrawChoices(ulong seed, SongStructure form, IReadOnlyCollection<TrackRole> parts) =>
        from lane in LaneEntries.Choices
        from part in SongParts.All
        where parts.Contains(part) && !lane.NotFor.Contains(part) && LaneEntries.ReadOnlyOn(lane, part) is null
        let context = new GenerationContext(Seeds.Derive(seed, Seeds.Key(ChoiceStream, PointKey(lane, part))))
        where context.TestProbability(ChoiceChance)
        select DrawChoice(context, form, lane, part);

    private static Set DrawChoice(IGenerationContext context, SongStructure form, LaneEntry lane, TrackRole part)
    {
        int[] ids = [..form.SectionIds.Distinct()];
        var id = ids[context.GenerateInt(0, ids.Length)];
        Appearance? appearance = context.GenerateInt(0, 2) == 0 ? null : new Appearance(context.GenerateInt(0, form.SectionIds.Count(x => x == id)), 0);
        var options = SongSets.OptionsOf(lane, part).Remove(SongSets.OwnChoice);
        var points = Enumerable.Range(0, context.GenerateInt(1, 4))
            .Select(_ => (Bar: context.GenerateInt(1, 5), Beat: context.GenerateInt(1, 5), Own: context.TestProbability(OwnChoiceChance), Option: options[context.GenerateInt(0, options.Length)])).ToArray()
            .DistinctBy(x => (x.Bar, x.Beat)).OrderBy(x => x.Bar).ThenBy(x => x.Beat);
        return new Set(form.KeyOf(id), LaneEntries.ChoiceOf(lane, part), string.Join(" ", points.Select(x => $"{x.Bar}:{x.Beat}:{(x.Own ? SongSets.OwnChoice : x.Option)}")), null) { Appearance = appearance };
    }

    /// <summary>The stream a song's lists in the brackets are drawn from, each lane's and part's keyed from it (<see cref="DrawBracketPoints" />).</summary>
    private const long BracketStream = 0x427261636B6574;

    /// <summary>The chance a song's lane is drawn a list in a bracket, and a part's lane of each part it is for, as a user now and then edits a song's ends.</summary>
    private const double BracketSongLaneChance = 1.0 / 8, BracketPartLaneChance = 1.0 / 128;

    /// <summary>
    ///     A lane's list in a bracket, at its chance, in one the song plays it in (<see cref="SongEnds.NotTaken" />), the intro or
    ///     the ending, either as likely where it plays both, but the ending's timing, which its final chord, the band's hit, keeps
    ///     on the beat: one to three points in its first bar, as <see cref="DrawPoint" /> draws them, a count-in's a bar long, a
    ///     part's first in the ending on its first beat, where its chord is struck; none where the chance misses or no bracket
    ///     takes the lane.
    /// </summary>
    public static Set? DrawBracketPoint(IGenerationContext context, SongEnds ends, LaneEntry lane, TrackRole? part)
    {
        if (!context.TestProbability(part is null ? BracketSongLaneChance : BracketPartLaneChance))
            return null;
        Bracket[] brackets = [..new[] { Bracket.Intro, Bracket.Ending }.Where(x => ends.NotTaken(x, lane, part) is null && !(x == Bracket.Ending && lane.Kind == CompositionStateKinds.TimingOffset))];
        if (brackets.Length == 0)
            return null;
        var bracket = brackets.Length == 1 ? brackets[0] : brackets[context.GenerateInt(0, brackets.Length)];
        return new Set(default, LaneEntries.ChoiceOf(lane, part), PointsText(context, lane, 1, part is not null && bracket == Bracket.Ending), null) { Bracket = bracket };
    }

    /// <summary>A lane's stream's key, of its name and its part, a part's by its role, as wide as a seed.</summary>
    private static long PointKey(LaneEntry lane, TrackRole? part) =>
        Seeds.Key(lane.Name.Aggregate(PointStream, (key, c) => Seeds.Key(key, c)), part is { } role ? (long)role + 1 : 0);

    /// <summary>
    ///     A lane's point list, at its chance, on a section the traced form plays, for every appearance of it or one of the traced
    ///     form's, as a value set is (<see cref="DrawSet" />): one to three points, each in one of its first four bars on a beat
    ///     of four, a few past a short appearance's bars or its bar's end left not applied, each at a quarter's step from the
    ///     lane's least to its most, a factor's on its axis, gliding or not; none where the chance misses.
    /// </summary>
    public static Set? DrawPoint(IGenerationContext context, SongStructure form, LaneEntry lane, TrackRole? part)
    {
        if (!context.TestProbability(part is null ? SongLaneChance : PartLaneChance))
            return null;
        int[] ids = [..form.SectionIds.Distinct()];
        var id = ids[context.GenerateInt(0, ids.Length)];
        Appearance? appearance = context.GenerateInt(0, 2) == 0 ? null : new Appearance(context.GenerateInt(0, form.SectionIds.Count(x => x == id)), 0);
        return new Set(form.KeyOf(id), LaneEntries.ChoiceOf(lane, part), PointsText(context, lane, 4), null) { Appearance = appearance };
    }

    /// <summary>
    ///     A lane's points drawn, as a list's option gives them: one to three, each in one of its first bars given on a beat of
    ///     four, at a quarter's step from the lane's least to its most, a factor's on its axis, gliding or not; the first moved to
    ///     the first bar's first beat where <paramref name="fromStart" />.
    /// </summary>
    private static string PointsText(IGenerationContext context, LaneEntry lane, int bars, bool fromStart = false)
    {
        var (least, most, _) = lane.Adjustment!.Value;
        var adds = lane.Kind.Aggregation == Aggregation.Additive;
        var points = Enumerable.Range(0, context.GenerateInt(1, 4)).Select(_ =>
        {
            var (bar, beat, step, glide) = (context.GenerateInt(1, bars + 1), context.GenerateInt(1, 5), context.GenerateInt(0, 5) / 4.0, context.GenerateInt(0, 2) == 1);
            return (bar, beat, Value: Math.Round(adds ? least + (most - least) * step : least * Math.Pow(most / least, step), 3), glide);
        }).DistinctBy(x => (x.bar, x.beat)).OrderBy(x => x.bar).ThenBy(x => x.beat).ToArray();
        if (fromStart)
            points = [..points.Select((x, i) => i == 0 ? x with { bar = 1, beat = 1 } : x).DistinctBy(x => (x.bar, x.beat))];
        return string.Join(" ", points.Select(x => $"{x.bar}:{x.beat}:{(adds && x.Value >= 0 ? "+" : "")}{x.Value.ToString(CultureInfo.InvariantCulture)}{(x.glide ? "g" : "")}"));
    }

    /// <summary>The parts a take of one appearance is drawn of, none for its section's every draw.</summary>
    private static readonly TrackRole?[] TakenParts = [null, TrackRole.Melody, TrackRole.Bass, TrackRole.Drum, TrackRole.Chords];

    /// <summary>
    ///     A take of one appearance of a section the drawn form plays more than once, its section's or a part's, the
    ///     appearance one of the section's in the drawn form, which the form edit may drop, the take then not applied; none
    ///     where no section plays twice.
    /// </summary>
    public static Take? DrawTake(IGenerationContext context, SongStructure form)
    {
        int[] repeated = [..form.SectionIds.Distinct().Where(id => form.SectionIds.Count(x => x == id) > 1)];
        if (repeated.Length == 0)
            return null;
        var id = repeated[context.GenerateInt(0, repeated.Length)];
        var ordinal = context.GenerateInt(0, form.SectionIds.Count(x => x == id));
        var part = TakenParts[context.GenerateInt(0, TakenParts.Length)];
        return new Take(form.KeyOf(id), part, 1, null) { Appearance = new Appearance(ordinal, 0) };
    }

    /// <summary>The parts a take across the song is drawn of.</summary>
    private static readonly TrackRole[] AcrossParts = [TrackRole.Melody, TrackRole.Bass, TrackRole.Drum, TrackRole.Chords];

    /// <summary>
    ///     A take of a kind beside a section's and a part's, each as likely, of a section the drawn form plays: its chords
    ///     (<see cref="TakeConcern.Chords" />), or, where the take of one appearance is its section's, its chords kept under
    ///     it, a chords take 0 of the same appearance; who plays in it (<see cref="TakeConcern.Plays" />); a
    ///     part's across the song; or the drums' fill into it (<see cref="Take.Fill" />), each not applied where the song
    ///     has nothing for it to draw again.
    /// </summary>
    /// <param name="appearance">The take of one appearance drawn before it, none where none was.</param>
    public static Take DrawOtherTake(IGenerationContext context, SongStructure form, Take? appearance)
    {
        int[] ids = [..form.SectionIds.Distinct()];
        var section = form.KeyOf(ids[context.GenerateInt(0, ids.Length)]);
        return context.GenerateInt(0, 4) switch
        {
            0 when appearance is { Part: null } => new Take(appearance.Section, null, 0, null) { Appearance = appearance.Appearance, Concern = TakeConcern.Chords },
            0 => new Take(section, null, 1, null) { Concern = TakeConcern.Chords },
            1 => new Take(section, null, 1, null) { Concern = TakeConcern.Plays },
            2 => new Take(null, AcrossParts[context.GenerateInt(0, AcrossParts.Length)], 1, null),
            _ => new Take(section, TrackRole.Drum, 1, null) { Fill = true }
        };
    }

    // how many chords each section of a song plays before its devices colour them, as its trace records them unset
    private static ImmutableDictionary<int, int> ChordsOf(IReadOnlyList<StateTraceEntry> trace) => trace
        .Where(x => x.Point == TracePoints.SectionValue && x.Appearance is null && x.Value is SectionValueTrace { Choice: var choice } && choice == SongSets.Chords.Name)
        .DistinctBy(x => x.Section)
        .ToImmutableDictionary(x => x.Section, x => SongSets.DegreesOf(((SectionValueTrace)x.Value!).Drawn.Option!)!.Value.Length);

    // the drums' role entries of the drums a song's trace records a role of, in their order, none where the song leaves its drums out
    private static ImmutableArray<Settable> DrumRolesOf(IReadOnlyList<StateTraceEntry> trace)
    {
        var recorded = trace.Where(x => x.Point == TracePoints.SectionValue && x.Value is SectionValueTrace).Select(x => ((SectionValueTrace)x.Value!).Choice).ToHashSet();
        return [..SongSets.DrumRoleDevices.Where(x => recorded.Contains(x.Name))];
    }

    /// <summary>
    ///     A value set of a kind drawn, each as likely, on a section the drawn form plays, for every appearance of it or one of
    ///     the drawn form's, as a take of one appearance is drawn (<see cref="DrawTake" />): its energy a step up or down from
    ///     the song's, its bars, a part playing or resting, how its parts come in, its key, its tempo, its drums' time, its mode,
    ///     a template, its chords' pace, its own chords, as many degrees as divide its chords' count, an instrument of a part drawn,
    ///     its meter, which is set for every appearance alone, a device of its bass, its riff or its melody, a switch's option
    ///     on or off or the bass's cycle, one of its drums or its band, a switch on or off or the share of its bars that roll, a
    ///     quarter's step from none to every one, one of its harmony, a switch on or off, one its stages decide, a switch's
    ///     option on or off or its pedal's place, a part's level at a quarter's step, a part soloing or not, a way of its solo on or
    ///     off, or of a part drawn its articulation or its tremolo on or off or its variant's mode, or of a drum drawn its role,
    ///     which is set for every appearance alone.
    /// </summary>
    /// <param name="chords">How many chords each section plays, by its id, which its own chords' count is drawn to divide.</param>
    /// <param name="drumRoles">The drums' role entries a drum's role is drawn of, the song's drums'; none where it leaves its drums out, no drum's role then drawn.</param>
    public static Set DrawSet(IGenerationContext context, SongStructure form, IReadOnlyDictionary<int, int> chords, IReadOnlyList<Settable> drumRoles)
    {
        int[] ids = [..form.SectionIds.Distinct()];
        var id = ids[context.GenerateInt(0, ids.Length)];
        Appearance? appearance = context.GenerateInt(0, 2) == 0 ? null : new Appearance(context.GenerateInt(0, form.SectionIds.Count(x => x == id)), 0);
        string Option(Settable entry) => entry.Options[context.GenerateInt(0, entry.Options.Length)];
        (string, string?, double?) Pool(Settable entry) => (entry.Name, Option(entry), null);
        // a switch's option on or off
        (string, string?, double?) Switch(Settable entry) => (entry.Name, Option(entry), context.GenerateInt(0, 2));
        // a setting's option at a quarter's step from its least to its most
        (string, string?, double?) Setting(Settable entry) => (entry.Name, Option(entry), entry.Min + (entry.Max - entry.Min) * context.GenerateInt(0, 5) / 4.0);
        (string, string?, double?) Device(Settable entry) => entry.Kind switch { SetKind.Switch => Switch(entry), SetKind.Setting => Setting(entry), _ => Pool(entry) };
        // the devices of the section's own and the parts' levels, each one, and those of a part's own, each family one, of a part
        // drawn
        ImmutableArray<Settable> devices = [..SongSets.LineDevices, ..SongSets.DrumDevices, ..SongSets.HarmonyDevices, ..SongSets.StageDevices, SongSets.Levels, ..SongSets.SoloDevices];
        // and of a drum drawn its role, where the song has drums whose roles it records
        // but its effects, drawn from streams of their own (DrawEffects)
        IReadOnlyList<Settable>[] families =
        [
            ..SongSets.PartDevices.Where(x => x != SongSets.Effects).Select(x => x.OrderBy(e => e.Key).Select(e => e.Value).ToArray()), ..drumRoles.Count > 0 ? new[] { drumRoles } : []
        ];
        Settable OfPart(IReadOnlyList<Settable> family) => family[context.GenerateInt(0, family.Count)];
        (string Choice, string? Option, double? Value) drawn = context.GenerateInt(0, 13 + devices.Length + families.Length) switch
        {
            0 => (SongSets.Energy.Name, null, context.GenerateInt(0, 2) == 0 ? -1.0 : 1.0),
            1 => (SongSets.Length.Name, Option(SongSets.Length), null),
            2 => (SongSets.Plays.Name, Option(SongSets.Plays), context.GenerateInt(0, 2)),
            3 => (SongSets.Texture.Name, Option(SongSets.Texture), null),
            // a key of the entry's but the song's own
            4 => (SongSets.Key.Name, null, context.GenerateInt(0, 11) is var step && step < 5 ? step - 5 : step - 4),
            5 => (SongSets.Tempo.Name, Option(SongSets.Tempo), null),
            6 => (SongSets.TimeFeel.Name, Option(SongSets.TimeFeel), null),
            7 => Pool(SongSets.Mode),
            8 => Pool(SongSets.Progression),
            9 => Pool(SongSets.HarmonicRhythm),
            10 => (SongSets.Chords.Name, DrawDegrees(context, chords[id]), null),
            11 => Pool(SongSets.Instruments[InstrumentParts[context.GenerateInt(0, InstrumentParts.Length)]]),
            12 => Pool(SongSets.Meter),
            // a device of the bass's, the riff's or the melody's, of the drums' or the band's, of the harmony's, of the stages', the
            // parts' levels, or who solos and how
            var kind when kind - 13 < devices.Length => Device(devices[kind - 13]),
            // or a part's articulation, tremolo or variant, or a drum's role
            var kind => Device(OfPart(families[kind - 13 - devices.Length]))
        };
        return new Set(form.KeyOf(id), drawn.Choice, drawn.Option, drawn.Value) { Appearance = SongSets.Settable[drawn.Choice].EveryAppearanceOnly ? null : appearance };
    }

    /// <summary>The parts an instrument set is drawn of, in order (<see cref="SongSets.Instruments" />).</summary>
    private static readonly TrackRole[] InstrumentParts = [..SongSets.Instruments.Keys.Order()];

    /// <summary>A section's own chords drawn, as many degrees, each as likely, as a count drawn of those dividing its chords' count.</summary>
    private static string DrawDegrees(IGenerationContext context, int chords)
    {
        int[] counts = [..Enumerable.Range(1, Math.Min(chords, SongSets.Chords.MaxCount!.Value)).Where(x => chords % x == 0)];
        var count = counts[context.GenerateInt(0, counts.Length)];
        return SongSets.NameOfDegrees(Enumerable.Range(0, count).Select(_ => context.GenerateInt((int)SongSets.Chords.Min!.Value, (int)SongSets.Chords.Max!.Value + 1)));
    }

    /// <summary>The form drawn with one edit of its order, from the sequence given; a form of one appearance played again.</summary>
    public static GivenForm Draw(IGenerationContext context, SongStructure form)
    {
        var count = form.SectionIds.Length;
        List<FormPlace> order = [..Enumerable.Range(0, count).Select(x => new FormPlace(x, 0))];
        var edited = context.GenerateInt(0, count);
        var kind = count > 1 ? context.GenerateInt(0, 3) : 2;
        switch (kind)
        {
            case 0:
                order.RemoveAt(edited);
                break;
            case 1:
                var moved = order[edited];
                order.RemoveAt(edited);
                order.Insert(context.GenerateInt(0, count), moved);
                break;
            default:
                order.Insert(edited + 1, new FormPlace(edited, 1));
                break;
        }

        return new GivenForm(form, [..order]);
    }
}

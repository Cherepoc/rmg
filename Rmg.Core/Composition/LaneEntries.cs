using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>Whose a lane is: the song's, one for the whole band, or each part's.</summary>
public enum LaneOwner
{
    /// <summary>The song's, read off its common timeline, as the tempo is.</summary>
    Song,

    /// <summary>Each part's, read off its notes at each one's onset, as the velocity is.</summary>
    Part
}

/// <summary>Where a lane's kind plays, which the editor serves its lane by and a point is applied by (<c>plans/track-editor/daw.md</c> §5).</summary>
public enum LanePlays
{
    /// <summary>Everywhere, on the song and on every part it is for, a part the song gives none of flat at nothing.</summary>
    Always,

    /// <summary>On every note of every part, as the velocity is struck.</summary>
    EveryNote,

    /// <summary>Where its kind is off its default, as a filter's depth is where a filter plays.</summary>
    OffDefault,

    /// <summary>Where the song swings pairs, its swing's delay above 0, not a lilt alone, a point placed and a glide stepped at them.</summary>
    SwingsPairs
}

/// <summary>Where a lane's points are joined to the song: on its timeline before the notes, the mix's after its filter, or on the notes after their expression.</summary>
public enum LaneLanding
{
    Song,
    Mix,
    Notes
}

/// <summary>Whose points a doubled note takes, one copied onto another part's track: its source's line, or the doubling part's own sound.</summary>
public enum LaneFollows
{
    Line,
    Sound
}

/// <summary>How a point's adjustment is turned into the kind's own unit: not at all, or milliseconds to beats at the tempo where the note plays.</summary>
public enum LaneConversion
{
    None,
    MillisecondsToBeats
}

/// <summary>
///     A lane as the editor draws it (<c>plans/track-editor/daw.md</c> §5): one kind of state along the song, the song's or
///     each part's, its words, and where it plays, as data, so that a new lane needs no page code. A lane that takes points
///     says how much a point may adjust it, its result's domain and where it lands; a read-only one draws its kind without
///     handles, its reason the lane's description.
/// </summary>
/// <param name="Name">The lane's name, as a set of its points will name it, <c>lane.velocity.bass</c>.</param>
/// <param name="Kind">The kind it draws.</param>
/// <param name="Label">Its label, "Velocity".</param>
/// <param name="Unit">The unit its played value reads in, "BPM"; empty for a number of its own.</param>
/// <param name="Decimals">How many decimals its played value is served to, 0 for a whole number.</param>
/// <param name="Plays">Where its kind plays (<see cref="LanePlays" />).</param>
/// <param name="Shown">Its kind's value as it reads, in its unit, such as the tempo's factor in beats a minute.</param>
public sealed record LaneEntry(string Name, IStateKind Kind, string Label, string Unit, int Decimals, LanePlays Plays, Func<double, double> Shown)
{
    /// <summary>
    ///     Whose it is, where its kind lives: the song's for a kind the whole band shares, or one the song's timeline alone
    ///     sets (<see cref="LivesOnTheSong" />), a part's for any other.
    /// </summary>
    public LaneOwner Owner => Kind.IsShared || LivesOnTheSong ? LaneOwner.Song : LaneOwner.Part;

    /// <summary>Whether its kind, though no kind the band shares, is set on the song's timeline alone, one value for every part, as a guitar's stroke is.</summary>
    public bool LivesOnTheSong { get; init; }

    /// <summary>Whether a part's is read each bar, its notes' median, rather than at each onset: a value that zigzags from note to note, as the velocity, the timing and the length do.</summary>
    public bool PerBar { get; init; }

    /// <summary>Its kind's class, a kind not classed failing by name.</summary>
    private LaneKind Classed => LaneKinds.Of(Kind) ?? throw new InvalidOperationException($"{Kind.Name}, the kind of lane {Name}, is not classed in LaneKinds.");

    /// <summary>Whether it takes points: a lane's kind (<see cref="LaneClass.Lane" />); a read-only kind's draws without handles.</summary>
    public bool IsLane => Classed.Class == LaneClass.Lane;

    /// <summary>Whether its points are choices, each an option set outright and held to the next (<see cref="LaneClass.Choice" />), of <see cref="SongSets.OptionsOf" />.</summary>
    public bool IsChoice => Classed.Class == LaneClass.Choice;

    /// <summary>What it is, a lane's, or why it takes no points, a read-only kind's (<see cref="LaneKind.Reason" />).</summary>
    public string Help => Classed.Reason;

    /// <summary>The read-only lanes drawn beside it, by their names, as the swing's lilt is beside its delay.</summary>
    public ImmutableArray<string> Beside { get; init; } = [];

    /// <summary>The parts it is not for: the drums for every expression lane, as their effects are sent once for the song.</summary>
    public ImmutableArray<TrackRole> NotFor { get; init; } = [];

    /// <summary>Whether it is not for a part played twice, a driven guitar's, which plays no sweep (<see cref="DoubleTracking" />).</summary>
    public bool NotForDoubled { get; init; }

    /// <summary>A lane's: how its adjustment is turned into its kind's unit (<see cref="LaneConversion" />).</summary>
    public LaneConversion Conversion { get; init; }

    /// <summary>A lane's: the least and the most a point adjusts it by, a multiplicative lane's reciprocal, and the step a point moves by, in the adjustment's unit; none for a read-only one.</summary>
    public (double Least, double Most, double Step)? Adjustment { get; init; }

    /// <summary>
    ///     A lane's: the least and the most its kind's value may come to, a point's result clamped to them, in the unit its
    ///     adjustment is given in: the kind's own, a multiplicative kind's factor, and the timing's milliseconds; the swing's an
    ///     8ths' pair's, a shorter pair's as much shorter (<see cref="In" />); none for a read-only one.
    /// </summary>
    public (double Lowest, double Highest)? Domain { get; init; }

    /// <summary>The lane as a song of a swing plays it: the swing's adjustment and its domain an 8ths' pair's, a beat long, as much shorter as the song's pair is; any other as it is.</summary>
    public LaneEntry In(Swing swing) => Plays != LanePlays.SwingsPairs ? this : this with
    {
        Adjustment = Adjustment is var (least, most, step) ? (least * swing.Period, most * swing.Period, step * swing.Period) : null,
        Domain = Domain is var (lowest, highest) ? (lowest * swing.Period, highest * swing.Period) : null
    };

    /// <summary>A lane's: where its points land (<see cref="LaneLanding" />); none for a read-only one.</summary>
    public LaneLanding? Landing { get; init; }

    /// <summary>A part's lane's: whose points a doubled note takes (<see cref="LaneFollows" />); none for a song's or a read-only one.</summary>
    public LaneFollows? Follows { get; init; }

    /// <summary>
    ///     A part's lane's: whether the band's hits keep their place under its points, stop time's, the ensemble hits' and the
    ///     final chord's, as the pocket keeps them on the beat (<see cref="Pocket.Anchored" />).
    /// </summary>
    public bool SparesHits { get; init; }

    /// <summary>
    ///     The value entry that sets the same thing a section at a time, by its name (<c>SongSets</c>'): the tempo's
    ///     <c>section.tempo</c>, the velocity's <c>levels</c>; none for any other. It is no value lane of its own, its edits
    ///     shown on this lane's curve (<c>plans/track-editor/daw.md</c> §5).
    /// </summary>
    public string? ValueEntry { get; init; }
}

/// <summary>
///     Every lane the editor draws (<c>plans/track-editor/daw.md</c> §5): each kind classed a lane, and each read-only kind
///     that is a number along a song, as <see cref="LaneKinds" /> classes them; the read-only kinds drawn as no lane of their
///     own are in <see cref="NotDrawn" />, with why, so that <c>LaneKindsTest</c> finds every one in either.
/// </summary>
public static class LaneEntries
{
    private static readonly ImmutableArray<TrackRole> Drums = [TrackRole.Drum];

    private static double Same(double value) => value;

    private static double Percent(double value) => 100 * value;

    // a lane's, taking points
    private static LaneEntry Lane(string name, IStateKind kind, string label, string unit, int decimals, LanePlays plays, Func<double, double> shown,
        (double, double, double) adjustment, (double, double) domain, LaneLanding landing, LaneFollows? follows) =>
        new(name, kind, label, unit, decimals, plays, shown) { Adjustment = adjustment, Domain = domain, Landing = landing, Follows = follows };

    // an expression lane's, a part's sound's: not the drums', whose effects are sent once for the song, and from nothing
    private static LaneEntry Expression(string name, IStateKind kind, string label, string unit, double reach, double highest, LanePlays plays = LanePlays.Always) =>
        Lane(name, kind, label, unit, 0, plays, Same, (-reach, reach, 1), (0, highest), LaneLanding.Notes, LaneFollows.Sound) with { NotFor = Drums };

    private static LaneEntry ReadOnly(string name, IStateKind kind, string label, string unit, int decimals, Func<double, double>? shown = null) =>
        new(name, kind, label, unit, decimals, LanePlays.OffDefault, shown ?? Same);

    // a line's or a chord's, of pitches, which no drum has
    private static LaneEntry Pitched(string name, IStateKind kind, string label, string unit, int decimals) => ReadOnly(name, kind, label, unit, decimals) with { NotFor = Drums };

    /// <summary>The velocity sums its mapping is sampled at, every tenth from -3 to 3, where the fixed scale has long reached its ends.</summary>
    private static readonly ImmutableArray<double> VelocitySums = [..Enumerable.Range(-30, 61).Select(x => x / 10.0)];

    /// <summary>
    ///     The velocity's sum, which a point adjusts, as MIDI plays a single note of it (<see cref="Render.ToMidiVelocity" />),
    ///     continuous, 127 times its share, to two decimals, not rounded to a note-on's whole steps; sampled at every tenth, so
    ///     that the editor shows a point's effect in MIDI with no formula of its own: a note's MIDI velocity scaled by the
    ///     mapping at its sum and the adjustment over the mapping at its sum, which is exact, as every other factor of its
    ///     loudness, a chord's softening, a mute's and a slur's, multiplies it.
    /// </summary>
    public static ImmutableArray<(double Sum, double Midi)> VelocityMapping { get; } = [..VelocitySums.Select(x => (x, Math.Round(127 * Render.ToMidiVelocity(x), 2)))];

    public static ImmutableArray<LaneEntry> All { get; } =
    [
        // the song's
        Lane("tempo", StateKinds.Tempo, "Tempo", "BPM", 1, LanePlays.Always, x => x * Meter.BaseTempo, (0.5, 2, 0.01), (0.25, 4), LaneLanding.Song, null) with { ValueEntry = "section.tempo" },
        // swung no later than a quarter of a pair, its second note half as long as its half, as a dotted 8th and a 16th
        Lane("swing", StateKinds.SwingDelay, "Swing", "beats", 3, LanePlays.SwingsPairs, Same, (-0.25, 0.25, 0.01), (0, 0.25), LaneLanding.Song, null) with
        {
            Beside = ["swingPeriod", "swingLilt", "swingWaltz"]
        },
        Lane("fade", StateKinds.Fade, "Fade", "%", 1, LanePlays.Always, Percent, (0.5, 2, 0.01), (0, 1), LaneLanding.Song, null),
        Lane("mixFilter", CompositionStateKinds.MixClosed, "Mix filter", "% closed", 1, LanePlays.Always, Percent, (-1, 1, 0.05), (0, 1), LaneLanding.Mix, null),

        // each part's: as each note is struck and placed, the line's, which a doubled note takes from its source
        Lane("velocity", StateKinds.Velocity, "Velocity", "MIDI", 1, LanePlays.EveryNote, Same, (-1, 1, 0.05), (-3, 3), LaneLanding.Notes, LaneFollows.Line) with { PerBar = true, ValueEntry = "levels" },
        // each bar's, as a part's pocket plays its roles' offsets apart, a drum's from another's; the band's hits on the beat
        Lane("timing", CompositionStateKinds.TimingOffset, "Timing", "ms", 1, LanePlays.EveryNote, Same, (-50, 50, 1), (-100, 100), LaneLanding.Notes, LaneFollows.Line) with
            { Conversion = LaneConversion.MillisecondsToBeats, PerBar = true, SparesHits = true },

        // and as it sounds, the doubling part's own
        Expression("tone", CompositionStateKinds.Tone, "Tone", "steps darker", 40, 64),
        Expression("pump", CompositionStateKinds.Pump, "Pump", "%", 100, 100),
        Expression("vibrato", CompositionStateKinds.Vibrato, "Vibrato depth", "cents", 50, 100) with { Beside = ["vibratoRate", "vibratoDelay"] },
        Expression("tremolo", CompositionStateKinds.Tremolo, "Tremolo depth", "%", 100, 100),
        Expression("filterDepth", CompositionStateKinds.FilterDepth, "Filter depth", "%", 100, 100, LanePlays.OffDefault) with { Beside = ["filterCycle"] },
        Expression("autoPan", CompositionStateKinds.AutoPan, "Auto-pan", "%", 100, 100) with { NotForDoubled = true },
        // the send, 1 less than the kind, which keeps 0 for a note sent none
        Expression("reverb", CompositionStateKinds.Reverb, "Reverb", "send", 64, 128) with { Shown = x => Math.Max(0, x - 1), Domain = (1, 128) },
        Expression("chorus", CompositionStateKinds.Chorus, "Chorus", "send", 64, 127),

        // read-only: the song's swing beside its delay
        ReadOnly("swingPeriod", StateKinds.SwingPeriod, "Swing pair", "beats", 3),
        ReadOnly("swingLilt", StateKinds.SwingLilt, "Lilt", "of a note", 3),
        ReadOnly("swingWaltz", StateKinds.SwingWaltz, "Waltz", "of a pulse", 3),

        // a part's
        ReadOnly("accentScale", CompositionStateKinds.AccentScale, "Accent", "", 3),
        ReadOnly("accentTop", CompositionStateKinds.AccentTop, "Accent top", "", 0),
        ReadOnly("accentPeriod", CompositionStateKinds.AccentPeriod, "Accent period", "beats", 3),
        ReadOnly("accentPhase", CompositionStateKinds.AccentPhase, "Accent phase", "beats", 3),
        Pitched("voiceLeading", StateKinds.VoiceLeading, "Voice leading", "", 3),
        ReadOnly("wow", CompositionStateKinds.Wow, "Wow", "cents", 0),
        ReadOnly("detune", CompositionStateKinds.Detune, "Detune", "cents", 0),
        // as the realizer reads them, each bar's
        ReadOnly("length", StateKinds.NextNoteDurationFactor, "Length", "of the way on", 2, Realizer.NextNoteDurationFactor) with { PerBar = true },
        ReadOnly("lengthPower", StateKinds.QuarterNoteDurationPower, "Note length", "beats", 2, Realizer.QuarterNoteDuration) with { PerBar = true },
        ReadOnly("legato", CompositionStateKinds.Legato, "Legato", "", 0),
        ReadOnly("palmMute", CompositionStateKinds.PalmMute, "Palm mute", "", 0),
        ReadOnly("strum", CompositionStateKinds.Strum, "Strum", "beats", 3),
        ReadOnly("stroke", CompositionStateKinds.Stroke, "Stroke", "seconds", 3) with { LivesOnTheSong = true },
        ReadOnly("gateLength", CompositionStateKinds.GateLength, "Gate length", "of the gap", 3),
        ReadOnly("gate", CompositionStateKinds.Gate, "Gate", "16ths", 0),
        ReadOnly("vibratoRate", CompositionStateKinds.VibratoRate, "Vibrato rate", "tenths a second", 0),
        ReadOnly("vibratoDelay", CompositionStateKinds.VibratoDelay, "Vibrato wait", "tenths of a cycle", 0),
        ReadOnly("wideVibrato", CompositionStateKinds.WideVibrato, "Wide vibrato", "scale steps", 0),
        ReadOnly("swell", CompositionStateKinds.Swell, "Swell", "", 0),
        ReadOnly("filter", CompositionStateKinds.Filter, "Filter", "", 0),
        ReadOnly("filterCycle", CompositionStateKinds.FilterCycle, "Filter cycle", "beats", 3),
        ReadOnly("echo", CompositionStateKinds.Echo, "Echo", "16ths", 0),
        ReadOnly("program", CompositionStateKinds.Program, "Program", "", 0),
        Pitched("register", CompositionStateKinds.LineRegister, "Register", "semitones", 3),
        Pitched("lift", CompositionStateKinds.LineLift, "Lift", "semitones", 3),
        Pitched("tension", CompositionStateKinds.LineTension, "Tension", "chance", 3),
        Pitched("appoggiatura", CompositionStateKinds.LineAppoggiatura, "Appoggiatura", "chance", 3),
        Pitched("goal", CompositionStateKinds.LineGoal, "Goal", "chance", 3),
        ReadOnly("soloIntensity", CompositionStateKinds.SoloIntensity, "Solo intensity", "", 0)
    ];

    /// <summary>
    ///     The read-only kinds drawn as no lane of their own, by name, with why: a generation kind's, gone before the song is
    ///     put together, and a kind that is no one number along the song.
    /// </summary>
    public static ImmutableDictionary<string, string> NotDrawn { get; } = new Dictionary<string, string>
    {
        ["ScaleOffsets"] = "a scale, its notes' semitones, which the mode's value lane shows",
        ["ArticulationOffset"] = "a drum's walk, each layer's step of it, no one number",
        ["CompositionArpeggioRhythm"] = "encoded, drawn with the arpeggio's value lane",
        ["CompositionArpeggioOrder"] = "encoded, drawn with the arpeggio's value lane",
        ["CompositionArpeggioSlots"] = "encoded, drawn with the arpeggio's value lane"
    }.ToImmutableDictionary();

    /// <summary>
    ///     The lanes of choices (<see cref="LaneEntry.IsChoice" />), a part's instrument alone: their points taken and landed
    ///     (<see cref="LanePoints.Chosen" />), and apart from <see cref="All" />, whose kinds read as numbers: the view serves none,
    ///     as the page draws one's points on the value lane of the entry that sets the same thing.
    /// </summary>
    public static ImmutableArray<LaneEntry> Choices { get; } =
        [new("instrument", CompositionStateKinds.Instrument, "Instrument", "", 0, LanePlays.EveryNote, Same) { NotFor = Drums, Follows = LaneFollows.Sound }];

    private static readonly ImmutableDictionary<string, LaneEntry> ByName = All.Concat(Choices).ToImmutableDictionary(x => x.Name);

    /// <summary>
    ///     Why a lane takes no points on a part beyond its entry, bare, "follows the riff's": the riff's twin's line lanes, as its
    ///     line is the riff's, struck and placed as the riff's is, and its instrument, which is the riff's; none for any other.
    /// </summary>
    public static string? ReadOnlyOn(LaneEntry entry, TrackRole part) => part == TrackRole.RiffTwin && (entry.Follows == LaneFollows.Line || entry.IsChoice) ? "follows the riff's" : null;

    /// <summary>The lane of the name given, a name no lane has failing.</summary>
    public static LaneEntry Of(string name) => ByName.TryGetValue(name, out var entry) ? entry : throw new ArgumentException($"No lane is named {name}.", nameof(name));

    /// <summary>Whether a lane of the name given takes points or is drawn.</summary>
    public static bool Has(string name) => ByName.ContainsKey(name);

    /// <summary>What a point list's choice starts with, the lane's name after it (<see cref="ChoiceOf" />).</summary>
    public const string ChoicePrefix = "lane.";

    /// <summary>
    ///     A lane's point lists' choice (<see cref="SetKind.Points" />): <c>lane.</c> and its name, a part's lane's with its part
    ///     after it, as a part's rhythm names it, <c>lane.velocity.bass</c>.
    /// </summary>
    public static string ChoiceOf(LaneEntry entry, TrackRole? part) =>
        $"{ChoicePrefix}{entry.Name}{(part is { } role ? $".{GenreChoices.Name(role.ToString())}" : "")}";

    /// <summary>The lane a point list's choice names and its part, none for a song's lane (<see cref="ChoiceOf" />); none for a choice that names no lane drawn, or a part none is.</summary>
    public static (LaneEntry Entry, TrackRole? Part)? OfChoice(string choice)
    {
        if (!choice.StartsWith(ChoicePrefix, StringComparison.Ordinal))
            return null;
        var names = choice[ChoicePrefix.Length..].Split('.');
        if (names.Length > 2 || !ByName.TryGetValue(names[0], out var entry))
            return null;
        if (names.Length == 1)
            return (entry, null);
        return Enum.GetValues<TrackRole>().Where(x => GenreChoices.Name(x.ToString()) == names[1]).Select(x => ((LaneEntry, TrackRole?)?)(entry, x)).FirstOrDefault();
    }

    /// <summary>
    ///     A state's value as a number, a kind's that adds or multiplies, or a lowest layer's, 0 where none is set; none for a
    ///     kind whose value is no number.
    /// </summary>
    public static double? NumberOf(object value) => value switch
    {
        double x => x,
        int x => x,
        long x => x,
        LayerValue<double> x => x.Value,
        LayerValue<int> x => x.Value,
        _ => null
    };
}

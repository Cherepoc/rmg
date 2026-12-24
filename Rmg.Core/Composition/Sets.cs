using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A value the editor sets a section, or a part in it, for every time it plays (<see cref="SongOverrides.Sets" />): one
///     of the entries the song decides per section (<see cref="SongSets.Settable" />), a genre choice's option, a part's
///     rhythm setting at its value on the genre's scale, from 0 through 0.5, as the songs have it, to 1, or a value of the
///     section's own, such as its energy, by its amount.
/// </summary>
/// <param name="Section">The section, by what it is (<see cref="SongStructure.KeyOf" />), wherever it plays.</param>
/// <param name="Choice">The entry, by its name, such as "rhythm.bass", "feel.bass", "figure.bass" or "section.energy".</param>
/// <param name="Option">The entry's option: the rhythm's setting, the feel or figure played, or the part that plays or rests; none for an amount.</param>
/// <param name="Value">A setting's value, from 0 to 1, an amount's, or a switch's, 1 on and 0 off; none for a pool's option.</param>
public sealed record Set(SectionKey Section, string Choice, string? Option, double? Value)
{
    /// <summary>The one appearance of the section the value is set in, none for every appearance, where it wins over a set for every appearance of its choice (<see cref="Take.Appearance" />).</summary>
    public Appearance? Appearance { get; init; }

    /// <summary>
    ///     The bracket a lane's point list plays in (<see cref="SetKind.Points" />), the intro before the first section or the
    ///     ending after the last, in place of an appearance: its section then none of the song's, 0, and its appearance none;
    ///     none for a list of an appearance, and for every other set.
    /// </summary>
    public Bracket? Bracket { get; init; }
}

/// <summary>
///     A song's ends, where a lane's point list plays in place of an appearance (<see cref="Set.Bracket" />): the intro before
///     the first section, a count-in, a hook intro or an intro of entries' window, and the ending after the last section, its
///     final chord; a fade's and a strip's tail are appearances already.
/// </summary>
public enum Bracket
{
    /// <summary>The intro before the first section.</summary>
    Intro,

    /// <summary>The ending after the last section, its final chord.</summary>
    Ending
}

/// <summary>What an entry the editor sets is (<see cref="Settable" />), which a value set of it is checked by.</summary>
public enum SetKind
{
    /// <summary>One option of the entry's, such as a part's feel or a section's length.</summary>
    Pool,

    /// <summary>A value from its least to its most for each option, such as a part's rhythm's speed.</summary>
    Setting,

    /// <summary>A number from its least to its most, the entry's alone, such as a section's energy or its key.</summary>
    Amount,

    /// <summary>On or off, 1 or 0, for each option, such as whether a part plays.</summary>
    Switch,

    /// <summary>
    ///     Whole numbers from its least to its most, as many as its most count or fewer, one at least, carried in the option
    ///     spaced, such as a section's chords as degrees, "1 6 4 5" (<see cref="SongSets.DegreesOf" />).
    /// </summary>
    Degrees,

    /// <summary>
    ///     A lane's points in an appearance (<see cref="LaneEntries" />), its choice the lane, a part's lane by its part,
    ///     <c>lane.tempo</c>, <c>lane.velocity.bass</c>, and its option the points, spaced, each its bar from 1 and its beat from 1
    ///     in quarters within the appearance and its adjustment, <c>g</c> after it for a glide: "1:1:1.1 3:2.25:0.9g"
    ///     (<see cref="SongSets.PointsOf" />); a lane of choices' (<see cref="LaneEntry.IsChoice" />) each an option in place of an
    ///     adjustment, <c>lane.instrument.chords</c>, "5:1:drawbarOrgan 7:1:own" (<see cref="SongSets.ChoicesOf" />); kept apart
    ///     from every other set (<see cref="SongSets.Points" />).
    /// </summary>
    Points
}

/// <summary>Where a value set lands (<see cref="Settable" />), which decides whether an appearance's own makes it a variant of its section.</summary>
public enum SetLanding
{
    /// <summary>Where the section is made (<see cref="SectionGenerator.Generate" />), an appearance's own made as a variant of it.</summary>
    Section,

    /// <summary>Where each appearance takes its section (<see cref="GeneratedSection.Appear" />), with no variant.</summary>
    Appearance,

    /// <summary>In a stage after the song is put together, by each appearance, with no variant.</summary>
    Stage
}

/// <summary>
///     An entry the editor may set a section (<see cref="Set" />): its name, as a request names it, its kind, its options,
///     its least and its most, and where it lands.
/// </summary>
/// <param name="Options">The options it names, a pool's, a setting's or a switch's; none for an amount.</param>
/// <param name="Min">The least a value set of it is, a setting's or an amount's; none for a pool, set by its option, or a switch, set 0 or 1.</param>
/// <param name="Max">The most a value set of it is, a setting's or an amount's; none for a pool or a switch.</param>
/// <param name="Whole">Whether a value set of it is a whole number, a key's semitones.</param>
/// <param name="EveryAppearanceOnly">Whether it is set for every appearance of a section only, never for one apart (<see cref="Set.Appearance" />).</param>
public sealed record Settable(string Name, SetKind Kind, ImmutableArray<string> Options, double? Min, double? Max, bool Whole, SetLanding Landing, bool EveryAppearanceOnly)
{
    /// <summary>
    ///     The genre options it covers, each as "choice.option": its draw's and those of the leans that weigh it, a genre
    ///     choice's every option of its own, so that every option of the genre's is an entry's or classed apart from them.
    /// </summary>
    public required ImmutableArray<string> Names { get; init; }

    /// <summary>Whether a value set of it is keyed by its option as well as its section, a setting's and a switch's, each option its own.</summary>
    public bool ByOption => Kind is SetKind.Setting or SetKind.Switch;

    /// <summary>The most numbers a value set of it gives, a degrees' (<see cref="SetKind.Degrees" />); none for any other.</summary>
    public int? MaxCount { get; init; }

    /// <summary>
    ///     Whether a value set on plays where the song drew the device off for the whole song, its gate closed, as stop time and
    ///     ensemble hits play in a song that never stops (<see cref="StopTime.Stops" />); one that does not is played off there by
    ///     the gate's rule.
    /// </summary>
    public bool OpensSongGate { get; init; }

    /// <summary>The group of rows the editor shows it in (<see cref="SetGroup" />); none for an entry the editor places by what it is: a value of the section's own, who plays, a part's instrument, rhythm, feel, figure and arpeggio.</summary>
    public SetGroup? Group { get; init; }

    /// <summary>
    ///     The part whose cell shows its rows, the drums' for a drum device and a drum role's rhythm, feel and figure; none for
    ///     one of the section's, shown at its head, or one whose options are parts.
    /// </summary>
    public TrackRole? Part { get; init; }

    /// <summary>
    ///     What its options are where the editor places their rows by them (<see cref="SetOptions" />): parts, each option's row
    ///     at its part's cell, but a section's effect's at its head, or the drums' roles, a drum's row in the tab of the role it plays; none for any other.
    /// </summary>
    public SetOptions? OptionsAre { get; init; }

    /// <summary>
    ///     Its rows' words, as the editor shows them (<see cref="SetWords" />): a setting's and a switch's one for each of its
    ///     options, in their order, each a row; a pool's, an amount's and degrees' one, its row's, a pool's ends its options' in
    ///     their order.
    /// </summary>
    public required ImmutableArray<SetWords> Words { get; init; }

    /// <summary>
    ///     The genre's chances that draw each of a device's options, by the option, each as one of its <see cref="Names" />
    ///     names it, any of them above 0 at an end making the option one of the genre's; an option with none, such as a bass
    ///     cycle's none, every genre's. Empty for an entry with no group.
    /// </summary>
    public ImmutableDictionary<string, ImmutableArray<string>> Chances { get; init; } = ImmutableDictionary<string, ImmutableArray<string>>.Empty;

    /// <summary>
    ///     The step a value set of it moves by, as the editor offers it, a setting's, where its option's words give none of their
    ///     own (<see cref="SetWords.Step" />), and an amount's; none for another.
    /// </summary>
    public double? Step { get; init; }
}

/// <summary>What an entry's options are, where the editor places its rows by them (<see cref="Settable.OptionsAre" />).</summary>
public enum SetOptions
{
    /// <summary>Parts, by their names (<see cref="GenreChoices.Name" />), each option's row at its part's cell, but a section's effect's at its head: a part's level, who solos, a line's chord.</summary>
    Parts,

    /// <summary>The drums' roles (<see cref="DrumRole" />), a drum's row in the Drums cell's tab of the role it plays: a drum's role.</summary>
    DrumRoles
}

/// <summary>A group of rows the editor shows entries in (<see cref="Settable.Group" />), by what they are of.</summary>
public enum SetGroup
{
    /// <summary>A part's own way of playing its line in a section, at its cell: a bass's octaves, a riff's chugs.</summary>
    Style,

    /// <summary>The section's own tricks, the band's, at its head, each on or off: a push, stop time.</summary>
    Effects,

    /// <summary>The drums' own devices in a section, at their cell, after their roles: ghost notes, hat rolls.</summary>
    Drums,

    /// <summary>Who solos in an appearance, each part's at its cell beside who plays.</summary>
    Solos,

    /// <summary>A part's effects switched on or off in an appearance, each part's at its cell beside who plays: a filter, an echo, a gate.</summary>
    PartEffects
}

/// <summary>
///     A row's words, as the editor shows an entry's option (<see cref="Settable.Words" />): its short label, its help, a
///     device's in one sentence, what may still vary under a set of it (<c>Varies</c>), empty where nothing is said to, and
///     its ends: a switch's words for off and on, each saying what plays, a setting's and an amount's at its least and its
///     most, a pool's each option's; none where the editor words its values otherwise, by the genre's labels, by General
///     MIDI's names or by what they are, a tempo's ratio, a meter's signature or a section's own chords' numerals.
/// </summary>
public sealed record SetWords(string Label, string Help, string Varies, ImmutableArray<string> Ends)
{
    /// <summary>What a setting's share is of, as a value is said, "30% of free bars"; none for another, or a share of the whole.</summary>
    public string? Of { get; init; }

    /// <summary>
    ///     The step its row's slider moves by where its option moves by steps of its own, a part's rhythm's settings that move in
    ///     the engine's steps (<see cref="GenreRhythm.Steps" />); none where it moves as its entry does (<see cref="Settable.Step" />).
    /// </summary>
    public double? Step { get; init; }

    /// <summary>
    ///     The end, 0 or 1, toward which alone a value set of it changes how it plays, a rhythm setting's that moves only one
    ///     way from the middle, as off the beat moves only off it; none for one that moves either way, or another.
    /// </summary>
    public int? Only { get; init; }
}

/// <summary>
///     Why a value set plays otherwise, recorded where the rule applies: a key or a tempo where a stage plays them
///     (<see cref="SetLanding.Stage" />), a section's harmony where it is drawn (<see cref="HarmonySets" />), and its meter
///     where every section's is (<see cref="MeterValue" />).
/// </summary>
public enum StageRule
{
    /// <summary>The song's first appearance, whose key, tempo, mode and meter are the song's, and which never solos.</summary>
    First,

    /// <summary>A loop, which plays in the key and the harmony of the section it loops.</summary>
    Loop,

    /// <summary>A value that does not fit the section, such as a chord's span its phrase cannot hold.</summary>
    Fit,

    /// <summary>A section vamping on its home, which holds its one chord.</summary>
    Vamp,

    /// <summary>A section planing, every chord the home's shape moved.</summary>
    Planing,

    /// <summary>A value the section holds as it is, as a held home holds its first chord.</summary>
    Held,

    /// <summary>A breakdown, whose riff chugs on its pedal, which no twin leads and which plays no solo, a breakdown chorus's built up from the voice among them.</summary>
    Breakdown,

    /// <summary>A part the song leaves out, whose device nothing plays.</summary>
    Absent,

    /// <summary>The riff's twin leading, the riff in single notes, neither in power chords nor chugging.</summary>
    Twin,

    /// <summary>Another device of the section's that excludes it, as a chugging riff a drone and a bass's octaves, a solo a push, stop time a polymeter.</summary>
    Excludes,

    /// <summary>The song's drums marking its form, keeping no time for a ghost note or a hat roll to play around, nor a groove to solo or trade from.</summary>
    Marks,

    /// <summary>A device's condition the section does not meet, as ensemble hits a louder section after them, or stop time a band to stop.</summary>
    Requires,

    /// <summary>A calm or a plucked section, whose broken chords ring, whose guitars pick no tremolo and build none, and which a calm one plays no solo over.</summary>
    Calm,

    /// <summary>The part's point list, which gives it another instrument throughout the appearance, played plain (<see cref="SectionInstrument.Points" />).</summary>
    Points
}

/// <summary>A value as it is set or drawn (<see cref="Set" />): an option, a number, or both, a setting's.</summary>
public sealed record SetValue(string? Option, double? Value);

/// <summary>
///     What a section drew of an entry the editor may set and what it played (<see cref="SongSets.Decide" />), the set's where
///     it is set, by the entry's name and, a setting's or a switch's, its option.
/// </summary>
/// <param name="Appearance">The appearance it was decided in, by its place among the song's sections, an appearance's or a stage's landing; none for the section's.</param>
public sealed record SectionValueTrace(string Choice, string? Option, SetValue Drawn, SetValue Used, int? Appearance)
{
    /// <summary>The rule that plays a set otherwise, where a landing records it (<see cref="SongSets.Switch" />); none where nothing is set, it plays as set or its landing records none.</summary>
    public StageRule? Rule { get; init; }

    /// <summary>
    ///     A part's instrument's: the one the appearance would start on without its choice points, its set's or its own, where
    ///     they start it on another (<see cref="PartProgram.Own" />); none where it starts on its own, and for any other entry.
    /// </summary>
    public SetValue? Own { get; init; }

    /// <summary>
    ///     The values a rule of the section would play otherwise were they set, each with its rule, a device's
    ///     (<see cref="Settable.Group" />), as the section plays its other values: a switch's on or off, a pool's options, a
    ///     setting's most; none for another entry, or where a landing records none.
    /// </summary>
    public ImmutableArray<RefusedValue> Refused { get; init; } = ImmutableArray<RefusedValue>.Empty;

    // alike where everything it records is, its refusals by their values in order
    public bool Equals(SectionValueTrace? other) => other is not null && Choice == other.Choice && Option == other.Option && Drawn == other.Drawn && Used == other.Used
                                                    && Appearance == other.Appearance && Rule == other.Rule && Own == other.Own && Refused.SequenceEqual(other.Refused);

    public override int GetHashCode() => HashCode.Combine(Choice, Option, Drawn, Used, Appearance, Rule, Own, Refused.Length);
}

/// <summary>A value a rule of the section would play otherwise were it set, and the rule (<see cref="SectionValueTrace.Refused" />).</summary>
public sealed record RefusedValue(SetValue Value, StageRule Rule);

/// <summary>
///     What a section played otherwise of a part's rhythm, feel, figure or arpeggio set it, recorded only where a rule plays
///     the set otherwise (<see cref="SongSets.PartEntries" />): the record, its rule typed, and its cause in words, as the rule
///     found it where it applied, worded there at the record's site, not by the comparer that tells it; none for a loop's,
///     which the loop words.
/// </summary>
internal sealed record PartValue(SectionValueTrace Value, string? Cause);

/// <summary>
///     The values a song is set (<see cref="Set" />), each landing where its choice is decided, so that a set draws nothing
///     and every draw is made as it was: a part's rhythm as a difference from what it inherits, its genre's, added at the
///     part's layer in the section, so that every layer below still varies around it as around the genre's, a value set
///     back changing nothing; its feel as its own in the section (<see cref="StateDepths.SectionTrack" />); a figure
///     in place of the one the section draws, where a rule of the section lets it play, and so a chords part's arpeggio; and
///     a line's stepwiseness and a part's dynamics as layers of the part's in the section (<see cref="LineValues" />).
/// </summary>
public sealed class SongSets
{
    private readonly ImmutableDictionary<(long Section, string Choice, string? Option, Appearance? At), double?> _given;

    // the sets as the appearance read in has them, its own choices' in place of every appearance's
    private readonly ImmutableDictionary<(long Section, string Choice, string? Option), double?> _sets;

    // the lanes' point lists as given, by their sections, lanes and appearances, none for every appearance
    private readonly ImmutableDictionary<(long Section, string Choice, Appearance? At), Set> _points;

    // the lanes' point lists in the brackets, by their brackets and lanes
    private readonly ImmutableDictionary<(Bracket Bracket, string Choice), Set> _brackets;

    // the point lists kept apart from every other set, which no reader of the sets meets (Points), those in a bracket apart
    // from those of an appearance (PointsIn)
    public SongSets(IEnumerable<Set> sets) : this(sets.ToLookup(x => IsPoints(x.Choice)))
    {
    }

    private SongSets(ILookup<bool, Set> sets) : this(sets[false].ToImmutableDictionary(x => (x.Section.Value, x.Choice, x.Option, x.Appearance), x => x.Value),
        sets[true].Where(x => x.Bracket is null).ToImmutableDictionary(x => (x.Section.Value, x.Choice, x.Appearance)),
        sets[true].Where(x => x.Bracket is not null).ToImmutableDictionary(x => (x.Bracket!.Value, x.Choice)), null)
    {
    }

    private SongSets(ImmutableDictionary<(long Section, string Choice, string? Option, Appearance? At), double?> given,
        ImmutableDictionary<(long Section, string Choice, Appearance? At), Set> points, ImmutableDictionary<(Bracket Bracket, string Choice), Set> brackets, Appearance? at)
    {
        (_given, _points, _brackets) = (given, points, brackets);
        // what an appearance sets of its own replaces every appearance's at its address: a pool's choice, whose one option it
        // is, an amount, or a setting's or a switch's option, its others as every appearance has them
        (long, string, string?) Address((long Section, string Choice, string? Option, Appearance? At) x) =>
            (x.Section, x.Choice, Settable[x.Choice].ByOption ? x.Option : null);
        var own = given.Keys.Where(x => x.At is { } a && a == at).Select(Address).ToHashSet();
        _sets = given.Where(x => x.Key.At is null ? !own.Contains(Address(x.Key)) : x.Key.At == at)
            .ToImmutableDictionary(x => (x.Key.Section, x.Key.Choice, x.Key.Option), x => x.Value);
        // and a lane's list of its own in place of every appearance's of the lane, by its section and lane, never its option
        var ownLists = points.Keys.Where(x => x.At is { } a && a == at).Select(x => (x.Section, x.Choice)).ToHashSet();
        Points = points.Where(x => x.Key.At is null ? !ownLists.Contains((x.Key.Section, x.Key.Choice)) : x.Key.At == at)
            .ToImmutableDictionary(x => (new SectionKey(x.Key.Section), x.Key.Choice), x => x.Value);
    }

    /// <summary>The sets as an appearance of a section plays them, a choice it is set of its own in place of every appearance's of the choice.</summary>
    public SongSets At(Appearance appearance) => new(_given, _points, _brackets, appearance);

    /// <summary>
    ///     The lanes' point lists (<see cref="SetKind.Points" />), kept apart from every other set, which <see cref="All" /> and
    ///     every reader of the sets never meet: as the appearance read in has them, its own list of a lane in place of its
    ///     section's for every appearance, by the section and the lane; every appearance's alone where none is read in.
    /// </summary>
    public ImmutableDictionary<(SectionKey Section, string Choice), Set> Points { get; }

    /// <summary>The point lists an appearance of a section plays, by the lane's choice, its own over its section's for every appearance: what the landings read.</summary>
    public ImmutableDictionary<string, Set> PointsAt(SectionKey section, Appearance appearance) =>
        At(appearance).Points.Where(x => x.Key.Section == section).ToImmutableDictionary(x => x.Key.Choice, x => x.Value);

    /// <summary>The point lists a bracket plays, by the lane's choice (<see cref="Set.Bracket" />): what the landings read there.</summary>
    public ImmutableDictionary<string, Set> PointsIn(Bracket bracket) =>
        _brackets.Where(x => x.Key.Bracket == bracket).ToImmutableDictionary(x => x.Key.Choice, x => x.Value);

    /// <summary>Whether a choice is a lane's, whose set is a point list (<see cref="SetKind.Points" />).</summary>
    public static bool IsPoints(string choice) => choice.StartsWith(LaneEntries.ChoicePrefix, StringComparison.Ordinal);

    /// <summary>
    ///     Where a set lands, one value an address (<see cref="Check" />): its section, its choice, a setting's or a switch's
    ///     option, and its appearance; a point list's without its option, which is its points, and with its bracket.
    /// </summary>
    public static (SectionKey Section, string Choice, string? Option, Appearance? Appearance, Bracket? Bracket) AddressOf(Set set) =>
        (set.Section, set.Choice, !IsPoints(set.Choice) && Settable[set.Choice].ByOption ? set.Option : null, set.Appearance, set.Bracket);

    /// <summary>
    ///     Whether an appearance of a section is set a value of its own that lands where the section is made, which it is made
    ///     apart from the section's other appearances by (a variant); one that lands in the appearance or a stage makes none.
    /// </summary>
    public bool HasOwn(SectionKey section, Appearance appearance) =>
        // a point list among none of them, as the lanes land after the notes (Points)
        _given.Keys.Any(x => x.Section == section.Value && x.At == appearance && Settable[x.Choice].Landing == SetLanding.Section);

    /// <summary>A section's energy against the song's, in the place of its own layers of it, the lane's steps (<see cref="SectionEnergy" />).</summary>
    public static Settable Energy { get; } = new("section.energy", SetKind.Amount, [], -2, 2, false, SetLanding.Section, false)
    {
        Names = [], Step = 0.25, Words = [new("Energy", "How strongly the section plays against the song: its parts and drums follow; its chords keep the song's.", "", ["Less energy", "More energy"])]
    };

    /// <summary>A section's drums in half time, as written or in double time (<see cref="Groove.DrawTimeFeel" />).</summary>
    public static Settable TimeFeel { get; } = new("section.timeFeel", SetKind.Pool, ["half", "written", "double"], null, null, false, SetLanding.Section, false)
    {
        Names = NamesOf(GenreChoices.FeelChances, "halfTime", "doubleTime"),
        Words = [new("Drums in half or double time", "Whether the drums play the section in half time, as written or in double time.", "", ["Half time", "As written", "Double time"])]
    };

    /// <summary>A time feel as the entry names it, 1, half time, "half", 0 "written" and -1, double time, "double" (<see cref="TimeFeel" />).</summary>
    internal static string NameOfTimeFeel(int feel) => TimeFeel.Options[1 - feel];

    /// <summary>The time feel an option of the entry names, 1 for "half", 0 for "written" and -1 for "double" (<see cref="NameOfTimeFeel" />).</summary>
    internal static int TimeFeelOf(string name) => TimeFeel.Options.IndexOf(name) is var at and >= 0 ? 1 - at : throw new ArgumentException($"{name} is no time feel.", nameof(name));

    /// <summary>How many four-bar phrases a section plays, its pattern played over and over, the genre's lengths by their bars (<see cref="GenreChoices.SectionLength" />).</summary>
    public static Settable Length => Settable[GenreChoices.SectionLength.Name];

    /// <summary>
    ///     Whether a part plays or rests in an appearance, each part with notes of its own by its name (<see cref="Arrangement" />):
    ///     not the riff's twin, which follows the riff, nor the soloist, whose solos are its own.
    /// </summary>
    public static Settable Plays { get; } = new("section.plays", SetKind.Switch, [..SongParts.All.Where(x => x.HasNotesOfItsOwn()).Select(x => GenreChoices.Name(x.ToString()))],
        null, null, false, SetLanding.Appearance, false)
    {
        Names = [..NamesOf(GenreChoices.Rests), ..NamesOf(GenreChoices.Voice, "verses")],
        Words = [..SongParts.All.Where(x => x.HasNotesOfItsOwn()).Select(_ => new SetWords("Plays here",
            "Whether the part plays in the section or rests there. A rule of the song may still play it otherwise, such as a breakdown's or the harmony's need of a chords part.", "",
            ["rests", "plays"]))]
    };

    /// <summary>The part a who-plays set names by its option (<see cref="Plays" />).</summary>
    internal static TrackRole PartOf(string name) => SongParts.All.Single(x => GenreChoices.Name(x.ToString()) == name);

    /// <summary>A part as a who-plays set names it, its option (<see cref="Plays" />).</summary>
    internal static string NameOfPart(TrackRole part) => GenreChoices.Name(part.ToString());

    /// <summary>How an appearance brings its parts in over its phrases, the genre's textures by their names (<see cref="GenreChoices.Texture" />).</summary>
    public static Settable Texture => Settable[GenreChoices.Texture.Name];

    /// <summary>The texture an option of the entry names (<see cref="Texture" />).</summary>
    internal static TextureKind TextureOf(string name) => Enum.GetValues<TextureKind>().Single(x => GenreChoices.Name(x.ToString()) == name);

    /// <summary>A texture as the entry names it, its option (<see cref="Texture" />).</summary>
    internal static string NameOfTexture(TextureKind kind) => GenreChoices.Name(kind.ToString());

    /// <summary>An appearance's key, in semitones from the song's, each key once, the nearest the song's (<see cref="KeyChange" />).</summary>
    public static Settable Key { get; } = new("section.key", SetKind.Amount, [], -5, 6, true, SetLanding.Stage, false)
    {
        Names = [..NamesOf(GenreChoices.KeyChanges, "sections"), ..NamesOf(GenreChoices.SectionKey)],
        Step = 1, Words = [new("Key", "The key the section plays in, in semitones from the song's.", "", ["Lower key", "Raise key"])]
    };

    /// <summary>An appearance's tempo, as a ratio to the song's, each of the engine's factors and the song's own (<see cref="SectionTempo.Factors" />).</summary>
    public static Settable Tempo { get; } = new("section.tempo", SetKind.Pool,
        [..TempoFactors.Order().Select(RatioOf)], null, null, false, SetLanding.Stage, false)
    {
        Names = NamesOf(GenreChoices.SectionChanges, "tempo", "modulation", "eased"), Words = [new("Tempo", "The section's tempo, as a ratio to the song's.", "", [])]
    };

    // the tempos an appearance is set, the engine's factors and the song's own
    private static IEnumerable<double> TempoFactors => SectionTempo.Factors.Select(x => x.Factor).Append(1);

    /// <summary>The factor an option of the entry names, the engine's own, 1 for "1:1" (<see cref="Tempo" />).</summary>
    internal static double TempoOf(string name) =>
        TempoFactors.SingleOrDefault(x => RatioOf(x) == name) is var factor and > 0 ? factor : throw new ArgumentException($"{name} is no tempo.", nameof(name));

    /// <summary>A tempo as the entry names it, its option, none where it is none of them, as one taken by a metric ratio may be (<see cref="Tempo" />).</summary>
    internal static string? NameOfTempo(double factor) => TempoFactors.Where(x => Math.Abs(x - factor) < 1e-9).Select(RatioOf).FirstOrDefault();

    /// <summary>
    ///     A section's mode, the scale its chords and lines are on, on the section's key's tonic, each of the scales by its name
    ///     as the genre's choice of the song's names it (<see cref="GenreChoices.Scale" />); the song's first section's the
    ///     song's.
    /// </summary>
    public static Settable Mode { get; } = new("section.mode", SetKind.Pool, [..GenreChoices.Scale.Options.Select(x => x.Name)], null, null, false, SetLanding.Section, false)
    {
        Names = NamesOf(GenreChoices.Scale),
        Words = [new("Mode", "The mode the section's chords and lines are in, on its key. Its chords move with it, and a progression may no longer fit it.", "", [])]
    };

    /// <summary>
    ///     The progression a section plays, the songs' own drawn or a template the genre names, each relative to the section's
    ///     home, the genre's pool by its names (<see cref="GenreChoices.Progression" />); one set "drawn" plays the section's own.
    /// </summary>
    public static Settable Progression => Settable[GenreChoices.Progression.Name];

    /// <summary>How long a section's chords last, the genre's spans by their names (<see cref="GenreChoices.HarmonicRhythm" />).</summary>
    public static Settable HarmonicRhythm => Settable[GenreChoices.HarmonicRhythm.Name];

    /// <summary>
    ///     A section's own chords, each a degree of the section's scale above its key's tonic, 1 to 7, the quality its mode makes
    ///     it, played over and over through its pattern's chords where their count divides them, the first its home, but in a
    ///     section that ends the song on its tonic; 64 at most.
    /// </summary>
    public static Settable Chords { get; } = new("section.chords", SetKind.Degrees, [], 1, Scales.StepCount, true, SetLanding.Section, false)
    {
        MaxCount = 64, Names = NamesOf(GenreChoices.SectionHome), Words = [new("Chords", "", "", [])]
    };

    /// <summary>The degrees an option of a degrees' entry gives, in order (<see cref="SetKind.Degrees" />); none where it is no whole numbers, single spaced, with no leading zero.</summary>
    public static ImmutableArray<int>? DegreesOf(string option)
    {
        var parts = option.Split(' ');
        return parts.All(x => x.Length is > 0 and <= 9 && x[0] != '0' && x.All(char.IsAsciiDigit)) ? [..parts.Select(int.Parse)] : null;
    }

    /// <summary>Degrees as a degrees' entry gives them, its option, spaced (<see cref="DegreesOf" />).</summary>
    internal static string NameOfDegrees(IEnumerable<int> degrees) => string.Join(" ", degrees);

    /// <summary>
    ///     Whether degrees given play as degrees played (<see cref="DegreesOf" />): laid over and over through as many, as a
    ///     section lays them through its chords, so that "1 5" plays as "1 5 1 5".
    /// </summary>
    internal static bool PlaysAs(string given, string played) => DegreesOf(given) is { } laid && DegreesOf(played) is { } chords
                                                                && chords.Length % laid.Length == 0 && chords.Select((x, i) => x == laid[i % laid.Length]).All(x => x);

    /// <summary>
    ///     A section's meter, every time it plays, each of the meters by its name as the genre's choice of the song's names it
    ///     (<see cref="GenreChoices.Meter" />, <see cref="Composition.Meter.NameOf" />), its phrases as the section's; the song's
    ///     first section's the song's. Set for every appearance only, as the song reads every section's meter before any is
    ///     made: its swing and its waltz, its hook intro, its loops and its drums.
    /// </summary>
    public static Settable Meter { get; } = new("section.meter", SetKind.Pool, [..Composition.Meter.Options.Select(x => Composition.Meter.NameOf(x.Meter))], null, null, false,
        SetLanding.Section, true)
    {
        Names = [..NamesOf(GenreChoices.Meter), ..NamesOf(GenreChoices.SectionChanges, "meter")],
        Words = [new("Meter", "The section's meter, every time it plays. Its phrases keep their bars; its drums, the song's swing and whether it loops the first section follow it.", "", [])]
    };

    /// <summary>The meter an option of the entry names, its groups in their usual order (<see cref="Meter" />).</summary>
    internal static Composition.Meter MeterOf(string name) => Composition.Meter.Options.Select(x => x.Meter).Single(x => Composition.Meter.NameOf(x) == name);

    /// <summary>The scale an option of the entry names (<see cref="Mode" />).</summary>
    public static Scale ScaleOf(string name) => Scales.All.Single(x => GenreChoices.Name(x.Name) == name);

    /// <summary>A scale as the entry names it, its option (<see cref="Mode" />).</summary>
    internal static string NameOfScale(Scale scale) => GenreChoices.Name(scale.Name);

    /// <summary>
    ///     The instrument each part with notes of its own plays in an appearance, in place of the one its plan has there, by
    ///     the part: the chords, the melody, the bass, the pad, the counter-melody, the riff and the rhythm part, each a pool over
    ///     its genre choice's options, every General MIDI instrument by its name (<see cref="GenreChoices.Instruments" />), and
    ///     the solo part's; a part's solo plays on the instrument set, as it plays on the one its line was planned for unset; not
    ///     the riff's twin, which plays what the riff is set.
    /// </summary>
    public static ImmutableDictionary<TrackRole, Settable> Instruments { get; } = GenreChoices.InstrumentPools
        .ToImmutableDictionary(x => x.Role, x => new Settable($"section.{GenreChoices.Instruments[x.Role].Name}", SetKind.Pool,
            [..GenreChoices.Instruments[x.Role].Options.Select(o => o.Name)], null, null, false, SetLanding.Stage, false)
        {
            Names = NamesOf(GenreChoices.Instruments[x.Role]), Part = x.Role,
            Words = [new("Instrument", "The instrument the part plays in the section. Its notes move to its register; its rhythm, its voicings and its articulations stay those written for the instrument the song chose.", "", [])]
        });

    /// <summary>
    ///     The options an entry lists as its role's own, a part's instrument's, which its options list first, every other General
    ///     MIDI instrument after them (<see cref="InstrumentRole.Everything" />); none for any other entry.
    /// </summary>
    public static ImmutableArray<string>? RoleOptionsOf(Settable entry) => InstrumentPartOf(entry.Name) is { } part
        ? [..InstrumentsOverTime.RoleOf(part)!.Instruments.Select(x => GenreChoices.Name(x.Name))]
        : null;

    /// <summary>The part an instrument entry is of, by its name; none for another entry (<see cref="Instruments" />).</summary>
    internal static TrackRole? InstrumentPartOf(string choice) => Instruments.Where(x => x.Value.Name == choice).Select(x => (TrackRole?)x.Key).FirstOrDefault();

    /// <summary>The program an option of a part's instrument entry names (<see cref="Instruments" />).</summary>
    internal static int ProgramOf(TrackRole part, string name) => InstrumentsOverTime.RoleOf(part)!.Everything.Single(x => GenreChoices.Name(x.Name) == name).Program;

    /// <summary>A program as a part's instrument entry names it, its option, every General MIDI instrument's name, the role's own or not (<see cref="Instruments" />).</summary>
    internal static string NameOfProgram(TrackRole part, int program) => GenreChoices.Name(InstrumentsOverTime.RoleOf(part)!.Everything.Single(x => x.Program == program).Name);

    /// <summary>Whether a section's bass plays in octaves, its weak notes after one of the same chord an octave from it (<see cref="GenreChoices.OctaveBass" />).</summary>
    public static Settable OctaveBass { get; } = new("octaveBass", SetKind.Switch, ["octaves"], null, null, false, SetLanding.Section, false) {
        Names = NamesOf(GenreChoices.OctaveBass), Group = SetGroup.Style, Part = TrackRole.Bass, Chances = ChancesOf("octaves", "octaveBass.sections"),
        Words = [new("Octaves", "Whether the bass plays a weak note after another of the same chord an octave from it; a walk, a doubled line or a note leading into the next chord stays as it is.",
            LineVaries, ["no octaves", "octaves"])]
    };

    /// <summary>
    ///     The cycle a section's bass plays on its strong beats while a chord lasts: none, its root and fifth by turns, or a
    ///     boogie, which plays over the alternation (<see cref="GenreChoices.AlternatingBass" />).
    /// </summary>
    public static Settable BassCycle { get; } = new("section.bassCycle", SetKind.Pool, ["none", "rootAndFifth", "boogie"], null, null, false, SetLanding.Section, false)
    {
        Names = NamesOf(GenreChoices.AlternatingBass), Group = SetGroup.Style, Part = TrackRole.Bass, Chances = ChancesOf("rootAndFifth", "alternatingBass.sections").Add("boogie", ["alternatingBass.boogie"]),
        Words = [new("Cycle", "Whether the bass plays its root on its strong beats while a chord lasts, its root and fifth by turns, or a boogie.",
            "Its notes between them and its rhythm still vary as the section draws them.", ["no cycle", "root and fifth", "a boogie"])]
    };

    // a device's option drawn by chances of its genre's (Settable.Chances)
    private static ImmutableDictionary<string, ImmutableArray<string>> ChancesOf(string option, params string[] chances) =>
        ImmutableDictionary<string, ImmutableArray<string>>.Empty.Add(option, [..chances]);

    // what may still vary under a set of a line's device: its notes and rhythm
    private const string LineVaries = "Its notes and its rhythm still vary as the section draws them.";

    /// <summary>A bass cycle as the entry names it, a boogie's over an alternation's (<see cref="BassCycle" />).</summary>
    internal static string NameOfCycle(bool alternates, bool boogie) => BassCycle.Options[boogie ? 2 : alternates ? 1 : 0];

    /// <summary>
    ///     The section's riff's devices, each on or off: in power chords, its and the guitars' repeats palm-muted, droning on
    ///     its open string, and on a hook, its first bar's notes kept over the chords after it (<see cref="GenreChoices.Riff" />).
    /// </summary>
    public static Settable Riff { get; } = new("riff", SetKind.Switch, ["powerChords", "chugs", "drone", "hook"], null, null, false, SetLanding.Section, false)
    {
        Names = NamesOf(GenreChoices.Riff, "powerChords", "chugs", "drone", "hook"), Group = SetGroup.Style, Part = TrackRole.Riff, Chances = new[] { "powerChords", "chugs", "drone", "hook" }.ToImmutableDictionary(x => x, x => ImmutableArray.Create($"riff.{x}")),
        Words =
        [
            new("Power chords", "Whether the riff plays its notes as power chords, each with its fifth, rather than single notes.", LineVaries, ["single notes", "power chords"]),
            new("Chugs", "Whether the riff's repeated notes are palm-muted, and the other guitars' and a picked bass's with them.", LineVaries, ["no chugs", "chugs"]),
            new("Drone", "Whether the riff drones on its open string between its notes, in single notes.", LineVaries, ["no drone", "a drone"]),
            new("Hook", "Whether the riff keeps its first bar's notes over the chords after it, rather than following each chord.", LineVaries, ["no hook", "a hook"])
        ]
    };

    /// <summary>
    ///     Whether a section's melody plays on a hook, its repeats its first bar's, a chorus's by its role or any other's, its
    ///     repeats moved along the scale as the section draws it (<see cref="GenreChoices.Hook" />).
    /// </summary>
    public static Settable Hook { get; } = new("section.hook", SetKind.Switch, ["hook"], null, null, false, SetLanding.Section, false) {
        Names = NamesOf(GenreChoices.Hook), Group = SetGroup.Style, Part = TrackRole.Melody, Chances = ChancesOf("hook", "hook.choruses", "hook.sections"),
        Words = [new("Hook", "Whether the melody repeats its first bar's rhythm, its repeats moved along the scale.", LineVaries, ["no hook", "a hook"])]
    };

    /// <summary>Whether a section's melody is sung in 8ths, no note of it shorter (<see cref="GenreChoices.Sung" />).</summary>
    public static Settable Sung { get; } = new("sung", SetKind.Switch, ["eighths"], null, null, false, SetLanding.Section, false) {
        Names = NamesOf(GenreChoices.Sung, "eighths"), Group = SetGroup.Style, Part = TrackRole.Melody, Chances = ChancesOf("eighths", "sung.eighths"),
        Words = [new("In 8ths", "Whether the melody is sung in 8ths, no note of it shorter.", LineVaries, ["no 8ths run", "sung in 8ths"])]
    };

    /// <summary>Whether the riff's twin leads a section, the riff busier and in single notes, played as a soloist plays (<see cref="GenreChoices.Doubling" />).</summary>
    public static Settable TwinLead { get; } = new("section.twinLead", SetKind.Switch, ["twin"], null, null, false, SetLanding.Section, false)
    {
        Names = NamesOf(GenreChoices.Doubling, "twin"), Group = SetGroup.Style, Part = TrackRole.Riff, Chances = ChancesOf("twin", "doubling.twin"),
        Words = [new("Twin lead", "Whether the riff's twin leads the section beside the riff, which plays busier and in single notes.", "The twin's notes still follow the riff's as the section draws them.",
            ["no twin lead", "a twin lead"])]
    };

    /// <summary>The devices of a section's bass, its riff and its melody the editor sets (<see cref="SectionGenerator" />).</summary>
    public static ImmutableArray<Settable> LineDevices { get; } = [OctaveBass, BassCycle, Riff, Hook, Sung, TwinLead];

    /// <summary>
    ///     Whether a section's snare plays ghost notes around its backbeat, the song's snares keeping it, as their roles are
    ///     drawn for the song, not a section's (<see cref="GenreChoices.Ghosts" />, how many its lean).
    /// </summary>
    public static Settable Ghosts { get; } = new("ghosts", SetKind.Switch, ["ghosts"], null, null, false, SetLanding.Section, false)
    {
        Names = [..NamesOf(GenreChoices.Ghosts), ..NamesOf(GenreChoices.GhostNotes)], Group = SetGroup.Drums, Part = TrackRole.Drum, Chances = ChancesOf("ghosts", "ghosts.sections"),
        Words = [new("Ghost notes", "Whether the snare plays soft ghost notes around its backbeat, as many as the song draws.", "Which 16ths it ghosts still varies as the section draws them.",
            ["no ghost notes", "ghost notes"])]
    };

    /// <summary>
    ///     How often a bar of an appearance rolls where no fill, build or stop takes it, its hi-hat keeping time rolling into one
    ///     of its beats, in place of the chance the song draws each bar's by, the roll's speed as the song draws it
    ///     (<see cref="GenreChoices.HatRolls" />, its speed's pool its lean).
    /// </summary>
    public static Settable HatRolls { get; } = new("hatRolls", SetKind.Setting, ["bars"], 0, 1, false, SetLanding.Stage, false)
    {
        Names = [..NamesOf(GenreChoices.HatRolls), ..NamesOf(GenreChoices.HatRollRate)], Group = SetGroup.Drums, Part = TrackRole.Drum, Step = 0.05, Chances = ChancesOf("bars", "hatRolls.bars"),
        Words = [new("Hat rolls", "The share of its free bars, those no fill, build or stop takes, whose hi-hat rolls into a beat.",
            "Which bars roll, how long and how fast still vary as the song draws them.", ["no rolls", "every free bar"]) { Of = "free bars" }]
    };

    /// <summary>Whether a section's band pushes its chord changes an eighth early, every part that strikes them and the kick and crash (<see cref="GenreChoices.Push" />).</summary>
    public static Settable Push { get; } = new("push", SetKind.Switch, ["changes"], null, null, false, SetLanding.Section, false) {
        Names = NamesOf(GenreChoices.Push), Group = SetGroup.Effects, Chances = ChancesOf("changes", "push.sections"),
        Words = [new("Push", "Whether the band pushes its chord changes an eighth early, every part that strikes them and the kick and crash with it.", "Which changes it pushes still follows the chords as the section draws them.",
            ["changes on the beat", "changes pushed"])]
    };

    /// <summary>
    ///     Whether a section runs its riff and bass, and the kick it draws, in a cycle across the bar, the cycle as the section
    ///     draws it (<see cref="GenreChoices.Polymeter" />, whether it closes and its cells' lengths its leans).
    /// </summary>
    public static Settable Polymeter { get; } = new("polymeter", SetKind.Switch, ["cycle"], null, null, false, SetLanding.Section, false)
    {
        Names = [..NamesOf(GenreChoices.Polymeter), ..NamesOf(GenreChoices.PolymeterCell)], Group = SetGroup.Effects, Chances = ChancesOf("cycle", "polymeter.sections"),
        Words = [new("Polymeter", "Whether the riff, the bass and the kick run in a cycle across the bar, its length as the section draws it.",
            "Its cycle's length still varies as the section draws it.", ["no polymeter", "polymeter across the bar"])]
    };

    /// <summary>
    ///     Whether an appearance plays its first phrase in stop time, the whole band striking each bar's first beat under the
    ///     lines, in a song that stops or not (<see cref="GenreChoices.StopTime" />, its sections' and their later appearances').
    /// </summary>
    public static Settable Stops { get; } = new("section.stops", SetKind.Switch, ["stopTime"], null, null, false, SetLanding.Stage, false)
    {
        Names = NamesOf(GenreChoices.StopTime), OpensSongGate = true, Group = SetGroup.Effects, Chances = ChancesOf("stopTime", "stopTime.sections"),
        Words = [new("Stop time", "Whether the whole band strikes each bar's first beat of the first phrase and rests under the lines, even in a song that never stops otherwise.",
            "The parts that carry its bars still follow the section as it plays.", ["no stop time", "stop time"])]
    };

    /// <summary>
    ///     Whether a section's band strikes its last bar before a louder section in ensemble hits, on the ground's notes, in a
    ///     song that stops or not (<see cref="GenreChoices.EnsembleHits" />).
    /// </summary>
    public static Settable EnsembleHits { get; } = new("ensembleHits", SetKind.Switch, ["hits"], null, null, false, SetLanding.Section, false)
    {
        Names = NamesOf(GenreChoices.EnsembleHits), OpensSongGate = true, Group = SetGroup.Effects, Chances = ChancesOf("hits", "ensembleHits.sections"),
        Words = [new("Ensemble hits", "Whether the band strikes together on the kick's notes of the last bar before a louder section, even in a song that never stops otherwise.",
            "Its hits still fall where the section's kick plays them.", ["no ensemble hits", "ensemble hits"])]
    };

    /// <summary>The drums' and the band's devices of a section the editor sets, decided in the stages that play them (<see cref="SongStages" />).</summary>
    public static ImmutableArray<Settable> DrumDevices { get; } = [Ghosts, HatRolls, Push, Polymeter, Stops, EnsembleHits];

    /// <summary>
    ///     Whether a section's pattern turns around in its last bar, its last chord the fifth's and the one before it the
    ///     second's where the bar holds two, leading back to its start (<see cref="GenreChoices.Turnaround" />).
    /// </summary>
    public static Settable Turnaround { get; } = new("turnaround", SetKind.Switch, ["turnaround"], null, null, false, SetLanding.Section, false)
    {
        Names = NamesOf(GenreChoices.Turnaround), Group = SetGroup.Effects, Chances = ChancesOf("turnaround", "turnaround.sections"),
        Words = [new("Turnaround", "Whether the pattern's last bar turns back to its start, its last chord on the fifth, the one before it on the second where the bar holds two.",
            HarmonyVaries, ["no turnaround", "a turnaround"])]
    };

    /// <summary>
    ///     Whether a section vamps on its home chord, every chord of its pattern the home, struck again at each change, the
    ///     cadence's raise let go of (<see cref="GenreChoices.Vamp" />).
    /// </summary>
    public static Settable Vamp { get; } = new("vamp", SetKind.Switch, ["vamp"], null, null, false, SetLanding.Section, false)
    {
        Names = NamesOf(GenreChoices.Vamp), Group = SetGroup.Effects, Chances = ChancesOf("vamp", "vamp.sections"),
        Words = [new("Vamp", "Whether the section sits on its home chord throughout, struck again at every change, as a funk band vamps.",
            "How often it is struck and every part's line still vary as the section draws them.", ["chords that move", "a vamp on one chord"])]
    };

    /// <summary>
    ///     Whether a section planes, every chord the home chord's shape moved by its root, the song's last sliding home at its
    ///     end (<see cref="GenreChoices.Planing" />; whether its chords take modes of their own a draw of its own, no set's).
    /// </summary>
    public static Settable Planing { get; } = new("planing", SetKind.Switch, ["planing"], null, null, false, SetLanding.Section, false)
    {
        Names = NamesOf(GenreChoices.Planing, "sections"), Group = SetGroup.Effects, Chances = ChancesOf("planing", "planing.sections"),
        Words = [new("Planing", "Whether every chord takes the home chord's shape, slid up or down to its root, as parallel chords slide.",
            "Its slides and whether its chords each take a different mode still vary as the section draws them.", ["chords in the key", "planed chords"])]
    };

    /// <summary>
    ///     Whether a section's cadence deceives, its last pass's fifth moving to the sixth rather than home and the pass played
    ///     again to close home, the section a pass longer, where its chords cadence home and it plays its pattern twice or more
    ///     (<see cref="GenreChoices.DeceptiveCadence" />).
    /// </summary>
    public static Settable DeceptiveCadence { get; } = new("deceptiveCadence", SetKind.Switch, ["deceptive"], null, null, false, SetLanding.Section, false)
    {
        Names = NamesOf(GenreChoices.DeceptiveCadence), Group = SetGroup.Effects, Chances = ChancesOf("deceptive", "deceptiveCadence.sections"),
        Words = [new("Deceptive cadence", "Whether the last pass's fifth moves to the sixth rather than home, and the pass plays again to close home, the section a pass longer.",
            HarmonyVaries, ["a cadence home", "a deceptive cadence"])]
    };

    // what may still vary under a set of a device of the harmony: its other chords
    private const string HarmonyVaries = "Its other chords still follow the section's progression as it draws them.";

    /// <summary>The devices of a section's harmony the editor sets, drawn and decided with its harmony (<see cref="HarmonySets" />).</summary>
    public static ImmutableArray<Settable> HarmonyDevices { get; } = [Turnaround, Vamp, Planing, DeceptiveCadence];

    /// <summary>
    ///     Where a section's bass holds a pedal, or its pad where the song has no bass: none, its home under its first phrase, its
    ///     dominant under its last, or its home under the whole of it, a drone, under chords that change there
    ///     (<see cref="SectionPedals" />; a six-four's and a key change's pedals their own).
    /// </summary>
    public static Settable Pedal { get; } = new("section.pedal", SetKind.Pool, ["none", ..SectionPedals.Places.Select(x => NameOfPedal(x.Place))], null, null, false, SetLanding.Section, false)
    {
        Names = [..NamesOf(GenreChoices.HarmonyDevices, "pedal"), ..NamesOf(GenreChoices.SectionPedal)], Group = SetGroup.Effects,
        Chances = ChancesOf("home", "harmonyDevices.pedal").Add("dominant", ["harmonyDevices.pedal"]).Add("drone", ["sectionPedal.drone"]),
        Words = [new("Pedal", "Whether the bass, or the pad where the song has no bass, holds one note under chords that change, its home under the first phrase, its dominant under the last or its home throughout.",
            "Its chords above it still follow the section as it draws them.", ["no pedal", "home under the first phrase", "dominant under the last phrase", "a drone throughout"])]
    };

    /// <summary>A pedal's place as the entry names it, its option (<see cref="Pedal" />).</summary>
    internal static string NameOfPedal(PedalPlace place) => GenreChoices.Name(place.ToString());

    /// <summary>The place an option of the entry names, none for "none" (<see cref="Pedal" />).</summary>
    internal static PedalPlace? PedalOf(string name) => name == "none" ? null : SectionPedals.Places.Select(x => x.Place).Single(x => NameOfPedal(x) == name);

    /// <summary>
    ///     Whether a section's held chords move inside: a chromatic inner line, the line cliché, in a chord held two bars, and a
    ///     suspension, its third lifted or lowered and back, in one held a bar (<see cref="InnerLines" />).
    /// </summary>
    public static Settable InnerHarmony { get; } = new("harmonyDevices", SetKind.Switch, ["innerLine", "suspension"], null, null, false, SetLanding.Section, false)
    {
        Names = NamesOf(GenreChoices.HarmonyDevices, "innerLine", "suspension"), Group = SetGroup.Effects,
        Chances = ChancesOf("innerLine", "harmonyDevices.innerLine").Add("suspension", ["harmonyDevices.suspension"]),
        Words =
        [
            new("Inner line", "Whether a chord held two bars or more moves a chromatic line inside, its root falling a semitone each quarter, as C, Cmaj7, C7, C6.",
                "Which held chords it moves in still follows the chords as the section draws them.", ["held chords still", "an inner line"]),
            new("Suspension", "Whether a chord held a bar or more is suspended, its third lifted to the fourth or lowered to the second and back.",
                "Which held chords it suspends and how still vary as the section draws them, its cadence's always and the others now and then, so a section whose cadence holds none may suspend none.", ["held chords as they are", "suspended chords"])
        ]
    };

    /// <summary>
    ///     Whether a section calls and its band answers, the melody singing each phrase's first half and the riff, or the
    ///     counter-melody where no riff plays, its second, where its phrases split in two (<see cref="Composition.CallAndResponse" />).
    /// </summary>
    public static Settable CallAndResponse { get; } = new("callAndResponse", SetKind.Switch, ["calls"], null, null, false, SetLanding.Section, false)
    {
        Names = NamesOf(GenreChoices.CallAndResponse), Group = SetGroup.Effects, Chances = ChancesOf("calls", "callAndResponse.sections"),
        Words = [new("Call and response", "Whether the melody sings each phrase's first half and the riff, or the counter-melody, answers in its second.",
            "Which phrases a part answers still follows who plays there.", ["no call and response", "call and response"])]
    };

    /// <summary>Whether the solo part answers the melody in an appearance's gaps outside its solos, now and then, in its soloist's vocabulary (<see cref="Composition.SoloAnswers" />).</summary>
    public static Settable SoloAnswers { get; } = new("soloAnswers", SetKind.Switch, ["answers"], null, null, false, SetLanding.Stage, false)
    {
        Names = NamesOf(GenreChoices.SoloAnswers), Group = SetGroup.Effects, Chances = ChancesOf("answers", "soloAnswers.sections"),
        Words = [new("Solo answers", "Whether the solo part answers the melody in the gaps between its phrases with short new lines.",
            "Which gaps it answers and its lines still vary as the song draws them.", ["no answers", "the solo part answers"])]
    };

    /// <summary>
    ///     Whether an appearance's riff lands on a chord where it starts, and its melody leans on double stops on every bar's
    ///     downbeat, the band's chord under their notes, where their instrument plays chords (<see cref="Composition.LineChords" />).
    /// </summary>
    public static Settable LineChords { get; } = new("lineChords", SetKind.Switch, ["riff", "melody"], null, null, false, SetLanding.Stage, false)
    {
        Names = NamesOf(GenreChoices.LineChords), Group = SetGroup.Effects, OptionsAre = SetOptions.Parts, Chances = ChancesOf("riff", "lineChords.riff").Add("melody", ["lineChords.melody"]),
        Words =
        [
            new("Riff's chord", "Whether the riff lands on a chord where the section starts, as a guitar hits one with the crash.", "How many notes it stacks still varies as the song draws it.",
                ["single notes", "a chord at the start"]),
            new("Melody's double stops", "Whether the melody leans on a double stop on every bar's downbeat, as a pianist or a guitarist plays a tune.", "Its notes still vary as the song draws them.",
                ["single notes", "double stops"])
        ]
    };

    /// <summary>The devices of a section's lines and harmony the editor sets, decided in the stages that play them after the song is put together (<see cref="SongStages" />).</summary>
    public static ImmutableArray<Settable> StageDevices { get; } = [Pedal, InnerHarmony, CallAndResponse, SoloAnswers, LineChords];

    // the parts whose sound the editor sets, each with an instrument of its own but the soloist, whose solos are its own
    private static IEnumerable<TrackRole> SoundParts => Instruments.Keys.Where(x => x != TrackRole.Solo);

    /// <summary>
    ///     How a part articulates its notes in an appearance, each on or off, by the part, the options its role plays
    ///     (<see cref="Composition.Articulations.Allows" />): a line's steps slurred, a piano's held chords rolled, the chords struck short,
    ///     broken chords let ring, whole chords cycled at a chip's frame rate, a 16th chain's notes muted between the 8ths; in
    ///     place of the part's own for the song (<see cref="GenreChoices.Articulation" />); not the riff's twin, which plays as
    ///     the riff, nor the soloist, whose solos are its own.
    /// </summary>
    public static ImmutableDictionary<TrackRole, Settable> Articulations { get; } = SoundParts.ToImmutableDictionary(role => role, role =>
    {
        ImmutableArray<string> options = [..Composition.Articulations.Flags.Select(x => x.Option).Where(x => Composition.Articulations.Allows(role, x))];
        return new Settable($"section.articulation.{NameOfPart(role)}", SetKind.Switch, options, null, null, false, SetLanding.Stage, false)
        {
            Names = NamesOf(GenreChoices.Articulation, [..options]), Group = SetGroup.Style, Part = role,
            Chances = options.ToImmutableDictionary(x => x, x => ImmutableArray.Create($"{GenreChoices.Articulation.Name}.{x}")),
            Words = [..options.Select(x => ArticulationWords[x])]
        };
    });

    private const string ArticulationVaries = "Which notes it touches still follows the part's line as the section draws it; a note doubling another part's line plays as that part does.";

    // each articulation's words
    private static ImmutableDictionary<string, SetWords> ArticulationWords => new Dictionary<string, SetWords>
    {
        ["legato"] = new("Legato", "Whether the part slurs its steps, a note a step from the one before tied into it.", ArticulationVaries, ["struck notes", "slurred steps"]),
        ["roll"] = new("Rolled chords", "Whether a piano's held chords of three notes or more are rolled upward.", ArticulationVaries, ["struck together", "rolled"]),
        ["stabs"] = new("Stabs", "Whether the chords are struck short, as a skank's chop.", ArticulationVaries, ["held chords", "stabs"]),
        ["letRing"] = new("Let ring", "Whether broken chords ring on under the notes after them; a calm or a plucked section's always ring.", ArticulationVaries, ["damped", "let ring"]),
        ["frames"] = new("Frame cycling", "Whether whole chords cycle their notes at a sound chip's frame rate.", ArticulationVaries, ["whole chords", "cycled at the frame rate"]),
        ["deadNotes"] = new("Dead notes", "Whether a 16th chain's notes between the 8ths are muted.", ArticulationVaries, ["every note ringing", "dead notes"])
    }.ToImmutableDictionary();

    /// <summary>
    ///     Whether a part tremolo-picks its notes in an appearance, a riff's, a rhythm part's or a lead's, at a step the
    ///     appearance draws by its energy, and whether it builds, picking faster and faster through its last bar into a louder
    ///     appearance or over a build into a drop, a line's or a part's chords, by the part (<see cref="Composition.Articulations.Allows" />,
    ///     <see cref="GenreChoices.Articulation" />, its speed and whether it is carried through its rests the song's).
    /// </summary>
    public static ImmutableDictionary<TrackRole, Settable> Tremolos { get; } = SoundParts
        .Where(role => Composition.Articulations.Allows(role, "tremolo") || Composition.Articulations.Allows(role, "tremoloBuild"))
        .ToImmutableDictionary(role => role, role =>
        {
            // each option, the genre's option it covers, and its words, where the part plays it
            (string Option, string Genre, SetWords Words)[] options =
            [
                ..new (string Option, string Genre, SetWords Words)[]
                {
                    ("picked", "tremolo", new("Tremolo picking", "Whether the part tremolo-picks its notes, the finer the more energy the section has; never in a calm section, whose guitars ring.",
                        "Its step still varies as the section draws it, its speed as the song draws it.", ["single strokes", "tremolo-picked"])),
                    ("built", "tremoloBuild", new("Build", "Whether the part picks faster and faster through its last bar into a louder section, or over a drop's build, where its instrument strikes again and the steps can climb.",
                        "Its steps still follow the song's speed and the tempo.", ["no build", "a build"]))
                }.Where(x => Composition.Articulations.Allows(role, x.Genre))
            ];
            return new Settable($"section.tremolo.{NameOfPart(role)}", SetKind.Switch, [..options.Select(x => x.Option)], null, null, false, SetLanding.Stage, false)
            {
                Names = NamesOf(GenreChoices.Articulation, [..options.Select(x => x.Genre)]), Group = SetGroup.Style, Part = role,
                Chances = options.ToImmutableDictionary(x => x.Option, x => ImmutableArray.Create($"{GenreChoices.Articulation.Name}.{x.Genre}")),
                Words = [..options.Select(x => x.Words)]
            };
        });

    /// <summary>
    ///     How a part plays its instrument's other articulation in an appearance, an articulation General MIDI has as an
    ///     instrument of its own, a slapped bass or a muted guitar: never, in a bar now and then, or on its accents, by the part
    ///     (<see cref="GenreChoices.ArticulationModes" />, <see cref="InstrumentsOverTime.Variants" />); the riff's twin the riff's.
    /// </summary>
    public static ImmutableDictionary<TrackRole, Settable> ArticulationModes { get; } = SoundParts.ToImmutableDictionary(role => role, role =>
        new Settable($"section.articulationMode.{NameOfPart(role)}", SetKind.Pool, [..InstrumentsOverTime.Modes.Select(x => NameOfMode(x.Mode))], null, null, false, SetLanding.Stage, false)
        {
            Names = NamesOf(GenreChoices.ArticulationModes), Group = SetGroup.Style, Part = role,
            Chances = InstrumentsOverTime.Modes.Where(x => x.Mode != ArticulationMode.None)
                .ToImmutableDictionary(x => NameOfMode(x.Mode), x => ImmutableArray.Create($"{GenreChoices.ArticulationModes.Name}.{NameOfMode(x.Mode)}")),
            Words = [new("Variant", "Whether and how the part plays its instrument's other articulation, as a slapped bass or a muted guitar, in a bar now and then, which some sections draw none of, or on its accents.",
                "Which bars and which variant still vary as the section draws them.", [..InstrumentsOverTime.Modes.Select(x => InstrumentsOverTime.LabelOf(x.Mode).ToLowerInvariant())])]
        });

    /// <summary>
    ///     Whether a part plays each of the effects that need a kind of their own in an appearance, each on or off, by the part
    ///     (<see cref="PartEffect" />): a filter's wobble, squelch or opening, an echo, a gate and a tape's detune, in
    ///     its own drawn settings, its echo's delay leaned to its gaps, whatever the song draws; on where the part would not play
    ///     it, on an instrument or a role it never goes to, as a user asks for what the song usually does not. One filter at a
    ///     time, the first of them on, a set one before a drawn one; an echo playing the part straight; not the riff's twin, which plays as the riff, nor the
    ///     soloist, whose solos are its own, nor the drums, whose effects are sent once for the song.
    /// </summary>
    public static ImmutableDictionary<TrackRole, Settable> Effects { get; } = SoundParts.ToImmutableDictionary(role => role, role =>
        new Settable($"section.effect.{NameOfPart(role)}", SetKind.Switch, [..Enum.GetValues<PartEffect>().Select(NameOfEffect)], null, null, false, SetLanding.Stage, false)
        {
            Names = [], Group = SetGroup.PartEffects, Part = role,
            Words = [..Enum.GetValues<PartEffect>().Select(x => EffectWords(role)[NameOfEffect(x)])]
        });

    /// <summary>A switchable effect as the entry names it, its option (<see cref="Effects" />).</summary>
    internal static string NameOfEffect(PartEffect effect) => GenreChoices.Name(effect.ToString());

    // what may still vary under an effect switched
    private const string EffectVaries = "The song chooses its settings for each part.";

    // each effect's words for a part, the bass's echo blurring its low notes
    private static ImmutableDictionary<string, SetWords> EffectWords(TrackRole role) => new Dictionary<string, SetWords>
    {
        ["wobble"] = new("Wobble filter", "Whether a filter closes and opens on the part again and again, in time, as a wobbling bass does; one filter at a time, a set one before a drawn one.", EffectVaries, ["no wobble", "a wobble"]),
        ["squelch"] = new("Squelch filter", "Whether a filter opens on every note of the part and closes over it, as an acid line squelches; one filter at a time, a set one before a drawn one.", EffectVaries, ["no squelch", "a squelch"]),
        ["opening"] = new("Opening filter", "Whether a filter opens on the part over the section's first pattern, as a track builds in; one filter at a time, a set one before a drawn one.", EffectVaries, ["no opening", "an opening"]),
        ["echo"] = new("Echo", $"Whether the part's notes echo, a delay repeating them; the part plays straight where it echoes, with no vibrato, bends or slides{(role == TrackRole.Bass ? ", and its low notes may blur" : "")}.", EffectVaries, ["no echo", "an echo"]),
        ["gate"] = new("Gate", "Whether a trance gate chops the part in 16ths, sounding in some and silent between; a pad, the chords, a rhythm part or a riff holding its chords for it, a line's notes on a silent 16th falling silent.", EffectVaries,
            ["no gate", "gated"]),
        ["detune"] = new("Tape detune", "Whether the part is held a few cents off the rest of the band, as a worn tape holds a part off.", EffectVaries, ["in tune", "held off"])
    }.ToImmutableDictionary();

    /// <summary>An articulation mode as the entry names it, its option (<see cref="ArticulationModes" />).</summary>
    internal static string NameOfMode(ArticulationMode mode) => GenreChoices.Name(mode.ToString());

    /// <summary>The articulation mode an option of the entry names (<see cref="ArticulationModes" />).</summary>
    internal static ArticulationMode ModeOf(string name) => InstrumentsOverTime.Modes.Select(x => x.Mode).Single(x => NameOfMode(x) == name);

    /// <summary>
    ///     How loud each part plays against the others in an appearance, from the quietest any genre plays it, 0, to the
    ///     loudest, 1, the drums as one, its velocity moved there from the genre's level of it (<see cref="GenreChoices.Levels" />,
    ///     <see cref="VelocityLayers.GenreLevel" />); its drawn value the genre's, and none moved where the part rests throughout.
    ///     A part left alone in a phrase and a soloist's lift follow the genre's level, not this.
    /// </summary>
    public static Settable Levels { get; } = new("levels", SetKind.Setting, [..GenreChoices.Levels.Options.Select(x => x.Name)], 0, 1, false, SetLanding.Stage, false)
    {
        Names = NamesOf(GenreChoices.Levels), Group = SetGroup.Style, OptionsAre = SetOptions.Parts, Step = 0.05,
        Words = [..GenreChoices.Levels.Options.Select(x => SongDescriptions.PartName(PartOfOption(x.Name))).Select(part => new SetWords($"{char.ToUpperInvariant(part[0])}{part[1..]}{(part.EndsWith('s') ? "'" : "'s")} level",
            $"The level of the {part} against the others here, from the quietest any genre plays it to the loudest; a part left alone in a phrase and a soloist's lift still follow the genre's.",
            "Its accents and the section's loudness still vary as the song draws them.", ["quietest", "loudest"]))]
    };

    /// <summary>The part an option of an entry whose options are parts names, the drums as one (<see cref="SetOptions.Parts" />).</summary>
    internal static TrackRole PartOfOption(string option) => Enum.GetValues<TrackRole>().Single(x => GenreChoices.Name(x.ToString()) == option);

    /// <summary>
    ///     Which parts solo in an appearance, each on or off, by the part, the drums alone or trading with a pitched solo by its
    ///     ways (<see cref="SoloWays" />): the soloists it drew, those set on joining them and those set off leaving, a pitched
    ///     solo played in place of the melody, how several share it and its step as the appearance draws them, where it drew
    ///     none too (<see cref="GenreChoices.Solos" />, <see cref="GenreChoices.Soloists" />, how many and how they share it its
    ///     leans).
    /// </summary>
    public static Settable Soloing { get; } = new("section.solos", SetKind.Switch, [..Composition.Solos.Soloists.Select(x => NameOfPart(x.Part))], null, null, false,
        SetLanding.Appearance, false)
    {
        Names = [..NamesOf(GenreChoices.Solos, "sections"), ..NamesOf(GenreChoices.Soloists), ..NamesOf(GenreChoices.SoloCount), ..NamesOf(GenreChoices.SoloShare)],
        Group = SetGroup.Solos, OptionsAre = SetOptions.Parts,
        Chances = Composition.Solos.Soloists.ToImmutableDictionary(x => NameOfPart(x.Part), x => ImmutableArray.Create($"{GenreChoices.Soloists.Name}.{NameOfPart(x.Part)}")),
        Words = [..Composition.Solos.Soloists.Select(x => SongDescriptions.PartName(x.Part)).Select(part => new SetWords("Solos here",
            $"Whether the {part} {(part.EndsWith('s') ? "solo" : "solos")} here, a pitched solo in place of the melody and the drums alone or trading turns with it.",
            "Its line, how several soloists share it and its ways still vary as the song draws them.", ["no solo", "a solo"]))]
    };

    /// <summary>
    ///     The ways an appearance's solo plays, each on or off: trading with the drums, twinned by a second part, the band's
    ///     hits under a drum solo, a line of its own over the chords, rolled round the tune, and its later passes backed
    ///     (<see cref="GenreChoices.Solos" />); played where its solo can take them, the solo itself as who solos has it.
    /// </summary>
    public static Settable SoloWays { get; } = new("solos", SetKind.Switch, ["trades", "twins", "hits", "own", "rolls", "backgrounds"], null, null, false, SetLanding.Appearance, false)
    {
        Names = NamesOf(GenreChoices.Solos, "trades", "twins", "hits", "own", "rolls", "backgrounds"), Group = SetGroup.Effects,
        Chances = new[] { "trades", "twins", "hits", "own", "rolls", "backgrounds" }.ToImmutableDictionary(x => x, x => ImmutableArray.Create($"{GenreChoices.Solos.Name}.{x}")),
        Words =
        [
            new("Trades", "Whether a pitched solo trades turns with the drums, as a jazz band trades fours.", SoloVaries, ["no trades", "trades with the drums"]),
            new("Twin", "Whether a solo of one pitched part is played by a second part with it a third away, a twin-guitar break.", SoloVaries, ["one part", "twinned"]),
            new("Hits", "Whether the band strikes its chord together under a drum solo, every bar or every second, rather than resting.",
                "Whether it strikes every bar or every second still varies as the song draws it.", ["the band resting", "the band's hits"]),
            new("Solo's line", "Whether a pitched solo plays a new line over the chords, rather than a variation on the melody.", SoloVaries, ["on the melody", "a new line"]),
            new("Rolls", "Whether a solo on the melody rolls 8ths of its chords round the tune's notes, as a bluegrass break does.", SoloVaries, ["the tune as sung", "rolled round the tune"]),
            new("Backgrounds", "Whether the riff or the counter-melody backs a pitched solo's later passes, where it plays two or more and the part would rest.",
                "How it backs them still varies as the song draws it.", ["no backing", "backed"])
        ]
    };

    // what may still vary under a set of a solo's way: its line
    private const string SoloVaries = "Its line still varies as the song draws it.";

    /// <summary>Who solos in an appearance and how, decided before its sections are arranged (<see cref="SongDecisions" />).</summary>
    public static ImmutableArray<Settable> SoloDevices { get; } = [Soloing, SoloWays];

    /// <summary>
    ///     The role each drum plays in a section's groove, by the drum, one entry for each drum a song may have, in the order of
    ///     their groups (<see cref="DrumGroups.AllDrums" />): the ground, the backbeat, the time or colour, in place of the role
    ///     the section draws it, before the section's kit is chosen by the roles, so that the kit, the drums every section plays
    ///     to keep each heard and their rhythms follow it (<see cref="GenreChoices.DrumRoles" />, how often a section moves a
    ///     drum its lean). Set for every appearance only, as the song reads every section's drums before any is made; ghost
    ///     notes and hat rolls follow the roles the song gives its drums.
    /// </summary>
    public static ImmutableArray<Settable> DrumRoleDevices { get; } =
    [
        ..DrumGroups.AllDrums.Select(drum => new Settable($"section.drumRole.{DrumPieces.NameOf(drum)}", SetKind.Pool, [..Enum.GetValues<DrumRole>().Select(NameOfRole)], null, null, false,
            SetLanding.Section, true)
        {
            Names = [..GenreChoices.DrumRoles.Values.OrderBy(x => x.Name, StringComparer.Ordinal).SelectMany(x => NamesOf(x)), ..NamesOf(GenreChoices.DrumRoleMoves)],
            Group = SetGroup.Drums, Part = TrackRole.Drum, OptionsAre = SetOptions.DrumRoles,
            Words = [new($"{drum.Name}'s role", $"The role the {drum.Name.ToLowerInvariant()} plays in the groove every time the section plays, grounding it, on the backbeat, keeping time or colouring it.",
                "Its rhythm still varies as the section draws it, and ghost notes and hat rolls follow the roles the song gives its drums.", ["the ground", "the backbeat", "the time", "colour"])]
        })
    ];

    /// <summary>A drum's role as its entry names it, its option (<see cref="DrumRoleDevices" />).</summary>
    internal static string NameOfRole(DrumRole role) => GenreChoices.Name(role.ToString());

    /// <summary>The role an option of a drum's role entry names (<see cref="DrumRoleDevices" />).</summary>
    internal static DrumRole DrumRoleOf(string name) => Enum.GetValues<DrumRole>().Single(x => NameOfRole(x) == name);

    /// <summary>A drum's role entry (<see cref="DrumRoleDevices" />).</summary>
    internal static Settable DrumRoleEntry(PercussionInstrumentDefinition drum) => DrumRoleDevices[DrumGroups.AllDrums.IndexOf(drum)];

    /// <summary>The drum a drum's role entry is of, by the entry's name; none for another entry (<see cref="DrumRoleDevices" />).</summary>
    internal static PercussionInstrumentDefinition? DrumOfEntry(string choice) =>
        DrumRoleDevices.Select((x, i) => (x.Name, i)).Where(x => x.Name == choice).Select(x => DrumGroups.AllDrums[x.i]).FirstOrDefault();

    /// <summary>The devices of a part's sound the editor sets, decided in the stages that play them (<see cref="SongStages" />): its articulations, its tremolo, its instrument's variant, its effects, by the part, and the parts' levels.</summary>
    public static ImmutableArray<Settable> SoundDevices { get; } =
    [
        ..Articulations.OrderBy(x => x.Key).Select(x => x.Value), ..Tremolos.OrderBy(x => x.Key).Select(x => x.Value), ..ArticulationModes.OrderBy(x => x.Key).Select(x => x.Value), Levels,
        ..Effects.OrderBy(x => x.Key).Select(x => x.Value)
    ];

    /// <summary>The devices the editor sets a part of, one entry for each part, by the part (<see cref="Articulations" />, <see cref="Tremolos" />, <see cref="ArticulationModes" />, <see cref="Effects" />).</summary>
    public static ImmutableArray<ImmutableDictionary<TrackRole, Settable>> PartDevices { get; } = [Articulations, Tremolos, ArticulationModes, Effects];

    /// <summary>
    ///     The part an entry of a part's own sets, by the entry's name: a part's rhythm, feel, figure and arpeggio its part's
    ///     (<see cref="PartEntries" />), a drum role's the drums', an instrument's, an articulation's, a tremolo's, a variant's and an effect's,
    ///     a drum's role the drums', one whose options are parts, a level's and who solos, by its option, and a part's lane's
    ///     point list its part's (<see cref="LaneEntries.OfChoice" />); none for any other entry.
    /// </summary>
    internal static TrackRole? PartOfEntry(string choice, string? option) =>
        IsPoints(choice) ? LaneEntries.OfChoice(choice)?.Part
        : Settable.TryGetValue(choice, out var entry) && entry.OptionsAre == SetOptions.Parts ? option is null ? null : PartOfOption(option)
        : entry is not null && PartEntries.Contains(entry) ? entry.Part
        : DrumOfEntry(choice) is not null ? TrackRole.Drum
        : InstrumentPartOf(choice) ?? PartDevices.SelectMany(x => x).Where(x => x.Value.Name == choice).Select(x => (TrackRole?)x.Key).FirstOrDefault();

    /// <summary>
    ///     The family an entry is of, the name its parts' or its drums' entries share, "section.articulation" for each part's
    ///     articulation, "section.drumRole" for each drum's role, so that they name the genre's options they share as one; an
    ///     entry's own name for any other.
    /// </summary>
    public static string FamilyOf(Settable entry) =>
        PartDevices.Any(x => x.Values.Contains(entry)) || DrumRoleDevices.Contains(entry) ? entry.Name[..entry.Name.LastIndexOf('.')] : entry.Name;

    /// <summary>
    ///     Every device the editor sets, a part's and the section's, its lines', its drums' and its band's, its harmony's, those
    ///     its stages decide, its parts' sound, who solos and how, and its drums' roles, in that order.
    /// </summary>
    public static ImmutableArray<Settable> Devices { get; } = [..LineDevices, ..DrumDevices, ..HarmonyDevices, ..StageDevices, ..SoundDevices, ..SoloDevices, ..DrumRoleDevices];

    /// <summary>
    ///     The entries that are no genre choice but values of the section's own, who plays among them, each its domain and its
    ///     words served as the page offers them, by their names.
    /// </summary>
    public static ImmutableArray<Settable> ByHand { get; } = [..new[] { Energy, TimeFeel, Plays, Key, Tempo, Mode, Chords, Meter }.OrderBy(x => x.Name, StringComparer.Ordinal)];

    // the part a rhythm or a feel is of: the drums' for a drum role's, else the pitched part whose rhythm it is, the riff's
    // over its twin's
    private static TrackRole PartOf(RhythmPart part) =>
        Enum.GetValues<DrumRole>().Any(x => DrumRoles.PartOf(x) == part) ? TrackRole.Drum
        : Enum.GetValues<TrackRole>().Where(x => x != TrackRole.RiffTwin).Single(x => GenreRhythm.PartOf(x) == part);

    // a rhythm setting's words where the genre's label does not word it, its ends, and whether it moves in the engine's
    // steps or smoothly and toward one end alone (GenreRhythm.Of); speed named by its notes, as speed and faster on a part's
    // row would be the song's tempo
    private static readonly ImmutableDictionary<string, (string? Label, string[] Ends, bool IsStepped, int? Only)> RhythmWords =
        new Dictionary<string, (string? Label, string[] Ends, bool IsStepped, int? Only)>
        {
            ["speed"] = ("Note lengths", ["longer notes", "shorter notes"], true, null),
            ["offbeat"] = (null, ["on the beat", "off it"], true, 1),
            ["fineness"] = (null, ["coarser", "finer"], true, 0),
            ["syncopation"] = (null, ["strong beats", "weaker beats"], true, 1),
            ["fullness"] = (null, ["sparser", "fuller"], false, null),
            ["repetition"] = (null, ["varied", "repeated"], false, null),
            ["busyness"] = (null, ["calmer", "busier"], false, null)
        }.ToImmutableDictionary();

    // the step a rhythm setting that moves in the engine's steps moves by, a quarter of the scale (GenreRhythm.Steps), and one
    // that moves smoothly
    private const double RhythmStep = 0.5 / GenreRhythm.Steps;
    private const double SmoothStep = 0.05;

    // a part's rhythm as an entry, at its part's cell, each setting its row, its help the rhythm's
    private static Settable RhythmEntry(RhythmPart part, GenreChoice choice) => EntryOf(choice, SetLanding.Section, [..choice.Options.Select(x =>
    {
        var (label, ends, isStepped, only) = RhythmWords[x.Name];
        return new SetWords(label ?? x.Label, choice.Description, "Each bar may still vary around it.", [..ends]) { Step = isStepped ? RhythmStep : null, Only = only };
    })]) with { Part = PartOf(part), Step = SmoothStep };

    // a part's pool as an entry, at its part's cell: its feel, its figure or its arpeggio, its options worded by the genre's labels
    private static Settable PartPoolEntry(TrackRole part, GenreChoice choice, string label, string varies) =>
        EntryOf(choice, SetLanding.Section, [new SetWords(label, choice.Description, varies, [])]) with { Part = part };

    // a value of the section's own that is a genre choice, at its head, its options worded by the genre's labels, its help
    // the one given or the choice's own
    private static Settable SectionEntry(GenreChoice choice, SetLanding landing, string label, string? help, params GenreChoice[] leans) =>
        EntryOf(choice, landing, [new SetWords(label, help ?? choice.Description, "", [])], leans);

    /// <summary>
    ///     How often a part's line means to leap rather than move on to its next note in a section, from 0, most often, to 1,
    ///     never, used as given: the line drawn by it in every bar, its layers above it given back
    ///     (<see cref="CompositionStateKinds.LineStepwiseness" />); a strong beat's next note its chord's next, which may be a
    ///     third or a fourth away, so that the line moves by step only a little more at 1 than at 0; for each
    ///     part that draws a line, the melody, the bass, the counter-melody and the riff, its twin playing the riff's.
    /// </summary>
    public static ImmutableDictionary<TrackRole, Settable> Stepwiseness { get; } = new[] { TrackRole.Melody, TrackRole.Bass, TrackRole.CounterMelody, TrackRole.Riff }
        .ToImmutableDictionary(role => role, role => new Settable($"stepwiseness.{NameOfPart(role)}", SetKind.Amount, [], 0, 1, false, SetLanding.Section, false)
        {
            Names = [], Part = role, Step = 0.05,
            Words = [new("Stepwiseness", "How often the part's line means to leap rather than move on to its next note, most often at 0 and never at 1; on a strong beat its next note is its chord's next, which may be a third or a fourth away.",
                "A line repeating a figure or holding its chord's root may change little or not at all.", ["leaps", "steps"])]
        });

    /// <summary>
    ///     How strongly a part's beats are accented in a section, a factor on the part's own, from ×0, its beats accented alike,
    ///     through ×1, as the song plays it, to ×2, twice as strongly (<see cref="CompositionStateKinds.NoteDynamics" />): its
    ///     accents and their spread, the part a little softer or louder with them; for each part whose notes its bar patterns accent, not the pad's held chords, the soloist's solos, the
    ///     riff's twin, which plays the riff's, nor the drums, whose pieces are accented each by its own.
    /// </summary>
    public static ImmutableDictionary<TrackRole, Settable> Dynamics { get; } = new[]
        {
            TrackRole.Melody, TrackRole.Bass, TrackRole.Chords, TrackRole.CounterMelody, TrackRole.Riff, TrackRole.Rhythm
        }
        .ToImmutableDictionary(role => role, role => new Settable($"dynamics.{NameOfPart(role)}", SetKind.Amount, [], 0, 2, false, SetLanding.Section, false)
        {
            Names = [], Part = role, Step = 0.25,
            Words = [new("Dynamics", "How strongly the part's beats are accented, alike at ×0 though its notes still vary, as the song plays them at ×1 and twice as strongly at ×2, the part playing a little softer or louder with them.",
                "Its level and its articulations still shape it as the song draws them.", ["even", "accented"])]
        });

    /// <summary>
    ///     The values of a part's line the editor sets in a section, landing where it is made as layers of the part's
    ///     (<see cref="Stepwiseness" />, <see cref="Dynamics" />), each at its part's cell, recorded where the part plays.
    /// </summary>
    public static ImmutableArray<Settable> LineValues { get; } =
        [..Stepwiseness.OrderBy(x => x.Key).Select(x => x.Value), ..Dynamics.OrderBy(x => x.Key).Select(x => x.Value)];

    /// <summary>
    ///     The entries the editor sets a part of in a section, its rhythm, its feel, its figure and its arpeggio, the genre's
    ///     choices of them, each at its part's cell, a drum role's the drums', and its line's values (<see cref="LineValues" />),
    ///     landing where the part is made.
    /// </summary>
    public static ImmutableArray<Settable> PartEntries { get; } =
    [
        ..GenreChoices.Rhythms.Select(x => RhythmEntry(x.Key, x.Value)),
        ..GenreChoices.PartFeels.Select(x => PartPoolEntry(PartOf(x.Key), x.Value, "Feel", "A bar or a lead may still change it here and there.")),
        ..GenreChoices.Figures.Select(x => PartPoolEntry(Figures.RoleOf(x.Key), x.Value, "Figure", "A rule of the section may still play another figure here.")),
        ..GenreChoices.PartArpeggios.Select(x => PartPoolEntry(x.Key, x.Value, "Arpeggio", "Heard only where the part breaks its chords: under its usual rhythm, or a figure that breaks them.")),
        ..LineValues
    ];

    /// <summary>The entry of a part's rhythm.</summary>
    public static Settable RhythmOf(RhythmPart part) => Settable[GenreChoices.Rhythms[part].Name];

    /// <summary>The entry of a part's feel.</summary>
    public static Settable FeelOf(RhythmPart part) => Settable[GenreChoices.PartFeels[part].Name];

    /// <summary>The entry of a player's figure.</summary>
    public static Settable FigureOf(FigurePlayer player) => Settable[GenreChoices.Figures[player].Name];

    /// <summary>The entry of a part's arpeggio, none for a part that breaks no chords.</summary>
    public static Settable? ArpeggioOf(TrackRole role) => GenreChoices.PartArpeggios.TryGetValue(role, out var choice) ? Settable[choice.Name] : null;

    /// <summary>
    ///     The entries the editor sets per section, by their names: a part's rhythm, its feel, its figure and its arpeggio, its
    ///     line's stepwiseness and dynamics, and the section's length, its progression, its chords' pace and its texture, the genre choices the song decides per
    ///     section and part, as the genre names their options; and the values of the section's own, its energy, its drums'
    ///     time, who plays, its key, its tempo, its mode, its own chords and its meter, each part's instrument, and the devices of
    ///     its lines, its drums, its band and its harmony, those its stages decide among them; each landing where it is decided.
    /// </summary>
    public static ImmutableDictionary<string, Settable> Settable { get; } =
        PartEntries
            .Append(SectionEntry(GenreChoices.SectionLength, SetLanding.Section, "Bars", null))
            .Append(SectionEntry(GenreChoices.Progression, SetLanding.Section, "Chords",
                "The section's chords: those the song chose, a progression the genre names, or numerals you type, each a degree of the section's mode above its key, the mode making each chord major, minor or diminished. A passing chord, a turnaround or a borrowed chord may still colour it."))
            .Append(SectionEntry(GenreChoices.HarmonicRhythm, SetLanding.Section, "Chords' pace", "How often the section's chords change. A pace its phrase does not share alike is not offered."))
            .Append(SectionEntry(GenreChoices.Texture, SetLanding.Appearance, "How the parts come in", null, GenreChoices.Alone))
            .Concat(ByHand)
            .Concat(Devices)
            .Concat(Instruments.Values)
            .ToImmutableDictionary(x => x.Name);

    /// <summary>
    ///     The values of a section's own, set at its head, in the order the editor lists them: its energy, its bars, how its parts
    ///     come in, its drums' time, its key, its tempo, its mode, its progression and its own chords, its chords' pace and its
    ///     meter.
    /// </summary>
    public static ImmutableArray<Settable> SectionValues { get; } = [Energy, Length, Texture, TimeFeel, Key, Tempo, Mode, Progression, Chords, HarmonicRhythm, Meter];

    // a genre choice as an entry, worded so: a choice of values a setting of each from 0 to 1, a pool one of its options;
    // covering its every option and every option of the leans that weigh its draw
    private static Settable EntryOf(GenreChoice choice, SetLanding landing, ImmutableArray<SetWords> words, params GenreChoice[] leans)
    {
        ImmutableArray<string> names = [..NamesOf(choice), ..leans.SelectMany(x => NamesOf(x))];
        return choice.Kind == GenreChoiceKind.Values
            ? new Settable(choice.Name, SetKind.Setting, [..choice.Options.Select(x => x.Name)], 0, 1, false, landing, false) { Names = names, Words = words }
            : new Settable(choice.Name, SetKind.Pool, [..choice.Options.Select(x => x.Name)], null, null, false, landing, false) { Names = names, Words = words };
    }

    // a genre choice's options as an entry names them (Settable.Names), "choice.option": those given, or every one
    private static ImmutableArray<string> NamesOf(GenreChoice choice, params string[] options) =>
        [..(options.Length > 0 ? options : choice.Options.Select(x => x.Name)).Select(x => $"{choice.Name}.{x}")];

    // a factor as the ratio of the smallest whole numbers that make it, the slower's first, 2:3 for two thirds
    private static string RatioOf(double factor)
    {
        var below = Enumerable.Range(1, 12).First(x => Math.Abs(factor * x - Math.Round(factor * x)) < 1e-9);
        return $"{Math.Round(factor * below)}:{below}";
    }

    /// <summary>
    ///     Whether sets are some: of entries and their options, a pool's by its option alone, a setting's, an amount's and a
    ///     switch's with a value from its least to its most, whole where it must be, an amount's with no option, degrees by their
    ///     option alone, each a whole number from the least to the most and one to the most count of them, one set for every
    ///     appearance where it is set so only, and one at an address.
    /// </summary>
    public static void Check(ImmutableArray<Set> sets)
    {
        foreach (var set in sets)
        {
            if (IsPoints(set.Choice))
            {
                CheckPoints(set);
                continue;
            }
            if (set.Bracket is not null)
                throw new ArgumentException($"{set.Choice} is set a section, never a bracket: a lane's points alone play in one.", nameof(sets));
            if (!Settable.TryGetValue(set.Choice, out var entry) || entry.Kind switch
                {
                    SetKind.Amount => set.Option is not null,
                    SetKind.Degrees => set.Option is null,
                    _ => !entry.Options.Contains(set.Option!)
                })
                throw new ArgumentException($"{set.Choice} {set.Option} is no value a section is set.", nameof(sets));
            // a value out of range, NaN among them, failing the test that it is within
            if (entry.Kind switch
                {
                    SetKind.Pool => set.Value is not null,
                    SetKind.Switch => set.Value is not (0.0 or 1.0),
                    SetKind.Degrees => set.Value is not null || DegreesOf(set.Option!) is not { } degrees || degrees.Length > (entry.MaxCount ?? throw new InvalidOperationException($"{entry.Name} has no most count."))
                                       || degrees.Any(x => x < entry.Min || x > entry.Max),
                    _ => set.Value is not { } value || !(value >= entry.Min && value <= entry.Max) || entry.Whole && value != Math.Round(value)
                })
                throw new ArgumentException($"{set.Choice} {set.Option} is set {RangeOf(entry)}.", nameof(sets));
            if (entry.EveryAppearanceOnly && set.Appearance is not null)
                throw new ArgumentException($"{set.Choice} is set for every appearance of a section only.", nameof(sets));
        }
        // one value at an address: a setting's or a switch's option, a pool's one option, an amount, in every appearance or one;
        // a lane's one list in a bracket
        if (sets.GroupBy(AddressOf).FirstOrDefault(x => x.Count() > 1) is { Key: var twice })
            throw new ArgumentException(twice.Bracket is { } bracket
                ? $"{twice.Choice} is given one list in the {GenreChoices.Name(bracket.ToString())}."
                : "A section is set one value at an address.", nameof(sets));
    }

    /// <summary>
    ///     Whether a point list is some (<see cref="SetKind.Points" />): of a lane that takes points, one of choices' each an option of its part's and none gliding (<see cref="ChoicesOf" />), a part's of a part it is
    ///     for and the song's of none, but the riff twin's lanes of its line, which follows the riff's, its points by its option alone, each in its grammar (<see cref="PointsOf" />), its place
    ///     no number below 1, its adjustment from its lane's least to its most, a multiplicative lane's a plain factor, one
    ///     point at a place, and one in a bracket with no section and no appearance.
    /// </summary>
    private static void CheckPoints(Set set)
    {
        if (LaneEntries.OfChoice(set.Choice) is not var (lane, part))
            throw new ArgumentException($"{set.Choice} is no lane a song is given points of.", nameof(set));
        if (lane.Adjustment is null && !lane.IsChoice)
            throw new ArgumentException($"{set.Choice} is drawn read-only: {lane.Help}.", nameof(set));
        if (lane.Owner == LaneOwner.Song ? part is not null : part is not { } role || lane.NotFor.Contains(role) || !SongParts.All.Contains(role))
            throw new ArgumentException($"{set.Choice} is not a lane of {(part is { } named ? $"the {SongDescriptions.PartName(named)}" : "the song")}.", nameof(set));
        if (part is { } on && LaneEntries.ReadOnlyOn(lane, on) is { } follows)
            throw new ArgumentException($"{set.Choice} takes no points: it {follows}.", nameof(set));
        ImmutableArray<IPlacedPoint> places = lane.Adjustment is var (least, most, _) ? Adjustments(least, most) : Choices(OptionsOf(lane, part!.Value));
        if (places.DistinctBy(x => (x.Bar, x.Beat)).Count() < places.Length)
            throw new ArgumentException($"{set.Choice} is given one point at a place.", nameof(set));
        if (set.Bracket is not null && (set.Section != default || set.Appearance is not null))
            throw new ArgumentException($"{set.Choice} in a bracket names no section and no appearance.", nameof(set));

        ImmutableArray<IPlacedPoint> Adjustments(double least, double most)
        {
            if (set.Value is not null || set.Option is not { } option || PointsOf(option, lane.Kind.Aggregation == Aggregation.Additive) is not { } points)
                throw new ArgumentException($"{set.Choice} is set by its option alone, its points spaced, each bar:beat:adjustment, a glide's ending in g, its bar and beat numbers from 1.", nameof(set));
            return points.All(x => x.Value >= least && x.Value <= most)
                ? [..points]
                : throw new ArgumentException($"{set.Choice}'s points adjust it from {least} to {most}.", nameof(set));
        }

        ImmutableArray<IPlacedPoint> Choices(ImmutableArray<string> options)
        {
            if (set.Value is not null || set.Option is not { } option || ChoicesOf(option) is not { } points)
                throw new ArgumentException($"{set.Choice} is set by its option alone, its points spaced, each bar:beat:option, its bar and beat numbers from 1.", nameof(set));
            if (points.FirstOrDefault(x => !options.Contains(x.Option)) is not { } unknown)
                return [..points];
            throw new ArgumentException(unknown.Option.EndsWith('g') && options.Contains(unknown.Option[..^1])
                ? $"{set.Choice}'s points are choices, which hold: none glides, as {unknown.Bar}:{unknown.Beat.ToString(CultureInfo.InvariantCulture)}'s g asks."
                : $"{set.Choice} is given {unknown.Option}, which is none of its options.", nameof(set));
        }
    }

    private static string Capitalized(string words) => $"{char.ToUpperInvariant(words[0])}{words[1..]}";

    /// <summary>
    ///     The points a point list gives (<see cref="SetKind.Points" />), in order: each <c>bar:beat:adjustment</c>, single spaced,
    ///     its bar a whole number from 1 and its beat a number from 1 in quarters within its appearance, "3:2.25" the 2nd beat's
    ///     second 16th, its adjustment a decimal, signed where it adds, a plain factor where it multiplies, <c>g</c> after it
    ///     for a glide; none where one is not, or where there are none.
    /// </summary>
    /// <param name="signed">Whether its adjustments add, each signed or not, rather than multiply, each a plain factor.</param>
    public static ImmutableArray<LanePoint>? PointsOf(string option, bool signed)
    {
        var points = ImmutableArray.CreateBuilder<LanePoint>();
        foreach (var point in option.Split(' '))
        {
            var match = PointGrammar.Match(point);
            if (!match.Success || !signed && match.Groups[3].Value.Length > 0)
                return null;
            if (PlaceOf(match) is not var (bar, beat))
                return null;
            points.Add(new LanePoint(bar, beat, double.Parse(match.Groups[3].Value + match.Groups[4].Value, CultureInfo.InvariantCulture), match.Groups[5].Length > 0));
        }

        return points.ToImmutable();
    }

    /// <summary>
    ///     The points a lane of choices' list gives (<see cref="LaneEntry.IsChoice" />), in order: each <c>bar:beat:option</c>, single
    ///     spaced, its place as an adjustment's (<see cref="PointsOf" />), "5:1:drawbarOrgan 7:1:own"; none where one is not, or
    ///     where there are none.
    /// </summary>
    public static ImmutableArray<ChoicePoint>? ChoicesOf(string option)
    {
        var points = ImmutableArray.CreateBuilder<ChoicePoint>();
        foreach (var point in option.Split(' '))
        {
            var match = ChoiceGrammar.Match(point);
            if (!match.Success || PlaceOf(match) is not var (bar, beat))
                return null;
            points.Add(new ChoicePoint(bar, beat, match.Groups[3].Value));
        }

        return points.ToImmutable();
    }

    /// <summary>What a point of choices names in place of an option for what its appearance plays with no list: its section entry's set, or what the song planned there, its articulation too.</summary>
    public const string OwnChoice = "own";

    /// <summary>The options a point of a lane of choices names on a part, its instrument entry's (<see cref="Instruments" />), and the appearance's own (<see cref="OwnChoice" />).</summary>
    public static ImmutableArray<string> OptionsOf(LaneEntry lane, TrackRole part) => lane.Kind == CompositionStateKinds.Instrument
        ? [..Instruments[part].Options, OwnChoice]
        : throw new ArgumentException($"{lane.Name} is no lane of choices.", nameof(lane));

    /// <summary>How many points a checked list gives, of either grammar.</summary>
    internal static int CountOf(Set list) => list.Option!.Split(' ').Length;

    /// <summary>Where a checked list's points are, of either grammar, in its order.</summary>
    internal static ImmutableArray<PointPlace> PlacesOf(Set list) =>
        [..list.Option!.Split(' ').Select(x => x.Split(':')).Select(x => new PointPlace(int.Parse(x[0], CultureInfo.InvariantCulture), double.Parse(x[1], CultureInfo.InvariantCulture)))];

    // a point's bar and beat, each from 1; none below it
    private static (int Bar, double Beat)? PlaceOf(Match point) =>
        (int.Parse(point.Groups[1].Value, CultureInfo.InvariantCulture), double.Parse(point.Groups[2].Value, CultureInfo.InvariantCulture)) is var (bar, beat) && bar >= 1 && beat >= 1 ? (bar, beat) : null;

    private const string PlaceGrammar = @"^([0-9]{1,6}):([0-9]{1,4}(?:\.[0-9]{1,6})?):";

    // a point: its bar, its beat, its adjustment's sign and number, and a glide's g
    private static readonly Regex PointGrammar = new(PlaceGrammar + @"([+-]?)([0-9]{1,6}(?:\.[0-9]{1,9})?)(g?)$", RegexOptions.CultureInvariant);

    // a point of choices: its bar, its beat and its option
    private static readonly Regex ChoiceGrammar = new(PlaceGrammar + "([A-Za-z0-9]+)$", RegexOptions.CultureInvariant);

    // what a value set of an entry is, as a set out of it is told
    private static string RangeOf(Settable entry) => entry.Kind switch
    {
        SetKind.Pool => "by its option alone",
        SetKind.Switch => "1 to play or 0 to rest",
        SetKind.Degrees => $"by its option alone, 1 to {entry.MaxCount} whole numbers from {entry.Min} to {entry.Max}, spaced",
        _ => $"a {(entry.Whole ? "whole " : "")}value from {entry.Min} to {entry.Max}"
    };

    /// <summary>
    ///     The value an entry plays in a section as the sets have it, the appearance read in's own over every appearance's: the
    ///     option or the value set, at the drawn's option for a setting or a switch, or the drawn where none is set; recorded
    ///     with what the song drew (<see cref="TracePoints.SectionValue" />), so that whoever set it sees both. The one place a
    ///     set is resolved, a landing playing what it returns; where a value is read before it lands, it is decided under a pause.
    /// </summary>
    /// <param name="appearance">The appearance it is decided in, by its place among the song's sections, where it lands in the appearance or a stage; none where it lands where the section is made.</param>
    internal SetValue Decide(Settable entry, int sectionId, SectionKey section, int? appearance, SetValue drawn) => Decide(entry, sectionId, section, appearance, drawn, used => used);

    /// <summary>
    ///     The value an entry plays in a section as the sets have it (<see cref="Decide(Settable, int, SectionKey, int?, SetValue)" />),
    ///     where a rule of the section plays over a set, such as a breakdown's half time: what the rule makes of it recorded as
    ///     played.
    /// </summary>
    /// <param name="rule">What the section plays of the value set or drawn, its rule's where it has one.</param>
    internal SetValue Decide(Settable entry, int sectionId, SectionKey section, int? appearance, SetValue drawn, Func<SetValue, SetValue> rule)
    {
        var used = rule(Of(entry, section, drawn.Option) ?? drawn);
        StateTrace.RecordSection(TracePoints.SectionValue, SectionGenerator.SectionTrace, sectionId, $"{entry.Name}{(entry.ByOption ? $".{drawn.Option}" : "")} {used.Option ?? $"{used.Value:F2}"}",
            new SectionValueTrace(entry.Name, entry.ByOption ? drawn.Option : null, drawn, used, appearance));
        return used;
    }

    /// <summary>
    ///     The value an entry plays in a section as the sets have it (<see cref="Decide(Settable, int, SectionKey, int?, SetValue)" />),
    ///     where the section's rules play over what it draws and what it is set alike, such as a loop's its source's: what it
    ///     drew recorded as the rules play it with nothing set, the section's other values as they draw, so that it is what
    ///     plays unset; what it played as they play the set, or the drawn where none is, the other values as they play; and the
    ///     rule that played the set otherwise, where one did.
    /// </summary>
    /// <param name="rule">
    ///     What the section plays of the value set or drawn, and the rule it plays it by, none where it plays it as it is; told
    ///     whether it plays it unset, so that a rule reading another value reads it as drawn there and as played otherwise.
    /// </param>
    internal SectionValueTrace Decide(Settable entry, int sectionId, SectionKey section, int? appearance, SetValue drawn, Func<SetValue, bool, (SetValue Plays, StageRule? Rule)> rule)
    {
        var played = rule(drawn, true).Plays;
        var set = Of(entry, section, drawn.Option);
        var (used, by) = rule(set ?? drawn, false);
        // and each value a device may be set that a rule would play otherwise, as the section plays its other values
        ImmutableArray<SetValue> values = entry.Group is null ? []
            : entry.Kind switch
            {
                SetKind.Switch => [drawn with { Value = 0 }, drawn with { Value = 1 }],
                SetKind.Pool => [..entry.Options.Select(x => new SetValue(x, null))],
                SetKind.Setting => [drawn with { Value = entry.Max }],
                _ => throw new InvalidOperationException($"{entry.Name} is a device of no kind a device's value is set.")
            };
        ImmutableArray<RefusedValue> refused = [..values.Select(x => (Value: x, Plays: rule(x, false))).Where(x => x.Plays.Plays != x.Value && x.Plays.Rule is not null)
            .Select(x => new RefusedValue(x.Value, x.Plays.Rule!.Value))];
        var value = new SectionValueTrace(entry.Name, entry.ByOption ? drawn.Option : null, played, used, appearance)
        {
            Rule = set is not null && used != set ? by : null, Refused = refused.IsEmpty ? ImmutableArray<RefusedValue>.Empty : refused
        };
        Record(sectionId, value);
        return value;
    }

    /// <summary>
    ///     A value decided where it is drawn and recorded where it lands (<see cref="TracePoints.SectionValue" />), as a section's
    ///     harmony decides its devices under a pause, drawn more than once, and records them once where the section is made
    ///     (<see cref="HarmonySets" />).
    /// </summary>
    internal static void Record(int sectionId, SectionValueTrace value) =>
        StateTrace.RecordSection(TracePoints.SectionValue, SectionGenerator.SectionTrace, sectionId,
            $"{value.Choice}{(value.Option is { } option ? $".{option}" : "")} {value.Used.Option ?? $"{value.Used.Value:F2}"}", value);

    /// <summary>
    ///     Whether a switch's option plays in a section, as the sets have it, over what the section drew
    ///     (<see cref="Decide(Settable, int, SectionKey, int?, SetValue, Func{SetValue, bool, (SetValue, StageRule?)})" />), 1 on
    ///     and 0 off: what it drew and what it played recorded as the section's rules play them, and the rule that played the
    ///     set otherwise.
    /// </summary>
    /// <param name="rule">Whether the section plays the option drawn or set on, unset or not, and the rule it plays it by, none where it plays it as it is.</param>
    internal SectionValueTrace Switch(Settable entry, string option, int sectionId, SectionKey section, int? appearance, bool drawn, Func<bool, bool, (bool Plays, StageRule? Rule)> rule) =>
        Decide(entry, sectionId, section, appearance, new SetValue(option, drawn ? 1 : 0),
            (value, unset) => rule(value.Value == 1, unset) is var (plays, by) ? (new SetValue(option, plays ? 1 : 0), by) : default);

    /// <summary>
    ///     The value an entry is set in a section as the appearance read in has it, its own over every appearance's: a pool's
    ///     option or degrees', or the value set at a setting's or a switch's option, or an amount; none where it is not set. Read without
    ///     a record, where what the section plays is recorded after it (<see cref="AppearanceSets" />).
    /// </summary>
    internal SetValue? Of(Settable entry, SectionKey section, string? option) => entry.Kind switch
    {
        SetKind.Pool or SetKind.Degrees => OptionOf(section, entry.Name) is { } chosen ? new SetValue(chosen, null) : null,
        _ => _sets.TryGetValue((section.Value, entry.Name, entry.ByOption ? option : null), out var value) ? new SetValue(option, value) : null
    };

    /// <summary>Every set, as given.</summary>
    public IEnumerable<Set> All => _given.Select(x => new Set(new SectionKey(x.Key.Section), x.Key.Choice, x.Key.Option, x.Value) { Appearance = x.Key.At });

    /// <summary>
    ///     A part's layer in a section as it is set, its rhythm's difference from the genre's and its feel, a pitched part's or
    ///     the drums' of a role; none where nothing is set it.
    /// </summary>
    internal StateMap Of(SectionKey section, RhythmPart part, Genre genre)
    {
        var rhythm = RhythmOf(part);
        var layer = StateMap.Default;
        if (GenreRhythm.Settings.Any(x => _sets.ContainsKey((section.Value, rhythm.Name, x.Name))))
        {
            double Inherited(string setting) => GenreRhythm.ShiftOf(genre, part, setting);
            // a value set back at what it inherits, as the view gives it on the 0 to 1 scale, the inherited shift exactly
            double Given(string setting) => _sets.TryGetValue((section.Value, rhythm.Name, setting), out var value) && Math.Abs(2 * value!.Value - 1 - Inherited(setting)) > 1e-9
                ? 2 * value.Value - 1
                : Inherited(setting);
            layer = GenreRhythm.Of(Given).MergeWith(GenreRhythm.Of(Inherited, -1));
        }
        return Feel(section, part) is { } feel ? layer.MergeWith(Feels.At(StateDepths.SectionTrack, feel)) : layer;
    }

    /// <summary>The melody's busyness in a section as it is set, moved as far from the drawn as its value from the genre's.</summary>
    internal MelodyBusyness Busyness(SectionKey section, Genre genre, MelodyBusyness drawn)
    {
        if (!_sets.TryGetValue((section.Value, RhythmOf(RhythmPart.Melody).Name, "busyness"), out var value))
            return drawn;
        var inherited = GenreRhythm.ShiftOf(genre, RhythmPart.Melody, "busyness");
        if (Math.Abs(2 * value!.Value - 1 - inherited) <= 1e-9)
            return drawn;
        return new MelodyBusyness(Math.Clamp(drawn.Value + GenreRhythm.BusynessRange * (2 * value!.Value - 1 - inherited), 0, 1));
    }

    /// <summary>The feel a part is set in a section, none where it plays its own.</summary>
    public int? Feel(SectionKey section, RhythmPart part) =>
        OptionOf(section, FeelOf(part).Name) is { } name ? Feels.Weights.Single(x => Feels.NameOf(x.Feel) == name).Feel : null;

    /// <summary>
    ///     How a part that plays the chords is set to break them in a section, the figure of its song's vocabulary of the
    ///     pattern, in steady notes and no colour where its vocabulary has none; none where it plays what the section draws.
    /// </summary>
    internal ArpeggioFigure? Arpeggio(SectionKey section, TrackRole role, ImmutableArray<ArpeggioFigure> vocabulary)
    {
        if (ArpeggioOf(role) is not { } entry || OptionOf(section, entry.Name) is not { } name)
            return null;
        var pattern = Enum.GetValues<ArpeggioPattern>().Single(x => GenreChoices.Name(x.ToString()) == name);
        return pattern == ArpeggioPattern.None ? ArpeggioFigure.Whole : vocabulary.FirstOrDefault(x => x.Pattern == pattern) is { Pattern: not ArpeggioPattern.None } own ? own : new ArpeggioFigure(pattern, ArpeggioRhythm.Steady, ChordColour.None);
    }

    /// <summary>The figure a player is set in a section, by its name, none where it plays what the section draws.</summary>
    public string? Figure(SectionKey section, FigurePlayer player) => OptionOf(section, FigureOf(player).Name);

    private string? OptionOf(SectionKey section, string choice) =>
        _sets.Keys.Where(x => x.Section == section.Value && x.Choice == choice).Select(x => x.Option).FirstOrDefault();
}

/// <summary>
///     The values the editor sets an appearance that land in it, who plays and its texture (<see cref="SetLanding.Appearance" />),
///     as the appearance has them, its own over its section's: read as it arranges its parts, and what it played of them
///     recorded once it has, beside what it would have played with none set.
/// </summary>
/// <param name="Index">The appearance's place among the song's sections, which its records are made with.</param>
internal sealed record AppearanceSets(SongSets Sets, int SectionId, SectionKey Section, int Index)
{
    /// <summary>The value an entry is set, a switch's at its option, none where it is not set.</summary>
    public SetValue? Of(Settable entry, string? option) => Sets.Of(entry, Section, option);

    /// <summary>What the appearance plays of an entry and what it would play with none set, recorded (<see cref="SongSets.Decide(Settable, int, SectionKey, int?, SetValue, Func{SetValue, SetValue})" />).</summary>
    public void Record(Settable entry, SetValue drawn, SetValue played) => Sets.Decide(entry, SectionId, Section, Index, drawn, _ => played);

    /// <summary>A value the appearance decided otherwise of a set that lands where its section is made, recorded as its own (<see cref="SongSets.Record" />).</summary>
    public void Record(SectionValueTrace value) => SongSets.Record(SectionId, value);
}

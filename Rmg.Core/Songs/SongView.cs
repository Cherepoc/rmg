using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Rmg.Core.Composition;

namespace Rmg.Core.Songs;

/// <summary>
///     A song as a map shows it, from what it decided and how it plays (<see cref="SongViews" />): its form as it was
///     drawn, its intro, every appearance of its sections in its order, its ending, and where every bar starts, all in
///     seconds; it decides nothing, so that a song viewed is the song made.
/// </summary>
/// <param name="Form">The form as it was drawn, its sections' ids, their roles and a cycle's pass.</param>
/// <param name="Bars">Where every bar of the song starts, in seconds, the intro's, the sections' and the ending's.</param>
/// <param name="Seconds">How long the song plays, in seconds.</param>
/// <param name="PlaysLean">How a length leans every section's plays, which a form edited is asked with again, so that its sections keep their passes.</param>
/// <param name="HasTarget">Whether the song has a length its plays lean to, given or its genre's.</param>
/// <param name="Edits">What the song's edits came to, those not applied and those a rule played otherwise.</param>
/// <param name="Rhythms">Every part's rhythm settings as its genre has them, which a set inherits, by the choice's name and its settings' (<see cref="Rmg.Core.Composition.SongSets" />).</param>
/// <param name="GenreOptions">The options of a section's values the song's genre names, by the entry's name (<see cref="SongOffers.Genre" />).</param>
/// <param name="Lanes">Every lane the song plays, the song's and each part's, as it plays them (<see cref="LaneViews" />).</param>
public sealed record SongView(
    SongStructure Form,
    IntroView Intro,
    ImmutableArray<AppearanceView> Appearances,
    EndingView Ending,
    ImmutableArray<double> Bars,
    double Seconds,
    double PlaysLean,
    bool HasTarget,
    SongEdits Edits,
    ImmutableDictionary<string, ImmutableDictionary<string, double>> Rhythms,
    ImmutableDictionary<string, ImmutableArray<string>> GenreOptions,
    ImmutableArray<LaneView> Lanes
);

/// <summary>A song's intro before its first section, its kind and where it plays, in seconds; none plays where it ends where it starts.</summary>
public sealed record IntroView(IntroKind Kind, double Start, double End);

/// <summary>A song's ending after its last section, its kind and where it plays, in seconds; none plays where it ends where it starts.</summary>
public sealed record EndingView(EndingKind Kind, double Start, double End);

/// <summary>
///     An appearance of a section: which section, by its key and its id in the form, its role, which time the section
///     plays it, where it plays, its energy, how many passes of its pattern it plays and which parts play in it.
/// </summary>
/// <param name="Section">The section's key (<see cref="SongStructure.KeyOf" />), which an edit addresses it by.</param>
/// <param name="Id">The section's id in the form (<see cref="SongStructure.SectionIds" />).</param>
/// <param name="Ordinal">How many times the section played before it.</param>
/// <param name="Copy">0 for an appearance the form plays, more for one played again as another.</param>
/// <param name="Start">Where it starts, in seconds.</param>
/// <param name="End">Where it ends, in seconds.</param>
/// <param name="FirstBar">Its first bar among the song's (<see cref="SongView.Bars" />).</param>
/// <param name="BarCount">How many bars it plays.</param>
/// <param name="Energy">Its energy against the song's, its section's and its step by its place.</param>
/// <param name="Passes">How many times it plays its section's pattern.</param>
/// <param name="Plays">The parts with notes in it.</param>
/// <param name="Chosen">
///     What each part plays in it of the choices a set names an option of, by the choice and the option: its feel, a drum
///     role's its first drum's (<c>feel.bass</c>: <c>straight</c>), its figure, none for a player that plays its own
///     rhythm (<c>figure.bass</c>: <c>eighths</c>), and a chords part's arpeggio (<c>arpeggio.chords</c>: <c>up</c>).
/// </param>
/// <param name="Values">
///     What it drew of each value the editor may set a section and what it plays, the set's where it is set, by the entry's
///     name and, a setting's or a switch's, its option after a dot (<c>section.energy</c>: drawn +0.4, used +1), so that
///     whoever set it sees what the song chose (<see cref="Composition.SongSets.Settable" />).
/// </param>
/// <param name="Letters">Each part's bar patterns over its bars, a letter each bar, as the index of its pattern from 0, by the part, for those of the parts it plays and does not rest with patterns of their own.</param>
/// <param name="Fill">The drums' fill into it, which a take of its fill draws again (<see cref="Composition.Take.Fill" />); none where none plays.</param>
/// <param name="Offers">What each option of a value it may be set would do there, a template's chords or why it does not fit, and whether its chords are held (<see cref="AppearanceOffers" />).</param>
public sealed record AppearanceView(
    long Section,
    int Id,
    SectionRole Role,
    int Ordinal,
    int Copy,
    double Start,
    double End,
    int FirstBar,
    int BarCount,
    double Energy,
    int Passes,
    ImmutableArray<TrackRole> Plays,
    ImmutableDictionary<TrackRole, ImmutableArray<int>> Letters,
    ImmutableDictionary<string, string> Chosen,
    ImmutableDictionary<string, SectionValueView> Values,
    FillView? Fill,
    AppearanceOffers Offers
);

/// <summary>A value of an appearance's the editor may set, as the song drew it and as it plays it, the set's where it is set (<see cref="AppearanceView.Values" />).</summary>
public sealed record SectionValueView(SetValue Drawn, SetValue Used)
{
    /// <summary>A part's instrument's: what the appearance's own is, which a choice point back to it plays, where a point starts it on another; left out elsewhere, as it is what plays.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SetValue? Own { get; init; }
}

/// <summary>The drums' fill into an appearance: the bar it starts in among the song's (<see cref="SongView.Bars" />), and where it starts and ends, in seconds, its end the appearance's start.</summary>
public sealed record FillView(int Bar, double Start, double End);

/// <summary>
///     What the editor may set a song's sections, as the song can play it: the options of a section's values the song's genre
///     names, and what each option of a value would do in each appearance.
/// </summary>
/// <param name="Genre">
///     The options of each section value its genre's pool names, by the entry's name: a mode's scales, the progressions and the
///     chords' paces, each the songs' own where the genre names none; and a device's options its genre may draw, a switch's and
///     a setting's those it may play on (<see cref="Rmg.Core.Composition.Settable.Chances" />).
/// </param>
/// <param name="Appearances">What each option would do in each appearance, by its place among the song's (<see cref="AppearanceOffers" />).</param>
public sealed record SongOffers(ImmutableDictionary<string, ImmutableArray<string>> Genre, ImmutableArray<AppearanceOffers> Appearances);

/// <summary>What each option of a value would do set an appearance (<see cref="SetOffer" />), and how its chords are held as it plays them.</summary>
/// <param name="Options">Each template's and each chords' pace's, and each value of a device a rule of the appearance would play otherwise.</param>
/// <param name="Held">
///     <c>vamp</c> where it vamps on its home, holding one chord, <c>planing</c> where every chord takes the home chord's shape,
///     whatever its progression; none where its chords move.
/// </param>
/// <param name="Tonic">The tonic its chords are named in, a pitch class from C, its key as it starts, a lift's among it.</param>
/// <param name="Degrees">Each degree's chord in its mode as it plays, 1 to 7 in order, by numeral and name, "vi" and "Am", which your own chords are shown by.</param>
/// <param name="DrawnDegrees">Each degree's chord in its mode as it drew it, which the chords the song chose are shown by.</param>
/// <param name="Counts">The counts of degrees your own chords are given in, those that divide its chords' count, the most first.</param>
public sealed record AppearanceOffers(ImmutableArray<SetOffer> Options, string? Held, int Tonic, ImmutableArray<DegreeName> Degrees, ImmutableArray<DegreeName> DrawnDegrees,
    ImmutableArray<int> Counts);

/// <summary>A degree's chord in a mode on a tonic, by its numeral, "♭VII", "ii°", and its name, "B♭", "Ddim".</summary>
public sealed record DegreeName(string Numeral, string Chord);

/// <summary>
///     What an option of a value would do set an appearance, as it is made with the sets it has, so that the editor offers
///     only what plays: a template's chords from the section's home, named in its key, "Am–G–D–Am", where it fits, and why
///     it does not else, as a set of it would be told, at length and in short; a chords' pace's alike, its chords none; and in
///     a loop, which plays its source's harmony, every one's its loop's; and a device's value a rule of the appearance would
///     play otherwise, as a set of it would be told (<see cref="Rmg.Core.Composition.SectionValueTrace.Refused" />).
/// </summary>
/// <param name="Choice">The entry's name, <c>progression</c>, <c>harmonicRhythm</c> or a device's.</param>
/// <param name="Option">The option, a template's, a span's or a device's name.</param>
/// <param name="Chords">A template's chords where it fits, one pass of its roots; none else, and for a pace.</param>
/// <param name="Misfit">Why it does not fit, as a set of it would be told, a loop's its loop's; none where it plays.</param>
/// <param name="Short">Why it does not fit in a few words, beside its name; none where it plays.</param>
public sealed record SetOffer(string Choice, string Option, string? Chords, string? Misfit, string? Short)
{
    /// <summary>The value of a switch's or a setting's option it offers, 1 on and 0 off, a setting's most; none for a pool's.</summary>
    public double? Value { get; init; }
}

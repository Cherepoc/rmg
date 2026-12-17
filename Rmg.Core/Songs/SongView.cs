using System.Collections.Immutable;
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
    ImmutableDictionary<string, ImmutableDictionary<string, double>> Rhythms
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
    FillView? Fill
);

/// <summary>A value of an appearance's the editor may set, as the song drew it and as it plays it, the set's where it is set (<see cref="AppearanceView.Values" />).</summary>
public sealed record SectionValueView(SetValue Drawn, SetValue Used);

/// <summary>The drums' fill into an appearance: the bar it starts in among the song's (<see cref="SongView.Bars" />), and where it starts and ends, in seconds, its end the appearance's start.</summary>
public sealed record FillView(int Bar, double Start, double End);

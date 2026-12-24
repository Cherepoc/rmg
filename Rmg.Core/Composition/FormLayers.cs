using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>How a drop takes the bar before it (<see cref="FormLayers.DropKinds" />).</summary>
public enum DropKind
{
    Silent,
    Filtered
}

/// <summary>How a song ends after its last section.</summary>
public enum EndingKind
{
    /// <summary>It stops on the last section's cadence, unresolved.</summary>
    Open,

    /// <summary>A bar more: everyone hits the home chord on its downbeat, short, then silence.</summary>
    Button,

    /// <summary>The home chord held for a bar or two, the last bar before it slowing down now and then.</summary>
    RingOut,

    /// <summary>The whole band stops a beat or two before the line, then hits the home chord together.</summary>
    Stop,

    /// <summary>The last section plays once more, as it would again, and the band fades out over it.</summary>
    Fade,

    /// <summary>The last section plays once more, its parts leaving one by one, the drums alone at its end, as a DJ's track ends for the next to mix in.</summary>
    Strip,

    /// <summary>
    ///     The home chord held for a bar or two while the drums roll round the toms, the kick and a crash on every beat,
    ///     louder as they go, then the whole band's last hit together, a button, as a rock band ends a show.
    /// </summary>
    Big,

    /// <summary>
    ///     The band holding the last chord it played, the cadence's dominant where it closes, for a bar or two, the drums
    ///     out, while the melody runs alone over it, slowing, then the whole band's last chord together on the home chord,
    ///     held its bar, as a soloist's cadenza before a jazz tune's or a concerto's last chord.
    /// </summary>
    Cadenza
}

/// <summary>How a song starts before its first section.</summary>
public enum IntroKind
{
    /// <summary>The whole band starts together.</summary>
    Cold,

    /// <summary>A bar of the pedal hi-hat on the beats before the first section.</summary>
    CountIn,

    /// <summary>
    ///     The band coming in part by part, in an order drawn, over bars of the first section's before it or over its
    ///     first phrase, and the parts left coming in together at its end, with a fill and a landing.
    /// </summary>
    Entries,

    /// <summary>
    ///     The chorus's first phrase before the first section, the whole band playing its hook, as a song opens on it, with a
    ///     fill into the first section.
    /// </summary>
    Hook
}

/// <summary>
///     A part of the band that comes in as one in an intro: a pitched track by its role, or the drums of a role in the
///     first section.
/// </summary>
/// <param name="DrumRole">The drums' role, for the drums; none for a pitched track.</param>
public readonly record struct IntroPart(TrackRole Role, DrumRole? DrumRole = null)
{
    public override string ToString() => DrumRole?.ToString() ?? Role.ToString();
}

/// <summary>Where an intro's parts come in: over bars of their own before the first section, over its first phrase, or over the whole of it.</summary>
/// <param name="Bars">How many bars the parts come in over.</param>
/// <param name="IsBefore">Whether they are bars of their own before the first section, rather than its first phrase.</param>
/// <param name="Whole">Whether they come in over the first section whole, a part at a time of its patterns, as a club track's do.</param>
public readonly record struct IntroWindow(int Bars, bool IsBefore, bool Whole = false)
{
    /// <summary>
    ///     The window over the first section's phrase at most, as the bars of four it is drawn in may be more than a phrase
    ///     of three, or over the section whole where it takes the whole.
    /// </summary>
    /// <param name="plays">How many times the first section plays its pattern.</param>
    public IntroWindow FittedTo(Meter first, int plays) => this with { Bars = Whole ? plays * first.PatternBarCount : Math.Min(Bars, first.PhraseBars) };
}

/// <summary>
///     How a song starts and ends around its sections. It starts with the whole band, with a count-in, or with the band
///     coming in part by part. It ends on the home chord of its last section, whose home is the song's tonic, most of
///     the time, or fades out; the further its form strays, the likelier an open or a stopped ending.
/// </summary>
internal static class FormLayers
{
    /// <summary>
    ///     The chance a song opens on one part alone, the band coming in part by part after it, as a riff-driven band's
    ///     song does on its riff, by its form facet: the songs' never; a genre's where it names it, in place of its other intro.
    /// </summary>
    public static ByConvention OpeningAlone { get; } = new(0, 0, 0);

    /// <summary>
    ///     The part a song opening on one alone opens on, and how likely: its riff, or a genre's drums, bass, chords or pad,
    ///     as a drummer counts in a groove or a pianist plays the first bars.
    /// </summary>
    public static ImmutableArray<(TrackRole Part, ByConvention Weight)> OpeningParts { get; } =
    [
        (TrackRole.Riff, new(1, 1, 1)), (TrackRole.Drum, new(0, 0, 0)), (TrackRole.Bass, new(0, 0, 0)), (TrackRole.Chords, new(0, 0, 0)), (TrackRole.Pad, new(0, 0, 0))
    ];

    /// <summary>
    ///     The chance a lift the drums announce (<see cref="LiftCues" />) is built to and dropped at: the band growing
    ///     louder over the phrase before it and out for its last bar, a genre's that the songs never play.
    /// </summary>
    public static ByConvention Drop { get; } = new(0, 0, 0);

    /// <summary>
    ///     How a drop takes the bar before it: the band silent, the songs' always, or playing on through the whole mix
    ///     closing to muffled and opening on the drop's downbeat, a dance track's (<see cref="MixFilter" />).
    /// </summary>
    public static ImmutableArray<(DropKind Kind, ByConvention Weight)> DropKinds { get; } =
    [
        (DropKind.Silent, new ByConvention(1, 1, 1)),
        (DropKind.Filtered, new ByConvention(0, 0, 0))
    ];

    /// <summary>The chance a build rolls on the snare into its drop, a dance track's, a genre's that drops; the songs, which never drop, never.</summary>
    public static ByConvention BuildRoll { get; } = new(0, 0, 0);

    /// <summary>How many bars a build grows louder over, the phrase before its drop, its section's at most.</summary>
    public const int BuildBars = 4;

    /// <summary>How many bars a build's snare rolls before its silent one, twice as fast each bar from 8ths, and how loud it starts and ends, as a fill's run does.</summary>
    public const int BuildRollBars = 3;

    public const double BuildRollStart = 0.5;

    public const double BuildRollFrom = FillLayers.RunStartVelocity;

    public const double BuildRollTo = FillLayers.RunEndVelocity;

    /// <summary>
    ///     The bars a build into a drop is played over, the snare's roll and the band's stutter (<see cref="Articulations.Tremolo" />):
    ///     the <see cref="BuildRollBars" /> bars of its section's meter before the bar before the drop, within the section, the
    ///     bar the band rests or plays filtered.
    /// </summary>
    /// <param name="drop">Where the drop lands.</param>
    /// <param name="bar">The bar of the section it builds in.</param>
    internal static (double From, double To) BuildOf(SongMap map, double drop, double bar)
    {
        var gap = drop - map.BarBefore(drop);
        return (Math.Max(gap - BuildRollBars * bar, map.Sections.Where(x => x.Start < gap - 1e-9).Select(x => x.Start).DefaultIfEmpty(0).Max()), gap);
    }

    /// <summary>
    ///     The bars a build ending at a place is played over, back from where it ends in the bar it ends in, within its
    ///     section, an intro's where it builds in one (<see cref="BuildOf" />), and the step each strikes at, in beats: an 8th
    ///     in the bar <see cref="BuildRollBars" /> before where it ends, and twice as fast each bar after, its 32nds in its
    ///     last, so that the snare's roll and the band's stutter walk one grid.
    /// </summary>
    /// <param name="to">Where the build ends, the bar before the drop.</param>
    internal static ImmutableArray<(double Start, double End, double Step)> RollBars(SongMap map, double to)
    {
        var bar = map.BarBefore(to);
        var from = map.Sections.Where(x => x.Start < to - 1e-9).Select(x => x.Start).DefaultIfEmpty(0).Max();
        return [..Enumerable.Range(1, BuildRollBars).Reverse().Select(k => (Start: to - k * bar, End: to - (k - 1) * bar, Step: BuildRollStart / Math.Pow(2, BuildRollBars - k)))
            .Where(x => x.Start > from - 1e-9)];
    }

    /// <summary>The drums a build's roll is played on, the first the song has.</summary>
    public static ImmutableArray<PercussionInstrumentDefinition> BuildRollDrums { get; } = [DrumDefinitions.ElectricSnare, DrumDefinitions.AcousticSnare, DrumDefinitions.Clap];

    public static ImmutableArray<Weighted<IntroKind>> Intros { get; } =
    [
        new(0.3, IntroKind.Cold),
        new(0.1, IntroKind.CountIn),
        new(0.6, IntroKind.Entries)
    ];

    /// <summary>
    ///     Where an intro's parts come in: bars of their own before the first section, its first phrase, as many bars as the
    ///     section's phrase has, or the section whole, a part a pattern, a genre's, as a club track brings its parts in
    ///     over its first 16 or 32 bars (<see cref="SongDecisions" />).
    /// </summary>
    public static ImmutableArray<(IntroWindow Window, ByConvention Weight)> IntroWindows { get; } =
    [
        (new IntroWindow(1, true), new ByConvention(0.12, 0.12, 0.12)),
        (new IntroWindow(2, true), new ByConvention(0.2, 0.2, 0.2)),
        (new IntroWindow(4, true), new ByConvention(0.1, 0.1, 0.1)),
        (new IntroWindow(Meter.DefaultPhraseBars, false), new ByConvention(0.58, 0.58, 0.58)),
        (new IntroWindow(0, false, Whole: true), new ByConvention(0, 0, 0))
    ];

    /// <summary>The intro's windows weighed by the song's rhythm and the genre's pool of them.</summary>
    public static ImmutableArray<Weighted<IntroWindow>> WeighWindows(double rhythm, Genre genre) =>
        ByConvention.Weigh(IntroWindows, rhythm, genre.Pool<IntroWindow>(GenreChoices.IntroWindow, WindowName));

    /// <summary>A window as a genre's pool names it.</summary>
    public static string WindowName(IntroWindow window) => window switch
    {
        { Whole: true } => "section",
        { IsBefore: false } => "phrase",
        { Bars: 1 } => "oneBar",
        { Bars: 2 } => "twoBars",
        _ => "fourBars"
    };

    /// <summary>How the page names a window.</summary>
    public static string WindowLabel(IntroWindow window) => window switch
    {
        { Whole: true } => "The first section whole, a part each pattern",
        { IsBefore: false } => "The first section's phrase",
        { Bars: 1 } => "One bar before the first section",
        { Bars: 2 } => "Two bars before the first section",
        _ => "Four bars before the first section"
    };

    /// <summary>
    ///     How likely each part is to come in next, of those left: most often one that keeps the time or the chords, and
    ///     the melody hardly ever before the band, as it is sung over it; those with a lean of 1 lean unconventional,
    ///     likelier the further the song's form strays.
    /// </summary>
    public static ImmutableArray<(IntroPart Part, double Weight, double Lean)> IntroParts { get; } =
    [
        (new IntroPart(TrackRole.Drum, DrumRole.Time), 2, 0),
        (new IntroPart(TrackRole.Chords), 2, 0),
        (new IntroPart(TrackRole.Pad), 1, 0),
        (new IntroPart(TrackRole.Drum, DrumRole.Ground), 1.5, 0),
        (new IntroPart(TrackRole.Bass), 1, 0),
        (new IntroPart(TrackRole.Drum, DrumRole.Backbeat), 0.7, 1),
        (new IntroPart(TrackRole.Drum, DrumRole.Colour), 0.5, 1),
        (new IntroPart(TrackRole.Melody), 0.05, 1),
        (new IntroPart(TrackRole.CounterMelody), 0.1, 1),
        (new IntroPart(TrackRole.Riff), 1.5, 0),
        (new IntroPart(TrackRole.Rhythm), 1.5, 0)
    ];

    /// <summary>The chance that a count-in clicks only the second half of the bar's pulses, where it has four or more, rather than all of them.</summary>
    public const double HalfCountInChance = 0.3;

    /// <summary>How loud a count-in's clicks are, over the state of the drum it clicks on.</summary>
    public const double CountInVelocity = -0.3;

    /// <summary>
    ///     The sounds a count-in clicks on, the first of them the song has: the hi-hat's pedal, as a drummer counts in, or
    ///     a dry sound of the percussion, or the snare's; the song's first drum where it has none of them.
    /// </summary>
    public static ImmutableArray<(PercussionInstrumentDefinition Drum, int Sound)> CountInSounds { get; } =
    [
        (DrumDefinitions.HiHat, DrumSounds.PedalHiHat),
        (DrumDefinitions.Claves, 75),
        (DrumDefinitions.WoodBlock, 76),
        (DrumDefinitions.Cowbell, 56),
        (DrumDefinitions.AcousticSnare, 37),
        (DrumDefinitions.ElectricSnare, 37),
        (DrumDefinitions.Clap, 39)
    ];

    public static ImmutableArray<Weighted<EndingKind>> Endings { get; } =
    [
        new(0.3, EndingKind.Button),
        new(0.34, EndingKind.RingOut),
        new(0.08, EndingKind.Open),
        new(0.13, EndingKind.Stop),
        new(0.15, EndingKind.Fade),
        // a genre's, which the songs never play
        new(0, EndingKind.Strip),
        new(0, EndingKind.Big),
        new(0, EndingKind.Cadenza)
    ];

    /// <summary>Whether an ending lands on a final chord, which it holds, after the last section.</summary>
    public static bool HasFinalChord(EndingKind ending) => ending is EndingKind.Button or EndingKind.RingOut or EndingKind.Stop or EndingKind.Big or EndingKind.Cadenza;

    /// <summary>Whether an ending holds a chord for bars, the ring-out's, the big ending's and the cadenza's, the last before its hit.</summary>
    public static bool HoldsFinalChord(EndingKind ending) => ending is EndingKind.RingOut or EndingKind.Big or EndingKind.Cadenza;

    /// <summary>A big ending's roll, the drums' step round the toms over the held chord, in beats: a 16th.</summary>
    public const double BigRollStep = 0.25;

    /// <summary>How often a fade steps down, in beats.</summary>
    public const double FadeStep = 0.25;

    /// <summary>How much louder the band plays at the end of a lift into a section of an energy more by 1, in velocity's layers.</summary>
    public const double LiftVelocity = 0.6;

    /// <summary>
    ///     How far a genre stretches a lift's swell at its most and its least, as a factor of its bar: over a phrase, four
    ///     bars, as an orchestra's crescendo, or a beat (<see cref="GenreChoices.Dynamics" />).
    /// </summary>
    public const double GenreLiftReach = 4;

    /// <summary>The endings on a hit, the band's last chord struck together and let go, which a mix closing over it would muffle (<see cref="MixFilter" />).</summary>
    public static ImmutableHashSet<EndingKind> HitEndings { get; } = [EndingKind.Button, EndingKind.Stop, EndingKind.Big, EndingKind.Cadenza];

    /// <summary>The endings that lean unconventional, likelier the further the song's form strays.</summary>
    public static ImmutableHashSet<EndingKind> AdventurousEndings { get; } = [EndingKind.Open, EndingKind.Stop];

    /// <summary>
    ///     The endings' weights by the form facet of the song's unconventionality: the plainest song ends with a button, a
    ///     ringing chord or a fade, the wildest in any way as likely.
    /// </summary>
    public static ImmutableArray<Weighted<EndingKind>> WeighEndings(double unconventionality, Genre genre)
    {
        return ByConvention.Weigh(EndingWeights, unconventionality, genre.Pool<EndingKind>(GenreChoices.Ending));
    }

    /// <summary>The endings' weights at the ends: the adventurous ones leaning unconventional, a genre's alone never the songs'.</summary>
    public static ImmutableArray<(EndingKind Ending, ByConvention Weight)> EndingWeights { get; } =
        [..Endings.Select(x => (x.Value, x.Weight == 0 ? new ByConvention(0, 0, 0) : RhythmicUnconventionality.WeightEnds(x.Weight, AdventurousEndings.Contains(x.Value) ? 1 : 0)))];

    /// <summary>An ending as a genre's page shows it.</summary>
    public static string LabelOf(EndingKind ending) => ending switch
    {
        EndingKind.Button => "A button",
        EndingKind.RingOut => "A ringing chord",
        EndingKind.Open => "Open",
        EndingKind.Stop => "A stop",
        EndingKind.Fade => "A fade",
        EndingKind.Strip => "Parts dropping out",
        EndingKind.Big => "A big ending",
        EndingKind.Cadenza => "A cadenza",
        _ => ending.ToString()
    };

    /// <summary>
    ///     The intros' weights by the form facet, alike at every end in the songs, among a genre's pool where it names one,
    ///     whose own ends lean them.
    /// </summary>
    public static ImmutableArray<Weighted<IntroKind>> WeighIntros(double unconventionality, Genre genre)
    {
        return ByConvention.Weigh(IntroWeights, unconventionality, genre.Pool<IntroKind>(GenreChoices.Intro));
    }

    /// <summary>
    ///     The intros' weights at the ends, the songs' alike at every end, but the chorus's hook, a convention and no aptest
    ///     in the plainest songs, a quarter of them and of the middling ones, never at the wild end, played where the song
    ///     has a chorus to quote.
    /// </summary>
    public static ImmutableArray<(IntroKind Intro, ByConvention Weight)> IntroWeights { get; } =
        [..Intros.Select(x => (x.Value, new ByConvention(x.Weight, x.Weight, x.Weight))), (IntroKind.Hook, new ByConvention(1 / 3.0, 1 / 3.0, 0))];

    /// <summary>An intro as a genre's page shows it.</summary>
    public static string LabelOf(IntroKind intro) => intro switch
    {
        IntroKind.Cold => "The whole band",
        IntroKind.CountIn => "A count-in",
        IntroKind.Entries => "Part by part",
        IntroKind.Hook => "The chorus's hook",
        _ => intro.ToString()
    };

    /// <summary>How long a button's hit is, in beats, in the bar it has.</summary>
    public const double ButtonLength = 1;

    /// <summary>How long a ringing chord is held, in bars: a bar or two.</summary>
    public static ImmutableArray<Weighted<double>> RingOutLengths { get; } = [new(0.5, 1), new(0.5, 2)];

    /// <summary>How long the band is silent before a stopped ending's hit, in beats.</summary>
    public static ImmutableArray<Weighted<double>> StopLengths { get; } = [new(0.6, 1), new(0.4, 2)];

    /// <summary>The chance that the bar before a ringing ending slows down.</summary>
    public const double RitardandoChance = 0.5;

    /// <summary>How the tempo slows over the bar before the ending, in as many even steps over the bar whatever its meter, and stays for the ending.</summary>
    public static ImmutableArray<double> Ritardando { get; } = [0.96, 0.92, 0.88, 0.85];

    /// <summary>The ritardando's steps over the bar before a line (<see cref="Ritardando" />).</summary>
    public static IEnumerable<TimelineItem<double>> RitardandoSteps(double line, double bar) =>
        Ritardando.Select((x, i) => x.ToTimelineItem(line - bar + i * bar / Ritardando.Length));
}

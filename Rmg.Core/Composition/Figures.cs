using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>Who plays a figure: the kick, the snare, the riff, the claves, the chords, the bass, the drum keeping time or the snare comping, in the order a section draws them.</summary>
public enum FigurePlayer
{
    Ground,
    Backbeat,
    Riff,
    Claves,
    Chords,
    Bass,
    Time,

    /// <summary>The snare comping where it colours the groove, a jazz drummer's, the backbeat its hi-hat's foot.</summary>
    Comp
}

/// <summary>
///     A figure a player plays in place of its own rhythm: where its notes start, in 16ths, over as many bars as it lasts,
///     or another player's, wherever that player's notes start, the kick's with the riff, the bass's with the kick; and
///     how a section's energy leans it, a loud section the likelier above 0.
/// </summary>
/// <param name="Sixteenths">How many 16ths it lasts, a bar of its meter's or two; none for one that follows, which lasts as what it follows does.</param>
/// <param name="Follows">The player whose notes' starts it strikes, played before it, none for one of its own onsets.</param>
/// <param name="AnswersKick">Whether it plays around the kick, between its beats, and so only in a bar the kick plays in, as a rolling bass does.</param>
/// <param name="In">The meter of its bars, four's where none is given.</param>
/// <param name="Exact">Whether it is played exactly at every end, as a clave, the swing ride or the waltz is, rather than as a player varies it (<see cref="Loose" />).</param>
/// <param name="Heavy">Whether it is a ground heavy enough that the snare under it strikes its head, as the double kick, the blast and the kick with its riff are.</param>
/// <param name="Walks">
///     Whether its line moves on at every onset, as a walking bass does, rather than striking its note again as a pulse:
///     each onset a note of its own, passing on the meter's backbeats between the chord's notes on the others
///     (<see cref="Figures.Walked" />).
/// </param>
/// <param name="Strong">
///     Whether its onsets are a bar's strong beats, as the boom on 1 and 3 is, its notes on the meter's groups struck as strong ones
///     (<see cref="CompositionStateKinds.BeatRank" /> 0) whatever the player's own note it is struck as was, its own notes a
///     loose figure keeps as they were, so that a bass's cycle of its chord's steps takes them by turns there
///     (<see cref="SectionGenerator.RootAndFifth" />).
/// </param>
/// <param name="SoloLean">
///     How a solo over the band leans it, the likelier above 0 under the soloist than in the section's other appearances,
///     the walk opening up under a solo from a head played in two (<see cref="Figures.SoloWalkOdds" />).
/// </param>
/// <param name="Over">The claves' figure it is played over, as the cáscara is over its clave's side, which it keeps as the song's clave does (<see cref="Side" />); none for one of no side.</param>
/// <param name="Drums">
///     The drums a drum's figure is laid on (<see cref="Figures.LaysOn" />): its player's own where none are given, the
///     kick's, the snares', the timekeepers' or the claves'; those given where they are its player's, and one of another
///     group where the section plays it in the player's role, as the cáscara on the hi-hat, the ride and a timbale keeping
///     time.
/// </param>
/// <param name="Sounds">
///     The sounds it strikes on a drum that has them, by their General MIDI notes, each section's drawn by its energy and
///     the sounds' loudness, as the cáscara's on the timbale's shell or its bell, the drum's own stroke elsewhere; none for
///     the drums' own strokes.
/// </param>
/// <param name="Broken">
///     Whether a part that breaks its chords plays them broken in it, as an arpeggio's run does, rather than striking the
///     whole chord at its every onset, as a comping figure, a pump, a skank or a strum, does (<see cref="Figures.StruckWhole" />).
/// </param>
/// <param name="Hand">
///     The 16ths between a strummer's strokes where its section draws its onsets, as a strum is, its hand going down and up
///     on them whether it strikes or not, and played only on an instrument that strums (<see cref="Figures.Strummed" />);
///     0 for a figure of given onsets.
/// </param>
/// <param name="Mutes">Whether a strummer's hand strikes every step, those it leaves open dead, as a funk guitar's scratch does, rather than passing over them.</param>
/// <param name="Dead">The onsets struck dead, a scratch's its section draws; none for none.</param>
/// <param name="Gate">
///     The share of the way to its next note each of its notes sounds, as a swing guitar's chunk or a Motown piano's pump is
///     let go of short (<see cref="CompositionStateKinds.GateLength" />); 0 for the part's own lengths.
/// </param>
public sealed record Figure(string Name, string Label, FigurePlayer Player, ImmutableArray<int> Onsets, int Sixteenths, FigurePlayer? Follows, double EnergyLean, bool AnswersKick, Meter? In = null, bool Exact = false, bool Heavy = false, bool Walks = false, bool Strong = false, double SoloLean = 0, string? Over = null,
    ImmutableArray<PercussionInstrumentDefinition> Drums = default, ImmutableArray<int> Sounds = default, bool Broken = false, int Hand = 0, bool Mutes = false, ImmutableArray<int> Dead = default, double Gate = 0)
{
    /// <summary>
    ///     The clave whose side it plays, by the claves' figure's name: a clave's its own, one played over a clave's that
    ///     clave's; none for one of no side. A song keeps its side, the claves' first (<see cref="Figures" />).
    /// </summary>
    public string? Side => Player == FigurePlayer.Claves ? Name : Over;

    /// <summary>
    ///     Whether it is played as a player varies it, its onsets and the player's own notes each by a chance, by how
    ///     strictly the section plays it (<see cref="Figures.Strictness" />): every figure but one kept exact, one that
    ///     follows another player, and a pulse, the same every beat, a double kick's, a gallop's or a skank's, whose point
    ///     is that it never varies.
    /// </summary>
    public bool Loose => !Exact && Follows is null && !Pulse;

    /// <summary>Whether its onsets are the same in every beat.</summary>
    private bool Pulse => Onsets.Length > 0 && Sixteenths % 4 == 0 && Onsets.All(x => Onsets.Contains((x + 4) % Sixteenths));

    /// <summary>
    ///     Whether it plays in a bar of the meter: one that follows in any; one its section draws in any its hand's step
    ///     divides; one at a steady step in any whose bar it divides evenly (<see cref="StepsIn" />); one of its own shape in
    ///     a meter whose bars' groups its own bars' are, a waltz's in three, a figure of four's in four.
    /// </summary>
    public bool Fits(Meter meter)
    {
        if (Follows is not null)
            return true;
        if (Hand > 0)
            return meter.Sixteenths % Hand == 0;
        if (Step > 0)
            return Divides(meter);
        var bar = In ?? Meter.FourFour;
        return bar.Groups.SequenceEqual(meter.Groups);
    }

    /// <summary>
    ///     Whether its steady step divides a bar of the meter evenly: a finer one than a quarter, or a half's or more in a
    ///     bar of uneven groups, always; a quarter's or more on every pulse, or on every few of them, as many as divide the
    ///     bar's pulses, so that the boom on 1 and 3 strikes 6/8's 1 and 4 and 12/8's 1 and 7, but no bar of three like
    ///     pulses, 3/4's or 9/8's, whose third pulse it would strike as it does the downbeat.
    /// </summary>
    private bool Divides(Meter meter)
    {
        if (Step < 4 || Step >= 8 && meter.Groups.Distinct().Count() > 1)
            return true;
        var share = meter.Pulses.Length * Step / 16.0;
        return share <= 1 + 1e-9 || share.IsEqualToByEpsilon(Math.Round(share)) && meter.Pulses.Length % (int)Math.Round(share) == 0;
    }

    /// <summary>The 16ths between its notes where it strikes at a steady step from the bar's start, every 16th or 8th, so that it plays in any meter; 0 for one of its own shape.</summary>
    public int Step { get; } = Sixteenths == 16 && Onsets.Length > 0 && 16 % Onsets.Length == 0 && Onsets.Select((x, i) => x == i * (16 / Onsets.Length)).All(x => x)
        ? 16 / Onsets.Length
        : 0;

    /// <summary>
    ///     Where it strikes in a bar of the meter at its steady step, in beats: a step of a quarter or more on the bar's
    ///     pulses, as many of them as it strikes of 4/4's, so that 6/8's boom and kick fall on its dotted quarters, 1 and 4;
    ///     a half's or more in a bar of uneven groups on the groups' starts, 5/4's 2+3 on 1 and 3; a finer one every 8th or
    ///     16th, the meter's own.
    /// </summary>
    public IEnumerable<double> StepsIn(Meter meter)
    {
        if (Step < 4)
            return Enumerable.Range(0, meter.Sixteenths).Where(x => x % Step == 0).Select(x => x * 0.25);
        if (Step >= 8 && meter.Groups.Distinct().Count() > 1)
        {
            var every = Math.Max(1, (int)Math.Round(Step / meter.Groups.Average(), MidpointRounding.AwayFromZero));
            return meter.Groups.Select((_, i) => meter.Groups.Take(i).Sum() * 0.25).Where((_, i) => i % every == 0);
        }
        var stride = Math.Max(1, (int)Math.Round(meter.Pulses.Length * Step / 16.0, MidpointRounding.AwayFromZero));
        return meter.Pulses.Where((_, i) => i % stride == 0);
    }
}

/// <summary>
///     The figures a genre gives its players in its sections: a groove or thrash band's kick with the riff, or in 16ths, a
///     double kick; a black metal band's blast beat and its cymbal riding it; a breakbeat's kick and snare; a heavy
///     band's galloping riff and its reverse gallop, and a breakdown's kick with the riff always (<see cref="Breakdowns" />); a punk band's
///     d-beat; a jazz drummer's ride, on the beats and the skip after 2 and 4, and a jazz drummer's comping on the snare; the
///     cáscara on the drums keeping time, over the song's side of the clave; a clave's three and two, and the 6/8 bell over two bars, and the chords comping
///     in clave,
///     and the bossa nova's on the snare's stroke, its cross-stick; a trance's chords in 16ths, its arpeggio's steady run, and its bass
///     rolling in the 16ths after the kick or on the offbeats, a salsa's tumbao, the bossa nova's bass and the tresillo; four on the floor,
///     drum and bass's two-step, the surdo's kick, the snare on every beat, the train beat, the dembow, the skank and the double skank, the Charleston, four to the bar, the strum, the scratch, a
///     bass's pulse in 8ths or 16ths, the boom-chicka, the bass on 1 and 3 and the chords on 2 and 4, and 6/8's chick, the
///     chords on the 8ths between its 1 and 4. A section draws each player's, its own rhythm or one of its
///     figures, from a sequence of its own, by the feel facet and the genre's pool, leaned by its energy, a figure two
///     players play, a blast's or a breakbeat's, drawn by the first and played by both; the songs play their own rhythms
///     always. The player plays the figure in every bar it plays in, its own notes
///     there given up but where a loose figure keeps them, as a player varies it, each struck as its own was at or before it. A stage of the song before its fills, which play over
///     it (<see cref="SongStages" />), a figure of its own shape in its own meter, the waltz in three, 6/8's chick and bell in six, the rest in four.
/// </summary>
internal static class Figures
{
    /// <summary>What a drum's figure keeps out of: a drop's build roll, which the form wrote into its bars, and a part the form stops.</summary>
    internal const Hold KeepsOutOf = Hold.Build | Hold.Cut;

    /// <summary>
    ///     The players in the turns they play their figures in, each turn after what it follows; the last the kick's with the
    ///     riff where the bass stands in for it and plays a figure of its own, which the kick then strikes with.
    /// </summary>
    // the snare's comping a turn after its backbeat's, the two its tracks, so that neither's edit takes the other's place
    private static readonly FigurePlayer[][] Turns = [[FigurePlayer.Riff, FigurePlayer.Backbeat, FigurePlayer.Time, FigurePlayer.Claves], [FigurePlayer.Ground, FigurePlayer.Chords, FigurePlayer.Comp], [FigurePlayer.Bass], [FigurePlayer.Ground]];

    /// <summary>The part a player is, the drums' for the drums' players.</summary>
    public static TrackRole RoleOf(FigurePlayer player) => player switch
    {
        FigurePlayer.Riff => TrackRole.Riff,
        FigurePlayer.Chords => TrackRole.Chords,
        FigurePlayer.Bass => TrackRole.Bass,
        FigurePlayer.Ground or FigurePlayer.Backbeat or FigurePlayer.Time or FigurePlayer.Claves or FigurePlayer.Comp => TrackRole.Drum,
        _ => throw new ArgumentOutOfRangeException(nameof(player), player, null)
    };

    /// <summary>
    ///     How strictly a section plays a loose figure, by its feel facet: exactly at the plain end, its onsets kept and
    ///     the player's own notes left out; at the wild end the player's own rhythm nearly as much as the figure's. A note on both
    ///     plays always; one on the figure alone by this chance, one of the player's own alone by its rest.
    /// </summary>
    public static ByConvention Strictness { get; } = new(1, 0.9, 0.6);

    /// <summary>How much likelier an alternating bass plays a figure of strong beats (<see cref="Figure.Strong" />) where its genre has one, the odds against the others.</summary>
    public const double AlternatingOnHalvesOdds = 16;

    /// <summary>
    ///     How much likelier a figure leaning to a solo (<see cref="Figure.SoloLean" />) is under a solo over the band than in
    ///     the section's other appearances, the odds against the others: a walk under the soloist where the head is in two.
    /// </summary>
    public const double SoloWalkOdds = 16;

    /// <summary>A player's own rhythm, as its pool names it.</summary>
    public const string Own = "own";

    /// <summary>The drums keeping time struck with a stick, which play the cáscara: the hi-hat, the ride and the timbale.</summary>
    private static readonly ImmutableArray<PercussionInstrumentDefinition> Sticks = [DrumDefinitions.HiHat, DrumDefinitions.Ride, DrumDefinitions.Timbale];

    /// <summary>The drums riding a blast: the timekeepers, and the crash where the section keeps time on it, as a blast is ridden on a crash.</summary>
    private static readonly ImmutableArray<PercussionInstrumentDefinition> Riding = [..DrumGroups.Timekeepers.Drums, DrumDefinitions.Cymbal];

    /// <summary>Every figure, by its player.</summary>
    public static ImmutableArray<Figure> All { get; } =
    [
        new("withRiff", "With the riff, wherever it plays", FigurePlayer.Ground, [], 0, FigurePlayer.Riff, 1, false, Heavy: true),
        new("doubleKick", "A double kick, every 16th", FigurePlayer.Ground, [..Enumerable.Range(0, 16)], 16, null, 1, false, Heavy: true),
        new("blast", "A blast beat, with the snare on every 8th", FigurePlayer.Ground, [0, 2, 4, 6, 8, 10, 12, 14], 16, null, 1, false, Heavy: true),
        new("blast", "A blast beat, with the kick on every 8th", FigurePlayer.Backbeat, [0, 2, 4, 6, 8, 10, 12, 14], 16, null, 1, false),
        new("blast", "A blast beat, a cymbal riding it on every 8th", FigurePlayer.Time, [0, 2, 4, 6, 8, 10, 12, 14], 16, null, 1, false, Drums: Riding),
        // the d-beat, a punk band's and a black metal band's driving beat between its blasts, the kick on 1, the 2-and and 3
        // under the snare on 2 and 4, drawn by the kick and played by both, leaning less to a loud section than the blast
        new("dBeat", "The d-beat, the kick on 1, the 2-and and 3", FigurePlayer.Ground, [0, 6, 8], 16, null, 0.5, false, Heavy: true),
        new("dBeat", "The d-beat, with the snare on 2 and 4", FigurePlayer.Backbeat, [4, 12], 16, null, 0.5, false),
        // the dembow, reggaeton's and dancehall's beat, the kick on every beat under the snare's 3+3+2 in each half bar, on
        // the 16th before 2 and 4 and on the 2-and and the 4-and, drawn by the kick and played by both
        new("dembow", "The dembow, the kick on every beat", FigurePlayer.Ground, [0, 4, 8, 12], 16, null, 0, false),
        new("dembow", "The dembow, the snare on the 1-a, the 2-and, the 3-a and the 4-and", FigurePlayer.Backbeat, [3, 6, 11, 14], 16, null, 0, false),
        // the cáscara, the time a timbalero plays on the shell over the clave's side, x.xx.x.x on its 3 and x.x.xx.x on its
        // 2, counted in half notes as the clave is, and in a louder section on the timbale's bell; a drummer's on the
        // hi-hat or the ride, struck with a stick, never on a shaker or a hand drum
        new("cascara32", "The cáscara over the clave's 3-2", FigurePlayer.Time, [0, 2, 3, 5, 7, 8, 10, 12, 13, 15], 16, null, 0, false, Exact: true, Over: "clave32", Drums: Sticks,
            Sounds: [DrumSounds.TimbaleShell, DrumSounds.TimbaleBell]),
        new("cascara23", "The cáscara over the clave's 2-3", FigurePlayer.Time, [0, 2, 4, 5, 7, 8, 10, 11, 13, 15], 16, null, 0, false, Exact: true, Over: "clave23", Drums: Sticks,
            Sounds: [DrumSounds.TimbaleShell, DrumSounds.TimbaleBell]),
        // the swing ride, the skip played late by the song's swing
        new("swingRide", "The swing ride, on the beats and the skip after 2 and 4", FigurePlayer.Time, [0, 4, 6, 8, 12, 14], 16, null, 0, false, Exact: true),
        // the kick on every beat, a dance track's, a reggae's steppers, a pop chorus's, the likelier the louder the section
        new("fourOnTheFloor", "Four on the floor, the kick on every beat", FigurePlayer.Ground, [0, 4, 8, 12], 16, null, 1, false),
        // the kick on 1 and 3 alone, the half notes under a surf band's snare, a country two-beat's
        new("oneAndThree", "The kick on 1 and 3", FigurePlayer.Ground, [0, 8], 16, null, 0, false),
        // drum and bass's, the kick on 1 and the 3-and around the snare's 2 and 4
        new("twoStep", "The two-step, the kick on 1 and the 3-and", FigurePlayer.Ground, [0, 10], 16, null, 0, false),
        // the bossa nova's surdo, on 1, the 2-and, 3 and the 4-and
        new("surdo", "The surdo, on 1, the 2-and, 3 and the 4-and", FigurePlayer.Ground, [0, 6, 8, 14], 16, null, 0, false),
        // the snare on every beat, Motown's, and a power metal band's over its double kick
        new("everyBeat", "The snare on every beat", FigurePlayer.Backbeat, [0, 4, 8, 12], 16, null, 1, false),
        // the surf beat, the snare on 2 and 4 and the 2-and between, over the kick's 1 and 3
        new("surf", "The surf beat, the snare on 2, the 2-and and 4", FigurePlayer.Backbeat, [4, 6, 12], 16, null, 0, false),
        // the country train beat, the snare in even 8ths
        new("trainBeat", "The train beat, the snare in even 8ths", FigurePlayer.Backbeat, [0, 2, 4, 6, 8, 10, 12, 14], 16, null, 0, false),
        new("breakbeat", "A breakbeat, with the snare broken around 2 and 4", FigurePlayer.Ground, [0, 2, 10, 11], 16, null, 0, false),
        new("breakbeat", "A breakbeat, with the kick broken around 1 and 3", FigurePlayer.Backbeat, [4, 7, 9, 12, 15], 16, null, 0, false),
        new("gallop", "A gallop, an 8th and two 16ths a beat", FigurePlayer.Riff, [0, 2, 3, 4, 6, 7, 8, 10, 11, 12, 14, 15], 16, null, 0, false),
        new("reverseGallop", "A reverse gallop, two 16ths and an 8th a beat", FigurePlayer.Riff, [0, 1, 2, 4, 5, 6, 8, 9, 10, 12, 13, 14], 16, null, 0, false),
        new("arpeggio16", "Every 16th, an arpeggio's steady run or stabs", FigurePlayer.Chords, [..Enumerable.Range(0, 16)], 16, null, 1, false, Broken: true),
        // a ska's or a reggae's chop on the 8ths' offbeats, and a swing band's Charleston comp, on 1 and the 2-and
        new("skank", "The skank, on the 8ths' offbeats", FigurePlayer.Chords, [2, 6, 10, 14], 16, null, 0, false),
        new("charleston", "The Charleston, on 1 and the 2-and", FigurePlayer.Chords, [0, 6], 16, null, 0, false),
        // four to the bar, a swing rhythm guitar's chunk and a blues or Motown piano's pump, a chord on every beat of any meter
        new("fourToTheBar", "Four to the bar, a chord on every beat, let go of short", FigurePlayer.Chords, [0, 4, 8, 12], 16, null, 0, false, Gate: 0.45),
        // the double skank, a reggae chop struck twice, on 2 and 4 of the one drop's count and the 8th after each, the
        // likelier the louder the section, the busier skank of a later verse or a chorus
        new("doubleSkank", "The double skank, on 2, the 2-and, 4 and the 4-and", FigurePlayer.Chords, [4, 6, 12, 14], 16, null, 1, false),
        // a strummed guitar's down, down-up, up-down-up, its 3 tied over
        new("strum", "The strum, its section's own, down on every beat, the hand down and up between in 8ths", FigurePlayer.Chords, [], 0, null, 0, false, Exact: true, Hand: 2),
        new("scratch", "The 16th scratch, a strum in 16ths, its section's own, the hand never stopping, about half its strokes dead", FigurePlayer.Chords, [], 0, null, 0, false, Exact: true, Hand: 1, Mutes: true),
        // the comp in clave, a Latin pianist's or guitarist's on the son clave and the bossa nova guitar's batida on its clave
        new("withClave", "With the clave, wherever it strikes", FigurePlayer.Chords, [], 0, FigurePlayer.Claves, 0, false),
        // the boom-chicka's chick, the chords on 2 and 4 over the bass's boom on 1 and 3
        new("backbeat", "The chick, on 2 and 4", FigurePlayer.Chords, [4, 12], 16, null, 0, false),
        // the waltz, the bass's oom on 1 and the chords' pah-pah on 2 and 3, drawn by the chords and played by both
        new("waltz", "The waltz, the pah-pah on 2 and 3", FigurePlayer.Chords, [4, 8], 12, null, 0, false, Meter.ThreeFour, Exact: true),
        // a jig's or a slip's chords, the 8ths between the bass's 1 and 4, a folk accompanist's, loose as the chick is
        new("sixEight", "6/8's chick, the 8ths between 1 and 4", FigurePlayer.Chords, [2, 4, 8, 10], 12, null, 0, false, Meter.SixEight),
        new("rolling", "Rolling, the three 16ths after every beat's kick", FigurePlayer.Bass, [1, 2, 3, 5, 6, 7, 9, 10, 11, 13, 14, 15], 16, null, 1, true),
        new("offbeat", "On the offbeats, the 8th between the kicks", FigurePlayer.Bass, [2, 6, 10, 14], 16, null, 0, true),
        // a pulse, the root hammered in even 8ths or 16ths, a disco's, a synthwave's, a darksynth's
        new("halves", "The boom, on 1 and 3", FigurePlayer.Bass, [0, 8], 16, null, 0, false, Strong: true),
        // a walking bass, a quarter on every beat of any meter, its line moving on at each, passing on 2 and 4 between
        // the chord's notes on 1 and 3
        new("walk", "Walking, a quarter on every beat", FigurePlayer.Bass, [0, 4, 8, 12], 16, null, 0, false, Walks: true, SoloLean: 1),
        new("waltz", "The waltz, the oom on 1", FigurePlayer.Bass, [0], 12, null, 0, false, Meter.ThreeFour, Exact: true),
        new("eighths", "A pulse in even 8ths", FigurePlayer.Bass, [0, 2, 4, 6, 8, 10, 12, 14], 16, null, 0, false),
        new("sixteenths", "A pulse in even 16ths", FigurePlayer.Bass, [..Enumerable.Range(0, 16)], 16, null, 0, false),
        new("withKick", "With the kick, wherever it plays", FigurePlayer.Bass, [], 0, FigurePlayer.Ground, 0, false),
        // a salsa's bass, counted in half notes as its clave is: each of its bars' 2-and and 4, anticipating the chord
        new("tumbao", "The tumbao, a salsa bar's 2-and and 4, ahead of the chord", FigurePlayer.Bass, [3, 6, 11, 14], 16, null, 0, false),
        new("bossaBass", "The bossa nova's bass, on 1, the 2-and, 3 and the 4-and, as its surdo", FigurePlayer.Bass, [0, 6, 8, 14], 16, null, 0, false),
        // the tresillo, 3+3+2 in each half of the bar, a jazz-funk vamp's bass arpeggio
        new("tresillo", "The tresillo, 3+3+2 in each half bar", FigurePlayer.Bass, [0, 3, 6, 8, 11, 14], 16, null, 0, false),
        // a son clave counted in half notes, a salsa's beat, its two sides in a bar
        // a jazz drummer's comping on the snare, soft strokes on the 2-and, the 3-and and the 4-and, as loose as the drummer
        // talks with the soloist
        new("jazzComp", "Comping on the 2-and, the 3-and and the 4-and", FigurePlayer.Comp, [6, 10, 14], 16, null, 0, false),
        new("clave32", "The clave's 3-2", FigurePlayer.Claves, [0, 3, 6, 10, 12], 16, null, 0, false, Exact: true),
        new("clave23", "The clave's 2-3", FigurePlayer.Claves, [2, 4, 8, 11, 14], 16, null, 0, false, Exact: true),
        // the 6/8 bell, a 12/8 bell over two bars of 6/8, an Afro-Cuban 6/8's, its 8ths 1, 3, 5, 6, 8, 10 and 12
        new("bell68", "The 6/8 bell, over two bars", FigurePlayer.Claves, [0, 4, 8, 10, 14, 18, 22], 24, null, 0, false, Meter.SixEight, Exact: true),
        new("bossaClave", "The bossa nova's clave, the 3-2 with its last stroke an 8th later", FigurePlayer.Backbeat, [0, 6, 12, 20, 26], 32, null, 0, false, Exact: true)
    ];

    /// <summary>A player's options, its own rhythm first, as its pool shows them, the songs' weight of each: their own always.</summary>
    public static IEnumerable<(string Name, string Label, ByConvention Weight)> OptionsOf(FigurePlayer player) =>
    [
        (Own, "Its own rhythm", new ByConvention(1, 1, 1)),
        ..All.Where(x => x.Player == player).Select(x => (x.Name, x.Label, new ByConvention(0, 0, 0)))
    ];

    /// <summary>A player as its pool's page shows it.</summary>
    public static string LabelOf(FigurePlayer player) => player switch
    {
        FigurePlayer.Ground => "Kick's figure",
        FigurePlayer.Backbeat => "Snare's figure",
        FigurePlayer.Riff => "Riff's figure",
        FigurePlayer.Chords => "Chords' figure",
        FigurePlayer.Bass => "Bass's figure",
        FigurePlayer.Time => "Time keeper's figure",
        FigurePlayer.Comp => "Snare's comping",
        _ => "Claves' figure"
    };

    /// <summary>A player's figure of the name, none for its own rhythm or one it does not play.</summary>
    internal static Figure? Of(FigurePlayer player, string name) => All.FirstOrDefault(x => x.Player == player && x.Name == name);

    /// <summary>The cause of a figure set laid otherwise by no rule the stage names, which no song should record.</summary>
    internal const string UnexplainedCause = "a rule of the section plays another here";

    // an instrument's name after its article, as a rule tells it
    private static string Article(string name) => $"{("aeiou".Contains(name[0]) ? "an" : "a")} {name}";

    /// <summary>A player's figure on a side of the clave (<see cref="Figure.Side" />), none where it has none there.</summary>
    private static Figure? OnSide(FigurePlayer player, string side) => All.FirstOrDefault(x => x.Player == player && x.Side == side);

    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var laid = Lay(song, draft);
        // and the chords as laid on the instrument planned, where a choice point gives up or takes up a strum, untraced
        if (!song.Playing.TrackOf().TryGetValue(TrackRole.Chords, out var chords) || !draft.Timeline.TrackTimelineMap.ContainsKey(chords) || draft.Planned[chords].All(x => x.Points.IsEmpty))
            return laid;
        using var pause = StateTrace.Pause();
        return laid with { PlannedTracks = laid.PlannedTracks.SetItem(chords, Lay(song, draft with { Instruments = draft.WithoutPoints }).Timeline.TrackTimelineMap[chords]) };
    }

    private static SongDraft Lay(SongDecisions song, SongDraft draft)
    {
        var players = Enum.GetValues<FigurePlayer>();
        // every section's figure of each player under a solo over the band, drawn apart where a figure of its pool leans to a
        // solo, which its appearances that are solos play, none where it plays the section's own
        var underSolos = new Dictionary<SectionVariant, Dictionary<FigurePlayer, Figure?>>();
        // each figure the editor sets a player in a section, by the section as its appearances play it and the player: the set,
        // what the section drew, none where its rule lays whatever is drawn as it lays the set, and the rule of the section that
        // plays another, where one does, with its cause in words
        var setRules = new Dictionary<(SectionVariant Section, FigurePlayer Player), (string Set, string? Drawn, StageRule? Rule, string? Cause)>();
        // every section's figure of each player as its appearances play it, an appearance with edits of its own its own, none
        // for its own rhythm, each player drawn in turn
        var drawn = song.Variants.ToDictionary(variant => variant, variant =>
        {
            var section = song.SectionOf(variant);
            var context = song.Stream(SongStream.Figures, variant);
            // the figures under a solo from a sequence of their own, a draw for every player whatever its pool
            var apart = song.Stream(SongStream.FiguresUnderSolos, variant);
            // a figure of its own shape in a bar of its meter alone, a steady one in any
            var meter = song.SectionMeters[variant.Id];
            var energy = section.EnergyTilt;
            var figures = new Dictionary<FigurePlayer, Figure?>();
            var underSolo = underSolos[variant] = [];
            // a figure drawn as the section plays it: one an earlier player drew that this one plays too, a blast's snare
            // with its kick, a breakdown's kick with its riff, and none in a calm section, neither a riff's gallop nor the
            // drums' blast
            Figure? Settled(FigurePlayer player, string name, Dictionary<FigurePlayer, Figure?> earlier)
            {
                // the player's part of a shared figure only where it fits the meter too, as a set may give the kick the dembow's
                // steady beat in a bar its snare's figure does not fill
                var shared = earlier.Values.FirstOrDefault(x => x is not null && Of(player, x.Name) is not null);
                var figure = shared is not null && shared.Fits(meter) && Of(player, shared.Name) is { } along && along.Fits(meter) ? along : Of(player, name);
                if (player == FigurePlayer.Ground && section.Breakdown)
                    figure = Of(player, "withRiff");
                // a strum's strokes the section's own, from a sequence of their own
                if (figure is { Hand: > 0 })
                    figure = Strummed(figure, meter, section.Facets[Facet.Feel], energy, song.Stream(SongStream.Strums, variant));
                return section.Form.Kind == SectionFormKind.Calm ? null : figure;
            }

            foreach (var player in players)
            {
                // the player's own rhythm where a genre's pool keeps no figure a bar not in four plays, a figure several players
                // play only where each one's part of it does, the dembow's kick on every beat no more than its snare
                Weighted<string>[] options = [..ByConvention.Weigh(OptionsOf(player).Select(x => (x.Name, x.Weight)), section.Facets[Facet.Feel],
                    song.Genre.Pool<string>(GenreChoices.Figures[player], x => x)).Where(x => All.Where(f => f.Name == x.Value).All(f => f.Fits(meter)))];
                if (!options.Any(x => x.Weight > 0))
                    options = [new Weighted<string>(1, Own)];
                // a bass alternating its chord's root and fifth the likelier on a figure striking the halves of a bar of two like halves, the
                // boom on 1 and 3 or 6/8's 1 and 4, each a strong beat its cycle takes the next step on, as a country bass plays,
                // where its own rhythm strikes a bar's one strong note; as likely in the genre's pool as the genre has it, none
                // where it has none
                if (player == FigurePlayer.Bass && section.BassCycle.SequenceEqual(SectionGenerator.RootAndFifth) && meter.Groups is [var first, var second] && first == second)
                    options = [..Tilt.Of(AlternatingOnHalvesOdds, 1).Weigh(options, x => Of(player, x) is { Strong: true } ? 1 : 0)];
                var weighed = energy.Weigh(options, x => Of(player, x)?.EnergyLean ?? 0);
                var name = context.Pick(weighed);
                // the figure the editor sets the player in the section, every draw made all the same, where it fits the meter
                var given = song.SetsOf(variant).Figure(song.KeyOf(variant.Id), player);
                var set = given is { } option && (option == Own || Of(player, option) is { } figure && figure.Fits(meter)) ? option : null;
                if (given is not null)
                    setRules[(variant, player)] = (given, name, set is null ? StageRule.Fit : null, set is null ? "it does not fit the section's meter" : null);
                if (set is not null)
                    name = set;
                // under a solo the options leaning to it the likelier, a walk under the soloist, drawn apart where the pool
                // weighs one, every draw made all the same; shared, a breakdown's and a calm section's as the section's
                double SoloLean(string x) => Of(player, x)?.SoloLean ?? 0;
                var soloName = apart.Pick(Tilt.Of(SoloWalkOdds, 1).Weigh(weighed, SoloLean));
                // under a solo too, as the editor sets it
                soloName = set ?? soloName;
                figures[player] = Settled(player, name, figures);
                // a set the section settles otherwise, by the rule that does, which would settle what it drew so too
                if (set is not null && figures[player]?.Name != (set == Own ? null : set))
                    setRules[(variant, player)] = setRules[(variant, player)] with
                    {
                        Drawn = null,
                        Rule = section.Form.Kind == SectionFormKind.Calm ? StageRule.Calm : player == FigurePlayer.Ground && section.Breakdown ? StageRule.Breakdown : StageRule.Excludes,
                        Cause = section.Form.Kind == SectionFormKind.Calm ? "a calm section plays its parts' own rhythms"
                            : player == FigurePlayer.Ground && section.Breakdown ? "a breakdown's kick plays with its riff"
                            : $"it plays the {LabelOf(figures.First(x => x.Key != player && x.Value is not null && Of(player, x.Value.Name) is not null).Key).ToLowerInvariant()}, which it shares"
                    };
                if (weighed.Any(x => x.Weight > 0 && SoloLean(x.Value) != 0))
                    underSolo[player] = Settled(player, soloName, figures.Where(x => x.Key != player).ToDictionary(x => x.Key, x => underSolo.TryGetValue(x.Key, out var f) ? f : x.Value));
            }
            return figures;
        });
        // the claves keeping the song's clave, the first section's that plays one in a bar of the section's meter, as a
        // clave's direction runs through a song, a section in a meter no earlier clave fits keeping its own; and a figure
        // played over a clave, the cáscara, on the song's side of it, the claves' where they play one in the meter and the
        // first such figure's where they do not, every section drawn all the same
        var sides = new List<string>();
        foreach (var player in players.OrderBy(x => x != FigurePlayer.Claves))
            foreach (var (variant, figures) in drawn.Where(x => x.Value[player]?.Side is not null))
                if (sides.Select(side => OnSide(player, side)).FirstOrDefault(x => x is not null && x.Fits(song.SectionMeters[variant.Id])) is { } kept)
                {
                    figures[player] = kept;
                    if (setRules.TryGetValue((variant, player), out var rule) && rule.Rule is null && kept.Name != rule.Set)
                        setRules[(variant, player)] = rule with { Rule = StageRule.Held, Cause = "the song keeps its clave's side" };
                }
                else
                    sides.Add(figures[player]!.Side!);
        // and a loop's bass and riff the figures of the section whose lines it plays, the section itself as its state quotes it,
        // drawn all the same
        foreach (var (variant, source) in drawn.Keys.Select(x => (Variant: x, Source: song.SectionOf(x).LinesFrom)).Where(x => x.Source is not null).ToArray())
            foreach (var player in new[] { FigurePlayer.Bass, FigurePlayer.Riff })
            {
                var quoted = SectionVariant.Of(source!.Value);
                drawn[variant][player] = drawn[quoted][player];
                if (setRules.TryGetValue((variant, player), out var rule))
                    setRules[(variant, player)] = rule with { Drawn = null, Rule = StageRule.Loop, Cause = null };
                // its figure under a solo its source's too
                if (underSolos[quoted].TryGetValue(player, out var under))
                    underSolos[variant][player] = under;
                else
                    underSolos[variant].Remove(player);
            }
        // but a section running a figure across its bar lines, its cycle kept, as a mutating groove keeps it, its figures
        // drawn all the same: one of fixed onsets, as one that follows, the kick with the riff, follows it as the cycle runs it
        foreach (var variant in drawn.Keys.Where(draft.Polymeters.Contains))
            foreach (var player in players)
            {
                if (setRules.TryGetValue((variant, player), out var rule) && rule.Rule is null && drawn[variant][player] is { Follows: null })
                    setRules[(variant, player)] = rule with { Rule = StageRule.Excludes, Cause = "its parts play a cycle across the bar lines here" };
                drawn[variant][player] = drawn[variant][player] is { Follows: not null } follows ? follows : null;
                // and under a solo one that follows, or where its figure there cannot play, the section's it keeps
                if (underSolos[variant].TryGetValue(player, out var under) && under is not { Follows: not null })
                    underSolos[variant].Remove(player);
            }

        // the appearances played as a solo over the band, a drum solo's band resting or striking its hits, each playing its
        // section's figures under a solo but a soloist's, whose part solos
        bool Apart(Play play, FigurePlayer player) => song.Solos.TryGetValue(play.Index, out var solo) && !solo.IsDrumSolo && !solo.Soloists.Contains(RoleOf(player))
                                                     && underSolos[song.VariantAt(play.Index)].ContainsKey(player);
        // a player's figure in a stretch the song plays as a section, an intro's window and a hook intro as their sources
        Figure? FigureAt(Play play, FigurePlayer player) => Apart(play, player) ? underSolos[song.VariantAt(play.Index)][player] : drawn[song.VariantAt(play.Index)][player];

        // the figures laid, by their sections as their appearances play them and their players, and by the appearances playing
        // one apart under a solo, which the stages after read: one drawn and never played, its player resting or its time
        // halved, leaves the player its own rhythm
        var laid = new HashSet<(SectionVariant Section, FigurePlayer Player)>();
        var laidApart = new HashSet<(int Index, FigurePlayer Player)>();
        // and the appearances whose choice points alone let a strum be laid, a guitar's in a piano's section, which are theirs
        // and not their section's, whose other appearances play as they did
        var laidByPoint = new HashSet<(int Index, FigurePlayer Player)>();
        // and why a figure set was laid nowhere a section plays it: the first rule found that keeps it out of a whole stretch,
        // its part's instrument, its drums or its time, over the first that kept it out of a bar, its part resting there
        var missed = new Dictionary<(SectionVariant Section, FigurePlayer Player), (StageRule Rule, string Cause, bool Whole)>();
        var plays = song.Form.Map.Plays.Where(x => !x.IsEnding).ToArray();
        if (plays.All(play => players.All(x => FigureAt(play, x) is null)))
            return Laid(song, draft, drawn, laid, underSolos, laidApart, laidByPoint, setRules, missed);

        // a two-bar figure's side counted from the song's first bar, so that a clave runs on across the sections
        var barsBefore = new Dictionary<SectionSpan, int>();
        foreach (var span in song.Form.Map.Plays.Where(x => !x.IsEnding).Select(x => x.Span))
            barsBefore[span] = barsBefore.Count == 0 ? 0 : barsBefore.Last().Value + barsBefore.Last().Key.BarCount;

        int? TrackOf(TrackRole role) => song.Playing.Where(x => x.Value == role).Select(x => (int?)x.Key).FirstOrDefault(x => draft.Timeline.TrackTimelineMap.ContainsKey(x!.Value));
        var all = draft.Timeline.TrackTimelineMap;
        var tracks = new Dictionary<FigurePlayer, int[]>
        {
            [FigurePlayer.Ground] = [..DrumGroups.Kick.Tracks.Where(all.ContainsKey)],
            [FigurePlayer.Backbeat] = [..DrumGroups.Snare.Tracks.Where(all.ContainsKey)],
            [FigurePlayer.Comp] = [..DrumGroups.Snare.Tracks.Where(all.ContainsKey)],
            [FigurePlayer.Time] = [..TracksOf(FigurePlayer.Time).Union(All.Where(x => x.Player == FigurePlayer.Time && !x.Drums.IsDefault).SelectMany(x => x.Drums).Select(DrumGroups.GetTrackNumber)).Where(all.ContainsKey).Order()],
            [FigurePlayer.Riff] = TrackOf(TrackRole.Riff) is { } own ? [own] : [],
            [FigurePlayer.Claves] = [..new[] { DrumGroups.GetTrackNumber(DrumDefinitions.Claves) }.Where(all.ContainsKey)],
            [FigurePlayer.Chords] = TrackOf(TrackRole.Chords) is { } chords ? [chords] : [],
            [FigurePlayer.Bass] = TrackOf(TrackRole.Bass) is { } bass ? [bass] : []
        };
        // a figure set a player no track of the song plays, a drum the song's kit lacks or a part it brings in nowhere
        foreach (var ((variant, player), _) in setRules.Where(x => x.Value.Rule is null && tracks[x.Key.Player].Length == 0))
            missed[(variant, player)] = (StageRule.Absent, $"the song has no {(Drums.Contains(player) ? "drum" : SongDescriptions.PartName(RoleOf(player)))} to play it", true);

        // what a figure that follows a player strikes with in a section: its tracks, the riff's the bass's where the song has no
        // riff, the claves' the snare's where the claves play no figure there and the snare plays the bossa nova's clave
        int[] Followed(FigurePlayer player, Play play) => player switch
        {
            FigurePlayer.Riff when tracks[player].Length == 0 && TrackOf(TrackRole.Bass) is { } bass => [bass],
            FigurePlayer.Claves when (tracks[player].Length == 0 || FigureAt(play, player) is null) && FigureAt(play, FigurePlayer.Backbeat)?.Name == "bossaClave"
                => tracks[FigurePlayer.Backbeat],
            FigurePlayer.Claves when FigureAt(play, player) is null => [],
            _ => tracks[player]
        };

        // a figure that follows the riff where the bass stands in for it and plays a figure of its own there, not one around
        // the kick, which it then follows as that figure plays it, in the last turn
        bool AfterBass(Figure figure, Play play) => figure.Follows == FigurePlayer.Riff && tracks[FigurePlayer.Riff].Length == 0
                                                   && FigureAt(play, FigurePlayer.Bass) is { Follows: null, AnswersKick: false };

        // the parts the form stops, a stop ending's silence, which no figure strikes into
        var holds = draft.Holds(song);
        // the instruments as planned, which a strum is played on
        var planned = draft;
        // the bars, by their tracks, where a figure strikes the chords whole
        var whole = new List<(int Track, double Start, double End)>();
        // the players in turn by what they follow: the kick with the riff as its figure plays it, the bass around the kick
        // as its figure plays it
        foreach (var turn in Turns)
        {
            var late = turn == Turns[^1];
            var timelines = draft.Timeline.TrackTimelineMap;
            var edits = new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>>();
            foreach (var player in turn)
            foreach (var track in tracks[player])
                edits[track] = notes =>
                {
                    var played = notes.ToList();
                    // the sections as the song plays them, an intro's window and a hook intro as their sources
                    foreach (var play in plays)
                    {
                        var span = play.Span;
                        var section = song.SectionAt(play.Index);
                        if (FigureAt(play, player) is not { } figure || AfterBass(figure, play) != late)
                            continue;
                        // a figure kept out of a stretch, or of a bar, by the first rule that keeps it out, one of the whole stretch over a bar's
                        void Missed(StageRule rule, string cause, bool whole = true)
                        {
                            // none of a solo's that lays its figure apart, which is not the set's
                            if (Apart(play, player))
                                return;
                            if (!missed.TryGetValue((song.VariantAt(play.Index), player), out var first) || whole && !first.Whole)
                                missed[(song.VariantAt(play.Index), player)] = (rule, cause, whole);
                        }
                        // the snare comping only where it colours the groove, never where it leads the backbeat
                        if (player == FigurePlayer.Comp && section.DrumRoles.GetValueOrDefault(track) != DrumRole.Colour)
                        {
                            Missed(StageRule.Requires, "the snare comps only where it colours the groove");
                            continue;
                        }
                        // a drum's on the drums it is laid on there
                        if (Drums.Contains(player) && !LaysOn(figure, track, section))
                        {
                            Missed(StageRule.Requires, "no drum it is played on plays here");
                            continue;
                        }
                        // one that follows where the song plays what it follows, the riff's where it has a riff or a bass
                        if (figure.Follows is { } followed && Followed(followed, play).Length == 0)
                        {
                            Missed(StageRule.Absent, "what it follows does not play here");
                            continue;
                        }
                        // a strum only in the bars that start on an instrument of the part's that strums, its planned one or a choice
                        // point's, a piano or an organ keeping its own rhythm
                        bool Strums(int bar) => figure.Hand == 0 || InstrumentTraits.Has(planned.ProgramAt(track, play, span.Bar(bar).Start).Program, InstrumentTrait.Strums);
                        void Unstrummed(int bar, bool whole) =>
                            Missed(StageRule.Requires, $"{Article(GeneralMidi.Programs[planned.ProgramAt(track, play, span.Bar(bar).Start).Program].ToLowerInvariant())} strums no figure, keeping its own rhythm", whole);
                        if (!Enumerable.Range(0, span.BarCount).Any(Strums))
                        {
                            Unstrummed(0, true);
                            continue;
                        }
                        // every bar, a short last one's figure cut at the section's end
                        for (var index = 0; index < span.BarCount; index++)
                        {
                            if (!Strums(index))
                            {
                                Unstrummed(index, false);
                                continue;
                            }
                            var (bar, end) = span.Bar(index);
                            bool In(double position) => Span.Within(position, bar, end);
                            var own = played.Where(x => In(x.Position)).ToArray();
                            double[] onsets = figure.Follows is { } follows
                                ? [..Followed(follows, play).SelectMany(t => timelines[t].EventTimeline).Where(x => In(x.Position)).Select(x => x.Position).Distinct().Order()]
                                : figure.Step > 0
                                    ? [..figure.StepsIn(span.Meter).Select(x => bar + x)]
                                    : [..figure.Onsets.Select(x => x - (barsBefore[span] + index) % (figure.Sixteenths / span.Meter.Sixteenths) * span.Meter.Sixteenths)
                                        .Where(x => x >= 0 && x < span.Meter.Sixteenths).Select(x => bar + x * 0.25)];
                            onsets = [..onsets.Where(x => !holds.At(Hold.Cut, x, track))];
                            var held = Drums.Contains(player) && holds.Meets(KeepsOutOf, bar, end, track);
                            // in a bar both play, each struck as the player's own note at or before it was, at its own place's
                            // rank in its own rhythm (BeatAccent.RestrikeAt), which its accent is (BeatAccent.Of); one around the kick
                            // where the kick plays, the player's own rhythm where it rests; and no drum's of fixed onsets in half
                            // or double time, whose figure is the drum's own rhythm stretched or pressed, as the time feel
                            // stretches the drums alone, but one that follows, whose notes are as what it follows plays them
                            // there, a breakdown's kick on its chugs, and the kick's steady step, a double kick's 16ths or a
                            // blast's 8ths, no groove the time feel stretches, under the backbeat it halves or doubles
                            // and a drum's never over a drop's build roll, which the form wrote into the bar
                            (StageRule Rule, string Cause, bool Whole)? keptOut = own.Length == 0 ? (StageRule.Absent, $"the {SongDescriptions.PartName(RoleOf(player))} {(RoleOf(player) == TrackRole.Drum ? "play" : "plays")} no note here", false)
                                : onsets.Length == 0 ? figure.Follows is null ? (StageRule.Excludes, "the form stops it here", false) : (StageRule.Absent, "what it follows plays no note here", false)
                                : held ? (StageRule.Excludes, "a drop's build roll or a stop keeps it out", false)
                                : section.TimeFeel != 0 && figure.Follows is null && Drums.Contains(player) && !(player == FigurePlayer.Ground && figure.Step > 0)
                                    ? (StageRule.Excludes, $"the drums play in {(section.TimeFeel > 0 ? "half" : "double")} time here", true)
                                : figure.AnswersKick && !tracks[FigurePlayer.Ground].Any(t => timelines[t].EventTimeline.Any(x => In(x.Position)))
                                    ? (StageRule.Absent, "the kick it answers plays no note here", false)
                                : null;
                            if (keptOut is { } rule)
                            {
                                Missed(rule.Rule, rule.Cause, rule.Whole);
                                continue;
                            }
                            // an appearance's figure apart as the appearance lays it, a hook intro's playing it as its source
                            // does without telling of the source's own
                            if (!Apart(play, player))
                            {
                                if (figure.Hand > 0 && !InstrumentTraits.Has(planned.UnpointedAt(track, play.Index, bar).Program, InstrumentTrait.Strums))
                                    laidByPoint.Add((play.Index, player));
                                else
                                    laid.Add((song.VariantAt(play.Index), player));
                            }
                            else if (play.Span == play.Source)
                                laidApart.Add((play.Index, player));
                            played.RemoveAll(x => In(x.Position));
                            // a loose figure's onsets and the player's own notes each kept by a chance, from a sequence of the
                            // bar's, by its place in its section, and the track's own
                            double[] kept = figure.Loose
                                ? Loosen([..own.Select(x => x.Position)], [..onsets.Where(In)], Strictness.At(section.Facets[Facet.Feel]),
                                    song.PlaceStream(SongStream.LooseFigures, bar, track))
                                : [..onsets.Where(In)];
                            // on a drum that has the figure's own sounds, the section's of them in place of its strokes and its accents,
                            // the cáscara's shell or bell
                            var stroke = SoundOf(song, figure, track, song.VariantAt(play.Index));
                            // each ranked in its bar's own meter, a short last bar's (SongMap.PlaceOf)
                            played.AddRange(kept.Select(at => own.Where(x => x.Position <= at + 1e-9).DefaultIfEmpty(own[0]).Last() is var source
                                                              && song.Form.Map.PlaceOf(at) is var place && figure.Walks
                                    ? Walked(source, at, place).ToTimelineItem(at)
                                    : figure.Strong && onsets.Any(x => Math.Abs(x - at) < 1e-9) && place.Meter.Levels[1].Any(g => Math.Abs(g.Start / 4.0 - place.Beat) < 1e-9)
                                        ? BeatAccent.RestrikeStrongest(source.Value).ToTimelineItem(at)
                                    : Math.Abs(source.Position - at) < 1e-9 ? source
                                    : BeatAccent.RestrikeAt(source.Value, place.Meter, place.Beat).ToTimelineItem(at))
                                .Select(x => stroke is { } struck ? x.Value.Except([StateKinds.DrumStroke]).MergeWith(struck).ToTimelineItem(x.Position) : x)
                                // a scratch's dead strokes muted, its section's draw at the bar's places
                                .Select(x => !figure.Dead.IsDefaultOrEmpty && figure.Dead.Any(d => Math.Abs(bar + d * 0.25 - x.Position) < 1e-9)
                                    ? x.Value.With(CompositionStateKinds.PalmMute, 1).ToTimelineItem(x.Position) : x)
                                // a short figure's notes let go of its share of the way to their next
                                .Select(x => figure.Gate > 0 ? x.Value.With(CompositionStateKinds.GateLength, figure.Gate).ToTimelineItem(x.Position) : x));
                            // the chords struck whole in the bar, the section's broken chord too, but in a figure that breaks them
                            if (player == FigurePlayer.Chords && !figure.Broken)
                                whole.Add((track, bar, end));
                        }
                    }

                    return EventTimeline.Create(notes.Duration, played.OrderBy(x => x.Position));
                };
            draft = draft with { Timeline = draft.Timeline.MapTrackEvents(edits) };
        }

        return Laid(song, StruckWhole(draft, whole), drawn, laid, underSolos, laidApart, laidByPoint, setRules, missed);
    }

    /// <summary>
    ///     The draft with its chords struck whole in the bars given, as a comping figure strikes them (<see cref="Figure.Broken" />):
    ///     over the section's broken chord, a bar's choice over its section's, so that every note the part sounds there is
    ///     whole, one the realizer strikes again at a change among them.
    /// </summary>
    private static readonly LayerValue<int> Whole = new(StateDepths.BarPattern, (int)ArpeggioPattern.None);

    private static SongDraft StruckWhole(SongDraft draft, List<(int Track, double Start, double End)> bars)
    {
        if (bars.Count == 0)
            return draft;
        var duration = draft.Timeline.Duration;
        var timelines = draft.Timeline.TrackTimelineMap.ToBuilder();
        foreach (var track in bars.GroupBy(x => x.Track))
        {
            // each bar whole from its start, the section's own again from its end, a bar after it whole from there still
            var items = track.SelectMany(x => new[] { Whole.ToTimelineItem(x.Start), LayerValue<int>.Unset.ToTimelineItem(x.End) });
            timelines[track.Key] = timelines[track.Key].MergeStateTimelineMap(StateTimelineMap.Create(duration, [StateTimeline.Create(duration, CompositionStateKinds.Arpeggio, items)]));
        }

        return draft with { Timeline = TrackEventStateTimelineMap.Create(duration, timelines, draft.Timeline.CommonStateTimelineMap) };
    }

    /// <summary>How likely a strum strikes a stroke between its beats, by its section's feel facet, a louder section the likelier (<see cref="Strummed" />).</summary>
    public static ByConvention UpChance { get; } = new(0.7, 0.65, 0.6);

    /// <summary>How likely a scratch strikes a stroke between its beats open rather than dead, by its section's feel facet, a louder section the likelier (<see cref="Strummed" />).</summary>
    public static ByConvention OpenChance { get; } = new(0.25, 0.3, 0.35);

    /// <summary>How likely a strum leaves out a beat's down stroke after the stroke before it struck open, the stroke tied over, by its section's feel facet (<see cref="Strummed" />).</summary>
    public static ByConvention TieChance { get; } = new(0.4, 0.5, 0.6);

    /// <summary>
    ///     A strum's strokes in a bar of the meter, which the section plays in every bar: the hand on its step from the bar's
    ///     start, down on the even steps from each beat and up on the odd (<see cref="Articulations" />); every beat's down
    ///     stroke struck, but one after the stroke before it struck open, tied over by a chance, never the bar's first, and
    ///     every stroke between the beats by a chance, so that down, down-up, up-down-up is the up on 2-and tied over 3, and
    ///     a compound beat's down-up-down; a scratch's every step struck, those left
    ///     open dead, a beat tied over struck dead after the open stroke before it. A draw for every step all
    ///     the same.
    /// </summary>
    internal static Figure Strummed(Figure figure, Meter meter, double feel, Tilt energy, IGenerationContext context)
    {
        var (up, tie) = (energy.Chance((figure.Mutes ? OpenChance : UpChance).At(feel), 1), TieChance.At(feel));
        var beats = meter.Pulses.Select(x => (int)Math.Round(x * 4)).ToHashSet();
        var (open, dead) = (new List<int>(), new List<int>());
        for (var at = 0; at < meter.Sixteenths; at += figure.Hand)
        {
            var draw = context.GenerateDouble();
            var tied = open.Count > 0 && open[^1] == at - figure.Hand && draw < tie;
            if (beats.Contains(at) ? at == 0 || !tied : draw < up)
                open.Add(at);
            else if (figure.Mutes)
                dead.Add(at);
        }
        return figure with { Onsets = [..open.Concat(dead).Order()], Dead = [..dead], Sixteenths = meter.Sixteenths };
    }

    /// <summary>
    ///     A walking figure's note at an onset, from the player's own note at or before it, which goes on from the note before
    ///     by a step or a leap, staying only as the line repeats now and then (<see cref="LineProfile.RepeatChance" />): a note of its own where it moves on from it, keyed by its own note's key and how far it lies from it, so that its line places it afresh rather than
    ///     echoing its own note's pitch, and a section that comes back walks as it did; on its bar's backbeats, a short last bar's own, a weak beat's,
    ///     which the line passes on by its scale, and a strong beat's on the others, which takes the chord's notes
    ///     (<see cref="LineProfile.StrongestWeakRank" />).
    /// </summary>
    internal static StateMap Walked(TimelineItem<StateMap> source, double at, Place place)
    {
        var isBackbeat = place.Meter.Backbeats.Any(x => Math.Abs(x - place.Beat) < 1e-6);
        var weak = BassLeadingLayers.Line.StrongestWeakRank + 1;
        // never a pickup, whose note the line leaves out but where it leads into a change, though its own note was one
        var note = BeatAccent.Restrike(source.Value, isBackbeat ? weak : 0, weak)
            .With(CompositionStateKinds.LineStep, Math.Max(1, source.Value.GetStateValue(CompositionStateKinds.LineStep)))
            .With(CompositionStateKinds.LinePickup, 0);
        // how far it lies from its own note in the map's places a beat, as every place is keyed (SongMap.PlaceKey)
        var offset = (long)Math.Round((at - source.Position) * SongMap.PlacesPerBeat);
        return offset == 0 ? note : note.With(CompositionStateKinds.NoteKey, Seeds.Key(source.Value.GetStateValue(CompositionStateKinds.NoteKey), offset));
    }

    /// <summary>
    ///     A loose figure's onsets in a bar as the section plays them, by how strictly: a place both the figure and the
    ///     player's own rhythm strike always, one the figure's alone by the strictness, one the player's own alone by its
    ///     rest, so that at 1 the figure is played exactly. Each place kept is where it lies, the player's own note's where it
    ///     strikes, never rounded, so that a note kept at a tuplet's place is found again as itself.
    /// </summary>
    internal static double[] Loosen(double[] own, double[] onsets, double strict, IGenerationContext context)
    {
        // the places alike to a millionth of a beat one, its own note's position where the player strikes there
        var ownAt = own.GroupBy(x => Math.Round(x, 6)).ToDictionary(x => x.Key, x => x.First());
        var onAt = onsets.GroupBy(x => Math.Round(x, 6)).ToDictionary(x => x.Key, x => x.First());
        return [..ownAt.Keys.Union(onAt.Keys).Order()
            .Where(at => context.GenerateDouble() < (ownAt.ContainsKey(at) && onAt.ContainsKey(at) ? 1 : onAt.ContainsKey(at) ? strict : 1 - strict))
            .Select(at => ownAt.TryGetValue(at, out var position) ? position : onAt[at])];
    }

    /// <summary>
    ///     The stroke a figure of its own sounds (<see cref="Figure.Sounds" />) strikes a drum with in a section, those of
    ///     them the drum has drawn by the section's energy, a louder sound the likelier the louder the section, as the
    ///     cáscara moves from the timbale's shell to its bell, from a sequence of the section's and the track's; none on a
    ///     drum with none of them, which keeps its stroke.
    /// </summary>
    private static StateMap? SoundOf(SongDecisions song, Figure figure, int track, SectionVariant section)
    {
        if (figure.Sounds.IsDefaultOrEmpty)
            return null;
        var drum = DrumGroups.GetDrum(track);
        ImmutableArray<Weighted<int>> sounds = [..drum.Sounds.Select((x, i) => (Sound: x, Index: i)).Where(x => figure.Sounds.Contains(x.Sound.Code))
            .Select(x => new Weighted<int>(song.SectionOf(section).EnergyTilt.Weigh(1, x.Sound.Loudness), x.Index))];
        return sounds.Length == 0 ? null : DrumStrokes.At(StateDepths.Note, song.Stream(SongStream.FigureSounds, section, track).Pick(sounds));
    }

    /// <summary>A drum player's own drums' tracks, the kick's, the snares', the timekeepers' or the claves'.</summary>
    internal static ImmutableArray<int> TracksOf(FigurePlayer player) => player switch
    {
        FigurePlayer.Ground => DrumGroups.Kick.Tracks,
        FigurePlayer.Backbeat or FigurePlayer.Comp => DrumGroups.Snare.Tracks,
        FigurePlayer.Time => DrumGroups.Timekeepers.Tracks,
        FigurePlayer.Claves => [DrumGroups.GetTrackNumber(DrumDefinitions.Claves)],
        _ => throw new ArgumentOutOfRangeException(nameof(player), player, null)
    };

    /// <summary>The role in the groove a drum player's figure is played in, which a drum of another group is drawn into to play it.</summary>
    private static DrumRole RoleIn(FigurePlayer player) => player switch
    {
        FigurePlayer.Ground => DrumRole.Ground,
        FigurePlayer.Backbeat or FigurePlayer.Claves => DrumRole.Backbeat,
        FigurePlayer.Time => DrumRole.Time,
        FigurePlayer.Comp => DrumRole.Colour,
        _ => throw new ArgumentOutOfRangeException(nameof(player), player, null)
    };

    /// <summary>
    ///     Whether a drum's figure is laid on a drum in a section (<see cref="Figure.Drums" />): one of its player's own where
    ///     it names none, the time keeper's on the timekeepers; one it names where its player's, or where the section plays
    ///     it in the player's role, a timbale keeping time.
    /// </summary>
    internal static bool LaysOn(Figure figure, int track, GeneratedSection section) =>
        figure.Drums.IsDefault
            ? TracksOf(figure.Player).Contains(track)
            : figure.Drums.Any(x => DrumGroups.GetTrackNumber(x) == track)
              && (TracksOf(figure.Player).Contains(track) || section.DrumRoles.TryGetValue(track, out var role) && role == RoleIn(figure.Player));

    /// <summary>The drums' players, whose rhythm a half or double time stretches or presses.</summary>
    private static readonly ImmutableHashSet<FigurePlayer> Drums = [FigurePlayer.Ground, FigurePlayer.Backbeat, FigurePlayer.Time, FigurePlayer.Claves, FigurePlayer.Comp];

    /// <summary>
    ///     Whether a drum plays a figure of a drum player in a section, or a figure follows the player there, as the bass
    ///     with the kick: the drum the figure is laid on (<see cref="LaysOn" />), or one of the player's own where it plays
    ///     none but is followed.
    /// </summary>
    /// <param name="figures">The figures the section plays there, by their players (<see cref="SongDraft.FiguresAt" />).</param>
    internal static bool PlaysOn(IReadOnlyDictionary<FigurePlayer, string> figures, int track, GeneratedSection section) =>
        Drums.Any(player => figures.TryGetValue(player, out var name)
            ? LaysOn(Of(player, name)!, track, section)
            : figures.Any(x => Of(x.Key, x.Value)?.Follows == player) && TracksOf(player).Contains(track));

    /// <summary>
    ///     The song with the figures laid traced and handed on, a section's and, where an appearance under a solo plays one
    ///     apart or a choice point alone lets a strum be laid, the appearance's, its section's others with it, and a heavy
    ///     figure's backbeat under them.
    /// </summary>
    private static SongDraft Laid(SongDecisions song, SongDraft draft, Dictionary<SectionVariant, Dictionary<FigurePlayer, Figure?>> drawn, HashSet<(SectionVariant Section, FigurePlayer Player)> laid,
        Dictionary<SectionVariant, Dictionary<FigurePlayer, Figure?>> underSolos, HashSet<(int Index, FigurePlayer Player)> laidApart, HashSet<(int Index, FigurePlayer Player)> laidByPoint,
        Dictionary<(SectionVariant Section, FigurePlayer Player), (string Set, string? Drawn, StageRule? Rule, string? Cause)> setRules,
        Dictionary<(SectionVariant Section, FigurePlayer Player), (StageRule Rule, string Cause, bool Whole)> missed)
    {
        var figures = drawn.ToImmutableDictionary(x => x.Key, x => x.Value.Where(f => f.Value is not null && laid.Contains((x.Key, f.Key))).ToImmutableDictionary(f => f.Key, f => f.Value!.Name));
        // recorded as an appearance's own where it is its variant (StateTraceEntry.Appearance), the sections first by their ids
        foreach (var variant in drawn.Keys.OrderBy(x => x.Own is not null).ThenBy(x => x.Id))
            using (song.Recording(variant))
                StateTrace.RecordSection(TracePoints.Figures, SectionGenerator.SectionTrace, variant.Id, string.Join(", ", figures[variant].Select(x => $"{x.Key} {x.Value}")), figures[variant]);
        // each appearance under a solo whose player plays a figure apart, or its own rhythm apart, its section's others with it
        var apart = new Dictionary<int, ImmutableDictionary<FigurePlayer, string>>();
        foreach (var (index, solo) in song.Solos.Where(x => !x.Value.IsDrumSolo).OrderBy(x => x.Key))
        {
            var variant = song.VariantAt(index);
            var players = underSolos[variant].Keys.Where(x => !solo.Soloists.Contains(RoleOf(x))).ToArray();
            if (players.Length == 0)
                continue;
            var played = figures[variant].RemoveRange(players).AddRange(players.Where(x => laidApart.Contains((index, x))).Select(x => KeyValuePair.Create(x, underSolos[variant][x]!.Name)));
            apart[index] = played;
            using var recording = song.Recording(variant);
            StateTrace.RecordSection(TracePoints.FiguresUnderSolo, SectionGenerator.SectionTrace, variant.Id, $"{index}: {string.Join(", ", played.Select(x => $"{x.Key} {x.Value}"))}", (index, played));
        }

        foreach (var (index, player) in laidByPoint.Where(x => !laid.Contains((song.VariantAt(x.Index), x.Player))))
            apart[index] = apart.GetValueOrDefault(index, figures[song.VariantAt(index)]).SetItem(player, drawn[song.VariantAt(index)][player]!.Name);

        // each figure set that a section plays otherwise where it plays, laid as another or as none, and the rule that played
        // it so: the section's rule as it settled it, or the first that kept it out of its stretches; none where its
        // appearances under a solo lay it apart as set, or play their own apart alone, nor of a part the song leaves out, whose
        // set is not applied (SongSets.PartOfEntry). One no rule explains is recorded excluded all the same, and a test holds
        // that the corpus has none (PartValueTest)
        var values = ImmutableDictionary.CreateBuilder<(SectionVariant Variant, FigurePlayer Player), PartValue>();
        foreach (var ((variant, player), set) in setRules.OrderBy(x => x.Key.Section.Own is not null).ThenBy(x => x.Key.Section.Id).ThenBy(x => x.Key.Player))
        {
            int[] at = [..Enumerable.Range(0, song.Played.Count).Where(x => song.VariantAt(x) == variant)];
            var used = figures[variant].GetValueOrDefault(player) ?? Own;
            bool Apart(int index) => song.Solos.TryGetValue(index, out var solo) && !solo.IsDrumSolo && !solo.Soloists.Contains(RoleOf(player)) && underSolos[variant].ContainsKey(player);
            if (at.Length == 0 || song.Absent.Contains(RoleOf(player)) || used == set.Set || at.Any(x => laidByPoint.Contains((x, player))) || at.Any(x => laidApart.Contains((x, player)) && underSolos[variant][player]?.Name == set.Set)
                || set.Rule is null && !missed.ContainsKey((variant, player)) && at.All(Apart))
                continue;
            var (rule, cause) = set.Rule is { } settled ? (settled, set.Cause)
                : missed.TryGetValue((variant, player), out var kept) ? (kept.Rule, kept.Cause)
                : (StageRule.Excludes, UnexplainedCause);
            var value = values[(variant, player)] = new PartValue(new SectionValueTrace(SongSets.FigureOf(player).Name, null, new SetValue(set.Drawn ?? used, null), new SetValue(used, null), null)
                { Rule = rule }, cause);
            using (song.Recording(variant))
                SongSets.Record(variant.Id, value.Value);
        }

        return HeavyBackbeat(song, draft with { Figures = figures, AppearanceFigures = apart.ToImmutableDictionary(), FigureValues = values.ToImmutable() });
    }

    /// <summary>
    ///     A heavy figure's backbeat: the snare under it struck on its head, never its cross-stick, as a thrash or a
    ///     breakdown's drummer hits it; and from a section's second phrase on, a bar the snares would leave empty under it
    ///     given its backbeat on the snare's head, the meter's (2 and 4 in four), so that a double kick runs a phrase at most without one,
    ///     as a drummer brings the snare in, where the section's kit plays none too; only in a bar the other drums play,
    ///     never where the drums rest, as while a part opens the song alone or the drums come in late.
    /// </summary>
    private static SongDraft HeavyBackbeat(SongDecisions song, SongDraft draft)
    {
        var map = song.Form.Map;
        var spans = map.Plays.Where(x => !x.IsEnding).Where(x => draft.FiguresAt(song, x.Index).GetValueOrDefault(FigurePlayer.Ground) is { } ground && Of(FigurePlayer.Ground, ground)?.Heavy == true)
            .Select(x => (x.Span, Section: song.SectionAt(x.Index))).ToArray();
        var snares = DrumGroups.Snare.Tracks.Where(draft.Timeline.TrackTimelineMap.ContainsKey).ToArray();
        if (spans.Length == 0 || snares.Length == 0)
            return draft;
        // the other drums, which play where the drums do
        var others = draft.Timeline.TrackTimelineMap.Keys.Where(x => song.Tracks.Definitions[x].Role == TrackRole.Drum && !snares.Contains(x)).ToArray();
        bool DrumsPlay(double start, double end) => others.Any(t => draft.Timeline.TrackTimelineMap[t].EventTimeline.Any(x => x.IsWithin(start, end)));
        // the backbeat added on one snare's head, the first the song plays, where no drum of the snare's group strikes in the
        // bar, a clap's beside it neither doubling it nor taking one of its own
        bool SnaresPlay(double start, double end) => snares.Any(t => draft.Timeline.TrackTimelineMap[t].EventTimeline.Any(x => x.IsWithin(start, end)));
        var adding = DrumGroups.SnareHeads.FirstOrDefault(t => draft.Timeline.TrackTimelineMap.TryGetValue(t, out var head) && head.EventTimeline.Count > 0, -1);
        // and never in a part the form stops
        var holds = draft.Holds(song);

        return draft with
        {
            Timeline = draft.Timeline.MapTrackEvents(snares.ToDictionary(x => x, track => (Func<EventTimeline<StateMap>, EventTimeline<StateMap>>)(notes =>
            {
                var head = DrumStrokes.At(StateDepths.Note, 0);
                var played = notes.Select(x => spans.Any(s => x.IsWithin(s.Span.Start, s.Span.End)) ? x.Value.MergeWith(head).ToTimelineItem(x.Position) : x).ToList();
                // a snare the song never plays, which has no note to add, and the group's others, which add none
                if (played.Count == 0 || track != adding)
                    return EventTimeline.Create(notes.Duration, played);
                foreach (var (span, section) in spans)
                {
                    // the section's own snare note, its state, which a backbeat added plays, or the nearest the snare plays in the
                    // song where its kit there has none, struck at the rank its own rhythm gives the backbeat's place (BeatAccent.RestrikeAt)
                    var own = played.FirstOrDefault(x => x.IsWithin(span.Start, span.End)).Value ?? played.MinBy(x => Math.Abs(x.Position - span.Start)).Value;
                    for (var bar = span.Meter.PhraseBars; bar < span.BarCount; bar++)
                    {
                        var (start, end) = span.Bar(bar);
                        if (SnaresPlay(start, end) || !DrumsPlay(start, end))
                            continue;
                        played.AddRange(span.Meter.BackbeatsIn(section.TimeFeel).Select(x => start + x)
                            .Where(x => x < end - 1e-9 && !holds.At(Hold.Cut, x, track))
                            .Select(x => BeatAccent.RestrikeAt(own, map.PlaceOf(x).Meter, map.PlaceOf(x).Beat).MergeWith(head).ToTimelineItem(x)));
                    }
                }

                return EventTimeline.Create(notes.Duration, played.OrderBy(x => x.Position));
            })))
        };
    }
}

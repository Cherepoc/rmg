using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     The chord progression of a section: the root of every chord of its pattern, in scale steps from the
///     section's home. The first chord is the home chord, the last the cadence, which resolves to the first when the
///     pattern plays again, the one before it prepares the cadence, and the others move away; four chords, a chord a
///     bar, are home, away, preparation and cadence, two are home and cadence. Each chord's root is drawn by how
///     strongly the previous root leads to it, falling a fifth the most, and by how well it suits its place. Roots stay
///     within 3 steps of home, so the progression keeps to one register.
/// </summary>
internal static class Progressions
{
    /// <summary>
    ///     The chance a progression of four chords or more holds its home over its first two, a slower start, I for two bars
    ///     before the rest move: a plain song's way to start, every time at the plain end, now and then in the middle and
    ///     never at the wild end.
    /// </summary>
    public static ByConvention HeldHome { get; } = new(1, 0.15, 0);

    /// <summary>How much a root that does not suit its bar weighs against one that does.</summary>
    private const double OutOfRoleWeight = 0.05;

    /// <summary>
    ///     How strongly a root leads to the next, by how many steps up the scale the next is: falling a fifth (3 steps
    ///     up, the same as a fifth down) the most, then falling a third and moving a step, and the same root rarely.
    /// </summary>
    private static readonly ImmutableArray<double> MotionWeights =
    [
        0.1, // the same root
        0.5, // a step up
        0.35, // a third up
        1, // a fourth up, a fifth down
        0.3, // a fifth up, a fourth down
        0.6, // a third down
        0.4 // a step down
    ];

    /// <summary>
    ///     The motions as a genre names them (<see cref="GenreChoices.RootMotions" />), by how many steps up the scale the
    ///     next root is, as <see cref="MotionWeights" /> has them, and how a page shows them.
    /// </summary>
    public static ImmutableArray<(string Name, string Label)> Motions { get; } =
    [
        ("same", "The same root"),
        ("stepUp", "Up a step"),
        ("thirdUp", "Up a third"),
        ("fifthDown", "Down a fifth, as ii–V or V–I"),
        ("fourthDown", "Down a fourth, as IV–I or ♭VII–IV"),
        ("thirdDown", "Down a third"),
        ("stepDown", "Down a step")
    ];

    /// <summary>How far a genre's lean of a motion moves it, at its most or its least, as odds: four times as likely, or a quarter.</summary>
    public const double MotionOdds = 4;

    /// <summary>
    ///     The degrees a genre leans a root to (<see cref="GenreChoices.RootDegrees" />), by its steps above the section's
    ///     home, as its mode makes them, and how a page shows them: rock's ♭VII and ♭VI, which the motions alone reach by
    ///     chance. A degree leans as a motion does, by <see cref="MotionOdds" />.
    /// </summary>
    public static ImmutableArray<(string Name, string Label)> Degrees { get; } =
    [
        ("home", "Home, I or i"),
        ("second", "The second, ii, ii° or Phrygian's ♭II"),
        ("third", "The third, iii or ♭III"),
        ("fourth", "The fourth, IV or iv"),
        ("fifth", "The fifth, V or v"),
        ("sixth", "The sixth, vi or ♭VI"),
        ("seventh", "The seventh, vii° or ♭VII")
    ];

    /// <summary>
    ///     The progressions a genre names, which its sections play as named rather than drawn (<see cref="GenreChoices.Progression" />):
    ///     each its roots in steps from the section's home and the semitones each lies above it, which the section's scale must
    ///     make, so that rock's ♭VII is a ♭VII, played over Mixolydian's I, Dorian's and Aeolian's i, and never over a major
    ///     scale's vii°, and every chord of it major or minor, never diminished; the songs' own drawn (<see cref="Drawn" />).
    /// </summary>
    public static ImmutableArray<ProgressionTemplate> Templates { get; } =
    [
        new("rockLoop", "I–♭VII–IV–I, rock's loop", [0, 6, 3, 0], [0, 10, 5, 0], false, -1),
        new("axis", "I–V–vi–IV, pop's axis", [0, 4, 5, 3], [0, 7, 9, 5], false, -0.5),
        new("minorAxis", "i–♭VI–♭III–♭VII, the axis in minor", [0, 5, 2, 6], [0, 8, 3, 10], false, -0.5),
        new("andalusian", "i–♭VII–♭VI–V, the Andalusian cadence", [0, 6, 5, 4], [0, 10, 8, 7], true, -0.5),
        new("aeolianClimb", "i–♭VI–♭VII–i, the climb", [0, 5, 6, 0], [0, 8, 10, 0], false, 0),
        // a loop of two chords, a section's pattern playing it over and over: the minor's i–♭VI, Phrygian's i–♭II, the
        // fourth's, I–IV in major and i–iv in minor as the scale makes its third, and the modal shuttle a whole step down,
        // Mixolydian's I–♭VII, Dorian's and Aeolian's i–♭VII and Phrygian's i–♭vii, never a major scale's leading tone
        new("minorTwo", "i–♭VI, two chords", [0, 5], [0, 8], false, 0),
        new("phrygianTwo", "i–♭II, Phrygian's two chords", [0, 1], [0, 1], false, 0),
        new("plagalTwo", "I–IV or i–iv, two chords", [0, 3], [0, 5], false, 0),
        new("modalShuttle", "I–♭VII or i–♭VII, the modal shuttle", [0, 6], [0, 10], false, 0),
        // the circle round to the fifth, a standard's A and a doo-wop ballad's, and its sibling through IV, their V major
        new("circle", "I–vi–ii–V, the circle", [0, 5, 1, 4], [0, 9, 2, 7], true, 0),
        new("fifties", "I–vi–IV–V, the fifties' progression", [0, 5, 3, 4], [0, 9, 5, 7], true, -0.5)
    ];

    /// <summary>A progression drawn as the songs draw theirs, by its motions and its roots' places, a pool's name for none of the templates.</summary>
    public const string Drawn = "drawn";

    /// <summary>The progressions as a genre's pool names them: the songs' drawn, and the templates, a genre's alone.</summary>
    public static IEnumerable<(string Name, string Label, ByConvention Weight)> TemplateOptions =>
        [(Drawn, "Drawn by the motions", new ByConvention(1, 1, 1)), ..Templates.Select(x => (x.Name, x.Label, new ByConvention(0, 0, 0)))];

    /// <summary>
    ///     A section's chords as a template names them, every one of its roots in steps from home, the template played over
    ///     and over, where the section's scale makes its roots' intervals above home and its pattern has a whole number of
    ///     them; none for a progression drawn, or a template the section cannot play, which it draws.
    /// </summary>
    public static ImmutableArray<int>? Named(string name, Scale scale, int home, int count)
    {
        if (name == Drawn || MisfitOf(name, scale, home, count) is not null)
            return null;
        var template = Templates.Single(x => x.Name == name);
        return [..Enumerable.Range(0, count).Select(i => Normalize(template.Steps[i % template.Steps.Length]))];
    }

    /// <summary>
    ///     A template's chord on a root of it, a step above a section's home, as the section plays it where the template fits
    ///     (<see cref="MisfitOf" />): its root in semitones above the section's tonic, and its name's suffix, its triad's as the
    ///     scale makes it, a major fifth's major where the template names it so, as the cadence raises it.
    /// </summary>
    internal static (int Semitones, string Suffix) ChordOf(ProgressionTemplate template, Scale scale, int home, int step)
    {
        var degree = Mod(home + step);
        var quality = ChordNames.Of(ChordNames.Triad(degree, scale.Offsets));
        return (scale.Offsets[degree], template.MajorFifth && Mod(step) == 4 && !quality.Major ? "" : quality.Suffix);
    }

    /// <summary>
    ///     Why a template does not play over a section (<see cref="Named" />), as the facts of the section: its pattern's chords
    ///     no whole number of its roots, or the first of its roots the section's scale does not make above the section's home
    ///     as the template has it, its interval, its fifth major, or its chord major or minor; none where it plays, and for a
    ///     progression drawn.
    /// </summary>
    /// <param name="count">How many chords the section's pattern changes, the first four bars' of a longer phrase.</param>
    public static HarmonyMisfit? MisfitOf(string name, Scale scale, int home, int count)
    {
        if (name == Drawn)
            return null;
        var template = Templates.Single(x => x.Name == name);
        if (count % template.Steps.Length != 0)
            return new HarmonyMisfit(HarmonyMisfitKind.Count) { Template = template, Scale = scale, Home = home, Chords = count };
        // its fifth major where it names it so, as the scale makes it or raised as a cadence raises it, every chord else as
        // the scale makes it, never diminished
        foreach (var (step, semitones) in template.Steps.Zip(template.Semitones))
        {
            HarmonyMisfitKind? kind = GetInterval(scale.Offsets, home, home + step) != semitones ? HarmonyMisfitKind.Interval
                : template.MajorFifth && Mod(step) == 4 ? GetQuality(scale.Offsets, home + step) != TriadQuality.Major && GetCadenceRaisedStep(scale.Offsets, home, step) is null
                    ? HarmonyMisfitKind.MajorFifth
                    : null
                : GetQuality(scale.Offsets, home + step) == TriadQuality.Other ? HarmonyMisfitKind.Quality
                : null;
            if (kind is { } lacking)
                return new HarmonyMisfit(lacking) { Template = template, Scale = scale, Home = home, Chords = count, Step = step, Semitones = semitones };
        }
        return null;
    }

    /// <summary>
    ///     How a phrase of a longer progression starts and ends by its place, by the root's step above home, the others as
    ///     a root out of its place weighs (<see cref="OutOfPlaceWeight" />): a middle phrase from IV, now and then from home;
    ///     the last from V, now and then from IV, but the second of two from home (<see cref="AnswerStarts" />); and every
    ///     phrase but the last back home, the first of two on V now and then, a half close (<see cref="QuestionEnds" />), so
    ///     that three phrases make the blues' I / IV–I / V–IV–I (<see cref="TurnaroundSeconds" />) and two a song's 8-bar, a question and its answer.
    /// </summary>
    private static readonly ImmutableDictionary<int, double> MiddlePhraseStarts = ImmutableDictionary<int, double>.Empty.Add(3, 1).Add(0, 0.15);

    private static readonly ImmutableDictionary<int, double> LastPhraseStarts = ImmutableDictionary<int, double>.Empty.Add(4, 1).Add(3, 0.15);

    /// <summary>The second of two phrases from home, as a period's answer starts as its question did, now and then from IV.</summary>
    private static readonly ImmutableDictionary<int, double> AnswerStarts = ImmutableDictionary<int, double>.Empty.Add(0, 1).Add(3, 0.15);

    /// <summary>
    ///     How much a root out of its phrase's place weighs, by the progression's strictness: none at the plainest, which
    ///     keeps a longer pattern's phrases as they go, as much as a root out of its bar's role at a middling song's
    ///     strictness, and more the wilder, where the strictness then lets every root weigh alike.
    /// </summary>
    private static double OutOfPlaceWeight(double strictness) => OutOfRoleWeight * (1 - strictness) / (1 - Strictness.Tuned);

    private static readonly ImmutableDictionary<int, double> PhraseEnds = ImmutableDictionary<int, double>.Empty.Add(0, 1);

    /// <summary>A question's end, the first of two phrases: home, or V now and then, a half close.</summary>
    private static readonly ImmutableDictionary<int, double> QuestionEnds = PhraseEnds.Add(4, 0.25);

    /// <summary>The roots that prepare a cadence: ii and IV.</summary>
    private static readonly ImmutableHashSet<int> PreCadenceSteps = [1, 3];

    /// <summary>
    ///     The last of three phrases, the blues' turnaround, V–IV–I–V: its second chord down a step to IV, now and then
    ///     ii, and the cadence prepared from home rather than ii or IV.
    /// </summary>
    private static readonly ImmutableDictionary<int, double> TurnaroundSeconds = ImmutableDictionary<int, double>.Empty.Add(3, 1).Add(1, 0.15);

    private static readonly ImmutableHashSet<int> TurnaroundPreparations = [0];

    /// <summary>
    ///     The blues' first two phrases between their start and their end: each holding its start through its first half
    ///     and its end, home, through the rest, the 12 bars' I–I–I–I and IV–IV–I–I; the first phrase's second chord IV now
    ///     and then, the quick change.
    /// </summary>
    private static ImmutableDictionary<int, double> Held(int start, bool quickChange) =>
        quickChange ? ImmutableDictionary<int, double>.Empty.Add(start, 1).SetItem(3, QuickChange) : ImmutableDictionary<int, double>.Empty.Add(start, 1);

    /// <summary>How likely the quick change's IV is against the first phrase's held home, as a weight of it.</summary>
    private const double QuickChange = 0.25;

    /// <summary>
    ///     The homes a section may have, as a genre names them, and how likely each is: the tonic itself most often, the
    ///     relative key (the third degree of a minor scale, the sixth of a major one) sometimes, and IV or V now and then, the
    ///     wilder the likelier, the plainest songs' IV seldom and their V never; and the classical form's
    ///     contrast, a major key's fifth and a minor one's relative major, a genre's alone.
    /// </summary>
    public static ImmutableArray<(string Name, string Label, ByConvention Weight)> Homes { get; } =
    [
        ("tonic", "The tonic", new ByConvention(0.75, 0.6, 0.45)),
        ("relative", "The relative key, a minor scale's third, a major one's sixth", new ByConvention(0.2, 0.2, 0.2)),
        ("fourth", "The fourth", new ByConvention(0.05, 0.1, 0.17)),
        ("fifth", "The fifth", new ByConvention(0, 0.1, 0.17)),
        ("contrast", "The contrast, a major key's fifth, a minor one's relative major", new ByConvention(0, 0, 0))
    ];

    /// <summary>
    ///     The step of a section's home above the song's tonic, from -3 to 3, one of <see cref="Homes" />, as likely as the
    ///     genre weighs it where it names them, a black metal band's on its minor tonic and never its relative major; never
    ///     a step but the tonic whose triad in the section's scale is neither major nor minor, as harmonic minor's augmented
    ///     third or Lydian's diminished fourth, which no key is built on, the tonic where it leaves no other.
    /// </summary>
    /// <param name="role">What the section does in the song's form: a bridge leans away from the tonic, to another key.</param>
    /// <param name="progression">The section's progression facet, which the homes' weights are taken at.</param>
    public static int GenerateHome(IGenerationContext context, Scale scale, SectionRole role, Genre genre, double progression)
    {
        var relativeStep = GetQuality(scale.Offsets, 0) == TriadQuality.Minor ? 2 : 5;
        // the contrast by the key's third, a minor one's relative major, a diminished tonic's too, a major one's fifth
        var minorThird = scale.Offsets[2] - scale.Offsets[0] == 3;
        int[] steps = [0, Normalize(relativeStep), Normalize(3), Normalize(4), Normalize(minorThird ? 2 : 4)];
        var pool = genre.Pool<string>(GenreChoices.SectionHome, x => x);
        // the homes at the section's progression facet, a genre's as its pool keeps them, an end it leaves empty playing the nearer end's
        ImmutableArray<Weighted<int>> homes =
        [
            ..ByConvention.Weigh(Homes.Select((x, i) => (Option: i, x.Weight)), progression, pool is null ? null : i => pool(Homes[i].Name))
                .Select(x => new Weighted<int>(x.Weight, steps[x.Value])).Where(x => CanBeHome(scale, x.Value))
        ];
        if (!homes.Any(x => x.Weight > 0))
            homes = [new Weighted<int>(1, 0)];
        var away = Tilt.Of(BridgeAwayOdds, role == SectionRole.Bridge ? 1 : 0);
        return context.Pick(away.Weigh(homes, home => home == 0 ? 0 : 1));
    }

    /// <summary>
    ///     Whether a section's home may be a step of its scale above the tonic: the tonic, or a step whose triad in the scale is
    ///     major or minor, never harmonic minor's augmented third or Lydian's diminished fourth, which no key is built on.
    /// </summary>
    public static bool CanBeHome(Scale scale, int step) => Mod(step) == 0 || GetQuality(scale.Offsets, step) != TriadQuality.Other;

    /// <summary>How far a bridge leans its home away from the tonic, as the odds of any other home over the tonic.</summary>
    public const double BridgeAwayOdds = 4;

    /// <summary>
    ///     How closely a section's progression keeps to its rules by its progression facet: to all of them at the plain
    ///     end, to none at the wild, where every root is as likely, and at the middle as closely as a middling song did.
    /// </summary>
    public static ByConvention Strictness { get; } = new(1, 0.85, 0);

    /// <summary>
    ///     A section's strictness at its progression facet, leaned by a genre's shift of it, from -1 to 1
    ///     (<see cref="GenreChoices.Strictness" />): toward keeping every rule above 0, as a blues keeps its twelve bars, and
    ///     toward none below it; the songs' at 0.
    /// </summary>
    public static double StrictnessOf(double progression, double shift)
    {
        var songs = Strictness.At(progression);
        return shift >= 0 ? songs + shift * (1 - songs) : songs * (1 + shift);
    }

    /// <summary>
    ///     The roots of the chords, in steps above the section's home, from -3 to 3.
    /// </summary>
    /// <param name="count">How many chords the pattern has, at least two.</param>
    /// <param name="home">The step of the section's home above the song's tonic, which sets the chords around it.</param>
    /// <param name="strictness">
    ///     How closely the progression keeps to its rules, from 1, which follows them, to 0, which picks every root
    ///     as likely as any other.
    /// </param>
    /// <param name="phrases">
    ///     How many phrases the progression is, its chords shared among them alike: one, as a four-bar pattern is, its first
    ///     chord home and its last the cadence; more, each starting and ending by its place, as a longer pattern's are.
    /// </param>
    /// <param name="motionLean">
    ///     How a genre leans each motion, by its place in <see cref="Motions" />, from -1 to 1, 0 as the songs have it,
    ///     beyond the strictness, so that a genre's motions are heard in its wildest songs too.
    /// </param>
    /// <param name="degreeLean">
    ///     How a genre leans each root, by its steps above home, its place in <see cref="Degrees" />, as the motions are
    ///     leaned.
    /// </param>
    /// <param name="cadenceLean">
    ///     How a genre leans the chord that leads home, by its steps above home, its place in <see cref="Degrees" />: a black
    ///     metal band's ♭II or ♭VI rather than V, as the degrees are leaned.
    /// </param>
    /// <param name="mood">
    ///     The song's mood, which leans each root by its chord's quality in the scale (<see cref="Darkness" />): a dark song
    ///     the likelier to a minor or a diminished chord, a minor key's i, iv and v and a major key's vi, ii and iii, a bright
    ///     one to a major chord, a minor key's ♭III, ♭VI and ♭VII, never leaving the scale.
    /// </param>
    public static ImmutableArray<int> Generate(IGenerationContext context, Scale scale, int home, double strictness, int count, int phrases, Func<int, double> motionLean,
        Func<int, double> degreeLean, Func<int, double> cadenceLean, Mood mood)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(strictness);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(strictness, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 2);
        if (phrases < 1 || count % phrases != 0 || count / phrases < 2)
            throw new ArgumentOutOfRangeException(nameof(phrases), phrases, $"{count} chords do not share alike among {phrases} phrases of two or more.");
        var perPhrase = count / phrases;

        var cadenceWeights = GetCadenceWeights(scale, home);
        var tilt = Tilt.Of(MotionOdds, 1);
        var roots = new int[count];
        for (var chord = 1; chord < count; chord++)
        {
            var previous = roots[chord - 1];
            var isCadence = chord == count - 1;
            var isPreparation = chord == count - 2;
            var weights = new Weighted<int>[Scales.StepCount];
            for (var step = 0; step < Scales.StepCount; step++)
            {
                // a longer progression's phrases, past the first, start by their place, and all but the last end home; the
                // blues' first two hold their start, then home
                var phrase = chord / perPhrase;
                var turnaround = phrases == 3 && phrase == 2;
                // a chord a blues phrase holds, by its place alone, not by how the root would move
                var holds = phrases == 3 && !turnaround && chord % perPhrase != 0 && chord % perPhrase != perPhrase - 1;
                var placed = chord % perPhrase == 0 ? phrase == phrases - 1 ? phrases == 2 ? AnswerStarts : LastPhraseStarts : MiddlePhraseStarts
                    : chord % perPhrase == perPhrase - 1 && phrase < phrases - 1 ? phrases == 2 ? QuestionEnds : PhraseEnds
                    : turnaround && chord % perPhrase == 1 && !isPreparation && !isCadence ? TurnaroundSeconds
                    // the blues' first two phrases holding their start, then home
                    : holds ? chord % perPhrase < perPhrase / 2 ? Held(Mod(roots[phrase * perPhrase]), phrase == 0 && chord == 1) : PhraseEnds
                    : null;
                // a phrase's place before the cadence's preparation, which a phrase of two chords starts on: the blues' V at
                // bar 9 in chords of two bars
                var roleWeight = isCadence ? cadenceWeights[step] > 0 ? cadenceWeights[step] : OutOfRoleWeight
                    : placed is not null ? placed.GetValueOrDefault(step, OutOfPlaceWeight(strictness))
                    : isPreparation ? (turnaround ? TurnaroundPreparations : PreCadenceSteps).Contains(step) ? 1 : OutOfRoleWeight
                    : 1;
                var motion = Mod(step - previous);
                var weight = tilt.Weigh(tilt.Weigh(tilt.Weigh(Math.Pow((holds ? 1 : MotionWeights[motion]) * roleWeight, strictness), motionLean(motion)), degreeLean(step)),
                    isCadence ? cadenceLean(step) : 0);
                weights[step] = new Weighted<int>(mood.Tilt((Darkness(scale, home + step), 0)).Weigh(weight, 1), step);
            }

            // a root out of its phrase's place weighs nothing at the plainest
            roots[chord] = Normalize(context.Pick([..weights.Where(x => x.Weight > 0)]));
        }

        return [..roots];
    }

    /// <summary>How dark the chord on a step of the scale sounds, by its third: a major one's -1, a minor or a diminished one's 1.</summary>
    public static double Darkness(Scale scale, int step) => GetInterval(scale.Offsets, step, step + 2) == 4 ? -1 : 1;

    /// <summary>
    ///     How well each root, in steps above the home, ends a phrase that returns home. They follow from the chords
    ///     the scale builds around the home, so the cadence suits the mode: a major chord on the fifth (V), or a
    ///     minor one less; a major chord a whole step below home (♭VII, as in mixolydian or natural minor); a major
    ///     chord a half step above it (♭II, phrygian) or a whole step above it (II, lydian); the leading-tone chord a
    ///     half step below it a little; IV, more when it is major over a minor home (dorian); and VI now and then, which
    ///     does not resolve.
    /// </summary>
    public static ImmutableArray<double> GetCadenceWeights(Scale scale, int home)
    {
        var scaleOffsets = scale.Offsets;
        var weights = new double[Scales.StepCount];
        var homeQuality = GetQuality(scaleOffsets, home);
        for (var step = 1; step < Scales.StepCount; step++)
        {
            var quality = GetQuality(scaleOffsets, home + step);
            var interval = GetInterval(scaleOffsets, home, home + step);
            weights[step] = step switch
            {
                4 => quality switch { TriadQuality.Major => 1, TriadQuality.Minor => 0.5, _ => 0.2 },
                6 when interval == 10 => quality == TriadQuality.Major ? 1 : 0.3,
                6 when interval == 11 => 0.2,
                1 when quality == TriadQuality.Major => interval == 1 ? 1 : 0.7,
                3 => quality == TriadQuality.Major && homeQuality == TriadQuality.Minor ? 0.8 : 0.3,
                5 => 0.1,
                _ => 0
            };
        }

        return [..weights];
    }

    /// <summary>
    ///     The chance a cadence raises the seventh where the scale allows it, by the progression facet: every time at the
    ///     plain end and the middle, as a minor key leads home, and never at the wild end, whose chord on the fifth stays
    ///     modal; a genre's where it names it, a modal band's never (<see cref="GenreChoices.CadenceRaise" />).
    /// </summary>
    public static ByConvention CadenceRaise { get; } = new(1, 1, 0);

    /// <summary>
    ///     The chance a section's cadence deceives (<see cref="DeceptiveRun" />), by the progression facet: a genre's alone,
    ///     which the songs never play (<see cref="GenreChoices.DeceptiveCadence" />).
    /// </summary>
    public static ByConvention Deceptive { get; } = new(0, 0, 0);

    /// <summary>
    ///     The deceptive cadence: where a section's pattern cadences home, its last chord on the fifth and its first home,
    ///     a pass of it after the first starting on the sixth instead, vi in major, ♭VI in minor, the chord the section's scale
    ///     builds there, so that the V the pass before ended on moves to vi rather than I, and the pass then played again
    ///     from home to its cadence. How many of the pattern's first chords it moves, those on home before the first that
    ///     is not, a home held over two bars both; none where the pattern does not cadence home, its first chords are moved
    ///     by semitones or in a scale of their own, the chord after them is the sixth already, as the fifties' I–vi, or the
    ///     scale's chord on the sixth is neither major nor minor, Dorian's vi°.
    /// </summary>
    /// <param name="progression">The section's chords' roots, in steps above the home.</param>
    /// <param name="chordScales">Every chord's own scale.</param>
    /// <param name="shifts">Every chord's move by semitones.</param>
    public static int? DeceptiveRun(Scale scale, int home, ImmutableArray<int> progression, ImmutableArray<ChordScale> chordScales, ImmutableArray<int> shifts)
    {
        if (progression.Length < 2 || Mod(progression[0]) != 0 || Mod(progression[^1]) != 4 || GetQuality(scale.Offsets, home + DeceptiveStep) == TriadQuality.Other)
            return null;
        var run = Enumerable.Range(0, progression.Length).TakeWhile(i => Mod(progression[i]) == 0).Count();
        // and never into a sixth the pattern goes to next, the fifties' I–vi, which would only hold it
        return Mod(progression[run]) != Mod(DeceptiveStep) && Enumerable.Range(0, run).All(i => shifts[i] == 0 && chordScales[i].Steps == StepAlterations.None) ? run : null;
    }

    /// <summary>The deceptive cadence's root's move from home, a third down to the sixth, in scale steps.</summary>
    public const int DeceptiveStep = -2;

    /// <summary>
    ///     The chance a section's cadence opens on the cadential six-four (<see cref="SixFour" />), by the progression facet:
    ///     a genre's alone, which the songs never play (<see cref="GenreChoices.CadentialSixFour" />).
    /// </summary>
    public static ByConvention CadentialSixFour { get; } = new(0, 0, 0);

    /// <summary>
    ///     The cadential six-four: where a section's pattern ends on a major chord on the fifth, in its own chord scale, a
    ///     minor key's raised V, never a modal v or Phrygian's diminished chord, a bar long or longer, its first half the home
    ///     chord over the fifth's bass, its second the fifth, I⁶₄–V, the upper parts falling onto V's chord over the bass
    ///     it holds; where in the pattern the six-four starts and where the V it resolves to does, on the start of the group
    ///     nearest its middle, as a passing chord's (<see cref="PassingChords" />); none where the pattern ends elsewhere,
    ///     on a V shorter than a bar, which has no half to split, or on one moved by semitones.
    /// </summary>
    /// <param name="progression">The section's chords' roots, in steps above the home.</param>
    /// <param name="chordScales">Every chord's own scale.</param>
    /// <param name="shifts">Every chord's move by semitones.</param>
    public static CadentialSixFour? SixFour(Scale scale, int home, HarmonicRhythm rhythm, ImmutableArray<int> progression, ImmutableArray<ChordScale> chordScales, ImmutableArray<int> shifts)
    {
        var last = progression.Length - 1;
        var length = rhythm.LengthOf(last);
        if (progression.Length < 2 || Mod(progression[last]) != 4 || shifts[last] != 0 || length < rhythm.Meter.BarDuration - 1e-9
            || Realizer.TryAlterScaleSteps(scale.Offsets, chordScales[last].Steps) is not { } offsets || GetQuality(offsets, home + progression[last]) != TriadQuality.Major)
            return null;
        var start = rhythm.Changes[last];
        return new CadentialSixFour(start, rhythm.Meter.NearestGroupStart(start + length / 2));
    }

    /// <summary>
    ///     A section's harmony with its cadential six-four (<see cref="SixFour" />): its last chord's first half the home
    ///     chord, in the section's scale, and its second the fifth as it was.
    /// </summary>
    public static (HarmonicRhythm Rhythm, ImmutableArray<int> Progression, ImmutableArray<ChordScale> ChordScales, ImmutableArray<int> Shifts) WithSixFour(
        CadentialSixFour sixFour, HarmonicRhythm rhythm, ImmutableArray<int> progression, ImmutableArray<ChordScale> chordScales, ImmutableArray<int> shifts) =>
        (rhythm with { Resolution = sixFour.Resolution }, progression.Insert(progression.Length - 1, 0), chordScales.Insert(chordScales.Length - 1, ChordScale.Section),
            shifts.Insert(shifts.Length - 1, 0));

    /// <summary>
    ///     The chance a section turns its pattern around (<see cref="TurnAround" />), by the progression facet: never at the
    ///     plain end, which is never reharmonised, and as often at the wild end as in the middle.
    /// </summary>
    public static ByConvention Turnaround { get; } = new(0, 0.1, 0.1);

    /// <summary>
    ///     The progression with its pattern's last bar leading back to its start, the home: a fifth above it, V, and where the
    ///     bar has two chords or more, the one before a fifth above that, ii, as a ii–V does; the chords before kept.
    /// </summary>
    /// <param name="inLastBar">How many of its chords start in the pattern's last bar.</param>
    public static ImmutableArray<int> TurnAround(ImmutableArray<int> progression, int inLastBar)
    {
        var turned = progression.ToBuilder();
        turned[^1] = Normalize(4);
        // the first chord stays home
        if (inLastBar >= 2 && progression.Length > 2)
            turned[^2] = Normalize(1);
        return turned.ToImmutable();
    }

    /// <summary>
    ///     The step of the scale, above the song's tonic, to raise a semitone on the cadence bar so that a minor chord
    ///     on the fifth turns major and leads home as strongly as in harmonic minor; none when the cadence is another
    ///     chord, when the fifth's chord is major already, or when raising its third would not make it major, as in
    ///     phrygian. It is the step a whole step below the home, as in natural minor, dorian and mixolydian.
    /// </summary>
    /// <param name="cadenceRoot">The cadence bar's root, in steps above the home.</param>
    public static int? GetCadenceRaisedStep(ImmutableArray<int> scaleOffsets, int home, int cadenceRoot)
    {
        if (Mod(cadenceRoot) != 4 || GetQuality(scaleOffsets, home + 4) != TriadQuality.Minor)
            return null;

        var seventh = Mod(home + 6);
        if (GetInterval(scaleOffsets, seventh, home) != 2)
            return null;

        var raised = scaleOffsets.ToArray();
        raised[seventh]++;
        return GetQuality([..raised], home + 4) == TriadQuality.Major ? seventh : null;
    }

    private enum TriadQuality
    {
        Major,
        Minor,
        Other
    }

    /// <summary>The quality of the triad the scale builds on a step: its third and fifth above the root.</summary>
    private static TriadQuality GetQuality(ImmutableArray<int> scaleOffsets, int step)
    {
        var third = GetInterval(scaleOffsets, step, step + 2);
        var fifth = GetInterval(scaleOffsets, step, step + 4);
        return (third, fifth) switch
        {
            (4, 7) => TriadQuality.Major,
            (3, 7) => TriadQuality.Minor,
            _ => TriadQuality.Other
        };
    }

    /// <summary>The semitones from one step of the scale up to another, within an octave.</summary>
    private static int GetInterval(ImmutableArray<int> scaleOffsets, int from, int to)
    {
        return (scaleOffsets[Mod(to)] - scaleOffsets[Mod(from)]).Mod(12);
    }

    private static int Mod(int step)
    {
        return step.Mod(Scales.StepCount);
    }

    /// <summary>A section's chords' roots as degrees of its scale above its key's tonic, 1 to 7, its home and their steps above it.</summary>
    public static ImmutableArray<int> DegreesOf(int home, ImmutableArray<int> progression) => [..progression.Select(x => Mod(home + x) + 1)];

    /// <summary>The step, moved by octaves to within 3 steps of 0.</summary>
    internal static int Normalize(int step)
    {
        return Mod(step + 3) - 3;
    }
}

/// <summary>A progression a genre names (<see cref="Progressions.Templates" />).</summary>
/// <param name="Name">How a genre's pool names it.</param>
/// <param name="Label">How a page shows it.</param>
/// <param name="Steps">Its roots, in steps above the section's home, played over and over.</param>
/// <param name="Semitones">The semitones each root lies above the home, which the section's scale must make.</param>
/// <param name="MajorFifth">
///     Whether its chord on the fifth is major wherever it plays, as the scale makes it or raised as a cadence raises it,
///     as the Andalusian's V; it plays only where it is major.
/// </param>
/// <param name="Darkness">
///     How dark it sounds, its minor chords' share less its major chords', from -1, all major, to 1, all minor, as it is
///     named, which a song's mood leans it by (<see cref="Mood.Leans" />), as a drawn progression's roots are.
/// </param>
internal sealed record ProgressionTemplate(string Name, string Label, ImmutableArray<int> Steps, ImmutableArray<int> Semitones, bool MajorFifth, double Darkness);

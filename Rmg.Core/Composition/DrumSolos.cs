using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>What a drum solo's feet keep time with, where they keep it (<see cref="DrumSolos.Feet" />).</summary>
public enum SoloFeet
{
    /// <summary>The section's kick, as its groove played it.</summary>
    Groove,

    /// <summary>The hi-hat's pedal on 2 and 4, a jazz drummer's.</summary>
    HatFoot,

    /// <summary>A double kick in 16ths, a metal drummer's.</summary>
    DoubleKick,

    /// <summary>The bossa's kick, a dotted quarter and an 8th, twice a bar.</summary>
    Bossa
}

/// <summary>A sticking a drum solo's run or lick plays, its limbs in turn (<see cref="DrumSolos.Stickings" />).</summary>
public enum Sticking
{
    Singles,
    Doubles,
    Paradiddle,
    SixStroke,

    /// <summary>Two hands and the kick, a triplet round the kit.</summary>
    HandFoot,

    /// <summary>Both hands down the toms and the kick, a triplet from the highest tom, a metal drummer's cascade.</summary>
    Cascade
}

/// <summary>
///     A drum solo played as a pitched solo is (<see cref="SoloLines" />), gesture by gesture by the drummer's solo
///     vocabulary (<see cref="Soloist" />), the kit its scale: the section's snare, its toms from the highest to the
///     lowest, and its kick, in that order, so that a run's cells go round the kit as a pitched run's go up the scale, a
///     sequence a drum on at a time, an arpeggio skipping one, a turn between neighbours and a pedal on one drum between
///     the moving others, a gesture of the climax starting on a crash. In most solos the feet keep time, the section's
///     kick under the line, softer, and the kick is then none of the hands' drums. A held note is a roll swelling or
///     fading into the next gesture, and the release every phrase ends on a crash with the kick where it is loud, the floor
///     tom's with the kick where not; a pause is the hands silent; a quote is the section's own groove. It builds as a drummer does, its
///     loudness by the solo's arc, its cells' first strokes accents over taps near a ghost's, flammed now and then.
///     It leaves its last bar to the fill into the section after, so that the band comes back in on its landing. Every
///     percussion drum is a player of its own, its sounds its scale: as many soloists as the pitched solos have, drawn
///     among the kit's drummer and the players by the kit's share (<see cref="KitShare" />), trading by phrase or
///     together, and the others keep their groove under
///     them, softer, or rest, by the groove facet.
/// </summary>
internal static class DrumSolos
{
    /// <summary>
    ///     How loud a solo plays, as heard (<see cref="Rendering.Render.ToMidiVelocity" />): its base from its start's to its
    ///     climax's by the solo's arc at its place (<see cref="SoloLines.Arc" />), as a drummer builds a solo, moved by the
    ///     intensity there either way; a cell's first stroke the accent over it, its others the taps under it, near a ghost's.
    /// </summary>
    public const double StartLoudness = 0.5, ClimaxLoudness = 0.85, IntensityReach = 0.08, AccentGap = 0.12, TapDrop = 0.2;

    /// <summary>The softest and the loudest a solo's hit is, as heard.</summary>
    private const double Softest = 0.25, Loudest = 0.97;

    /// <summary>
    ///     The chance an accent on the snare or a tom of a run or a lick no faster than six a beat is a flam, its grace a
    ///     moment before it and softer, by the groove facet: never at the plain end; drawn for every gesture.
    /// </summary>
    public static ByConvention FlamChance { get; } = new(0, 0.3, 0.5);

    /// <summary>How long before its stroke a flam's grace falls, in beats, and how much softer than its tap it is, as heard.</summary>
    public const double FlamLead = 0.06, FlamSofter = 0.1;

    /// <summary>The fastest a run or a lick is played with flams, in strokes a beat.</summary>
    private const int FlamSpeed = 6;

    /// <summary>
    ///     A roll's rate, in strokes a beat, the fastest of these the drummer plays at the tempo: a held gesture rolled on the
    ///     snare or the floor tom, swelling towards a louder gesture after it and fading towards a quieter one, by this much
    ///     either side of its loudness, as heard.
    /// </summary>
    private static readonly int[] RollRates = [8, 6, 4];

    public const double RollSwell = 0.15;

    /// <summary>How far either side of a band's hit under a drum solo the hands leave it to the kick and the crash, in beats, a 16th.</summary>
    public const double HitClearance = 0.25;

    /// <summary>How intense a release is at least to ring a crash with the kick, a quieter one the floor tom's.</summary>
    public const double CrashRelease = 0.6;

    /// <summary>
    ///     The chance a phrase of a solo, but its first and its last, which play the section's groove, its theme, opens on
    ///     the groove varied, its strokes played round the kit, and the share of those on the triplets of the beat, by the
    ///     groove facet; drawn for every phrase.
    /// </summary>
    public static ByConvention ThemeVariationChance { get; } = new(0.3, 0.4, 0.5);

    public const double TripletVariation = 0.5;

    /// <summary>
    ///     A solo's build into the section after: its last bar, or its last two in a solo of eight bars or more, swelling from
    ///     its softest to its loudest, as heard, down the toms in 16ths, or a snare roll by this chance; drawn for every solo.
    /// </summary>
    public const double BuildFrom = 0.5, BuildTo = 0.95, BuildRollChance = 1 / 3.0;

    /// <summary>
    ///     The chance a loud accent of the kit's run or lick, as loud as heard as this at least, strikes a cymbal of colour
    ///     with it, by the groove facet: never at the plain end; and the cymbals, of those the song's kit has: the china, the
    ///     splash, the open hi-hat and the ride's bell.
    /// </summary>
    public static ByConvention StabChance { get; } = new(0, 0.2, 0.3);

    public const double StabLoudness = 0.7;

    private static readonly int[] Stabs = [DrumSounds.China, DrumSounds.Splash, DrumSounds.OpenHiHat, DrumSounds.RideBell];

    /// <summary>How quiet a snare's tap is, as heard, to be played on its rim, the cross-stick, where the snare has one.</summary>
    public const double CrossStickBelow = 0.4;

    /// <summary>How many bars a solo has at least to build at its end, and how many to build over two.</summary>
    private const int BuildingBars = 3, LongBuildBars = 8;

    /// <summary>How intense a run or a lick is before it starts on a crash, the solo's climax.</summary>
    public const double ClimaxIntensity = 0.8;

    /// <summary>The chance a drum solo stacks the kick under its runs' and licks' accents, as a drummer weighs a grouping.</summary>
    public const double KickUnderAccents = 0.5;

    /// <summary>
    ///     The chance the feet keep time under the kit's solo, the section's kick under the hands' line, which then leave
    ///     the kick out of their kit and stack none under their accents.
    /// </summary>
    public const double FeetKeepTime = 0.7;

    /// <summary>
    ///     The kit's drummer's share of a drum solo's turn to solo, against the hand-percussion players', who share the
    ///     rest, by the groove facet: the kit's alone at the plain end, as a band's drummer takes the solo, the players'
    ///     the likelier the wilder.
    /// </summary>
    public static ByConvention KitShare { get; } = new(1, 0.7, 0.3);

    /// <summary>
    ///     The chance a player that does not solo keeps its groove under the solo rather than resting, by the groove
    ///     facet: always at the plain end, never at the wild.
    /// </summary>
    public static ByConvention KeepTime { get; } = new(1, 0.6, 0);

    /// <summary>What the feet keep time with, and how likely: the groove's kick the songs', the others a genre's.</summary>
    public static ImmutableArray<(SoloFeet Feet, ByConvention Weight)> Feet { get; } =
    [
        (SoloFeet.Groove, new ByConvention(1, 1, 1)),
        (SoloFeet.HatFoot, new ByConvention(0, 0, 0)),
        (SoloFeet.DoubleKick, new ByConvention(0, 0, 0)),
        (SoloFeet.Bossa, new ByConvention(0, 0, 0))
    ];

    /// <summary>A feet's pattern, its 16ths in a bar of four beats; the groove's its own.</summary>
    private static int[] OnsetsOf(SoloFeet feet) => feet switch
    {
        SoloFeet.HatFoot => [4, 12],
        SoloFeet.DoubleKick => [..Enumerable.Range(0, 16)],
        SoloFeet.Bossa => [0, 6, 8, 14],
        _ => []
    };

    /// <summary>
    ///     The stickings the kit's runs and licks play, as hands play them rather than a scale: the right hand round the
    ///     toms, the left on the snare, the foot on the kick, each sticking's first stroke the accent; and how likely each
    ///     is, the plainest the singles and doubles, the wilder the six-stroke roll and the hands with the foot.
    /// </summary>
    public static ImmutableArray<(Sticking Sticking, ByConvention Weight)> Stickings { get; } =
    [
        (Sticking.Singles, new ByConvention(1, 1, 1)),
        (Sticking.Doubles, new ByConvention(0.4, 0.5, 0.6)),
        (Sticking.Paradiddle, new ByConvention(0.2, 0.4, 0.6)),
        (Sticking.SixStroke, new ByConvention(0, 0.2, 0.5)),
        (Sticking.HandFoot, new ByConvention(0, 0.3, 0.6)),
        (Sticking.Cascade, new ByConvention(0, 0.1, 0.3))
    ];

    /// <summary>A sticking's limbs, R and L the hands, R round the toms and L on the snare, T the left on the toms, K the foot.</summary>
    public static string LimbsOf(Sticking sticking) => sticking switch
    {
        Sticking.Cascade => "RTK",
        Sticking.Doubles => "RRLL",
        Sticking.Paradiddle => "RLRRLRLL",
        Sticking.SixStroke => "RLLRRL",
        Sticking.HandFoot => "RLK",
        _ => "RL"
    };

    /// <summary>
    ///     The chance a phrase's first run or lick of the kit's restates the phrase before's, its motif, the same sticking at
    ///     the same speed, moved a drum round the kit; and the chance it is displaced by a 16th besides.
    /// </summary>
    public const double MotifChance = SoloLines.MotifChance, DisplaceChance = 0.3;

    /// <summary>
    ///     How loud the drums keeping time under a solo strike their strongest beats, as heard, under its calmest accents
    ///     (its start's less its intensity's reach, with the accent's gap), their weaker beats under it by their own accents.
    /// </summary>
    public const double TimeLoudness = 0.42;

    /// <summary>A solo's loudness as heard, the velocity sum that renders it, kept within the softest and the loudest.</summary>
    private static double Heard(double share) => Rendering.Render.FromMidiVelocity(Math.Clamp(share, Softest, Loudest));

    /// <summary>
    ///     A drum solo's player: the kit's drummer, its hands' scale the kit's drums, or a percussion drum's player, its
    ///     scale the drum's sounds from the highest; the tracks it plays.
    /// </summary>
    private sealed class Player(RunSound[] scale, IReadOnlySet<int> tracks, bool isKit)
    {
        public RunSound[] Scale { get; } = scale;

        public IReadOnlySet<int> Tracks { get; } = tracks;

        public bool IsKit { get; } = isKit;

        // where its line is on its scale, and the cells it goes on with
        public int At { get; set; }

        public SoloLines.CellCursor? Cursor { get; set; }

        // its last phrase's first run or lick, its motif: the phrase, the gesture, the speed, the sticking and the drum it started on
        public (int Phrase, SoloGesture Gesture, int Speed, Sticking Sticking, int At)? Motif { get; set; }
    }

    /// <summary>The drum solos, the drummer's own, over the groove they quote, a stage of the song after it is put together (<see cref="SongStages" />).</summary>
    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var holds = draft.Holds(song);
        // where the drums solo, the turns they play, which the drum stages after keep out of
        var soloed = new List<(double From, double To)>();
        var timeline = Play(
                draft.Timeline,
                song.Tracks.SongDrums,
                song.Form.Map,
                song.Solos,
                song.Soloists.GetValueOrDefault(TrackRole.Drum),
                index => song.AppearanceStream(SongStream.DrumSolo, index),
                index => song.AppearanceStream(SongStream.DrumSoloStacks, index),
                index => song.AppearanceStream(SongStream.DrumSoloFeet, index),
                index => song.AppearanceStream(SongStream.DrumSoloPlayers, index),
                index => song.AppearanceStream(SongStream.DrumSoloOstinato, index),
                index => song.AppearanceStream(SongStream.DrumSoloStickings, index),
                index => song.AppearanceStream(SongStream.DrumSoloMotifs, index),
                index => song.AppearanceStream(SongStream.DrumSoloFlams, index),
                index => song.AppearanceStream(SongStream.DrumSoloThemes, index),
                index => song.AppearanceStream(SongStream.DrumSoloSounds, index),
                index => song.AppearanceStream(SongStream.DrumSoloPickups, index),
                index => song.SectionOf(song.Played[index]).Facets[Facet.Groove],
                // where the form next holds the drums, which a drum solo keeps out of as every drum stage does
                position => song.Tracks.Definitions.Where(x => x.Value is PercussionInstrumentTrack).Select(x => holds.NextAfter(Hold.Build | Hold.Cut, position, x.Key)).DefaultIfEmpty(double.PositiveInfinity).Min(),
                song.Genre,
                song.Meter,
                DrumSounds.OddsOf(song.Genre, GenreChoices.DrumSounds),
                soloed
            );
        return draft with { Timeline = timeline, Held = [..draft.Held, ..soloed.Select(x => new HeldSpan(Hold.DrumSolo, x.From, x.To, null))] };
    }

    /// <summary>
    ///     The song with every drum solo played, each from a sequence of its own by its appearance's place; the drums that
    ///     play in the section are its kit.
    /// </summary>
    /// <param name="drummer">The drummer's solo vocabulary; none where the song has no drum solo.</param>
    /// <param name="stacks">A solo's draw of whether it stacks the kick under its accents, by its appearance's place.</param>
    /// <param name="feet">A solo's draw of whether the feet keep time under it, by its appearance's place.</param>
    /// <param name="players">A solo's draw of its soloists among the players and of whether the others keep time, by its appearance's place.</param>
    /// <param name="ostinatos">A solo's draw of what its feet keep time with, by its appearance's place.</param>
    /// <param name="stickings">A solo's draws of its runs' and licks' stickings, by its appearance's place.</param>
    /// <param name="motifs">A solo's draws of which phrases restate the phrase before's motif, by its appearance's place.</param>
    /// <param name="flams">A solo's draws of which gestures flam their accents, by its appearance's place.</param>
    /// <param name="themes">A solo's draws of which phrases vary its groove and how it builds, by its appearance's place.</param>
    /// <param name="colours">A solo's draws of which accents strike a cymbal of colour, and which, by its appearance's place.</param>
    /// <param name="pickups">A solo's draws of which phrases come in on a pickup, by its appearance's place.</param>
    /// <param name="genre">The genre, whose pools of the feet's patterns, the stickings and the solos' count and share are the solo's where it names them.</param>
    /// <param name="groove">An appearance's groove facet, by its place, which leans how many solo and whether the others keep time.</param>
    /// <param name="stopsAfter">Where the form next holds the drums after a position, a drop's build and its silent bar, a stop ending's silence, which a solo keeps out of.</param>
    private static TrackEventStateTimelineMap<StateMap> Play(
        TrackEventStateTimelineMap<StateMap> song,
        IEnumerable<PercussionInstrumentDefinition> songDrums,
        SongMap map,
        IReadOnlyDictionary<int, SoloPlan> solos,
        Soloist? drummer,
        Func<int, IGenerationContext> streams,
        Func<int, IGenerationContext> stacks,
        Func<int, IGenerationContext> feet,
        Func<int, IGenerationContext> players,
        Func<int, IGenerationContext> ostinatos,
        Func<int, IGenerationContext> stickings,
        Func<int, IGenerationContext> motifs,
        Func<int, IGenerationContext> flams,
        Func<int, IGenerationContext> themes,
        Func<int, IGenerationContext> colours,
        Func<int, IGenerationContext> pickups,
        Func<int, double> groove,
        Func<double, double> stopsAfter,
        Genre genre,
        Meter meter,
        Func<int, double> odds,
        List<(double From, double To)> soloed
    )
    {
        if (drummer is null)
            return song;

        var sounds = new FillSounds(songDrums, odds).Sounds;
        foreach (var (index, solo) in solos.Where(x => x.Value.IsDrumSolo || x.Value.TradesWithDrums).OrderBy(x => x.Key))
        {
            var whole = map.Sections[index];
            // a solo traded with the drums their turns alone, the band laying out for them
            var drumsTurn = solo.Soloists.IndexOf(TrackRole.Drum);
            bool IsDrumsTurn(double position) => !solo.TradesWithDrums || solo.TurnAt(whole, position) == drumsTurn;
            // the band laid out in every turn of the drums', a turn they leave to their fill among them, as a drum break
            TrackEventStateTimelineMap<StateMap> LaidOut(TrackEventStateTimelineMap<StateMap> played, IGenerationContext context)
            {
                if (!solo.TradesWithDrums)
                    return played;
                var cleared = new TimelineEdits(context, meter, map);
                foreach (var (start, end) in SoloPlan.Turns(whole).Where(x => IsDrumsTurn(x.Start)))
                    foreach (var track in played.TrackTimelineMap.Keys.Where(x => x < DrumGroups.FirstTrackNumber))
                        cleared.Clear(track, start, end);
                return cleared.ApplyTo(played);
            }

            // all but its last bar, a short one's, the fill's into the section after, nor where the form holds the drums, a
            // drop's build and its silent bar, a stop ending's silence
            var stopsAt = stopsAfter(whole.Start);
            // but the solo's own build in its last bars where it plays to the section's end, in the drums' turn, a solo of a
            // few bars or more, the fill's landing after it on the next section's first beat
            var buildFrom = whole.End - (whole.BarCount >= LongBuildBars ? 2 : 1) * whole.Meter.BarDuration;
            var builds = stopsAt >= whole.End - 1e-9 && whole.Cut == 0 && whole.BarCount >= BuildingBars && IsDrumsTurn(buildFrom);
            var until = builds ? buildFrom : Math.Min(whole.LastBar, stopsAt);
            var span = whole with { Duration = Math.Max(whole.Meter.BarDuration, until - whole.Start), Cut = 0 };
            bool Plays(RunSound sound) => song.TrackTimelineMap.TryGetValue(sound.Track, out var track) &&
                                          track.EventTimeline.Any(x => x.IsWithin(span.Start, span.End));
            RunSound[] Of(FillDrumRole role) => sounds.TryGetValue(role, out var all) ? [..all.Where(Plays).DistinctBy(x => x.Track)] : [];
            // the song's toms where the section's kit plays, its snare or its kick, every one of them by its note, as the toms are
            // one drum of several sounds, whether the groove there struck them or not; none in a section of percussion alone
            // a clap, which a kit and percussion both play, not the kit's
            var kitPlays = Of(FillDrumRole.Snare).Concat(Of(FillDrumRole.Kick)).Any(x => !DrumGroups.GetDrum(x.Track).Family.HasFlag(DrumFamily.Percussion));
            RunSound[] kitToms = kitPlays && sounds.TryGetValue(FillDrumRole.Toms, out var tomSounds)
                ? [..tomSounds.Where(x => song.TrackTimelineMap.ContainsKey(x.Track)).DistinctBy(x => x.Code)]
                : [];
            // the hands' kit from its highest to its lowest: the snare, the toms by their notes, and the kick unless the
            // feet keep time on it
            RunSound[] hands = [..Of(FillDrumRole.Snare).Take(1), ..kitToms.OrderByDescending(x => x.Code)];
            var kicks = Of(FillDrumRole.Kick);
            var kick = kicks.FirstOrDefault();
            var feetKeepTime = feet(index).TestProbability(FeetKeepTime) && kick is not null && hands.Length > 0;
            // and what they keep it with, a genre's pattern in a bar of four, the hi-hat's pedal where the song has the hi-hat
            var hat = DrumGroups.GetTrackNumber(DrumDefinitions.HiHat);
            var feetPattern = ostinatos(index).Pick(ByConvention.Weigh(Feet, groove(index), genre.Pool<SoloFeet>(GenreChoices.DrumSoloFeet)));
            if (whole.Meter.Sixteenths != 16 || feetPattern == SoloFeet.HatFoot && !song.TrackTimelineMap.ContainsKey(hat))
                feetPattern = SoloFeet.Groove;
            var tracks = song.TrackTimelineMap.Keys.Where(x => x >= DrumGroups.FirstTrackNumber).ToArray();
            // every percussion drum a player of its own, its sounds from the highest, and the kit's drummer playing the rest
            var percussion = sounds.TryGetValue(FillDrumRole.Percussion, out var all) ? all.Where(Plays).GroupBy(x => x.Track)
                // a hand drum's sounds from its high tone to its low, which its number runs up, as a pair's high drum is the lower
                .Select(x => new Player([..x.DistinctBy(y => y.Articulation).OrderBy(y => y.Code)], new HashSet<int> { x.Key }, false)).ToArray() : [];
            var kit = new Player(feetKeepTime ? hands : [..hands, ..kicks.Take(1)], tracks.Except(percussion.SelectMany(x => x.Tracks)).ToHashSet(), true);
            Player[] band = [kit, ..percussion];

            // the soloists, as many as the pitched solos have by the groove facet and the genre's pools, among the players with a scale of two
            // sounds or more, or the kit's alone; the others keeping time or resting
            var draws = players(index);
            var facet = groove(index);
            var count = draws.Pick(ByConvention.Weigh(Solos.Counts, facet, genre.Pool<int>(GenreChoices.SoloCount, Solos.CountName)));
            var mode = draws.Pick(ByConvention.Weigh(Solos.Modes, facet, genre.Pool<SoloMode>(GenreChoices.SoloShare)));
            var candidates = band.Where(x => x.Scale.Length >= 2).ToList();
            if (candidates.Count == 0)
                candidates = kit.Scale.Length > 0 ? [kit] : [];
            // each drawn by its share: the kit's by the groove facet (KitShare), the players' the rest among them, the kit's
            // drummer the plainest solo's
            var soloists = new List<Player>();
            while (soloists.Count < count && candidates.Count > 0)
            {
                var others = candidates.Count(x => !x.IsKit);
                var kitShare = others == 0 ? 1 : candidates.Any(x => x.IsKit) ? KitShare.At(facet) : 0;
                var soloist = draws.Pick([..candidates.Select(x => new Weighted<Player>(x.IsKit ? kitShare : (1 - kitShare) / others, x)).Where(x => x.Weight > 0)]);
                soloists.Add(soloist);
                candidates.Remove(soloist);
            }

            var keepers = band.Except(soloists).Where(_ => draws.TestProbability(KeepTime.At(facet))).ToHashSet();
            if (soloists.Count == 0)
            {
                song = LaidOut(song, streams(index));
                continue;
            }

            // the song's crash, whether its groove there played it or not
            var crash = sounds.TryGetValue(FillDrumRole.Cymbal, out var cymbals) ? cymbals.FirstOrDefault() : null;
            var context = streams(index);
            var kitSolos = soloists.Contains(kit);
            var stacksKick = stacks(index).TestProbability(KickUnderAccents) && kick is not null && !feetKeepTime;
            // the feet keep time while the kit solos, its turns and the others'
            var feetTracks = !kitSolos || !feetKeepTime ? []
                : feetPattern == SoloFeet.HatFoot ? new HashSet<int> { hat }
                : kicks.Select(x => x.Track).ToHashSet();
            var sticks = stickings(index);
            var motifDraws = motifs(index);
            var flamDraws = flams(index);
            var answered = new List<int>();
            var playedStickings = new List<Sticking>();
            var stickingWeights = ByConvention.Weigh(Stickings, groove(index), genre.Pool<Sticking>(GenreChoices.Stickings));
            var common = song.CommonStateTimelineMap;
            var plan = SoloLines.Plan(
                context,
                pickups(index),
                span,
                drummer,
                // the groove is there to quote throughout
                (_, _) => 1,
                position => Meter.BeatsPerSecond(common.GetStateTimeline(StateKinds.Tempo).GetEffectiveValueAt(position)),
                solo.TradesWithDrums ? SoloPlan.TurnOf(whole) : span.Duration,
                whole
            );
            // its segments in the drums' turns, a segment across a turn's end cut there
            var played = solo.TradesWithDrums
                ? plan.SelectMany(x => SoloPlan.Turns(whole).Select(t => x with { Start = Math.Max(x.Start, t.Start), End = Math.Min(x.End, t.End) })
                        .Where(y => y.End > y.Start + 1e-9 && IsDrumsTurn(y.Start)))
                    .ToArray()
                : plan;
            // a trade whose drums' turns fall in the bar the fill plays alone leaves them none
            if (played.Length == 0)
            {
                song = LaidOut(song, context);
                continue;
            }

            // its theme, the section's groove: its first phrase and its last opening on it, the others now and then on it varied
            // round the kit, on the triplets or as it is; and its build after them, a segment of its own
            var themeDraws = themes(index);
            var phrases = played.Select(x => x.Phrase).Distinct().ToArray();
            // a phrase's turn among the drums' own, a trade's pitched turns' phrases not counted, the build's after the last,
            // which the soloists trading take in turn
            int Turn(int phrase) => Array.IndexOf(phrases, phrase) is var i and >= 0 ? i : phrases.Length;
            var varied = new Dictionary<double, bool>();
            foreach (var phrase in phrases)
            {
                var (varies, triplets) = (themeDraws.TestProbability(ThemeVariationChance.At(facet)), themeDraws.TestProbability(TripletVariation));
                var opening = Array.FindIndex(played, x => x.Phrase == phrase && x.Gesture != SoloGesture.Pause);
                if (opening < 0)
                    continue;
                var states = phrase == phrases[0] || phrase == phrases[^1];
                if (states || varies)
                    played[opening] = played[opening] with { Gesture = SoloGesture.Quote };
                if (!states && varies)
                    varied[Math.Round(played[opening].Start, 6)] = triplets;
            }

            var buildsWithRoll = themeDraws.TestProbability(BuildRollChance);
            // the kit's cymbals of colour, and its snare's rim, where the song's kit has them
            var colourDraws = colours(index);
            // never a drum the feet keep time on, nor the open hi-hat where they keep time at all, a foot opening it
            RunSound[] stabs = [..sounds.Values.SelectMany(x => x).Where(x => Stabs.Contains(x.Code) && song.TrackTimelineMap.ContainsKey(x.Track) && !feetTracks.Contains(x.Track)
                                                                              && !(x.Code == DrumSounds.OpenHiHat && feetTracks.Count > 0)).DistinctBy(x => x.Code)];
            var snareDrum = hands.Length > 0 ? DrumGroups.GetDrum(hands[0].Track) : null;
            RunSound? rim = snareDrum is not null && snareDrum.ArticulationCodes.Contains(DrumSounds.CrossStick)
                ? hands[0] with { Articulation = snareDrum.GetArticulationIndex(DrumSounds.CrossStick), Code = DrumSounds.CrossStick }
                : null;
            (double From, double To)? build = builds ? (buildFrom, whole.End) : null;
            soloed.AddRange(played.Select(x => (x.Start, x.End)));
            if (build is { } built)
                soloed.Add(built);
            StateTrace.RecordSection(TracePoints.DrumSolo, FillGenerator.DrumsTrace, whole.SectionId,
                $"{played.Length} segments, {soloists.Count} soloists {mode}{(feetTracks.Count > 0 ? ", the feet keeping time" : "")}",
                new DrumSolo(index, played, feetTracks.Count > 0, [..soloists.Select(x => Array.IndexOf(band, x))], mode, [..keepers.Select(x => Array.IndexOf(band, x))], [..band.Select(x => x.Tracks.Order().ToArray())], answered, build, playedStickings));
            if (feetTracks.Count > 0)
                StateTrace.RecordSection(TracePoints.DrumSoloFeet, FillGenerator.DrumsTrace, whole.SectionId, $"{feetPattern}", (index, feetPattern));

            song = LaidOut(song, context);
            var edits = new TimelineEdits(context, meter, map);

            // a stroke as loud as heard, over the loudness the song and the drum's track already give it there, which adds to it,
            // so that a section's own dynamics cut across neither the solo's arc nor its build
            double Under(int track, double at)
            {
                var under = song.CommonStateTimelineMap.GetEffectiveStateMapAt(at);
                if (song.TrackTimelineMap.TryGetValue(track, out var own))
                    under = under.MergeWith(own.StateTimelineMap.GetEffectiveStateMapAt(at));
                return under.GetStateValue(StateKinds.Velocity);
            }

            // how loud the solo plays at a place, as heard: its arc there, moved by the intensity of the gesture playing
            double HeardAt(double at, double level) =>
                StartLoudness + (ClimaxLoudness - StartLoudness) * (SoloLines.Arc((at - whole.Start) / whole.Duration) - SoloLines.ArcStart) / (1 - SoloLines.ArcStart)
                + IntensityReach * (2 * level - 1);

            void Strike(RunSound sound, double at, double share) =>
                edits.Hit(sound.Track, at, Heard(share) - Under(sound.Track, at), sound.Articulation, whole.SectionId, HitKind.DrumSolo);

            // its gestures, and its build after them, played as one of them
            SoloLines.Segment[] playing = build is var (from, to) ? [..played, new SoloLines.Segment(from, to, 1, SoloGesture.Run, drummer.Speeds[0], SoloShape.Scale, [drummer.CellSizes[0]], false, phrases[^1] + 1, false)] : played;
            for (var k = 0; k < playing.Length; k++)
            {
                var (start, end, level, gesture, speed, shape, sizes, goesOn, phrase, isRelease) = playing[k];
                // whether its accents flam, drawn for every gesture
                var flamsHere = flamDraws.TestProbability(FlamChance.At(facet));
                // the groove quoted as it plays, but where it is varied, and anything else in place of it
                var isBuild = build is not null && k == playing.Length - 1;
                // where it is quoted as it plays, the soloists' own drums playing the groove there as they did, the others as
                // in any gesture
                var quoted = gesture == SoloGesture.Quote && !varied.ContainsKey(Math.Round(start, 6))
                    ? (mode == SoloMode.Trading ? [soloists[Turn(phrase) % soloists.Count]] : soloists).SelectMany(x => x.Tracks).ToHashSet()
                    : [];
                bool IsIn(TimelineItem<StateMap> note) => note.IsWithin(start, end);
                // every drum cleared but the feet's where they replay the groove's kick, and a quoting soloist's
                foreach (var track in tracks.Where(x => (!feetTracks.Contains(x) || feetPattern != SoloFeet.Groove) && !quoted.Contains(x)))
                    edits.Clear(track, start, end);
                // the feet and the players keeping time, softer, as heard as the solo is, their accents kept under it as the
                // section's dynamics scale them, the strongest at the time's loudness, the feet by their pattern where it is
                // not the groove's
                foreach (var track in (feetPattern == SoloFeet.Groove ? feetTracks : []).Concat(keepers.SelectMany(x => x.Tracks)))
                foreach (var note in song.TrackTimelineMap[track].EventTimeline.Where(IsIn))
                    edits.Replay(track, note, note.Value.GetStateValue(StateKinds.Velocity) - BeatAccent.StrongestOf(note.Value) + Heard(TimeLoudness) - Under(track, note.Position));
                if (feetPattern != SoloFeet.Groove && feetTracks.Count > 0)
                {
                    var (footTrack, footSound) = feetPattern == SoloFeet.HatFoot
                        ? (hat, DrumDefinitions.HiHat.GetArticulationIndex(DrumSounds.PedalHiHat))
                        : (kick!.Track, kick.Articulation);
                    if (!quoted.Contains(footTrack))
                        foreach (var bar in whole.Bars.Where(x => x.End > start + 1e-9 && x.Start < end - 1e-9))
                        foreach (var onset in OnsetsOf(feetPattern).Select(x => bar.Start + x * 0.25).Where(x => Span.Within(x, start, end)))
                            edits.Hit(footTrack, onset, Heard(TimeLoudness) - Under(footTrack, onset), footSound, whole.SectionId, HitKind.DrumSolo);
                }

                if (quoted.Count > 0)
                    continue;

                // how loud it plays, as heard, its accents over it and its taps under it
                var heard = HeardAt(start, level);
                var (accented, tapped) = (heard + AccentGap, heard - TapDrop);
                // the soloists in turn by phrase, or together
                foreach (var player in mode == SoloMode.Trading ? [soloists[Turn(phrase) % soloists.Count]] : soloists)
                {
                    var scale = player.Scale;
                    // the player's drums from the highest to the lowest the hands play, a kit's toms, or a player's sounds
                    RunSound[] down = player.IsKit ? [..scale.Skip(1).Where(x => kick is null || x.Track != kick.Track)] : scale;
                    // a roll's rate, the fastest the drummer plays at the tempo there
                    int RollRate()
                    {
                        var beatsASecond = Meter.BeatsPerSecond(song.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo).GetEffectiveValueAt(start));
                        return RollRates.FirstOrDefault(x => x * beatsASecond <= drummer.MaxNotesASecond + 1e-9, RollRates[^1]);
                    }
                    // the gesture's strokes at a rate, evenly from its start, each with how far through them it is
                    (double Position, double Share)[] Strokes(int rate)
                    {
                        var count = (int)Math.Round((end - start) * rate);
                        return [..Enumerable.Range(0, count).Select(i => (start + i / (double)rate, count == 1 ? 1.0 : i / (double)(count - 1)))];
                    }
                    if (isBuild)
                    {
                        // a build: a roll on the snare, or 16ths down the drums, swelling from the softest to the loudest
                        var rolls = buildsWithRoll || down.Length == 0;
                        var strokes = Strokes(rolls ? RollRate() : 4);
                        for (var i = 0; i < strokes.Length; i++)
                        {
                            var drum = rolls ? scale[0] : down[Math.Min(down.Length - 1, i * down.Length / strokes.Length)];
                            Strike(drum, strokes[i].Position, BuildFrom + (BuildTo - BuildFrom) * strokes[i].Share);
                        }

                        continue;
                    }

                    if (gesture == SoloGesture.Quote)
                    {
                        // the groove varied: its strokes there on the player's own drums, as the groove quoted unchanged plays
                        // them, round the player's drums, its snare's on the snare, its kick's on the lowest, the others' on the
                        // drums in turn from the highest, on the triplets now and then, the loud among them accents, one at a
                        // place; the feet's left to the feet
                        var triplets = varied[Math.Round(start, 6)];
                        // a stroke on the triplet of its beat, its beats counted from its bar's start, as a bar of 7/8 starts on a half beat
                        double Triplet(double position)
                        {
                            var bar = whole.BarAt(position).Start;
                            var beat = bar + Math.Floor(position - bar + 1e-9);
                            return beat + Math.Round((position - beat) * 3) / 3;
                        }
                        var snares = Of(FillDrumRole.Snare).Select(x => x.Track).ToHashSet();
                        var strokes = song.TrackTimelineMap.Where(x => player.Tracks.Contains(x.Key) && !feetTracks.Contains(x.Key))
                            .SelectMany(x => x.Value.EventTimeline.Where(n => n.IsWithin(start, end))
                                .Select(n => (Track: x.Key, Position: triplets ? Triplet(n.Position) : n.Position,
                                    Velocity: BeatAccent.VelocityOf(n.Value))))
                            .Where(x => x.Position < end - 1e-9)
                            .GroupBy(x => Math.Round(x.Position, 6)).Select(x => x.OrderBy(y => snares.Contains(y.Track) ? 0 : kick is not null && y.Track == kick.Track ? 1 : 2).First())
                            .OrderBy(x => x.Position).ToArray();
                        var loud = strokes.Select(x => x.Velocity).Order().ElementAtOrDefault(strokes.Length / 2);
                        var next = 0;
                        foreach (var (track, position, velocity) in strokes)
                        {
                            var drum = !player.IsKit || down.Length == 0 ? scale[next++ % scale.Length]
                                : snares.Contains(track) ? scale[0]
                                : kick is not null && track == kick.Track ? down[^1]
                                : down[next++ % down.Length];
                            Strike(drum, position, velocity >= loud ? accented : tapped);
                        }

                        continue;
                    }

                    switch (gesture)
                    {
                        case SoloGesture.Held when player.IsKit && !isRelease:
                        {
                            // a roll, on the snare or, low on the kit, the floor tom, at the fastest rate the drummer plays there,
                            // swelling into a louder gesture after it and fading into a quieter one
                            var drum = down.Length > 0 && player.At >= down.Length / 2 ? down[^1] : scale[0];
                            var swells = k + 1 < playing.Length && playing[k + 1].Intensity >= level;
                            foreach (var (position, share) in Strokes(RollRate()))
                                Strike(drum, position, heard + RollSwell * (swells ? 2 * share - 1 : 1 - 2 * share));

                            break;
                        }
                        case SoloGesture.Held:
                        {
                            // a release, a loud one a crash with the kick, a quieter one the floor tom's with the kick; a player's its lowest sound
                            var rings = player.IsKit && crash is not null && level >= CrashRelease;
                            if (rings)
                                Strike(crash!, start, accented);
                            var low = !player.IsKit ? scale[^1] : rings ? kick ?? scale[^1] : down.LastOrDefault() ?? scale[^1];
                            Strike(low, start, accented);
                            if (player.IsKit && !rings && kick is not null && low.Track != kick.Track)
                                Strike(kick, start, accented);
                            break;
                        }
                        case SoloGesture.Run or SoloGesture.Lick when player.IsKit:
                        {
                            // a sticking, the right hand round the toms, the left on the snare, the foot on the kick, but where the
                            // feet keep time on it; a section without a kick plays the foot's strokes as rests
                            var kickFree = kick is null || !feetTracks.Contains(kick.Track);
                            // the hands' own where the feet keep time and a genre's pool names those with the foot alone
                            ImmutableArray<Weighted<Sticking>> handsOnly = [..stickingWeights.Where(x => !LimbsOf(x.Value).Contains('K'))];
                            var sticking = sticks.Pick(kickFree ? stickingWeights : handsOnly.IsEmpty ? [new Weighted<Sticking>(1, Sticking.Singles)] : handsOnly);
                            var snare = scale[0];
                            var at = Math.Clamp(player.At, 0, Math.Max(0, down.Length - 1));
                            var (rhythm, speedOf) = (gesture, speed);
                            var displaced = false;
                            // a phrase's first restating the phrase before's motif now and then, a drum round the kit, displaced
                            // by a 16th now and then, its draws made whatever it plays
                            if (player.Motif?.Phrase != phrase)
                            {
                                var (answers, displaces) = (motifDraws.TestProbability(MotifChance), motifDraws.TestProbability(DisplaceChance));
                                if (answers && player.Motif is { } motif && (!LimbsOf(motif.Sticking).Contains('K') || kickFree))
                                {
                                    (rhythm, speedOf, sticking, displaced) = (motif.Gesture, motif.Speed, motif.Sticking, displaces);
                                    at = down.Length > 0 ? (motif.At + 1) % down.Length : 0;
                                    answered.Add(phrase);
                                }

                                player.Motif = (phrase, rhythm, speedOf, sticking, at);
                            }

                            playedStickings.Add(sticking);
                            // a cascade from the highest tom down
                            if (sticking == Sticking.Cascade)
                                at = 0;

                            var limbs = LimbsOf(sticking);
                            var positions = SoloLines.Positions(start, end, rhythm, speedOf).Select(x => x + (displaced ? 0.25 : 0)).Where(x => x < end - 1e-9).ToArray();
                            // a run walks the toms to their other end, a lick rocks between two of them, inward from the lowest,
                            // as the gesture played has it, a motif's restated
                            var step = at < down.Length / 2 ? 1 : -1;
                            var rock = at == down.Length - 1 ? -1 : 1;
                            var rights = 0;
                            for (var i = 0; i < positions.Length; i++)
                            {
                                var limb = limbs[i % limbs.Length];
                                RunSound sound;
                                if (limb == 'K' && kick is null)
                                    continue;
                                if (limb == 'K')
                                    sound = kick!;
                                else if (limb is 'R' or 'T' && down.Length > 0)
                                {
                                    sound = down[rhythm == SoloGesture.Lick ? Math.Clamp(at + rock * (rights % 2), 0, down.Length - 1) : at];
                                    if (rhythm == SoloGesture.Run)
                                    {
                                        if (at + step < 0 || at + step >= down.Length)
                                            step = -step;
                                        at = Math.Clamp(at + step, 0, down.Length - 1);
                                    }

                                    rights++;
                                }
                                else
                                    sound = snare;
                                var accent = i % limbs.Length == 0;
                                // a quiet tap on the snare played on its rim
                                Strike(!accent && sound == snare && rim is not null && tapped < CrossStickBelow ? rim : sound, positions[i], accent ? accented : tapped);
                                // a loud accent striking a cymbal of colour with it now and then, but where the climax's crash does
                                if (accent && accented >= StabLoudness && stabs.Length > 0 && !(i == 0 && level >= ClimaxIntensity) && colourDraws.TestProbability(StabChance.At(facet)))
                                    Strike(stabs[colourDraws.GenerateInt(0, stabs.Length)], positions[i], accented);
                                // an accent on a drum the hands play flammed, at a pace that leaves room for its grace, the grace within
                                // the gesture, never in a pause before it
                                if (accent && flamsHere && speedOf <= FlamSpeed && limb != 'K' && positions[i] - FlamLead >= start - 1e-9)
                                    Strike(sound, positions[i] - FlamLead, heard - TapDrop - FlamSofter);
                                // a climax's gesture starting on a crash
                                if (i == 0 && level >= ClimaxIntensity && crash is not null)
                                    Strike(crash, positions[i], accented);
                                // and the kick under an accent, but where the accent is the kick's own
                                if (stacksKick && accent && sound.Track != kick!.Track)
                                    Strike(kick, positions[i], accented);
                            }

                            player.At = at;
                            break;
                        }
                        case SoloGesture.Run:
                        case SoloGesture.Lick:
                        {
                            // round the scale to its other end
                            player.Cursor = goesOn && player.Cursor is not null ? player.Cursor : new SoloLines.CellCursor(player.At);
                            var heading = player.At < scale.Length / 2 ? scale.Length - 1 : 0;
                            var positions = SoloLines.Positions(start, end, gesture, speed);
                            var (hits, accents, _) = SoloLines.Cells([..Enumerable.Range(0, scale.Length)], player.Cursor, heading, positions.Length, SoloFigure.Of(shape), sizes, gesture == SoloGesture.Run, false, null, int.MaxValue);
                            for (var i = 0; i < hits.Length; i++)
                                Strike(scale[hits[i]], positions[i], accents[i] ? accented : tapped);
                            if (hits.Length > 0)
                                player.At = hits[^1];
                            break;
                        }
                    }
                }
            }

            // the band's hits under a kit's solo caught with them, as a drummer catches each with the kick and a crash and
            // solos between: the hands' strokes on the kit within a 16th of a hit given up, the percussion players' left as
            // they play, and the hit struck as loud as the solo's accent there, up to its build, which rolls over them; the
            // kick, which strikes the hit too, keeping its strokes, as a fill's double kick runs into it
            if (solo.HitEvery > 0 && kitSolos)
                foreach (var at in solo.Hits(whole).Where(x => x < span.End - 1e-9))
                {
                    var level = playing.FirstOrDefault(x => Span.Within(at, x.Start, x.End))?.Intensity ?? 0;
                    foreach (var track in kit.Tracks.Where(x => !feetTracks.Contains(x) && x != kick?.Track))
                        // but never before the solo, whose section before's fill runs into it
                        edits.Leave(track, Math.Max(whole.Start, at - HitClearance), at + HitClearance);
                    foreach (var sound in new[] { kick, crash }.OfType<RunSound>())
                    {
                        edits.Leave(sound.Track, at, at + 1e-6);
                        Strike(sound, at, HeardAt(at, level) + AccentGap);
                    }
                }

            song = edits.ApplyTo(song);
        }

        return song;
    }
}

/// <summary>A drum solo as the trace records it: its appearance's place, its gestures, whether the feet keep time, its
/// soloists and how they share it, the players keeping time, by their places among the players, and every player's
/// tracks, the kit's drummer first.</summary>
/// <param name="Answered">The phrases whose first run or lick restates the phrase before's motif.</param>
/// <param name="Build">Where the solo builds into the section after, after its gestures; none where it leaves its end to the fill.</param>
/// <param name="Stickings">The sticking each of the kit's runs and licks plays, in turn.</param>
internal sealed record DrumSolo(int Index, SoloLines.Segment[] Plan, bool Feet, int[] Soloists, SoloMode Mode, int[] Keepers, int[][] Tracks, IReadOnlyList<int> Answered, (double From, double To)? Build, IReadOnlyList<Sticking> Stickings);

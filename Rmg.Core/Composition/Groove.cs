using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A group of a feel: its slots, as many as its offsets and one, equally long from its start, each but the first played
///     its offset in beats off its place, late above 0, and everything between moved in proportion, so that the group's
///     ends stay where they are: a pair's second slot late, a swing.
/// </summary>
/// <param name="Start">Where the group starts in its warp's cycle, in beats.</param>
/// <param name="Length">How long the group is, in beats.</param>
/// <param name="Offsets">How far each slot after the first plays off its place, in beats, each less than a slot either way.</param>
public sealed record FeelGroup(double Start, double Length, ImmutableArray<double> Offsets)
{
    /// <summary>Where a place in the group, in beats from its start, plays: on the slot it falls in, stretched or squeezed between the slot's ends as moved.</summary>
    public double Apply(double within)
    {
        var slot = Length / (Offsets.Length + 1);
        var i = 0;
        while (i < Offsets.Length && within >= (i + 1) * slot)
            i++;
        var (from, to) = (i == 0 ? 0 : Offsets[i - 1], i == Offsets.Length ? 0 : Offsets[i]);
        return i * slot + from + (within - i * slot) * (slot + to - from) / slot;
    }
}

/// <summary>
///     A feel on a level of the meter: its groups along a cycle repeating from a span's start, a pair's swing a cycle of one
///     pair; a place no group holds plays where it is.
/// </summary>
/// <param name="Cycle">How long the groups repeat over, in beats.</param>
/// <param name="Groups">The groups, in order, none overlapping another, within the cycle.</param>
public sealed record FeelWarp(double Cycle, ImmutableArray<FeelGroup> Groups)
{
    /// <summary>Where a place plays, in beats, its cycles counted from the span's start given.</summary>
    public double Apply(double position, double from)
    {
        var start = from + Math.Floor((position - from) / Cycle) * Cycle;
        var within = position - start;
        // a place a rounding off a group's end its group's, which plays there as the next group's start does
        foreach (var group in Groups)
            if (within >= group.Start - 1e-9 && within < group.Start + group.Length + 1e-9)
                return start + group.Start + group.Apply(within - group.Start);
        return position;
    }
}

/// <summary>
///     A song's feel: how late the second of every pair of its swung notes plays, and how long a pair is, and how late the
///     second of every three of them, all in beats; played as each span's meter groups the notes (<see cref="WarpsIn" />).
/// </summary>
/// <param name="Delay">How late a pair's second note plays, in beats, 0 for pairs played straight.</param>
/// <param name="Period">How long a pair is, in beats, two of the swung notes.</param>
/// <param name="Lilt">
///     How late a three's second note plays, as a part of a note, its third <see cref="Groove.LiltThird" /> as late,
///     long-short-medium, a jig's lilt, its notes the swung notes or 8ths (<see cref="Groove.LiltNote" />); 0 for threes
///     played straight.
/// </param>
/// <param name="Waltz">
///     How early a bar of three pulses plays its second, as a part of a pulse, a Viennese waltz's, its third on time
///     (<see cref="Groove.WaltzPulse" />); 0 for a bar played straight. A decision of its own, beside the pairs' and the
///     threes'.
/// </param>
public readonly record struct Swing(double Delay, double Period, double Lilt, double Waltz)
{
    public static Swing None { get; } = new(0, 1, 0, 0);

    /// <summary>
    ///     The feel each stretch of the song plays, in order: where it starts, where its groups are counted from, its section's
    ///     start or the ending's, and its warps, as its meter's groups hold the swing's notes (<see cref="WarpsIn" />), so that a
    ///     section in a meter of its own neither swings across its groups nor shifts the groups of the sections after it, and a
    ///     swing that changes inside a section moves none of its groups; pairs counted from the song's start before the first,
    ///     and where there are none.
    /// </summary>
    public ImmutableArray<(double Start, double Origin, ImmutableArray<FeelWarp> Warps)> Spans { get; init; } = [];

    /// <summary>Whether another swing plays its pairs and threes as this one does, its waltz aside.</summary>
    public bool PairsAs(Swing other) => Math.Abs(Delay - other.Delay) < 1e-9 && Math.Abs(Period - other.Period) < 1e-9 && Math.Abs(Lilt - other.Lilt) < 1e-9;

    /// <summary>Whether the song swings its pairs or lilts its threes.</summary>
    public bool Plays => Delay > 0 || Lilt > 0;

    /// <summary>How much it swings, as a part of a triplet's swing: 0 straight, 1 the second of a pair a third late.</summary>
    public double Amount => Delay > 0 ? Delay * 6 / Period : Lilt / Groove.HeaviestLilt;

    /// <summary>Whether the song plays its notes off the grid at all, its pairs, its threes or a waltz's beats.</summary>
    public bool Moves => Plays || Waltz > 0;

    /// <summary>
    ///     The feel a span in a meter plays, its warps finest first: every group of the bar's that splits into two of the
    ///     swung notes swung, a meter of whole pairs repeating every pair, and every one that splits into three of the lilt's
    ///     notes lilted (<see cref="Meter.SlotGroupsOf" />, <see cref="Groove.LiltNote" />), and over them a bar of three
    ///     pulses its second early where the song waltzes (<see cref="Groove.WaltzPulse" />); pairs from the song's start
    ///     where no meter is given.
    /// </summary>
    public ImmutableArray<FeelWarp> WarpsIn(Meter? meter)
    {
        if (!Moves)
            return [];
        var warps = ImmutableArray.CreateBuilder<FeelWarp>();
        var pair = new FeelGroup(0, Period, [Delay]);
        if (Delay > 0 && (meter is null || meter.Pairs(Period)))
            warps.Add(new FeelWarp(Period, [pair]));
        else if (Delay > 0 && meter!.PairGroupsOf(Period) is { Length: > 0 } pairs)
            warps.Add(new FeelWarp(meter.BarDuration, [..pairs.Select(x => pair with { Start = x.Start / 4.0 })]));
        if (Lilt > 0 && meter is not null && Groove.LiltNote(meter, Period) is { } note)
        {
            var lilt = Lilt * note;
            warps.Add(new FeelWarp(meter.BarDuration, [
                ..meter.SlotGroupsOf((int)Math.Round(note * 4)).Where(x => x.Slots == 3)
                    .Select(x => new FeelGroup(x.Start / 4.0, x.Length / 4.0, [lilt, Groove.LiltThird * lilt]))
            ]));
        }

        if (Waltz > 0 && meter is not null && Groove.WaltzPulse(meter) is { } pulse)
            warps.Add(new FeelWarp(meter.BarDuration, [new FeelGroup(0, meter.BarDuration, [-Waltz * pulse, 0])]));
        return warps.ToImmutable();
    }

    /// <summary>
    ///     Where a song's groups are counted from, in order, and the meter that groups its notes from there: the intro's start, its
    ///     bars counted back from the first section's in the meter it plays in, a hook's its chorus's; every section's; and the
    ///     ending's, in the last section's.
    /// </summary>
    public static ImmutableArray<(double Start, Meter Meter)> GroupedFrom(SongMap map)
    {
        var intro = map.MeterAt(0);
        var introStart = map.Origin - Math.Ceiling(map.Origin / intro.BarDuration - 1e-9) * intro.BarDuration;
        return [(introStart, intro), ..map.Sections.Select(x => (x.Start, x.Meter)), (map.Ending.Start, map.Sections.IsEmpty ? map.Meter : map.Sections[^1].Meter)];
    }

    /// <summary>The swing over a song, one throughout, its groups counted from where the song's are (<see cref="GroupedFrom" />).</summary>
    public Swing Over(SongMap map)
    {
        var swing = this;
        return this with { Spans = [..GroupedFrom(map).Select(x => (x.Start, x.Start, swing.WarpsIn(x.Meter)))] };
    }

    /// <summary>Where each pair the swing moves starts in a bar of a meter, in beats, as its warps have them (<see cref="WarpsIn" />); none in a meter that pairs none of its notes.</summary>
    public static ImmutableArray<double> PairsIn(Meter meter, double period) => meter.Pairs(period)
        ? [..Enumerable.Range(0, (int)Math.Round(meter.BarDuration / period)).Select(x => x * period)]
        : [..meter.PairGroupsOf(period).Select(x => x.Start / 4.0)];

    /// <summary>
    ///     Where a position plays, as its span's feel moves it: every group's slots moved and everything in them, whatever
    ///     the grid, in proportion, a pair's first half stretched and its second squeezed so that its middle plays
    ///     <see cref="Delay" /> late. It keeps the order of any two positions and leaves the groups' ends where they are,
    ///     so that no note crosses another and a bar starts on time; and so where the swing changes too, from one pair to the
    ///     next, whose shared end neither moves.
    /// </summary>
    public double Apply(double position)
    {
        // the last span to start at or before it, by halving, as every note asks and a glide has a span a pair
        var (low, high) = (0, Spans.IsDefault ? -1 : Spans.Length - 1);
        while (low <= high)
        {
            var middle = (low + high) / 2;
            if (Spans[middle].Start <= position + 1e-9)
                low = middle + 1;
            else
                high = middle - 1;
        }

        var (_, origin, warps) = high >= 0 ? Spans[high] : (0, 0, WarpsIn(null));
        foreach (var warp in warps)
            position = warp.Apply(position, origin);
        return position;
    }
}

/// <summary>
///     How a song's notes sit off the grid: its feel, a song's own, which leans to playing off it the less conventional the
///     song's rhythm, as straight time is the convention of most of what it plays. It moves the finest notes long enough to
///     be heard so: 16ths at slow tempos, 8ths otherwise; their pairs swung and their threes lilted as the meter groups
///     them, and none where it groups them otherwise. Generation decides it, <c>Render</c> plays it, every track alike.
/// </summary>
internal static class Groove
{
    /// <summary>
    ///     The chance a song swings its pairs, by the feel facet of its unconventionality: never the plainest, and as often
    ///     the wildest as a middling one, as a swing is a feel, no stranger than straight, which the wild end strays from by
    ///     its meters and tuplets instead.
    /// </summary>
    public static ByConvention SwingChance { get; } = new(0, 0.2, 0.2);

    /// <summary>
    ///     The chance a song lilts its threes, as a jig's 8ths, by the feel facet: never the plainest but where a genre names
    ///     it, as Celtic's jig does, and as often the wildest as a middling one, as the swing's.
    /// </summary>
    public static ByConvention LiltChance { get; } = new(0, 0.2, 0.2);

    /// <summary>The lightest swing, as a part of the triplet's; the heaviest is the triplet's, the second note of a pair at two thirds of the pair.</summary>
    public const double LightestSwing = 0.3;

    /// <summary>How late a three's second note plays at the heaviest, as a part of a note: a third, the three's at 4/9 of it.</summary>
    public const double HeaviestLilt = 1.0 / 3;

    /// <summary>How late a three's third note plays, as a part of its second's lateness: a little, long-short-medium.</summary>
    public const double LiltThird = 0.25;

    /// <summary>
    ///     The notes a meter lilts in threes, in beats: the swung notes where it groups them in threes, as 6/8's 8ths, or
    ///     8ths where it groups those and swings 16ths, as a slow 12/8's triplets; none where it groups neither.
    /// </summary>
    public static double? LiltNote(Meter meter, double period) =>
        new[] { period / 2, period }.Where(x => x <= 0.5 + 1e-9).Select(x => (double?)x)
            .FirstOrDefault(x => meter.SlotGroupsOf((int)Math.Round(x!.Value * 4)).Any(g => g.Slots == 3));

    /// <summary>
    ///     How far a genre leans a feel's amount: the draw from 0 to 1 to the power of e to this times its shift, the feel
    ///     facet's lean added to it (<see cref="FeelLean" />), an amount's draw to the power of about 7, light, or of about
    ///     1/7, heavy, for either alone at its end, and of about 55 or 1/55 for both (<see cref="DrawAmount" />).
    /// </summary>
    public const double AmountLean = 2;

    /// <summary>
    ///     How far the feel facet leans a feel's amount as a genre's shift does, added to it: a wild song's swing as heavy as
    ///     a genre's at its most (hiphop-wild-swing, 5 to none), a plain one's as light, a middling one's as drawn.
    /// </summary>
    public const double FeelLean = 1;

    /// <summary>
    ///     A feel's amount, as a part of its heaviest: the lightest swing and over it a draw from 0 to 1 leaned by the genre's
    ///     shift of the feel's option and by the feel facet (<see cref="AmountLean" />, <see cref="FeelLean" />), one draw.
    /// </summary>
    /// <param name="option">The feel's option among the genre's feel values, its swing's or its waltz's.</param>
    private static double DrawAmount(IGenerationContext context, Genre genre, string option, double unconventionality) =>
        LightestSwing + (1 - LightestSwing) * Math.Pow(context.GenerateDouble(), Math.Exp(-AmountLean * (genre.Shift(GenreChoices.FeelValues, option) + FeelLean * (2 * unconventionality - 1))));

    /// <summary>The shortest note swung, in seconds: 16ths are swung where they are at least this long, 8ths otherwise.</summary>
    public const double ShortestSwungNote = 0.14;

    /// <summary>
    ///     The shortest a swung pair's second note, or a lilted three's, plays, in seconds, at the song's tempo: a drawn feel
    ///     lighter where it would play it shorter, as a drummer's swing evens out the faster the tempo, nearly straight at
    ///     the fastest; a section at a faster tempo of its own plays it a little shorter.
    /// </summary>
    public const double ShortestSecondNote = 0.1;

    /// <summary>
    ///     How far a genre moves the shortest note swung at its most and its least, as a factor: half as long, 16ths swung up
    ///     to 214 beats a minute, as a house track's shuffle, or twice, 8ths swung down to 53 (<see cref="GenreChoices.FeelValues" />).
    /// </summary>
    public const double GenreSwungNoteReach = 2;

    /// <summary>The pair a song swings at its tempo, in beats: 16ths where one lasts long enough to swing, as a genre moves it, 8ths otherwise.</summary>
    public static double SwungPeriod(double tempo, Genre genre) =>
        Meter.SecondsPerBeat(tempo) / 4 >= ShortestSwungNote * Math.Pow(GenreSwungNoteReach, -genre.Shift(GenreChoices.FeelValues, "sixteenths")) ? 0.5 : 1;

    /// <param name="meter">The meter the song's bars are in, which groups its swung notes or 8ths in threes or not, and so whose chance it swings by.</param>
    /// <param name="sectionMeters">The meters of its sections that have one of their own, whose groups it swings as theirs.</param>
    /// <param name="unconventionality">The feel facet of the song's unconventionality.</param>
    /// <param name="given">How much the song swings where it is given, as a part of the heaviest, 0 for straight.</param>
    /// <param name="genre">The genre the chance and the amount keep to, the amount leaning heavier or lighter.</param>
    public static Swing Generate(IGenerationContext context, double tempo, double unconventionality, Meter meter, IEnumerable<Meter> sectionMeters, double? given, Genre genre)
    {
        var period = SwungPeriod(tempo, genre);
        // one decision, by the chance of its threes where the song's meter groups its notes in threes, its pairs' otherwise,
        // drawn when it is given too, so that the rest is as it was
        var option = LiltNote(meter, period) is null ? "swing" : "lilt";
        var swings = context.TestProbability((option == "swing" ? SwingChance : LiltChance).At(unconventionality, genre.Chance(GenreChoices.FeelChances, option)));
        var amount = DrawAmount(context, genre, "swing", unconventionality);
        // every group of every meter the song plays, pairs and threes, by the one amount
        Meter[] meters = [..Meter.DistinctBars(sectionMeters.Prepend(meter))];
        var pairs = meters.Any(x => x.SwingsPairs(period));
        var lilts = meters.Select(x => LiltNote(x, period)).Where(x => x is not null).Select(x => x!.Value).ToArray();
        if (swings)
            amount = Math.Min(amount, Heaviest(tempo, period, meters));
        if (given is { } amountGiven)
            (swings, amount) = (amountGiven > 0, amountGiven);

        // a triplet's swing plays the pair's second note a sixth of the pair late of its middle, at two thirds
        var swing = new Swing(swings && pairs ? amount * period / 6 : 0, period, swings && lilts.Length > 0 ? amount * HeaviestLilt : 0, 0);
        return swing.Plays ? swing : Swing.None;
    }

    /// <summary>
    ///     The heaviest amount that leaves every note the song's meters move its shortest at its tempo
    ///     (<see cref="ShortestSecondNote" />): a pair's second note, its middle a sixth of the pair late at the triplet's; a
    ///     three's second, shortened by its lateness less its third's; and a pair's second inside a lilted three's, as a slow
    ///     6/8 swings its 16ths and lilts its 8ths over them, shortened by both.
    /// </summary>
    private static double Heaviest(double tempo, double period, IEnumerable<Meter> meters)
    {
        var (note, shortest) = (period / 2, ShortestSecondNote / Meter.SecondsPerBeat(tempo));
        var (pair, three) = (1.0 / 3, (1 - LiltThird) * HeaviestLilt);
        var heaviest = double.PositiveInfinity;
        foreach (var meter in meters)
        {
            var pairs = meter.SwingsPairs(period);
            if (pairs)
                heaviest = Math.Min(heaviest, 6 * (note - shortest) / period);
            if (LiltNote(meter, period) is not { } lilt)
                continue;
            heaviest = Math.Min(heaviest, (1 - shortest / lilt) / three);
            // the pair's second at note (1 - a pair) inside the three's short note at (1 - a three), from
            // pair three a² - (pair + three) a + 1 - r = 0
            if (pairs && lilt > note + 1e-9)
            {
                var (b, c) = (pair + three, 1 - shortest / note);
                heaviest = Math.Min(heaviest, (b - Math.Sqrt(b * b - 4 * pair * three * c)) / (2 * pair * three));
            }
        }

        return Math.Max(0, heaviest);
    }

    /// <summary>
    ///     The chance a song in a bar of three pulses plays its second early, a Viennese or a folk waltz's, by the feel facet:
    ///     never the plainest but where a genre names it, as Orchestral's and Chamber's waltzes do, and as often the wildest
    ///     as a middling one, a feel no stranger than straight.
    /// </summary>
    public static ByConvention WaltzChance { get; } = new(0, 0.1, 0.1);

    /// <summary>How early a waltz's second pulse plays at the heaviest, as a part of a pulse: a fifth, its first short and its second long.</summary>
    public const double HeaviestWaltz = 0.2;

    /// <summary>
    ///     How long a meter's pulse is where its bar is three of them alike, in beats, which a waltz moves: 3/4's quarters,
    ///     9/8's dotted quarters; none for a bar of another number or of uneven pulses.
    /// </summary>
    public static double? WaltzPulse(Meter meter)
    {
        var pulses = meter.Pulses;
        var pulse = meter.BarDuration / 3;
        return pulses.Length == 3 && pulses.Select((x, i) => Math.Abs(x - i * pulse) < 1e-9).All(x => x) ? pulse : null;
    }

    /// <summary>
    ///     The song's swing with its waltz: whether it plays a bar of three pulses' second early, by the chance its genre
    ///     gives where one of its meters, its own or a section's, is such a bar, and how much, leaned by its genre and its feel
    ///     facet as the swing's amount is; every such meter it plays then playing it, its intro's too. From a stream of its
    ///     own, both drawn whatever the meters, so that the rest is as it was.
    /// </summary>
    /// <param name="swing">The song's swing of its pairs and threes, which the waltz's first pulse squeezes further.</param>
    public static Swing Waltz(IGenerationContext context, double tempo, double unconventionality, Meter meter, IEnumerable<Meter> sectionMeters, Swing swing, Genre genre)
    {
        var waltzes = context.TestProbability(WaltzChance.At(unconventionality, genre.Chance(GenreChoices.FeelChances, "waltz")));
        var amount = DrawAmount(context, genre, "waltz", unconventionality);
        Meter[] meters = [..Meter.DistinctBars(sectionMeters.Prepend(meter).Where(x => WaltzPulse(x) is not null))];
        if (!waltzes || meters.Length == 0)
            return swing;
        var early = amount * HeaviestWaltz;
        // no earlier than leaves every note of the first pulse, as the pairs and threes play it, its shortest, or as long as
        // it was where it was shorter: the notes its tempo swings, whether or not it swings them
        var (seconds, period) = (Meter.SecondsPerBeat(tempo), SwungPeriod(tempo, genre));
        var shortest = ShortestSecondNote;
        foreach (var each in meters)
        {
            var pulse = WaltzPulse(each)!.Value;
            var warps = swing.WarpsIn(each);
            double Played(double at) => warps.Aggregate(at, (x, warp) => warp.Apply(x, 0));
            foreach (var note in new[] { period / 2, LiltNote(each, period) ?? period / 2 })
                for (var at = 0.0; at + note < pulse + 1e-9; at += note)
                {
                    var played = (Played(at + note) - Played(at)) * seconds;
                    early = Math.Min(early, Math.Max(0, 1 - Math.Min(note * seconds, shortest) / played));
                }
        }

        return early > 0 ? swing with { Waltz = early } : swing;
    }

    /// <summary>
    ///     The chance a song leaves its time at all, its sections then drawing half or double time, by the groove facet:
    ///     never in the plainest songs, which keep their time, and as often in the wildest as in a middling one, as a song
    ///     keeps its feel and a departure is an event of it (<see cref="GenreChoices.TimeChanges" />).
    /// </summary>
    public static ByConvention DepartChance { get; } = new(0, 0.4, 0.4);

    /// <summary>
    ///     The chance a section of a song that leaves its time plays its drums in half time, at a section of middling
    ///     energy: never in the plainest songs, and as often in the wildest as in a middling one.
    /// </summary>
    public static ByConvention HalfTimeChance { get; } = new(0, 0.15, 0.15);

    /// <summary>The chance a section of a song that leaves its time plays its drums in double time, as half time's, rarer, as it is a busy effect, heard as a scramble more often than a lift.</summary>
    public static ByConvention DoubleTimeChance { get; } = new(0, 0.04, 0.04);

    /// <summary>
    ///     How a section's role leans it to leave the song's time: a bridge the most, as a song breaks into half time or
    ///     gallops there, a chorus less, a nu-metal or a pop chorus's half time, and a verse, which carries the song's
    ///     feel, and a pre-chorus, which builds into the chorus, the least.
    /// </summary>
    public static ImmutableDictionary<SectionRole, double> DepartLeans { get; } = new Dictionary<SectionRole, double>
    {
        [SectionRole.Free] = 0,
        [SectionRole.Verse] = -1,
        [SectionRole.PreChorus] = -1,
        [SectionRole.Chorus] = -0.5,
        [SectionRole.Bridge] = 1,
        [SectionRole.Intro] = 0,
        [SectionRole.Outro] = 0,
        [SectionRole.PostChorus] = 0
    }.ToImmutableDictionary();

    /// <summary>The odds a role leaning to leave the song's time has, as the odds of 1.</summary>
    public const double DepartOdds = 3;

    /// <summary>
    ///     How a section's drums keep time: as a step of every drum's period, 1 for half time, the backbeat on the bar's
    ///     third beat and every cycle twice as long, -1 for double time, the backbeat on every beat, and 0 for the song's
    ///     time; half time the likelier the less energy the section has, double time the more, and neither in the plainest
    ///     songs.
    /// </summary>
    /// <param name="groove">The groove facet of the section's unconventionality, by which a genre's chances lean.</param>
    /// <param name="genre">The genre whose chances of half and double time, at a section of middling energy, they take.</param>
    /// <param name="departs">Whether the song leaves its time at all (<see cref="DepartChance" />).</param>
    /// <param name="role">The section's role, which leans it to leave the song's time (<see cref="DepartLeans" />).</param>
    public static int DrawTimeFeel(IGenerationContext context, Tilt energy, double groove, Genre genre, bool departs, SectionRole role)
    {
        double Within(ByConvention chance, string option) => Tilt.Of(DepartOdds, DepartLeans[role]).Chance(chance.At(groove, genre.Chance(GenreChoices.FeelChances, option)), 1);
        var half = energy.Chance(Within(HalfTimeChance, "halfTime"), -1);
        var twice = energy.Chance(Within(DoubleTimeChance, "doubleTime"), 1);
        // drawn all the same in a song that keeps its time, which none of its sections leaves
        var draw = context.GenerateDouble();
        return !departs ? 0 : draw < half ? 1 : draw < half + twice ? -1 : 0;
    }

    public static StateMap ToStateMap(Swing swing)
    {
        return new StateMapBuilder(Layers.Song, perTrack: false)
            .Add(StateKinds.SwingDelay, swing.Delay)
            .Add(StateKinds.SwingPeriod, swing.Period)
            .Add(StateKinds.SwingLilt, swing.Lilt)
            .Add(StateKinds.SwingWaltz, swing.Waltz)
            .ToStateMap();
    }
}

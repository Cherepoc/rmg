using System.Collections.Immutable;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     What each appearance drew and played of who solos and of its solo's ways (<see cref="SongSets.Soloing" />,
///     <see cref="SongSets.SoloWays" />), by its place among the song's sections, the entry's name and its option; why a value
///     set on there plays off, by the same, in words, as the rule that keeps it out found it; where the song placed its solo
///     part's own solo (<see cref="Solos.WithSoloist" />), none where it placed none; and the parts each appearance whose solo is
///     set to play otherwise than it would unset rests or plays otherwise for it, by its place, which its section's later
///     appearances follow, as parts only join.
/// </summary>
internal sealed record SoloValues(
    ImmutableDictionary<(int Index, string Choice, string Option), SectionValueTrace> Values,
    ImmutableDictionary<(int Index, string Choice, string Option), string> Causes,
    int? SoloistPlace,
    ImmutableDictionary<int, ImmutableHashSet<TrackRole>> Moved
);

/// <summary>
///     An appearance as its solo is decided (<see cref="SoloDecision" />): its place among the song's sections, its section and
///     the sets as it has them; what it drew of its solo, its solo after the song placed its solo part's (<c>Drawn</c>), and its
///     ways; the parts playing there and the song's; and the song's rules over it: a rule keeping every solo out, with its
///     words, the drums marking the form, and the song made without its stop time.
/// </summary>
internal sealed record SoloPlace(
    int Index,
    int SectionId,
    SectionKey Section,
    SongSets Sets,
    SoloDraw Draw,
    SoloPlan? Drawn,
    SoloWaysDrawn Ways,
    IReadOnlyCollection<TrackRole> Parts,
    IReadOnlyCollection<TrackRole> Song,
    (StageRule Rule, string Cause)? KeepsOut,
    bool Marks,
    bool StopTimeSkipped
);

/// <summary>The ways an appearance drew for its solo, each made whatever its solo turns out to be (<see cref="Solos" />).</summary>
internal sealed record SoloWaysDrawn(bool Trades, bool Rolls, bool Twins, int TwinStep, bool Backs, SoloBackground BackKind, bool Hits, bool HitsSecond);

/// <summary>
///     Who solos in an appearance and how, as the editor sets it over what the appearance drew: every part playing its solo,
///     the soloists it drew, a twin and the drums trading with them among them, those set off leaving and never joining as a
///     twin or a trade, those set on joining where the solo does not take them already, each part kept out by the song's
///     rules; every way of the solo then as set or drawn, played where the solo takes it; recorded with what the appearance
///     would play with nothing set (<see cref="SongSets.Switch" />), every option's and every way's, and the cause of each
///     kept out where set on. Every draw is made before, as the song makes it, so that a set draws nothing. Its backgrounds
///     are decided as the appearance plays them, once it is arranged (<see cref="DecideBackgrounds" />).
/// </summary>
internal static class SoloDecision
{
    /// <summary>
    ///     The appearance's solo as set, none for none, and as it would play with nothing set; whether a twin joins it; and what
    ///     it drew and played of each entry but its backgrounds, with the causes of what a rule keeps out.
    /// </summary>
    internal sealed record Decided(
        SoloPlan? Solo,
        SoloPlan? Unset,
        bool Twinned,
        ImmutableArray<SectionValueTrace> Values,
        ImmutableDictionary<(string Choice, string Option), string> Causes
    );

    // an appearance's solo as composed: the parts it may solo, each part kept out with its rule and words, those set not to
    // solo, its solo before its ways, after them before the drums marking the form and after, every part playing it, and
    // whether a twin joins it
    private sealed record Composed(
        ImmutableArray<TrackRole> Candidates,
        ImmutableDictionary<TrackRole, (StageRule Rule, string Cause)> Refused,
        ImmutableHashSet<TrackRole> Barred,
        SoloPlan? Base,
        SoloPlan? Unmarked,
        SoloPlan? Solo,
        bool Twinned
    )
    {
        public ImmutableArray<TrackRole> Soloists => Solo?.Soloists ?? [];
    }

    // the entries' sets as the appearance has them, a switch's on or off, none where unset
    private static bool? Set(SoloPlace place, Settable entry, string option) => place.Sets.Of(entry, place.Section, option)?.Value is { } value ? value == 1 : null;

    /// <summary>Who solos in an appearance and how, as set over what it drew, and what it drew and played of each entry but its backgrounds recorded.</summary>
    public static Decided Decide(SoloPlace place)
    {
        var (who, ways) = (SongSets.Soloing, SongSets.SoloWays);
        // the parts that may solo the song has, each by its option
        var parts = Solos.Soloists.Select(x => x.Part).Where(place.Song.Contains).ToArray();
        var unset = Compose(place, _ => null, _ => null);
        var values = new List<SectionValueTrace>();
        var causes = new Dictionary<(string, string), string>();
        foreach (var part in parts)
        {
            var option = SongSets.NameOfPart(part);
            // with the part at a value, as set or with nothing set; and, unset, as the other sets have it, which may take it as a
            // twin or a trade
            Composed With(bool value, bool none) => Compose(place, x => x == part ? value : none ? null : Set(place, who, SongSets.NameOfPart(x)), x => none ? null : Set(place, ways, x));
            var drawn = unset.Soloists.Contains(part);
            if (With(true, false) is var on && !on.Soloists.Contains(part))
                causes[(who.Name, option)] = RefusalOf(on, part).Cause;
            values.Add(place.Sets.Switch(who, option, place.SectionId, place.Section, place.Index, drawn, (value, none) =>
                !none && value == drawn && Set(place, who, option) is null ? (Compose(place, x => Set(place, who, SongSets.NameOfPart(x)), x => Set(place, ways, x)).Soloists.Contains(part), null)
                : With(value, none) is var composed && composed.Soloists.Contains(part) == value ? (value, null)
                : (false, RefusalOf(composed, part).Rule)));
        }
        foreach (var option in ways.Options.Where(x => x != "backgrounds"))
            values.Add(Way(place, option, null, causes));
        var decided = Compose(place, x => Set(place, who, SongSets.NameOfPart(x)), x => Set(place, ways, x));
        return new Decided(decided.Solo, unset.Solo, decided.Twinned, [..values], causes.ToImmutableDictionary());
    }

    /// <summary>
    ///     Whether the appearance's solo is backed as set over what it drew, as the appearance, arranged, backs it
    ///     (<see cref="GeneratedSection.BackingOf" />), recorded; and why a background set on plays none, none where it plays.
    /// </summary>
    /// <param name="backing">Why a pitched solo backed plays with no background in the appearance, none where one backs it (<see cref="GeneratedSection.BackingCause" />).</param>
    public static (SectionValueTrace Value, string? Cause) DecideBackgrounds(SoloPlace place, Func<SoloPlan, string?> backing)
    {
        var causes = new Dictionary<(string, string), string>();
        var value = Way(place, "backgrounds", backing, causes);
        return (value, causes.GetValueOrDefault((SongSets.SoloWays.Name, "backgrounds")));
    }

    // a way of the solo as set over what the appearance drew, recorded, and the cause where it is set on and plays off
    private static SectionValueTrace Way(SoloPlace place, string option, Func<SoloPlan, string?>? backing, Dictionary<(string, string), string> causes)
    {
        var (who, ways) = (SongSets.Soloing, SongSets.SoloWays);
        Composed With(bool value, bool none) => Compose(place, x => none ? null : Set(place, who, SongSets.NameOfPart(x)), x => x == option ? value : none ? null : Set(place, ways, x));
        if (With(true, false) is var on && !Plays(on, option, backing))
            causes[(ways.Name, option)] = Rule(place, on, option, backing).Cause;
        return place.Sets.Switch(ways, option, place.SectionId, place.Section, place.Index, Drawn(place, option), (value, none) =>
            With(value, none) is var composed && Plays(composed, option, backing) == value ? (value, null) : (false, Rule(place, composed, option, backing).Rule));
    }

    // what the appearance drew of a way, whatever its solo: its own line its drawn solo's, or its draw's where it drew none or
    // a drum solo
    private static bool Drawn(SoloPlace place, string way) => way switch
    {
        "trades" => place.Ways.Trades,
        "twins" => place.Ways.Twins,
        "hits" => place.Ways.Hits,
        "own" => place.Drawn is { IsDrumSolo: false } drawn ? drawn.IsOwn : place.Draw.IsOwn,
        "rolls" => place.Ways.Rolls,
        "backgrounds" => place.Ways.Backs,
        _ => throw new ArgumentOutOfRangeException(nameof(way), way, null)
    };

    // why a part set to solo plays none
    private static (StageRule Rule, string Cause) RefusalOf(Composed composed, TrackRole part) =>
        composed.Refused.TryGetValue(part, out var refused) ? refused : throw new InvalidOperationException($"The {part} set to solo plays none by no rule.");

    // the appearance's solo with the parts and the ways set as given, none where given none, the drawn otherwise: the parts it
    // drew but those set off, then those set on where the solo does not take them already, as a twin or trading with it
    private static Composed Compose(SoloPlace place, Func<TrackRole, bool?> who, Func<string, bool?> way)
    {
        ImmutableHashSet<TrackRole> barred = [..Solos.Soloists.Select(x => x.Part).Where(x => who(x) == false)];
        var drawn = Of([..(place.Drawn?.Soloists ?? []).Where(x => !barred.Contains(x))]);
        // every part set on joining as a soloist of its own where one the solo does not take joins, so that a part it took
        // as a twin or a trade still plays it
        TrackRole[] on = [..Solos.Soloists.Select(x => x.Part).Where(x => who(x) == true && !drawn.Candidates.Contains(x))];
        return on.All(drawn.Soloists.Contains) ? drawn : Of([..drawn.Candidates, ..on]);

        Composed Of(ImmutableArray<TrackRole> candidates)
        {
            ImmutableArray<TrackRole> given = place.Drawn?.Soloists ?? [];
            var refused = new Dictionary<TrackRole, (StageRule, string)>();
            // a part kept out: in the song's first appearance, where the appearance plays no solo, a drum solo where the drums
            // mark the form; and one it did not draw where the song brings it in later, or a pitched part where no melody plays
            // for it to take the place of
            (StageRule, string)? Rule(TrackRole part) =>
                place.Index == 0 ? (StageRule.First, "plays first: the song's first appearance never solos")
                : place.KeepsOut ?? (part == TrackRole.Drum && place.Marks ? (StageRule.Marks, "the song's drums mark its form, keeping no groove to solo from")
                    : given.Contains(part) ? null
                    : !place.Parts.Contains(part) ? (StageRule.Absent, $"the song brings the {SongDescriptions.PartName(part)} in later")
                    : part != TrackRole.Drum && !place.Parts.Contains(TrackRole.Melody) ? (StageRule.Absent, "no melody plays here for a solo to take the place of")
                    : null);
            var soloists = new List<TrackRole>();
            foreach (var part in candidates.Where(x => x != TrackRole.Drum))
                if (Rule(part) is { } rule)
                    refused[part] = rule;
                else
                    soloists.Add(part);
            // the drums alone, leaving the solo to the others where others solo
            if (candidates.Contains(TrackRole.Drum))
                if (Rule(TrackRole.Drum) is { } rule)
                    refused[TrackRole.Drum] = rule;
                else if (soloists.Count > 0)
                    refused[TrackRole.Drum] = (StageRule.Requires, "the drums solo alone: set the solo's trades for them to take turns with the others");
                else
                    soloists.Add(TrackRole.Drum);
            // the solo it drew where its soloists are those it drew, a drum solo, or one of the soloists given, sharing it and at
            // its step as it drew them
            SoloPlan? solo = soloists.Count == 0 ? null
                : soloists.SequenceEqual(given) ? place.Drawn
                : soloists is [TrackRole.Drum] ? Solos.DrumSolo
                : place.Drawn is { IsDrumSolo: false } own ? own with { Soloists = [..soloists] }
                : new SoloPlan([..soloists], place.Draw.Mode, place.Draw.Step, place.Draw.IsOwn, 0, false);
            // its line its own or on the melody's as set
            if (solo is { IsDrumSolo: false } && way("own") is { } isOwn && isOwn != solo.IsOwn)
                solo = solo with { IsOwn = isOwn };
            var basePlan = solo;
            bool Way(string name, bool drawnWay) => way(name) ?? drawnWay;
            // trading with the drums where they are not set off, and as drawn where the drums mark the form, which trade in
            // none, a set on changing nothing and a set off keeping the solo's own share
            var trades = place.Marks ? place.Ways.Trades && way("trades") != false : Way("trades", place.Ways.Trades) && !barred.Contains(TrackRole.Drum);
            solo = Solos.Traded(solo, trades, place.Parts);
            solo = Solos.Rolled(solo, Way("rolls", place.Ways.Rolls));
            var twin = Solos.Twinned(solo, Way("twins", place.Ways.Twins), place.Ways.TwinStep, place.Parts, barred);
            var twinned = !ReferenceEquals(twin, solo);
            solo = Solos.Backed(twin, Way("backgrounds", place.Ways.Backs), place.Ways.BackKind);
            // a drum solo over the band's hits, drawn all the same where the song plays no stop time to strike them
            solo = place.StopTimeSkipped ? solo : Solos.Hit(solo, Way("hits", place.Ways.Hits), place.Ways.HitsSecond);
            var unmarked = solo;
            // drums that only mark the form neither solo nor trade, as they play no groove to solo from, the appearance played as
            // it is, or by its pitched soloists alone
            if (place.Marks)
                solo = solo is { IsDrumSolo: true } ? null : solo is { TradesWithDrums: true } ? solo with { Soloists = [..solo.Soloists.Where(s => s != TrackRole.Drum)] } : solo;
            return new Composed(candidates, refused.ToImmutableDictionary(), barred, basePlan, unmarked, solo, twinned);
        }
    }

    // whether a solo as composed plays a way: trading with the drums, twinned, the band's hits, its own line, rolling, and
    // backed, as the appearance backs it
    private static bool Plays(Composed composed, string way, Func<SoloPlan, string?>? backing) => composed.Solo is { } solo && way switch
    {
        "trades" => solo.TradesWithDrums,
        "twins" => composed.Twinned,
        "hits" => solo.HitEvery > 0,
        "own" => !solo.IsDrumSolo && solo.IsOwn,
        "rolls" => solo.Rolls,
        "backgrounds" => solo is { IsDrumSolo: false, Background: not null } && backing!(solo) is null,
        _ => throw new ArgumentOutOfRangeException(nameof(way), way, null)
    };

    // why a solo as composed plays a way set on off: no solo there, by the rule that keeps it out; the drums marking the form;
    // and the way's condition, worded
    private static (StageRule Rule, string Cause) Rule(SoloPlace place, Composed composed, string way, Func<SoloPlan, string?>? backing)
    {
        if (composed.Base is not { } solo)
            return place.Index == 0 ? (StageRule.First, "plays first: the song's first appearance never solos")
                : place.KeepsOut ?? (StageRule.Requires, "no solo plays here: set a part to solo");
        bool TwinsBarred() => Solos.TwinParts.Any(x => place.Parts.Contains(x) && !solo.Soloists.Contains(x))
                              && Solos.TwinParts.Where(x => place.Parts.Contains(x) && !solo.Soloists.Contains(x)).All(composed.Barred.Contains);
        return way switch
        {
            "trades" or "hits" when place.Marks => (StageRule.Marks, "the song's drums mark its form, keeping no groove to solo from"),
            "trades" when solo.IsDrumSolo => (StageRule.Requires, "the drums solo alone here, with no one to trade with"),
            "trades" when composed.Barred.Contains(TrackRole.Drum) => (StageRule.Requires, "the drums are set not to solo, taking no turns"),
            "trades" => (StageRule.Absent, place.Song.Contains(TrackRole.Drum) ? "the song brings the drums in later, with none here to trade with" : "the song has no drums to trade with"),
            "hits" when place.StopTimeSkipped => (StageRule.Requires, "the song is made without its stop time, which strikes the hits"),
            "hits" => (StageRule.Requires, "the band strikes hits under a drum solo alone"),
            "own" or "rolls" or "twins" or "backgrounds" when solo.IsDrumSolo => (StageRule.Requires, "the drums solo here, with no line to play so"),
            "rolls" => (StageRule.Requires, "the solo plays a line of its own over the chords, with no tune to roll round"),
            "twins" when composed.Unmarked is { TradesWithDrums: true } => (StageRule.Requires, place.Marks
                ? "the solo was drawn to trade with the drums, which mark the form, and takes no twin"
                : "the solo trades with the drums, taking no twin"),
            "twins" when solo.Soloists.Length >= 2 => (StageRule.Requires, "its soloists share it already"),
            "twins" when TwinsBarred() => (StageRule.Requires, "the parts free to twin it are set not to solo"),
            "twins" => (StageRule.Requires, "no riff, rhythm part nor chords plays here free to twin it"),
            "backgrounds" => (StageRule.Requires, backing!((composed.Solo ?? composed.Unmarked)!) ?? throw new InvalidOperationException("A background plays off by no rule.")),
            _ => throw new InvalidOperationException($"The solo's {way} is kept out by no rule.")
        };
    }
}

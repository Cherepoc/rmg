using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     The section's pedals and the pedals leading into a key change: the bass holding a note under a phrase, or the pad
///     its open fifth where the song has no bass (<see cref="KeyChange.Pedal" />), a stage of the song after it is put
///     together (<see cref="SongStages" />).
/// </summary>
internal static class SectionPedals
{
    /// <summary>
    ///     The bass holding a note: a section's own pedal now and then, its home under its appearances' first phrase, its
    ///     dominant under their last or its home under the whole of them, a drone, the new key's dominant under the bar before a key change led into by a pedal,
    ///     and a cadential six-four's dominant under it and its V, over whatever it doubles or walks there; where the song has no bass, the pad holding it as an open fifth over the
    ///     note, a bagpipe's or an organ's drone, over the chords it held there; neither, none.
    /// </summary>
    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var holder = Holders.Where(x => !song.Absent.Contains(x)).Select(song.Track).FirstOrDefault(x => draft.Timeline.TrackTimelineMap.ContainsKey(x.Key));
        var held = holder.Value is null ? null : draft.Timeline.TrackTimelineMap[holder.Key];
        // a section's home, which the part's state holds over the progression's roots
        int Home(double position) => held!.StateTimelineMap.GetEffectiveStateMapAt(position).GetStateValue(StateKinds.ChordRoot);
        // a pedal under chords that change, none under a vamp or a home held, which it would only flatten onto one note
        var common = draft.Timeline.CommonStateTimelineMap;
        // a chord's root and its move by semitones, a planed chord's
        (int, int) Root(double position)
        {
            var state = common.GetEffectiveStateMapAt(position);
            return (state.GetStateValue(StateKinds.ChordRoot), state.GetStateValue(StateKinds.ChordShift));
        }

        bool Changes(double from, double to) => common.GetStateTimeline(StateKinds.ChordChange).Any(x => x.Position > from + 1e-9 && x.Position < to - 1e-9 && Root(x.Position) != Root(from));
        // where a pedal of a place starts and ends in a stretch played as its section
        (double Start, double End) SpanOf(PedalPlace place, SectionSpan span) =>
            (place == PedalPlace.Dominant ? span.Phrases.Last().Start : span.Start, place == PedalPlace.Home ? span.Phrases.First().End : span.End);
        bool Moves(PedalPlace place, SectionSpan span) => SpanOf(place, span) is var (start, end) && Changes(start, end);
        // a section's pedal now and then, by its progression facet, from a sequence of its own: its home under its
        // appearances' first phrase, its dominant under their last, building into what follows, or a drone under the whole;
        // drawn where a part holds it
        var drawn = holder.Value is null ? song.Variants.ToDictionary(x => x, _ => (PedalPlace?)null) : song.Variants.ToDictionary(variant => variant, variant =>
        {
            var context = song.Stream(SongStream.SectionPedal, variant);
            var progression = song.SectionOf(variant).Facets[Facet.Progression];
            var pedals = context.TestProbability(Chance.At(progression, song.Genre.Chance(GenreChoices.HarmonyDevices, "pedal")));
            var place = context.Pick(ByConvention.Weigh(Places, progression, song.Genre.Pool<PedalPlace>(GenreChoices.SectionPedal)));
            return pedals ? place : (PedalPlace?)null;
        });
        // each as the editor sets its variant (SongSets.Pedal), what it drew and played recorded: a section that loops another's
        // lines held as its source section is, its own drawn all the same, a set of the source's at what it played unset
        // changing nothing of it; none where no part holds it, and none where the chords under its span change in none of the
        // stretches it plays as, a vamp's, a home held or one chord, each appearance's own told where others play it
        var plays = song.Form.Map.Plays.Where(x => !x.IsEnding).ToLookup(x => song.VariantAt(x.Index));
        var decided = new Dictionary<SectionVariant, HeldDevice>();
        var pedalling = new Dictionary<SectionVariant, PedalPlace?>();
        // a section's place as set, as drawn unset
        PedalPlace? SetOrDrawn(SectionVariant variant, bool unset) =>
            !unset && song.SetsOf(variant).Of(SongSets.Pedal, song.KeyOf(variant.Id), null) is { } set ? SongSets.PedalOf(set.Option!) : drawn[variant];
        StageRule Unchanging(SectionVariant variant) => song.SectionOf(variant).HarmonySets.Held == StageRule.Vamp ? StageRule.Vamp : StageRule.Requires;
        // the sources before the sections that loop them
        foreach (var variant in song.Variants.OrderBy(x => song.SectionOf(x).LinesFrom is null ? 0 : 1))
        {
            var source = song.SectionOf(variant).LinesFrom is { } from ? SectionVariant.Of(from) : (SectionVariant?)null;
            var spans = plays[variant].Select(x => x.Span).ToArray();
            (SetValue, StageRule?) Played(PedalPlace? place, StageRule? by) =>
                place is not { } at ? (new SetValue("none", null), by)
                : spans.Length > 0 && spans.All(x => !Moves(at, x)) ? (new SetValue("none", null), Unchanging(variant))
                : (new SetValue(SongSets.NameOfPedal(at), null), by);
            using (song.Recording(variant))
            {
                var value = song.SetsOf(variant).Decide(SongSets.Pedal, variant.Id, song.KeyOf(variant.Id), null,
                    new SetValue(drawn[variant] is { } place ? SongSets.NameOfPedal(place) : "none", null), (x, unset) =>
                        holder.Value is null ? (new SetValue("none", null), x.Option == "none" ? null : StageRule.Absent)
                        : source is { } loops ? Played(SetOrDrawn(loops, unset), StageRule.Loop)
                        : Played(SongSets.PedalOf(x.Option!), null));
                var playing = value.Used.Option is { } used && SongSets.PedalOf(used) is { } at ? at : (PedalPlace?)null;
                decided[variant] = new HeldDevice(value, playing is { } p
                    ? plays[variant].GroupBy(x => x.Index).Where(x => x.All(play => !Moves(p, play.Span)))
                        .ToImmutableDictionary(x => x.Key, _ => Unchanging(variant))
                    : ImmutableDictionary<int, StageRule>.Empty);
                // as it is held before its chords are asked, a loop's its source's
                pedalling[variant] = holder.Value is null ? null : source is { } loop ? SetOrDrawn(loop, false)
                    : song.SetsOf(variant).Of(SongSets.Pedal, song.KeyOf(variant.Id), null) is { } set ? SongSets.PedalOf(set.Option!) : drawn[variant];
            }
        }
        draft = draft with { VariantDevices = draft.VariantDevices.SetItems(decided.Select(x => KeyValuePair.Create((x.Key, SongSets.Pedal.Name, (string?)null), x.Value))) };
        if (holder.Value is null)
            return draft;
        // traced as it is held, as an appearance's own where it is its variant (StateTraceEntry.Appearance)
        foreach (var (variant, place) in pedalling)
            using (song.Recording(variant))
                StateTrace.RecordSection(TracePoints.SectionPedal, SectionGenerator.SectionTrace, variant.Id, place is { } at ? $"{at}" : "none", place);
        // the sections and an intro that plays as one, not the ending's final chord
        var sections = song.Form.Map.Plays.Where(x => !x.IsEnding && pedalling[song.VariantAt(x.Index)] is not null)
            .Select(x => (Place: pedalling[song.VariantAt(x.Index)]!.Value, x.Span))
            .Select(x => (Start: x.Place == PedalPlace.Dominant ? x.Span.Phrases.Last().Start : x.Span.Start,
                End: x.Place == PedalPlace.Home ? x.Span.Phrases.First().End : x.Span.End, Home: Home(x.Span.Start), Root: x.Place == PedalPlace.Dominant ? 4 : 0))
            .Where(x => Changes(x.Start, x.End))
            // in the key where it starts, a key change within the section's
            .Select(x => (x.Start, x.End, x.Start, x.Home + x.Root));
        var changes = draft.Chains.Where(x => x.Device == KeyChange.Device.Pedal).Select(x => (x.Chords[0], x.Change, x.Change, 4));
        // and a cadential six-four's bass holding the V's root under it and the V it falls onto, in the key where it starts,
        // a song with a bass's alone (SectionGenerator); but one a key change's chain or pivot takes as one chord in its
        // new key, and under a section's pedal and a key change's, which hold their own note there
        var taken = draft.Chains.Where(x => x.Device != KeyChange.Device.Pedal).SelectMany(x => x.Chords).ToArray();
        var sixFours = SongStages.SixFours(song).Where(x => !taken.Any(c => Math.Abs(c - x.Start) < 1e-6)).Select(x => (x.Start, x.End, x.Start, Home(x.Start) + 4));
        // a key change's pedal over a section's in the bar they share, as it leads into the new key
        return draft with { Timeline = KeyChange.Pedal(draft.Timeline, holder.Key, (PitchInstrumentTrack)holder.Value, sixFours.Concat(sections).Concat(changes)) };
    }

    /// <summary>The parts that hold a pedal, the first the song plays: the bass, or the pad where it leaves the bass out (<see cref="SongDecisions.Absent" />).</summary>
    private static readonly TrackRole[] Holders = [TrackRole.Bass, TrackRole.Pad];

    /// <summary>The chance a section holds a pedal under a phrase of its appearances, by its progression facet: never in the plainest songs.</summary>
    public static ByConvention Chance { get; } = new(0, 0.06, 0.15);

    /// <summary>
    ///     Where a section holds its pedal, and how likely: its home under its first phrase, the likelier, its dominant under its
    ///     last, and its home under the whole of it, a drone, a genre's alone.
    /// </summary>
    public static ImmutableArray<(PedalPlace Place, ByConvention Weight)> Places { get; } =
        [(PedalPlace.Home, new(1, 1, 1)), (PedalPlace.Dominant, new(0.6, 0.6, 0.6)), (PedalPlace.Drone, new(0, 0, 0))];

    /// <summary>A place as a genre's page shows it.</summary>
    public static string LabelOf(PedalPlace place) => place switch
    {
        PedalPlace.Home => "Its home under its first phrase",
        PedalPlace.Dominant => "Its dominant under its last phrase",
        PedalPlace.Drone => "Its home under the whole of it, a drone",
        _ => throw new ArgumentOutOfRangeException(nameof(place), place, null)
    };
}

/// <summary>Where a section holds its pedal (<see cref="SectionPedals.Places" />).</summary>
public enum PedalPlace
{
    Home,
    Dominant,
    Drone
}

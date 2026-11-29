using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>An edit a mutating groove makes to its drums' bars (<see cref="Mutations" />).</summary>
public enum MutationKind
{
    /// <summary>A hit moved a 16th earlier or later.</summary>
    Shift,

    /// <summary>A hit left out.</summary>
    Drop,

    /// <summary>A hit struck again on an empty 16th of its drum.</summary>
    Double,

    /// <summary>A hit ratcheted, struck again a 32nd apart, two to four times.</summary>
    Ratchet,

    /// <summary>Two 8ths of the bar swapped, every drum's hits in them, a break chopped and resequenced.</summary>
    Swap,

    /// <summary>The kick and the snare traded within a beat.</summary>
    Trade
}

/// <summary>An edit at a place in the bar, in beats from its start, and what it moves by: a 16th either way, the times a ratchet strikes, or the slice swapped with.</summary>
public sealed record Mutation(MutationKind Kind, int Track, double At, double By);

/// <summary>
///     A groove that mutates, as a programmed break evolves: in a song whose groove mutates, every bar of a mutating
///     section's appearance after its first takes an edit or two now and then, by a vocabulary as data (<see cref="MutationKind" />), and keeps every edit made before it,
///     so that the groove strays further from its own as the section goes on, each bar its own pattern with the edits laid
///     on it; at a phrase's start it snaps back to its own now and then, the likelier the plainer. The downbeat's kick and
///     the backbeat's snare kept but at the wild end. Whether the song mutates is the song's choice and which of its
///     sections mutate each section's, every appearance alike, leaned by its energy, so that one song's groove evolves while
///     another's loops, as an IDM track's beat writhes or holds; each by the groove facet, a genre's alone, an IDM or a drum
///     and bass track's, the songs' never, as a played groove is not resequenced. A stage of the song after
///     its figures and before its fills, which play over it (<see cref="SongStages" />), its bars from a sequence of its own an
///     appearance.
/// </summary>
internal static class Mutations
{
    /// <summary>What the edits keep out of: a polymeter's cycle, whose section plays none, a drop's build roll and a part the form stops.</summary>
    internal const Hold KeepsOutOf = Hold.Build | Hold.Cut;

    /// <summary>The chance a song's groove mutates, by its groove facet: a genre's alone, a programmed break's.</summary>
    public static ByConvention SongChance { get; } = new(0, 0, 0);

    /// <summary>The chance a section of a song whose groove mutates mutates, by its groove facet, leaned by its energy: a genre's alone.</summary>
    public static ByConvention SectionChance { get; } = new(0, 0, 0);

    /// <summary>The chance a mutating section's bar adds an edit, by its groove facet: a genre's alone.</summary>
    public static ByConvention BarChance { get; } = new(0, 0, 0);

    /// <summary>How a section's energy leans its chance to mutate, through its odds: a louder section the likelier.</summary>
    public const double EnergyLean = 1;

    /// <summary>The edits, and how likely each is.</summary>
    public static ImmutableArray<Weighted<MutationKind>> Kinds { get; } =
    [
        new(1, MutationKind.Shift), new(1, MutationKind.Drop), new(0.7, MutationKind.Double), new(0.7, MutationKind.Ratchet),
        new(0.5, MutationKind.Swap), new(0.3, MutationKind.Trade)
    ];

    /// <summary>The chance a phrase's start snaps the groove back to its own, by the groove facet: always at the plain end, seldom at the wild.</summary>
    public static ByConvention SnapBack { get; } = new(1, 0.5, 0.15);

    /// <summary>The chance the downbeat's kick and the backbeat's snare are kept, by the groove facet: but at the wild end.</summary>
    public static ByConvention KeepsAnchors { get; } = new(1, 1, 0);

    /// <summary>The chance a bar that edits makes a second edit.</summary>
    public const double SecondEdit = 0.3;

    private const double Sixteenth = 0.25;

    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var timelines = draft.Timeline.TrackTimelineMap;
        // the drums the song plays but those it pins to their figure, which every bar plays as given
        var drums = song.Playing.Where(x => x.Value == TrackRole.Drum && timelines.ContainsKey(x.Key) && song.Tracks.Definitions[x.Key].StateMap.GetStateValue(CompositionStateKinds.Pinned) == 0)
            .Select(x => x.Key).Order().ToArray();
        if (drums.Length == 0)
            return draft;
        var kicks = DrumGroups.Kick.Tracks.ToHashSet();
        var snares = DrumGroups.Snare.Tracks.ToHashSet();
        var played = drums.ToDictionary(x => x, x => timelines[x].EventTimeline.ToList());
        var any = false;
        var claves = DrumGroups.GetTrackNumber(DrumDefinitions.Claves);
        var holds = draft.Holds(song);
        // whether the song's groove mutates, and each of its sections, every section drawn all the same
        var mutates = song.Stream(SongStream.MutatingSongs)
            .TestProbability(SongChance.At(song.Facets[Facet.Groove], song.Genre.Chance(GenreChoices.Mutation, "songs")));
        var mutating = song.SectionIds.Distinct().ToDictionary(id => id, id =>
        {
            var section = song.SectionOf(id);
            var chance = section.EnergyTilt.Chance(SectionChance.At(section.Facets[Facet.Groove], song.Genre.Chance(GenreChoices.Mutation, "sections")), EnergyLean);
            return song.Stream(SongStream.MutatingSections, id).TestProbability(chance) && mutates;
        });
        StateTrace.RecordSong(TracePoints.MutatingSong, $"{mutates}", mutates);
        foreach (var (id, mutated) in mutating)
            StateTrace.RecordSection(TracePoints.MutatingSection, FillGenerator.DrumsTrace, id, $"{mutated}", mutated);
        // every stretch the song plays as a section, an intro's window and a hook intro as their sections, from their sections'
        // sequences, but the ending's final chord
        foreach (var (span, index, isOwn) in song.Form.Map.Plays.Where(x => !x.IsEnding).Select(x => (x.Span, x.Index, x.IsOwn)))
        {
            var section = song.SectionOf(span.SectionId);
            // the drums playing their own rhythm alone: not a figure's or one a figure follows, a cycle's run across the bar lines, one bound to a lead or a lead
            var figures = draft.FiguresAt(song.Form.Map, index);
            // a player playing a figure, or one a figure follows, as a bass with the kick
            bool Fixed(FigurePlayer player) => figures.ContainsKey(player) || figures.Any(x => Figures.Of(x.Key, x.Value)?.Follows == player);
            int[] own = holds.Meets(Hold.Polymeter, span.Start, span.End) ? [] :
            [
                ..drums.Where(x => !section.Bindings.ContainsKey(x) && !section.Bindings.ContainsValue(x) && !(Fixed(FigurePlayer.Ground) && kicks.Contains(x))
                                   && !(Fixed(FigurePlayer.Backbeat) && snares.Contains(x)) && !(Fixed(FigurePlayer.Time) && (figures.GetValueOrDefault(FigurePlayer.Time) is { } time ? Figures.LaysOn(Figures.Of(FigurePlayer.Time, time)!, x, section) : Figures.TracksOf(FigurePlayer.Time).Contains(x)))
                                   && !(Fixed(FigurePlayer.Claves) && x == claves))
            ];
            var groove = section.Facets[Facet.Groove];
            var context = song.AppearanceStream(SongStream.Mutations, index);
            // a section that does not mutate drawing its bars all the same
            var chance = mutating[span.SectionId] ? BarChance.At(groove, song.Genre.Chance(GenreChoices.Mutation, "bars")) : 0;
            var anchored = context.TestProbability(KeepsAnchors.At(groove));
            var edits = new List<Mutation>();
            var made = 0;
            foreach (var (bar, start, barEnd) in span.Bars.Skip(1))
            {
                if (bar % span.Meter.PhraseBars == 0 && context.TestProbability(SnapBack.At(groove)))
                    edits.Clear();
                // the bar as long as it is and in its own meter, a short last bar's (ShortBars), which its hits are ranked in
                var (length, meter) = (barEnd - start, song.Form.Map.MeterAt(start));
                var count = context.TestProbability(chance) ? context.TestProbability(SecondEdit) ? 2 : 1 : 0;
                // the edits kept from the bars before laid first, and every new edit drawn on what they leave, those that find
                // something to edit made
                // but none in a stretch it keeps out of, a drop's build roll and a part the form stops, its draws made all the same
                bool Free(Mutation mutation) => !holds.Meets(KeepsOutOf, start, barEnd, mutation.Track);
                foreach (var mutation in edits.Where(Free))
                    Lay(mutation, played, own, start, length, meter, kicks, snares, anchored);
                for (var edit = 0; edit < count; edit++)
                    if (Draw(context, played, own, start, length, meter, kicks, snares, anchored) is { } mutation)
                    {
                        if (Free(mutation))
                            Lay(mutation, played, own, start, length, meter, kicks, snares, anchored);
                        edits.Add(mutation);
                        made++;
                    }
                any |= edits.Count > 0;
            }

            // traced by the appearance, its own stretch's, which a window plays the first bars of from the same sequence
            if (isOwn)
                StateTrace.RecordSection(TracePoints.Mutations, FillGenerator.DrumsTrace, span.SectionId, $"{made} edits", (index, made));
        }

        if (!any)
            return draft;
        return draft with
        {
            Timeline = draft.Timeline.MapTrackEvents(drums.ToDictionary(x => x,
                x => (Func<EventTimeline<StateMap>, EventTimeline<StateMap>>)(notes => EventTimeline.Create(notes.Duration, played[x].OrderBy(n => n.Position)))))
        };
    }

    /// <summary>The hits of a drum in a bar, in beats from its start.</summary>
    private static IEnumerable<double> HitsIn(List<TimelineItem<StateMap>> notes, double start, double length) =>
        notes.Where(x => x.IsWithin(start, start + length)).Select(x => x.Position - start);

    /// <summary>Whether a hit is an anchor: the downbeat's kick, a snare on a pulse of the meter after its first, its backbeat in any meter.</summary>
    private static bool IsAnchor(int track, double at, Meter meter, IReadOnlySet<int> kicks, IReadOnlySet<int> snares) =>
        kicks.Contains(track) && at < 1e-9 || snares.Contains(track) && at > 1e-9 && meter.Pulses.Skip(1).Any(x => Math.Abs(x - at) < 1e-9);

    /// <summary>An edit drawn on the bar as it is, none where it finds nothing to edit; every draw made whatever it finds.</summary>
    /// <param name="length">How long the bar is, in beats, a short last bar's shorter than its meter's.</param>
    private static Mutation? Draw(IGenerationContext context, Dictionary<int, List<TimelineItem<StateMap>>> played, int[] drums, double start, double length, Meter meter,
        IReadOnlySet<int> kicks, IReadOnlySet<int> snares, bool anchored)
    {
        var kind = context.Pick(Kinds);
        // a drum striking in the bar, as a hit's edit finds one to edit; a swap's and a trade's drums their own
        int[] striking = [..drums.Where(x => HitsIn(played[x], start, length).Any())];
        var drawn = context.GenerateInt(0, Math.Max(1, striking.Length));
        var track = striking.Length == 0 ? -1 : striking[drawn];
        var pick = context.GenerateDouble();
        var by = context.TestProbability(0.5) ? 1 : -1;
        var slices = (int)Math.Floor(length / (2 * Sixteenth) + 1e-9);
        var (from, to) = (context.GenerateInt(0, slices), context.GenerateInt(0, slices));
        var times = 2 + context.GenerateInt(0, 3);
        if (track < 0)
            return null;
        var hits = HitsIn(played[track], start, length).Where(x => !anchored || !IsAnchor(track, x, meter, kicks, snares)).Distinct().ToArray();
        bool Holds(double from, double width) => anchored && HoldsAnchor(played, drums, start, length, from, width, meter, kicks, snares);
        var beat = Math.Floor(pick * Math.Floor(length + 1e-9));
        return kind switch
        {
            MutationKind.Swap when from != to && !Holds(from * 2 * Sixteenth, 2 * Sixteenth) && !Holds(to * 2 * Sixteenth, 2 * Sixteenth) =>
                new Mutation(kind, track, from * 2 * Sixteenth, to * 2 * Sixteenth),
            MutationKind.Trade when !Holds(beat, 1) => new Mutation(kind, track, beat, 0),
            MutationKind.Swap or MutationKind.Trade => null,
            _ when hits.Length == 0 => null,
            MutationKind.Shift => new Mutation(kind, track, hits[(int)(pick * hits.Length)], by * Sixteenth),
            MutationKind.Ratchet => new Mutation(kind, track, hits[(int)(pick * hits.Length)], times),
            MutationKind.Double => new Mutation(kind, track, hits[(int)(pick * hits.Length)], by * 2 * Sixteenth),
            _ => new Mutation(kind, track, hits[(int)(pick * hits.Length)], 0)
        };
    }

    /// <summary>Whether a stretch of the bar holds an anchor, which a swap or a trade moves whole.</summary>
    private static bool HoldsAnchor(Dictionary<int, List<TimelineItem<StateMap>>> played, int[] drums, double start, double length, double from, double width, Meter meter,
        IReadOnlySet<int> kicks, IReadOnlySet<int> snares) =>
        drums.Any(drum => HitsIn(played[drum], start, length).Any(x => Span.Within(x, from, from + width) && IsAnchor(drum, x, meter, kicks, snares)));

    /// <summary>
    ///     An edit laid on a bar, as far as the bar has what it edits; a swap or a trade kept from a bar before left out where
    ///     this bar holds an anchor in what it moves, as it was drawn where the bar it was drawn in held none.
    /// </summary>
    private static void Lay(Mutation mutation, Dictionary<int, List<TimelineItem<StateMap>>> played, int[] drums, double start, double length, Meter meter,
        IReadOnlySet<int> kicks, IReadOnlySet<int> snares, bool anchored)
    {
        if (anchored && (mutation.Kind == MutationKind.Swap && (HoldsAnchor(played, drums, start, length, mutation.At, 2 * Sixteenth, meter, kicks, snares)
                                                                || HoldsAnchor(played, drums, start, length, mutation.By, 2 * Sixteenth, meter, kicks, snares))
                         || mutation.Kind == MutationKind.Trade && HoldsAnchor(played, drums, start, length, mutation.At, 1, meter, kicks, snares)))
            return;
        // an edit drawn on a full bar that reaches past a short one's end, which the next section plays, is left
        if (mutation.At >= length - 1e-9 || mutation.Kind == MutationKind.Swap && Math.Max(mutation.At, mutation.By) + 2 * Sixteenth > length + 1e-9
            || mutation.Kind == MutationKind.Trade && mutation.At + 1 > length + 1e-9)
            return;
        bool In(double position, double from, double width) => Span.Within(position, start + from, start + from + width);
        // a hit struck at another place, at the accent its own rhythm gives the place (BeatAccent.RestrikeAt)
        TimelineItem<StateMap> At(StateMap note, double position) => BeatAccent.RestrikeAt(note, meter, position - start).ToTimelineItem(position);
        var notes = played[mutation.Track];
        var at = notes.FindIndex(x => Math.Abs(x.Position - (start + mutation.At)) < 1e-9);
        switch (mutation.Kind)
        {
            case MutationKind.Drop when at >= 0:
                notes.RemoveAt(at);
                break;
            case MutationKind.Shift when at >= 0:
            {
                var moved = start + mutation.At + mutation.By;
                if (Span.Within(moved, start, start + length) && notes.All(x => Math.Abs(x.Position - moved) > 1e-9))
                    notes[at] = At(notes[at].Value, moved);
                break;
            }
            case MutationKind.Double when at >= 0:
            {
                var again = start + mutation.At + mutation.By;
                if (Span.Within(again, start, start + length) && notes.All(x => Math.Abs(x.Position - again) > 1e-9))
                    notes.Add(At(notes[at].Value, again));
                break;
            }
            case MutationKind.Ratchet when at >= 0:
            {
                // its strokes even between its ends as swung, the hit's and the last stroke's end
                var (from, to) = (start + mutation.At, start + mutation.At + (int)mutation.By * Sixteenth / 2);
                for (var hit = 1; hit < (int)mutation.By; hit++)
                {
                    var again = start + mutation.At + hit * Sixteenth / 2;
                    if (again < start + length - 1e-9 && notes.All(x => Math.Abs(x.Position - again) > 1e-9))
                        notes.Add(At(notes[at].Value.With(CompositionStateKinds.EvenFrom, from).With(CompositionStateKinds.EvenTo, to), again));
                }

                break;
            }
            case MutationKind.Swap:
                foreach (var drum in drums)
                {
                    var hits = played[drum];
                    var (a, b) = (mutation.At, mutation.By);
                    played[drum] = hits.Select(x => In(x.Position, a, 2 * Sixteenth) ? At(x.Value, x.Position - a + b)
                        : In(x.Position, b, 2 * Sixteenth) ? At(x.Value, x.Position - b + a) : x).ToList();
                }

                break;
            case MutationKind.Trade:
            {
                var kick = drums.FirstOrDefault(kicks.Contains, -1);
                var snare = drums.FirstOrDefault(snares.Contains, -1);
                if (kick < 0 || snare < 0)
                    break;
                var (kickHits, snareHits) = (played[kick].Where(x => In(x.Position, mutation.At, 1)).ToArray(), played[snare].Where(x => In(x.Position, mutation.At, 1)).ToArray());
                // each struck where the other was, as the other's note was
                // where both strike in the beat, as a trade of their hits; none where either rests there
                if (kickHits.Length == 0 || snareHits.Length == 0)
                    break;
                var (kickNote, snareNote) = (kickHits[0].Value, snareHits[0].Value);
                played[kick] = [..played[kick].Except(kickHits), ..snareHits.Select(x => At(kickNote, x.Position))];
                played[snare] = [..played[snare].Except(snareHits), ..kickHits.Select(x => At(snareNote, x.Position))];
                break;
            }
        }
    }
}

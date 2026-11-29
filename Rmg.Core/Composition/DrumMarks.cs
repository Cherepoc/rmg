using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>What the drums do in a song: keep time, as a band's do, or mark its form, as a calm piece's percussion does.</summary>
public enum DrumJob
{
    Groove,
    Marks
}

/// <summary>
///     The drums marking the form in place of keeping time: one or two of the song's drums, struck now and then where the
///     form moves, a section's start, a phrase's, a chord's change and the song's ending, the likelier the stronger the
///     place and the louder the section, and rolling now and then: into a section on the beat before it, or swelling
///     through a section's start or the ending, a roll quickening and growing to its peak there and slowing and fading
///     after it, as a calm piece's cymbal or timpani does (<see cref="Roll" />); nothing between, so that they never keep
///     time. A genre's, which the songs never play (<see cref="GenreChoices.DrumJob" />), an edit of
///     the drums' notes after the song is put together, in the sections where the drums play, from a sequence of its own.
/// </summary>
internal static class DrumMarks
{
    /// <summary>What the marks keep out of: a part the form stops and a cadenza's hold, the drums out while the melody runs alone.</summary>
    internal const Hold KeepsOutOf = Hold.Cut | Hold.Cadenza;

    /// <summary>The drums' jobs, and how likely: the songs' always a groove; marks a genre's alone.</summary>
    public static ImmutableArray<(DrumJob Job, ByConvention Weight)> Jobs { get; } =
    [
        (DrumJob.Groove, new ByConvention(1, 1, 1)),
        (DrumJob.Marks, new ByConvention(0, 0, 0))
    ];

    /// <summary>A job's name, as a genre names it.</summary>
    public static string NameOf(DrumJob job) => job == DrumJob.Groove ? "groove" : "marks";

    /// <summary>How many drums mark the form, and how likely: one, or two, a stronger and a lighter one.</summary>
    public static ImmutableArray<Weighted<int>> Counts { get; } = [new(1, 1), new(1, 2)];

    /// <summary>
    ///     The chance a place is marked, by its strength, a section's start, a phrase's and a chord's change, and how loud the
    ///     mark is against its drum's typical note, the middle of its notes by loudness, so that a mark colours the parts rather than
    ///     strikes over them; a section's start the likeliest and the loudest, as the ending's is.
    /// </summary>
    public static ImmutableArray<(double Chance, double Loudness)> Places { get; } = [(0.8, 1), (0.35, 0.85), (0.05, 0.7)];

    /// <summary>
    ///     The kits a song's drums mark its form on, whose drums colour rather than keep time, the orchestra's timpani and
    ///     the brushes, never a band's; the orchestra's first, played where a genre's pool names neither.
    /// </summary>
    public static ImmutableArray<int> Kits { get; } = [48, 40];

    /// <summary>The chance a section is rolled into on the beat before it.</summary>
    public const double RollChance = 0.15;

    /// <summary>How many notes a beat of a roll plays, and how likely: 16ths and 32nds.</summary>
    public static ImmutableArray<Weighted<int>> RollRates { get; } = [new(1, 4), new(1, 8)];

    /// <summary>How loud a roll's first and last notes play against its peak, the drum's typical note, and how fast, halfway from it to its rate there.</summary>
    public const double RollFrom = 0.3;

    /// <summary>The chance a section's start or the ending, where it is marked, swells instead of being struck once.</summary>
    public const double SwellChance = 0.25;

    /// <summary>How long a swell grows to its peak, and how long it fades after it, in beats.</summary>
    public const double SwellBeats = 2;

    /// <summary>How far a genre's value moves the chances at its most and its least, as odds: four times, or a quarter (<see cref="GenreChoices.Marks" />).</summary>
    public const double GenreOdds = 4;

    /// <summary>The song's drums' job, a genre's, from a sequence of its own.</summary>
    public static DrumJob Draw(IGenerationContext context, double unconventionality, Genre genre) =>
        context.Pick(ByConvention.Weigh(Jobs, unconventionality, genre.Pool<DrumJob>(GenreChoices.DrumJob, NameOf)));

    /// <summary>The song with its drums marking its form where its genre has them do so.</summary>
    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        // an empty marking traced where the drums keep the groove or the song has none, so that the trace is there on every path
        if (song.DrumJob == DrumJob.Groove)
            return Unmarked();

        var context = song.Stream(SongStream.DrumMarks);

        var notes = SongStages.NotesOf(draft);
        var drums = notes.Where(x => song.Tracks.Definitions[x.Key] is PercussionInstrumentTrack && x.Value.Count > 0).Select(x => x.Key).ToArray();
        if (drums.Length == 0)
            return Unmarked();
        var count = Math.Min(context.Pick(Counts), drums.Length);
        var marking = drums.OrderBy(_ => context.GenerateDouble()).Take(count).ToArray();
        // every drum's typical note in a section, the middle of its notes there by loudness, which its marks play as, so
        // that they keep the section's loudness, the song's where it plays none there
        static RealizedNote Middle(TimelineItem<RealizedNote>[] of) => of.OrderBy(n => n.Value.Velocity).ElementAt(of.Length / 2).Value;
        var songs = marking.ToDictionary(x => x, x => Middle([..notes[x]]));
        RealizedNote Typical(int drum, SectionSpan span) =>
            notes[drum].Where(n => n.IsWithin(span.Start, span.End)).ToArray() is { Length: > 0 } own ? Middle(own) : songs[drum];

        var map = song.Form.Map;
        var changes = draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).ToArray();
        // where the drums play in a section, which they mark only there
        bool Plays(SectionSpan span) => drums.Any(x => notes[x].Any(n => n.IsWithin(span.Start, span.End)));
        var often = Tilt.Of(GenreOdds, song.Genre.Shift(GenreChoices.Marks, "often"));
        var swells = Tilt.Of(GenreOdds, song.Genre.Shift(GenreChoices.Marks, "swells"));
        var marks = marking.ToDictionary(x => x, _ => new List<TimelineItem<RealizedNote>>());
        // the strikes, and the swells' stretches, a swell's beats either side of its place, which no strike on its drum plays in
        var strikes = new List<(int Drum, TimelineItem<RealizedNote> Note)>();
        var swollen = new List<(int Drum, double From, double To)>();
        // every stretch the song plays as a section, an intro's window and the ending as their sections, each from its
        // section's sequences, so that it marks as its section does; a cadenza's ending from its last chord, the melody
        // running alone over the band's hold before it, the drums out
        foreach (var play in map.Plays)
        {
            var (index, span) = (play.Index, play.Span);
            var section = song.SectionOf(span.SectionId);
            var energy = section.EnergyTilt;
            var plays = Plays(span);
            var from = play.IsEnding && map.Ending.Kind == EndingKind.Cadenza ? map.Ending.Start + map.Ending.Held : span.Start;
            // the section's places, each at its strongest: its start, its phrases' and its chords' changes
            var places = new SortedDictionary<double, int> { [from] = 0 };
            foreach (var (_, at, _) in span.Phrases.Skip(1).Where(x => x.Start > from + 1e-9))
                places.TryAdd(at, 1);
            foreach (var at in changes.Where(x => x > from + 1e-9 && x < span.End - 1e-9))
                places.TryAdd(at, 2);

            // a section's start and the ending swelling, from a sequence of the section's own, so that the strikes' draws stay
            var swelling = song.AppearanceStream(SongStream.DrumMarks, index);
            // and its strikes and its roll from sequences of its own, so that an earlier section's places leave them
            var (striking, rolling) = (song.AppearanceStream(SongStream.DrumMarks, index, 1), song.AppearanceStream(SongStream.DrumMarks, index, 2));
            // the drum swelling into the section's start, which no roll on it doubles, and those struck on it
            int? swelled = null;
            var struck = new HashSet<int>();
            foreach (var (at, strength) in places)
            {
                // drawn for every place, so that the draws are as many
                var (chance, loudness) = Places[strength];
                var (hits, drum) = (striking.TestProbability(often.Chance(energy.Chance(chance, 1), 1)), marking[striking.GenerateInt(0, marking.Length)]);
                var (swell, swellRate) = (swelling.TestProbability(swells.Chance(SwellChance, 1)), swelling.Pick(RollRates));
                if (hits && plays && strength == 0 && swell && at >= SwellBeats)
                {
                    marks[drum].AddRange(Roll(Typical(drum, span), at, SwellBeats, SwellBeats, swellRate));
                    swollen.Add((drum, at - SwellBeats, at + SwellBeats));
                    swelled = Math.Abs(at - span.Start) < 1e-9 ? drum : swelled;
                }
                else if (hits && plays)
                {
                    var note = Typical(drum, span);
                    strikes.Add((drum, note.WithVelocity(Render.ScaleLoudness(note.Velocity, loudness)).ToTimelineItem(at)));
                    if (strength == 0)
                        struck.Add(drum);
                }
            }

            // a roll into the section on the beat before it, where the drums play the section, but on a drum swelling into it,
            // ending on the section's first strike on its drum, struck where its start drew none; none into a cadenza's
            // ending, whose start the drums leave to the melody alone
            var (rolls, rate, roller) = (rolling.TestProbability(often.Chance(energy.Chance(RollChance, 1), 1)), rolling.Pick(RollRates), marking[rolling.GenerateInt(0, marking.Length)]);
            if (rolls && plays && span.Start >= 1 && swelled != roller && Math.Abs(from - span.Start) < 1e-9)
            {
                marks[roller].AddRange(Roll(Typical(roller, span), span.Start, 1, 0, rate));
                if (!struck.Contains(roller))
                {
                    var note = Typical(roller, span);
                    strikes.Add((roller, note.WithVelocity(Render.ScaleLoudness(note.Velocity, Places[0].Loudness)).ToTimelineItem(span.Start)));
                }
            }
        }

        foreach (var (drum, strike) in strikes.Where(x => !swollen.Any(s => s.Drum == x.Drum && x.Note.Position > s.From - 1e-9 && x.Note.Position < s.To - 1e-9)))
            marks[drum].Add(strike);

        // none in a part the form stops, a stop ending's silence, which a swell into it rolls up to, nor in a cadenza's hold,
        // the drums out while the melody runs alone, a swell into its last chord struck on it alone
        var holds = draft.Holds(song);
        var result = notes.ToBuilder();
        foreach (var track in drums)
            result[track] = EventTimeline.Create<RealizedNote>(notes[track].Duration,
                marks.TryGetValue(track, out var own)
                    ? own.Where(x => !holds.At(KeepsOutOf, x.Position, track)).GroupBy(x => x.Position).Select(x => x.First()).OrderBy(x => x.Position)
                    : []);
        StateTrace.RecordSong(TracePoints.DrumMarks, string.Join(", ", marking), marking.ToImmutableArray());
        return draft with { Notes = result.ToImmutable() };

        SongDraft Unmarked()
        {
            StateTrace.RecordSong(TracePoints.DrumMarks, "", ImmutableArray<int>.Empty);
            return draft;
        }
    }

    /// <summary>
    ///     A roll peaking at a place: growing from <see cref="RollFrom" /> of its drum's note to the whole of it over the
    ///     beats before, and fading as far over the beats after, its notes the quicker the louder, at its rate at the peak
    ///     and two-thirds of it at its softest, so that a roll a beat long still rolls; a roll into a section all growth, a
    ///     swell both, struck on its peak, so that a stop there keeps its peak as a roll into a section keeps its strike.
    /// </summary>
    internal static IEnumerable<TimelineItem<RealizedNote>> Roll(RealizedNote note, double peak, double before, double after, int rate)
    {
        double Loudness(double at) => at <= peak
            ? RollFrom + (1 - RollFrom) * (before > 0 ? (at - (peak - before)) / before : 1)
            : 1 - (1 - RollFrom) * (at - peak) / after;
        double Step(double at) => 2.0 / (rate * (1 + Loudness(at)));
        TimelineItem<RealizedNote> At(double at) => (note with { Duration = Math.Min(note.Duration, 1.0 / rate) }).WithVelocity(Render.ScaleLoudness(note.Velocity, Loudness(at))).ToTimelineItem(at);
        // up to its peak, a roll with nothing after it ending there, on the section's first strike
        for (var at = peak - before; at < peak - 1e-9; at += Step(at))
            yield return At(at);
        if (after <= 0)
            yield break;
        for (var at = peak; at < peak + after + 1e-9; at += Step(at))
            yield return At(at);
    }
}

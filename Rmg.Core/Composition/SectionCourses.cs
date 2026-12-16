using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>How a section's energy moves over its phrases, its course (<see cref="SectionCourses" />).</summary>
public enum SectionCourse
{
    /// <summary>One setting from its first bar to its last.</summary>
    Flat,

    /// <summary>A step up each phrase, from its lowest at its first to its highest at its last.</summary>
    Rising,

    /// <summary>A step down each phrase, from its highest at its first to its lowest at its last.</summary>
    Falling,

    /// <summary>Up to its highest at its middle and back down to its lowest at its last.</summary>
    RisingFalling
}

/// <summary>
///     A section's course: a step of its energy each phrase, flat, rising, falling, or rising and then falling, drawn once
///     for the section from a stream of its own, by its form facet, always flat at the plain end and a genre's to name, the
///     songs keeping theirs flat; a loop's its source's, and flat in a breakdown and a section that breaks its chords slowly
///     and lets them ring, a calm or a plucked one (<see cref="SectionGenerator" />). Its reader the loop's gate
///     (<see cref="Gate" />): a looping part's notes as long as the course has it, from a quarter of the way to their next
///     note at its lowest to the whole of it at its highest, a step each phrase, as a techno producer turns the decay over
///     a long section; and its second the time feel (<see cref="Turn" />), a departing section's drums a step slower where
///     its course is low and a step quicker where it is high, as a post-rock band's crescendo comes in from half time. Which
///     readers a song plays is a genre's to name (<see cref="GenreChoices.CourseReaders" />), Techno's both, Post-rock's
///     the feel alone, the gate a producer's.
/// </summary>
internal static class SectionCourses
{
    /// <summary>The courses' weights at their ends: the songs' flat at every end, a genre's the others.</summary>
    public static ImmutableArray<(SectionCourse Course, ByConvention Weight)> Weights { get; } =
    [
        (SectionCourse.Flat, new(1, 1, 1)),
        (SectionCourse.Rising, new(0, 0, 0)),
        (SectionCourse.Falling, new(0, 0, 0)),
        (SectionCourse.RisingFalling, new(0, 0, 0))
    ];

    /// <summary>The chance a song's sections' courses play the loop's gate (<see cref="Gate" />), every song's that has a course but where a genre names it otherwise.</summary>
    public static ByConvention GateChance { get; } = new(1, 1, 1);

    /// <summary>The chance a song's sections' courses play the time feel (<see cref="Turn" />), a genre's to name.</summary>
    public static ByConvention FeelChance { get; } = new(0, 0, 0);

    /// <summary>
    ///     How a section that turns its feel keeps time in a phrase of an appearance, 1 in half time, -1 in double time and 0
    ///     in the song's: a step slower than its own in a phrase its course is in the lowest third of, and a step quicker in its
    ///     highest, kept within half and double time, so that a section in half time rising plays the song's time at its top.
    /// </summary>
    public static int FeelIn(SectionCourse course, int timeFeel, int phrase, int phrases) => Level(course, phrase, phrases) is { } level
        ? Math.Clamp(timeFeel + (level < 1 / 3.0 ? 1 : level > 2 / 3.0 ? -1 : 0), -1, 1)
        : timeFeel;

    /// <summary>
    ///     The time feel, the course's second reader: in each of its own appearances of a section that turns (<see cref="GeneratedSection.Turns" />),
    ///     the drums of a bar in a phrase its course moves a step slower playing the first half of their bar over the whole of
    ///     it, as half time stretches them, and those of a step quicker their bar in each half, as double time presses them,
    ///     the drum keeping time on its own, as the drums in double time keep it no finer than they did; an intro's window
    ///     and a hook intro playing a section's bars as its first appearance turns them; but in a solo, whose drums are their
    ///     own, the ending, a bar whose halves fall off its beats, an odd bar's, and one the form wrote into, a build's roll,
    ///     a cut or a polymeter's cycle. A stage of the song put together, before the figures, which follow its kick as
    ///     turned, and the fills, which play over its bars.
    /// </summary>
    internal static SongDraft Turn(SongDecisions song, SongDraft draft)
    {
        var holds = draft.Holds(song);
        var turned = new List<(double Start, double End, int Step, int Index)>();
        // each own appearance's step at each bar, by its phrases, a section's first's kept for its intros
        var first = new Dictionary<int, int[]>();
        foreach (var play in song.Form.Map.Plays.Where(x => x is { IsOwn: true, IsEnding: false }))
        {
            var (section, phrases) = (song.Sections[play.Index], play.Span.Phrases.ToArray());
            if (!section.Turns || phrases.Length < 2 || song.Solos.ContainsKey(play.Index))
                continue;
            int[] bars = [..Enumerable.Range(0, play.Span.BarCount).Select(bar => FeelIn(section.Course, section.TimeFeel, play.Span.PhraseOf(play.Span.Bar(bar).Start), phrases.Length) - section.TimeFeel)];
            first.TryAdd(play.Span.SectionId, bars);
            Add(play.Span, play.Index, bars);
        }

        // an intro's window and a hook intro as the section's first appearance, bar for bar
        foreach (var play in song.Form.Map.Plays.Where(x => x is { IsOwn: false, IsEnding: false } && first.ContainsKey(x.Source.SectionId)))
            Add(play.Span, play.Index, first[play.Source.SectionId]);

        void Add(SectionSpan span, int index, int[] bars)
        {
            for (var bar = 0; bar < Math.Min(span.BarCount, bars.Length); bar++)
            {
                var (start, end) = span.Bar(bar);
                var half = (end - start) / 2;
                if (bars[bar] != 0 && span.Meter.Pulses.Any(x => Math.Abs(x - half) < 1e-9) && !holds.Meets(Hold.Build | Hold.Cut | Hold.Polymeter, start, end)
                    && !turned.Any(x => Math.Abs(x.Start - start) < 1e-9))
                    turned.Add((start, end, bars[bar], index));
            }
        }

        StateTrace.RecordSong(TracePoints.FeelTurns, string.Join(", ", turned.Select(x => $"{x.Start:0.##} {x.Step:+0;-0}")), turned.Select(x => (x.Start, x.Step)).ToImmutableArray());
        if (turned.Count == 0)
            return draft;
        var edits = new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>>();
        foreach (var (track, definition) in song.Tracks.Definitions.Where(x => x.Value is PercussionInstrumentTrack))
            edits[track] = notes => EventTimeline.Create(notes.Duration, notes.SelectMany(note =>
            {
                if (turned.FirstOrDefault(x => Span.Within(note.Position, x.Start, x.End)) is not { End: > 0 } bar)
                    return [note];
                var (from, half) = (note.Position - bar.Start, (bar.End - bar.Start) / 2);
                // slower, the bar's first half stretched over it; quicker, the bar pressed into each half, but the drum keeping time
                return bar.Step > 0
                    ? from < half - 1e-9 ? [note.Value.ToTimelineItem(bar.Start + 2 * from)] : []
                    : song.SectionAt(bar.Index).DrumRoles.GetValueOrDefault(track) == DrumRole.Time
                        ? [note]
                        : (IEnumerable<TimelineItem<StateMap>>)[note.Value.ToTimelineItem(bar.Start + from / 2), note.Value.ToTimelineItem(bar.Start + half + from / 2)];
            }).OrderBy(x => x.Position));
        return draft with { Timeline = draft.Timeline.MapTrackEvents(edits) };
    }

    /// <summary>How a course is shown on the page.</summary>
    public static string LabelOf(SectionCourse course) => course switch
    {
        SectionCourse.Flat => "Flat",
        SectionCourse.Rising => "Rising",
        SectionCourse.Falling => "Falling",
        SectionCourse.RisingFalling => "Rising, then falling",
        _ => throw new ArgumentOutOfRangeException(nameof(course), course, null)
    };

    /// <summary>A section's course, by its form facet, a genre's pool over the songs' flat.</summary>
    public static SectionCourse Draw(IGenerationContext context, double unconventionality, Genre genre) =>
        context.Pick(ByConvention.Weigh(Weights, unconventionality, genre.Pool<SectionCourse>(GenreChoices.Course)));

    /// <summary>
    ///     How high a course is in a phrase, from 0, its lowest, to 1, its highest; none for a flat one, nor in a section of one
    ///     phrase, which has nowhere to go.
    /// </summary>
    /// <param name="phrase">The phrase, from 0.</param>
    /// <param name="phrases">How many phrases the section plays, a cut last one among them.</param>
    public static double? Level(SectionCourse course, int phrase, int phrases)
    {
        if (course == SectionCourse.Flat || phrases < 2)
            return null;
        var along = phrase / (double)(phrases - 1);
        return course switch
        {
            SectionCourse.Rising => along,
            SectionCourse.Falling => 1 - along,
            SectionCourse.RisingFalling => 1 - Math.Abs(2 * along - 1),
            _ => throw new ArgumentOutOfRangeException(nameof(course), course, null)
        };
    }

    /// <summary>The share of the way to its next note a looping part's note sounds where its section's course is lowest; the whole at its highest.</summary>
    public const double Closed = 0.25;

    /// <summary>The shortest a note the gate cuts sounds, in beats, a 32nd, so that a closed gate still sounds its notes.</summary>
    public const double Shortest = 0.125;

    /// <summary>The share of the way to its next note a looping part's note sounds at a level of its course (<see cref="Level" />).</summary>
    public static double Share(double level) => Closed + (1 - Closed) * level;

    /// <summary>
    ///     The loop's gate, the course's first reader: in each of its own appearances, a section's looping parts, its riff, its
    ///     riff's twin, its bass and a chord part breaking its chords, each sound their notes as long as the course has it in
    ///     the phrase, a share of the way to their next note (<see cref="CompositionStateKinds.GateLength" />), the realizer
    ///     cutting them there; but in a solo, whose soloist plays its own, and in a drop's build, where the gate is open, as the
    ///     build rises whatever the course; and elsewhere, an intro or the ending playing a section, the parts' own lengths.
    /// </summary>
    internal static SongDraft Gate(SongDecisions song, SongDraft draft)
    {
        var holds = draft.Holds(song);
        var duration = draft.Timeline.Duration;
        var tracks = draft.Timeline.TrackTimelineMap.ToBuilder();
        var gated = new Dictionary<int, List<TimelineItem<double>>>();
        foreach (var play in song.Form.Map.Plays.Where(x => x is { IsOwn: true, IsEnding: false }))
        {
            var (span, index) = (play.Span, play.Index);
            var course = song.Sections[index].Course;
            var phrases = span.Phrases.ToArray();
            if (!song.Sections[index].Gated || phrases.Length < 2 || song.Solos.ContainsKey(index))
                continue;
            foreach (var (track, map) in tracks)
            {
                if (song.Tracks.Definitions.GetValueOrDefault(track) is not PitchInstrumentTrack { Role: var role })
                    continue;
                var items = gated.TryGetValue(track, out var list) ? list : gated[track] = [];
                foreach (var phrase in phrases)
                foreach (var bar in span.Bars.Where(x => x.Start >= phrase.Start - 1e-9 && x.Start < phrase.End - 1e-9))
                {
                    var loops = role is TrackRole.Riff or TrackRole.RiffTwin or TrackRole.Bass
                                || role.PlaysChords() && Arpeggios.PatternOf(map.GetEffectiveStateMapAt(bar.Start)) is not (ArpeggioPattern.None or ArpeggioPattern.Roll);
                    var share = loops ? holds.Meets(Hold.Build, bar.Start, bar.End) ? 1 : Share(Level(course, phrase.Index, phrases.Length)!.Value) : 0;
                    items.Add(share.ToTimelineItem(bar.Start));
                }
                // the part's own lengths again after it
                items.Add(0.0.ToTimelineItem(span.End));
            }
        }

        foreach (var (track, items) in gated)
        {
            // a later appearance's first bar over the reset at the end of the one before it
            var steps = items.GroupBy(x => Math.Round(x.Position, 6)).Select(x => x.Last()).OrderBy(x => x.Position).ToList();
            tracks[track] = tracks[track].MergeStateTimelineMap(StateTimelineMap.Create(duration, [StateTimeline.Create(duration, CompositionStateKinds.GateLength, steps)]));
        }

        return draft with { Timeline = TrackEventStateTimelineMap.Create(duration, tracks.ToImmutable(), draft.Timeline.CommonStateTimelineMap) };
    }
}

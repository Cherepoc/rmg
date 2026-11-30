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
///     a long section.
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
            if (course == SectionCourse.Flat || phrases.Length < 2 || song.Solos.ContainsKey(index))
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

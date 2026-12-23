using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A line's notes stacked now and then, the band's chord under them, where its instrument plays chords
///     (<see cref="CompositionStateKinds.LineVoices" />): a riff landing on a chord where a section starts, as a guitar hits
///     a power chord with the crash, and a melody leaning on a double stop on every bar's downbeat of a section, as a
///     pianist or a guitarist plays a tune. Neither plainer nor wilder, it does not lean by the song's unconventionality.
/// </summary>
internal static class LineChords
{
    /// <summary>
    ///     How a line stacks: the chance a section does, alike at every end, a genre's option of its own
    ///     (<see cref="GenreChoices.LineChords" />), whether on every bar's downbeat or its first note alone, and how many
    ///     notes, its own and the chord's under it.
    /// </summary>
    public sealed record Way(string Option, ByConvention Chance, bool EveryBar, ImmutableArray<Weighted<int>> Voices);

    /// <summary>The riff, landing on a chord half the time where a section starts, two or three notes.</summary>
    public static Way Riff { get; } = new("riff", new(0.5, 0.5, 0.5), false, [new(0.6, 2), new(0.4, 3)]);

    /// <summary>The melody, in a quarter of its sections, a double stop on every bar's downbeat.</summary>
    public static Way Melody { get; } = new("melody", new(0.25, 0.25, 0.25), true, [new(1, 2)]);

    /// <summary>Where a line stacks its notes in a stretch the song plays as a section, its start or every bar's downbeat.</summary>
    internal static IEnumerable<double> Landings(Play play, Way way) => play.Span.Bars.Take(way.EveryBar ? play.Span.BarCount : 1).Select(x => x.Start);

    /// <summary>
    ///     The instrument a line plays at a place of a stretch the song plays as a section that stacks no notes, one that plays
    ///     no chords; none where it stacks them: a choice point's as it is, and elsewhere the part's own as its line was
    ///     written for it, or what it is planned there.
    /// </summary>
    internal static int? Unstacked(SongDraft draft, int track, PitchInstrumentTrack line, Play play, double position)
    {
        var program = draft.ProgramAt(track, play, position).Program;
        var written = draft.Planned[track][play.Index].At(play, position).Pointed ? program : line.InstrumentCode;
        return !InstrumentRoles.PlaysChords(program) ? program : !InstrumentRoles.PlaysChords(written) ? written : null;
    }

    /// <summary>The song with a line's notes stacked as it stacks them, each section drawing from a sequence of its own.</summary>
    /// <param name="streams">A section's sequence, by its place among the song's sections.</param>
    /// <param name="melody">The song's melody facet, which the chance is read at.</param>
    /// <param name="decide">
    ///     Whether an appearance stacks, by its place, as the editor sets it in place of what it drew (<see cref="SongSets.LineChords" />),
    ///     told whether the stretch is the appearance's own, which records it, and what it drew; asked of each own stretch with
    ///     nothing drawn where the line's instrument plays no chords, nor any a choice point gives it, or the song has no line.
    /// </param>
    /// <param name="stacks">Whether the line plays chords at a place of a stretch the song plays as a section (<see cref="Stacks" />), landing on one only there.</param>
    public static TrackEventStateTimelineMap<StateMap> Apply(
        TrackEventStateTimelineMap<StateMap> song,
        int lineTrack,
        PitchInstrumentTrack line,
        SongMap map,
        Func<int, IGenerationContext> streams,
        Way way,
        Genre genre,
        double melody,
        Func<int, bool, bool, bool> decide,
        Func<Play, double, bool> stacks
    )
    {
        var plays = map.Plays.Where(x => !x.IsEnding).ToArray();
        if (!InstrumentRoles.PlaysChords(line.InstrumentCode) && !plays.Any(x => Landings(x, way).Any(at => stacks(x, at))) || !song.TrackTimelineMap.ContainsKey(lineTrack))
        {
            foreach (var play in plays.Where(x => x.IsOwn))
                decide(play.Index, true, false);
            return song;
        }

        // the places a line stacks on, a section's start or every bar's downbeat, and how many notes it stacks there
        var landings = new Dictionary<double, int>();
        // the sections and an intro that plays as one, as its source, not the ending's final chord
        foreach (var play in plays)
        {
            var (index, own) = (play.Index, play.IsOwn);
            var context = streams(index);
            var drawn = context.TestProbability(way.Chance.At(melody, genre.Chance(GenreChoices.LineChords, way.Option)));
            var voices = context.Pick(way.Voices);
            if (!decide(index, own, drawn))
                continue;
            foreach (var at in Landings(play, way).Where(x => stacks(play, x)))
                landings[Math.Round(at, 6)] = voices;
        }

        return song.MapTrackEvents(new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>>
        {
            [lineTrack] = notes => EventTimeline.Create(notes.Duration, notes.Select(x => landings.TryGetValue(Math.Round(x.Position, 6), out var voices)
                ? x.Value.With(CompositionStateKinds.LineVoices, voices).ToTimelineItem(x.Position)
                : x))
        });
    }
}

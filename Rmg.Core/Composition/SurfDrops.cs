using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A surf drop, a stage of the song after its notes are placed (<see cref="SongStages" />): a guitar's last bar before a
///     louder section played as a tremolo-picked, palm-muted slide down the neck onto the section's first note, swelling.
/// </summary>
internal static class SurfDrops
{
    /// <summary>The chance a lift into a louder section takes a surf drop, by the next section's form facet: a genre's alone, Surf rock's.</summary>
    public static ByConvention Chance { get; } = new(0, 0, 0);

    /// <summary>How far above its landing a drop starts at most, in semitones, an octave down the neck; a bar too short for it a semitone a stroke.</summary>
    public const int Fall = 12;

    /// <summary>How much softer a drop starts than the note before it and how much louder it ends, as a velocity sum, a swell into the section.</summary>
    public const double FromSofter = 0.2, ToLouder = 0.1;

    /// <summary>What a drop keeps out of: stop time, a drum solo, a solo, a build into a drop and a cut.</summary>
    internal const Hold KeepsOutOf = Hold.Stop | Hold.DrumSolo | Hold.Solo | Hold.Build | Hold.Cut;

    /// <summary>
    ///     Whether each appearance after the first is dropped into, should a lift into it be louder, from a sequence of its own
    ///     by its appearance, drawn for every one, by its section's form facet, a genre's (<see cref="SongDecisions.SurfDrops" />).
    /// </summary>
    internal static ImmutableArray<bool> Drops(SongDecisions song) =>
    [
        ..song.Form.Map.Sections.Select((x, i) => i > 0 && song.AppearanceStream(SongStream.SurfDrops, i)
            .TestProbability(Chance.At(song.SectionOf(x.SectionId).Facets[Facet.Form], song.Genre.Chance(GenreChoices.SurfDrop, "lifts"))))
    ];

    /// <summary>
    ///     The song with a surf drop into every louder section that draws one, from a sequence of its own by the section's
    ///     appearance, drawn for every one: the riff's guitar, or the melody's where no riff plays a guitar there, its notes in
    ///     the bar before taken out and its 16ths there sliding down by semitones from an octave above the next section's first
    ///     note, or as far as a bar too short for it reaches a semitone a 16th, to a semitone above it; a part doubling its line
    ///     there resting under the slide, as it no longer has the line to double.
    /// </summary>
    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var notes = SongStages.NotesOf(draft);
        var holds = draft.Holds(song);
        var sections = song.Form.Map.Sections;
        // the parts a drop may be played on, the riff's before the melody's
        int[] candidates = [..new[] { TrackRole.Riff, TrackRole.Melody }.SelectMany(role => song.Playing.Where(x => x.Value == role).Select(x => x.Key)).Where(notes.ContainsKey)];
        var result = notes.ToBuilder();
        for (var i = 1; i < sections.Length; i++)
        {
            if (!song.SurfDrops[i] || !song.LiftsInto(i - 1))
                continue;
            var (from, to) = sections[i - 1].Bar(sections[i - 1].BarCount - 1);
            // the section's first note on a part's first beat, where it plays it on a guitar, the instrument it plays there
            // and not its track's own
            TimelineItem<RealizedNote>? LandingOf(int track) =>
                result[track].FirstOrDefault(x => x.Position >= to - 1e-9) is { Value: not null } first && first.Position <= to + 1e-6 ? first : null;
            bool OnGuitar(int track, TimelineItem<RealizedNote> note) =>
                InstrumentTraits.IsGuitar(InstrumentsOverTime.ProgramOf(note.Value.State, ((PitchInstrumentTrack)song.Tracks.Definitions[track]).InstrumentCode));
            // the first part that plays the landing on a guitar, never in a stretch it keeps out of
            if (candidates.Select(x => (Track: x, Landing: LandingOf(x))).FirstOrDefault(x => x.Landing is { } found && OnGuitar(x.Track, found)) is not { Landing: { } landing } chosen
                || holds.Meets(KeepsOutOf, from, to))
                continue;
            var track = chosen.Track;
            var timeline = result[track];
            // struck as the guitar plays the section it drops out of, its last note there, or as the landing where it rests
            // through it
            var before = timeline.LastOrDefault(x => x.Position < from - 1e-9 && x.Position >= sections[i - 1].Start - 1e-9) is { Value: not null } last ? last : landing;
            var strokes = (int)Math.Round((to - from) * 4);
            var fall = Math.Min(Fall, strokes);
            var slide = Enumerable.Range(0, strokes).Select(k =>
            {
                var share = strokes == 1 ? 1 : k / (double)(strokes - 1);
                var pitch = landing.Value.Pitches.Max() + fall - (int)Math.Round((fall - 1) * share);
                // the note before's instrument and sends, never its ornament or its slur, which every stroke would play
                var state = before.Value.State.Except([CompositionStateKinds.Ornament, CompositionStateKinds.OrnamentStep, CompositionStateKinds.Legato]).With(CompositionStateKinds.PalmMute, 1);
                return new RealizedNote([pitch], 0, 0.25, state).WithVelocity(before.Value.Velocity - FromSofter + (FromSofter + ToLouder) * share).ToTimelineItem(from + k * 0.25);
            });
            result[track] = EventTimeline.Create(timeline.Duration, timeline.Cleared(from, to).Concat(slide).OrderBy(x => x.Position));
            // a part doubling the dropped line there, a bass with the riff or its twin, its copied notes there given up, so that it
            // does not play the bar the slide replaced
            var copied = (int)song.Playing[track] + 1;
            foreach (var other in result.Keys.Where(x => x != track).ToArray())
                if (result[other].Any(x => x.IsWithin(from, to) && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == copied))
                    result[other] = EventTimeline.Create(result[other].Duration, result[other].Where(x => !(x.IsWithin(from, to) && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == copied)));
            StateTrace.RecordSong(TracePoints.SurfDrop, $"{from}-{to}", (from, to));
        }

        return draft with { Notes = result.ToImmutable() };
    }
}

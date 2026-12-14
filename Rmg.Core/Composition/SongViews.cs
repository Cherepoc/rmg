using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A song as a map shows it (<see cref="SongView" />), from what its generation decided, as its trace records it, and
///     from the song as it plays; it decides nothing of its own, so viewing a song leaves it as it is.
/// </summary>
public static class SongViews
{
    /// <summary>A song viewed, from its rendering and the trace its generation recorded, with explains off (<see cref="StateTrace.Start" />).</summary>
    public static SongView Make(Song song, RenderedSong rendered, IReadOnlyList<StateTraceEntry> trace)
    {
        var map = song.Map!;
        var structure = (SongStructure)trace.First(x => x.Point == TracePoints.SongForm).Value!;
        // each appearance by what it is, its section's appearance in the form drawn and its copy
        var identities = (ImmutableArray<(int Ordinal, int Copy)>)trace.First(x => x.Point == TracePoints.AppearanceIdentities).Value!;
        var (lean, hasTarget) = ((double, bool))trace.First(x => x.Point == TracePoints.PlaysLean).Value!;
        var energies = trace.Where(x => x.Point == TracePoints.AppearanceEnergy).Select(x => ((int Index, double Energy))x.Value!).ToDictionary(x => x.Index, x => x.Energy);
        var roles = song.TrackDefinitions.ToDictionary(x => x.Key, x => x.Value.Role);
        // every part's bar patterns, by its section, the riff's twin playing the riff's, which it draws as
        var letters = trace.Where(x => x.Point == TracePoints.BarLetters).ToDictionary(
            x => (x.Section, Role: x.Track == FillGenerator.DrumsTrace ? TrackRole.Drum : roles[x.Track]), x => (ImmutableArray<int>)x.Value!);
        ImmutableArray<int>? LettersOf(int section, TrackRole role) =>
            letters.TryGetValue((section, role == TrackRole.RiffTwin ? TrackRole.Riff : role), out var found) ? found : null;
        // each part's feel in each section, a drum role's its first drum's, each player's figure and each chords part's arpeggio
        var chosen = trace.Where(x => x.Point == TracePoints.PartFeel).OrderBy(x => x.Track).Select(x => (x.Section, Chosen: ((string, string))x.Value!))
            .Concat(trace.Where(x => x.Point == TracePoints.Figures).SelectMany(x => ((ImmutableDictionary<FigurePlayer, string>)x.Value!).Select(f => (x.Section, Chosen: (GenreChoices.Figures[f.Key].Name, f.Value)))))
            .Concat(trace.Where(x => x.Point == TracePoints.Arpeggio && GenreChoices.PartArpeggios.ContainsKey(roles[x.Track]))
                .Select(x => (x.Section, Chosen: (GenreChoices.PartArpeggios[roles[x.Track]].Name, GenreChoices.Name(((ArpeggioPattern)x.Value!).ToString())))))
            .GroupBy(x => x.Section).ToDictionary(x => x.Key, x => x.Select(e => e.Chosen).DistinctBy(e => e.Item1).ToImmutableDictionary(e => e.Item1, e => e.Item2));
        var notes = song.Notes!.Where(x => roles.ContainsKey(x.Key)).Select(x => (Role: roles[x.Key], Positions: x.Value.Select(n => n.Position).ToArray())).ToArray();

        // every bar's start, the intro's in the song's first meter, each section's in its own, and the ending's in the last's
        var bars = new List<double>();
        for (var at = 0.0; at < map.Origin - 1e-9; at += map.Meter.BarDuration)
            bars.Add(at);
        var firstBars = new List<int>();
        foreach (var span in map.Sections)
        {
            firstBars.Add(bars.Count);
            bars.AddRange(span.Bars.Select(x => x.Start));
        }
        var last = map.Sections.IsEmpty ? map.Meter : map.Sections[^1].Meter;
        for (var at = map.Ending.Start; at < map.Ending.Start + map.Ending.Duration - 1e-9; at += last.BarDuration)
            bars.Add(at);

        // the parts each appearance plays, those with a note in it, and those it rests, whose notes there are another's, a
        // fill into the next section
        ImmutableArray<ImmutableArray<TrackRole>> playing = [..map.Sections.Select(span => notes.Where(x => x.Positions.Any(span.IsWithin)).Select(x => x.Role).Distinct().Order().ToImmutableArray())];
        var resting = trace.Where(x => x.Point == TracePoints.Arrangement).Select(x => (ImmutableHashSet<TrackRole>)x.Value!).ToArray();
        ImmutableArray<AppearanceView> appearances =
        [
            ..map.Sections.Select((span, index) => new AppearanceView(
                structure.KeyOf(span.SectionId).Value,
                span.SectionId,
                structure.Roles[span.SectionId],
                identities[index].Ordinal,
                identities[index].Copy,
                rendered.SecondsAt(span.Start),
                rendered.SecondsAt(span.End),
                firstBars[index],
                span.BarCount,
                energies[index],
                Math.Max(1, (int)Math.Round(span.Duration / span.Meter.PatternDuration)),
                playing[index],
                // the letters of the parts it plays and does not rest, so that a part resting there offers no pattern to take
                playing[index].Where(x => !resting[index].Contains(x) && LettersOf(span.SectionId, x) is not null).ToImmutableDictionary(x => x,
                    x => LettersOf(span.SectionId, x)!.Value is var pattern ? [..Enumerable.Range(0, span.BarCount).Select(bar => pattern[bar % pattern.Length])] : ImmutableArray<int>.Empty),
                chosen.GetValueOrDefault(span.SectionId) ?? ImmutableDictionary<string, string>.Empty
            ))
        ];
        return new SongView(
            structure,
            new IntroView(map.Intro.Kind, 0, rendered.SecondsAt(map.Origin)),
            appearances,
            new EndingView(map.Ending.Kind, rendered.SecondsAt(map.Ending.Start), rendered.SecondsAt(map.Ending.Start + map.Ending.Duration)),
            [..bars.Select(rendered.SecondsAt)],
            rendered.Seconds,
            lean,
            hasTarget,
            song.Edits ?? SongEdits.None,
            (ImmutableDictionary<string, ImmutableDictionary<string, double>>)trace.First(x => x.Point == TracePoints.PartRhythms).Value!
        );
    }
}

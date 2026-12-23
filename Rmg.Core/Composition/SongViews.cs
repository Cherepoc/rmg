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
    /// <summary>
    ///     Where every bar of a song starts, in beats, the intro's in the song's first meter, each section's in its own, and the
    ///     ending's in the last's, and each section's first among them.
    /// </summary>
    internal static (List<double> Bars, List<int> FirstBars) BarsOf(SongMap map)
    {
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
        return (bars, firstBars);
    }

    /// <summary>
    ///     A song viewed, from its rendering and the trace its generation recorded, with explains off (<see cref="StateTrace.Start" />):
    ///     its entries, and its appearances' own variants' (<see cref="StateTrace.VariantEntries" />), which such an appearance is
    ///     shown by, as it plays them.
    /// </summary>
    public static SongView Make(Song song, RenderedSong rendered, IReadOnlyList<StateTraceEntry> trace, IReadOnlyList<StateTraceEntry> variantTrace)
    {
        var map = song.Map!;
        var offers = song.Offers ?? throw new ArgumentException("A song viewed is a generated one, with what its sections may be set.", nameof(song));
        var structure = (SongStructure)trace.First(x => x.Point == TracePoints.SongForm).Value!;
        // each appearance by what it is, its section's appearance in the form drawn and its copy
        var identities = (ImmutableArray<(int Ordinal, int Copy)>)trace.First(x => x.Point == TracePoints.AppearanceIdentities).Value!;
        var (lean, hasTarget) = ((double, bool))trace.First(x => x.Point == TracePoints.PlaysLean).Value!;
        var energies = trace.Where(x => x.Point == TracePoints.AppearanceEnergy).Select(x => ((int Index, double Energy))x.Value!).ToDictionary(x => x.Index, x => x.Energy);
        var roles = song.TrackDefinitions.ToDictionary(x => x.Key, x => x.Value.Role);
        // the entries an appearance plays by: its own variant's where it has one, else its section's
        var variants = ((ImmutableArray<int>)trace.First(x => x.Point == TracePoints.Variants).Value!).ToHashSet();
        IEnumerable<StateTraceEntry> EntriesOf(int index) =>
            variants.Contains(index) ? variantTrace.Where(x => x.Appearance == index) : trace.Where(x => x.Section == map.Sections[index].SectionId);
        // every part's bar patterns in an appearance, the riff's twin playing the riff's, which it draws as
        ImmutableDictionary<TrackRole, ImmutableArray<int>> LettersIn(int index) => EntriesOf(index).Where(x => x.Point == TracePoints.BarLetters)
            .ToImmutableDictionary(x => x.Track == FillGenerator.DrumsTrace ? TrackRole.Drum : roles[x.Track], x => (ImmutableArray<int>)x.Value!);
        static ImmutableArray<int>? LettersOf(ImmutableDictionary<TrackRole, ImmutableArray<int>> letters, TrackRole role) =>
            letters.TryGetValue(role == TrackRole.RiffTwin ? TrackRole.Riff : role, out var found) ? found : null;
        // each part's feel in an appearance, a drum role's its first drum's, each player's figure and each chords part's arpeggio
        ImmutableDictionary<string, string> ChosenIn(int index)
        {
            var entries = EntriesOf(index).ToArray();
            return entries.Where(x => x.Point == TracePoints.PartFeel).OrderBy(x => x.Track).Select(x => ((string, string))x.Value!)
                .Concat(entries.Where(x => x.Point == TracePoints.Figures).SelectMany(x => ((ImmutableDictionary<FigurePlayer, string>)x.Value!).Select(f => (GenreChoices.Figures[f.Key].Name, f.Value))))
                .Concat(entries.Where(x => x.Point == TracePoints.Arpeggio && GenreChoices.PartArpeggios.ContainsKey(roles[x.Track]))
                    .Select(x => (GenreChoices.PartArpeggios[roles[x.Track]].Name, GenreChoices.Name(((ArpeggioPattern)x.Value!).ToString()))))
                .DistinctBy(e => e.Item1).ToImmutableDictionary(e => e.Item1, e => e.Item2);
        }
        // what it drew of each value the editor may set and what it plays: those decided where its section, or its variant, is
        // made, those set for every appearance only, decided for its section before any is made, which a variant makes no
        // more (Settable.EveryAppearanceOnly), and those decided for it alone, in the appearance or a stage, in whichever trace
        // they were recorded, over them
        var values = trace.Concat(variantTrace).Where(x => x.Point == TracePoints.SectionValue).Select(x => (Entry: x, Value: (SectionValueTrace)x.Value!)).ToArray();
        ImmutableDictionary<string, SectionValueView> ValuesIn(int index)
        {
            var own = EntriesOf(index).ToHashSet(ReferenceEqualityComparer.Instance);
            bool Section((StateTraceEntry Entry, SectionValueTrace Value) x) => own.Contains(x.Entry)
                                                                                || x.Entry.Appearance is null && x.Entry.Section == map.Sections[index].SectionId
                                                                                                              && SongSets.Settable.TryGetValue(x.Value.Choice, out var entry) && entry.EveryAppearanceOnly;
            return values.Where(x => x.Value.Appearance is null ? Section(x) : x.Value.Appearance == index).OrderBy(x => x.Value.Appearance is not null)
                .Select(x => x.Value).GroupBy(x => x.Option is { } option ? $"{x.Choice}.{option}" : x.Choice)
                .ToImmutableDictionary(x => x.Key, x => new SectionValueView(x.Last().Drawn, x.Last().Used) { Own = x.Last().Own });
        }
        var notes = song.Notes!.Where(x => roles.ContainsKey(x.Key)).Select(x => (Role: roles[x.Key], Positions: x.Value.Select(n => n.Position).ToArray())).ToArray();

        var (bars, firstBars) = BarsOf(map);

        // the parts each appearance plays, those with a note in it, and those it rests, whose notes there are another's, a
        // fill into the next section
        ImmutableArray<ImmutableArray<TrackRole>> playing = [..map.Sections.Select(span => notes.Where(x => x.Positions.Any(span.IsWithin)).Select(x => x.Role).Distinct().Order().ToImmutableArray())];
        var resting = trace.Where(x => x.Point == TracePoints.Arrangement).Select(x => (ImmutableHashSet<TrackRole>)x.Value!).ToArray();
        var letters = Enumerable.Range(0, map.Sections.Length).Select(LettersIn).ToArray();
        // the drums' fill into each appearance, the one whose line is its start, where it plays, in the bar it starts in; none
        // where the drums mark the form, whose marks replace their fills
        var marks = (DrumJob)trace.First(x => x.Point == TracePoints.DrumJob).Value! == DrumJob.Marks;
        FillDecision[] fills = marks ? [] : [..trace.Concat(variantTrace).Where(x => x.Point == TracePoints.FillDecision).Select(x => (FillDecision)x.Value!).Where(x => x.Span > 0)];
        FillView? FillInto(SectionSpan span) => fills.FirstOrDefault(x => Math.Abs(x.Line - span.Start) < 1e-6) is { } fill
            ? new FillView(bars.FindLastIndex(x => x <= fill.Line - fill.Span + 1e-9), rendered.SecondsAt(fill.Line - fill.Span), rendered.SecondsAt(fill.Line))
            : null;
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
                playing[index].Where(x => !resting[index].Contains(x) && LettersOf(letters[index], x) is not null).ToImmutableDictionary(x => x,
                    x => LettersOf(letters[index], x)!.Value is var pattern ? [..Enumerable.Range(0, span.BarCount).Select(bar => pattern[bar % pattern.Length])] : ImmutableArray<int>.Empty),
                ChosenIn(index),
                ValuesIn(index),
                FillInto(span),
                offers.Appearances[index]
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
            (ImmutableDictionary<string, ImmutableDictionary<string, double>>)trace.First(x => x.Point == TracePoints.PartRhythms).Value!,
            offers.Genre,
            LaneViews.Of(song, rendered, bars)
        );
    }
}

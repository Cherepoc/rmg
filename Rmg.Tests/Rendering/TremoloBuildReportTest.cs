using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Rendering;

/// <summary>A line's last bar before a louder section picked faster and faster into it, or a drop's build bars on the roll's grid (<see cref="ArticulationChoice.BuildFrom" />).</summary>
public sealed class TremoloBuildReportTest
{
    /// <summary>A genre's songs' appearances followed by another, the parts building into the next, and a build's strokes a second in each quarter of its bar.</summary>
    [Test]
    [Explicit]
    [Arguments("postRock")]
    [Arguments("surf")]
    [Arguments("blackMetal")]
    public async Task Report(string genre)
    {
        var (lifts, builds) = (0, 0);
        var rates = Enumerable.Range(0, 4).Select(_ => new List<double>()).ToArray();
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre)))))
        {
            lifts += song.Map.Sections.Length - 1;
            builds += song.Trace.Count(x => x.Point == TracePoints.TremoloBuild);
            foreach (var (_, timeline) in song.Song.Notes!)
            {
                var strokes = timeline.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Articulation).Value.BuildFrom > 0
                                                  && x.Value.State.GetStateValue(CompositionStateKinds.Picked) > 0).ToArray();
                foreach (var (a, b) in strokes.Zip(strokes.Skip(1)).Where(x => x.Second.Value.State.GetStateValue(CompositionStateKinds.Picked) == x.First.Value.State.GetStateValue(CompositionStateKinds.Picked) + 1))
                {
                    var place = song.Map.PlaceOf(a.Position);
                    rates[Math.Min(3, (int)Math.Floor(place.Beat / (place.Meter.BarDuration / 4) + 1e-9))].Add(1 / (song.Rendered.SecondsAt(b.Position) - song.Rendered.SecondsAt(a.Position)));
                }
            }
        }

        Console.WriteLine($"{genre}: {lifts} appearances followed by another, {builds} parts building into the next; strokes a second by quarter: {string.Join(", ", rates.Select(x => x.Count == 0 ? "-" : $"{x.Order().ElementAt(x.Count / 2):F1} ({x.Count})"))}");
        await Task.CompletedTask;
    }

    /// <summary>
    ///     A dropping genre's 64 songs with its tremolo build and the same songs without it: its drops, silent and filtered
    ///     apart, and how many a part stutters into over the build's bars, the parts that do, by role, and the builds into a
    ///     lift that does not drop, in the last bar.
    /// </summary>
    [Test]
    [Explicit]
    [Arguments("trance")]
    [Arguments("psytrance")]
    [Arguments("electronic")]
    [Arguments("techno")]
    [Arguments("dnb")]
    public async Task DropBuilds(string genre)
    {
        foreach (var (label, preset) in new[] { ("on", GenrePresets.Genre(genre)), ("off", Without(genre)) })
        {
            var (silent, filtered, stutteredSilent, stutteredFiltered, lastBars) = (0, 0, 0, 0, 0);
            var roles = new Dictionary<TrackRole, int>();
            foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: preset))))
            {
                foreach (var entry in song.Trace.Where(x => x.Point is TracePoints.Drop or TracePoints.FilteredDrop))
                {
                    var drop = (double)entry.Value!;
                    var isSilent = entry.Point == TracePoints.Drop;
                    if (isSilent) silent++;
                    else filtered++;
                    var stutters = song.Song.Notes!.Where(x => x.Value.Any(n => StuttersInto(song, n, drop))).ToArray();
                    if (stutters.Length > 0 && isSilent) stutteredSilent++;
                    if (stutters.Length > 0 && !isSilent) stutteredFiltered++;
                    foreach (var (track, _) in stutters)
                        roles[song.Song.TrackDefinitions[track].Role] = roles.GetValueOrDefault(song.Song.TrackDefinitions[track].Role) + 1;
                }

                lastBars += song.Song.Notes!.Sum(x => x.Value.Where(n => n.Value.State.GetStateValue(CompositionStateKinds.Articulation).Value is { BuildFrom: > 0, BuildTo: 0 }
                                                                         && n.Value.State.GetStateValue(CompositionStateKinds.Picked) == 1)
                    .Select(n => song.Map.PlayingAt(n.Position)?.Index).Distinct().Count());
            }

            Console.WriteLine($"{genre} {label}: {silent} silent drops, {stutteredSilent} stuttered into ({(silent > 0 ? stutteredSilent / (double)silent : 0):P0}); {filtered} filtered, {stutteredFiltered} ({(filtered > 0 ? stutteredFiltered / (double)filtered : 0):P0}); "
                              + $"parts stuttering {string.Join(", ", roles.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}"))}; part-appearances building in a last bar {lastBars}");
        }

        await Task.CompletedTask;
    }

    /// <summary>A genre's preset without its tremolo build, its other articulations its own; a preset naming no articulation fails.</summary>
    internal static Genre Without(string preset)
    {
        var genre = GenrePresets.Genre(preset);
        var own = genre.Choices[GenreChoices.Articulation.Name];
        return genre with { Choices = genre.Choices.SetItem(GenreChoices.Articulation.Name, own.SetItem("tremoloBuild", new ByConvention(0, 0, 0))) };
    }

    /// <summary>Whether a note is a stroke of a build stuttering into a drop: picked, its build reaching the drop's bar before.</summary>
    internal static bool StuttersInto(CorpusSong song, Rmg.Core.Events.TimelineItem<RealizedNote> note, double drop) =>
        note.Value.State.GetStateValue(CompositionStateKinds.Articulation).Value.BuildTo is var to and > 0
        && Math.Abs(to + song.Map.BarBefore(drop) - drop) < 1e-6 && note.Value.State.GetStateValue(CompositionStateKinds.Picked) > 0;
}

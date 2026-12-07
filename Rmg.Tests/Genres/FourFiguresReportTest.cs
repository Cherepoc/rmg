using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Songs;

namespace Rmg.Tests.Genres;

/// <summary>
///     Four to the bar, the double skank, the strum and the dembow (<see cref="Figures" />) in the presets that name them,
///     on the same songs with the figure and without it: how many of a genre's sections play it, how loud they are against
///     the others, and how long the chords' notes there are.
/// </summary>
public sealed class FourFiguresReportTest
{
    /// <summary>Each figure by the player whose pool names it, and the presets naming it.</summary>
    private static readonly (FigurePlayer Player, string Figure, string[] Genres)[] Measured =
    [
        (FigurePlayer.Chords, "fourToTheBar", ["jazz", "soul", "blues", "country"]),
        (FigurePlayer.Chords, "doubleSkank", ["reggae", "dub"]),
        (FigurePlayer.Ground, "dembow", ["latin", "reggae", "dub", "hipHop", "trap"]),
        (FigurePlayer.Chords, "strum", ["pop", "ballad", "folk", "country", "lyrical", "celtic", "rock", "blues"]),
        (FigurePlayer.Chords, "scratch", ["funk", "disco"])
    ];

    /// <summary>A preset with an option of a choice left out, its others as they are.</summary>
    private static Genre Dropping(string id, GenreChoice choice, string option)
    {
        var genre = GenrePresets.Genre(id);
        return genre with { Choices = genre.Choices.SetItem(choice.Name, genre.Choices[choice.Name].Remove(option)) };
    }

    /// <summary>Every section a song plays, with its energy, whether its player plays the figure, and its chords' notes' mean length in beats there.</summary>
    private static (double Energy, bool Plays, double Length)[] Sections(CorpusSong song, FigurePlayer player, string figure)
    {
        var energies = song.Trace.Where(x => x.Point == TracePoints.SectionEnergy).ToDictionary(x => x.Section, x => ((SectionEnergyTrace)x.Value!).Energy);
        var figures = song.Trace.Where(x => x.Point == TracePoints.Figures).ToDictionary(x => x.Section, x => (ImmutableDictionary<FigurePlayer, string>)x.Value!);
        var chords = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Chords));
        return
        [
            ..song.Map.Sections.GroupBy(x => x.SectionId).Select(x => x.First()).Select(span => (energies[span.SectionId],
                figures.GetValueOrDefault(span.SectionId)?.GetValueOrDefault(player) == figure,
                chords?.Where(x => x.IsWithin(span.Start, span.End)).Select(x => x.Value.Duration).DefaultIfEmpty(double.NaN).Average() ?? double.NaN))
        ];
    }

    private static string Share(int count, int of) => $"{count / (double)Math.Max(1, of):P1}";

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var (player, figure, genres) in Measured)
        foreach (var genre in genres)
        {
            var choice = GenreChoices.Figures[player];
            var (on, off) = (GenrePresets.Genre(genre), Dropping(genre, choice, figure));
            var songs = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => (
                On: Sections(TestCorpus.Get(seed, new SongOverrides(Genre: on)), player, figure),
                Off: Sections(TestCorpus.Get(seed, new SongOverrides(Genre: off)), player, figure)));
            var (all, without) = (songs.SelectMany(x => x.On).ToArray(), songs.SelectMany(x => x.Off).ToArray());
            var playing = all.Where(x => x.Plays).ToArray();
            double Length(IEnumerable<(double Energy, bool Plays, double Length)> x) => x.Select(y => y.Length).Where(y => !double.IsNaN(y)).DefaultIfEmpty(double.NaN).Average();
            Console.WriteLine($"{figure} in {genre}: {Share(playing.Length, all.Length)} of {all.Length} sections, in {songs.Count(x => x.On.Any(y => y.Plays))} of 64 songs; without it {Share(without.Count(x => x.Plays), without.Length)}; " +
                              $"energy {playing.Select(x => x.Energy).DefaultIfEmpty(double.NaN).Average():F2} against {all.Where(x => !x.Plays).Average(x => x.Energy):F2}; " +
                              $"the chords' notes {Length(playing):F2} beats against {Length(all.Where(x => !x.Plays)):F2}");
        }

        await Task.CompletedTask;
    }
}

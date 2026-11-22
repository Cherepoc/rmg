using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Songs;

namespace Rmg.Tests.Genres;

/// <summary>
///     The cáscara and the d-beat (<see cref="Figures" />) in the presets that name them, on the same songs with the
///     figure and without it: how many sections play it, what it takes the place of, how loud its sections are; and the
///     timbale keeping time, on its shell in the quieter sections and its bell in the louder (<see cref="DrumStrokes" />).
/// </summary>
public sealed class CascaraAndDBeatReportTest
{
    /// <summary>A preset with an option of a choice left out, its others as they are.</summary>
    private static Genre Dropping(string id, GenreChoice choice, params string[] options)
    {
        var genre = GenrePresets.Genre(id);
        return genre with { Choices = genre.Choices.SetItem(choice.Name, genre.Choices[choice.Name].RemoveRange(options)) };
    }

    /// <summary>Every section a song plays in four, but a calm one, with its energy and its figures.</summary>
    private static (double Energy, ImmutableDictionary<FigurePlayer, string> Figures)[] Sections(CorpusSong song)
    {
        var energies = song.Trace.Where(x => x.Point == TracePoints.SectionEnergy).ToDictionary(x => x.Section, x => ((SectionEnergyTrace)x.Value!).Energy);
        var figures = song.Trace.Where(x => x.Point == TracePoints.Figures).ToDictionary(x => x.Section, x => (ImmutableDictionary<FigurePlayer, string>)x.Value!);
        return [..song.Map.Sections.Where(x => x.Meter.Sixteenths == 16).Select(x => x.SectionId).Distinct().Select(id => (energies[id], figures.GetValueOrDefault(id, ImmutableDictionary<FigurePlayer, string>.Empty)))];
    }

    private static string Share(int count, int of) => $"{count / (double)Math.Max(1, of):P1}";

    [Test]
    [Explicit]
    public async Task ReportCascara()
    {
        var time = GenreChoices.Figures[FigurePlayer.Time];
        foreach (var genre in new[] { "latin", "disco" })
        {
            var (on, off) = (GenrePresets.Genre(genre), Dropping(genre, time, "cascara32", "cascara23"));
            var songs = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => (On: Sections(TestCorpus.Get(seed, new SongOverrides(Genre: on))), Off: Sections(TestCorpus.Get(seed, new SongOverrides(Genre: off)))));
            int Playing((double Energy, ImmutableDictionary<FigurePlayer, string> Figures)[] sections) =>
                sections.Count(x => Figures.Of(FigurePlayer.Time, x.Figures.GetValueOrDefault(FigurePlayer.Time) ?? "") is { Over: not null });
            var (sectionsOn, sectionsOff) = (songs.Sum(x => x.On.Length), songs.Sum(x => x.Off.Length));
            var withClave = songs.SelectMany(x => x.On).Where(x => x.Figures.ContainsKey(FigurePlayer.Claves)).ToArray();
            Console.WriteLine($"{genre}: the cáscara in {Share(songs.Sum(x => Playing(x.On)), sectionsOn)} of {sectionsOn} sections in four, in {songs.Count(x => Playing(x.On) > 0)} of 64 songs; " +
                              $"without it {Share(songs.Sum(x => Playing(x.Off)), sectionsOff)}; of the sections playing a clave, {Share(Playing(withClave), withClave.Length)} over it");
        }

        // the drums carrying it in Latin, their bars of it, and the timbale keeping time on its shell or its bell by the
        // section's energy
        var timbale = DrumGroups.GetTrackNumber(DrumDefinitions.Timbale);
        var carried = TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
        {
            var song = TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("latin")));
            var energies = song.Trace.Where(x => x.Point == TracePoints.SectionEnergy).ToDictionary(x => x.Section, x => ((SectionEnergyTrace)x.Value!).Energy);
            var kits = song.Trace.Where(x => x.Point == TracePoints.Kit).ToDictionary(x => x.Section, x => (SectionKit)x.Value!);
            var cascaras = song.Trace.Where(x => x.Point == TracePoints.Figures)
                .Select(x => (x.Section, Figure: Figures.Of(FigurePlayer.Time, ((ImmutableDictionary<FigurePlayer, string>)x.Value!).GetValueOrDefault(FigurePlayer.Time) ?? "")))
                .Where(x => x.Figure is { Over: not null }).ToDictionary(x => x.Section, x => x.Figure!);
            return song.Map.Sections.Where(x => cascaras.ContainsKey(x.SectionId)).SelectMany(span => span.Bars.SelectMany(bar => song.Song.Notes!.Where(x => song.IsDrum(x.Key))
                    .Select(x => (Track: x.Key, At: x.Value.Where(n => n.Position >= bar.Start - 1e-9 && n.Position < bar.End - 1e-9).ToArray()))
                    .Where(x => x.At.Length > 0 && x.At.All(n => cascaras[span.SectionId].Onsets.Contains((int)Math.Round((n.Position - bar.Start) * 4))) && x.At.Length >= 8)
                    .Select(x => (song.Seed, Drum: DrumGroups.GetDrum(x.Track).Name, Energy: energies[span.SectionId],
                        Time: kits[span.SectionId].Roles.GetValueOrDefault(DrumDefinitions.Timbale) == DrumRole.Time, Codes: x.At.Select(n => n.Value.Pitches[0]).ToArray()))))
                .ToArray();
        }).SelectMany(x => x).ToArray();
        Console.WriteLine($"latin: the cáscara's {carried.Length} bars by drum: " + string.Join(", ", carried.GroupBy(x => x.Drum).OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {Share(x.Count(), carried.Length)}")));
        var onTimbale = carried.Where(x => x.Drum == DrumDefinitions.Timbale.Name).ToArray();
        if (onTimbale.Length > 0)
        {
            var median = onTimbale.Select(x => x.Energy).Order().ElementAt(onTimbale.Length / 2);
            foreach (var (half, bars) in new[] { ("quieter", onTimbale.Where(x => x.Energy < median).ToArray()), ("louder", onTimbale.Where(x => x.Energy >= median).ToArray()) })
                Console.WriteLine($"latin: the timbale's cáscara bars in the {half} half, {bars.Length} in {bars.Select(x => x.Seed).Distinct().Count()} songs: on its bell {Share(bars.Count(x => x.Codes.All(c => c == DrumSounds.TimbaleBell)), bars.Length)}, " +
                                  $"its shell {Share(bars.Count(x => x.Codes.All(c => c == DrumSounds.TimbaleShell)), bars.Length)}");
        }

        // and how often the timbale keeps time where it plays, in Latin's sections
        var roles = TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
        {
            var song = TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("latin")));
            if (!song.Song.Notes!.ContainsKey(timbale))
                return [];
            return song.Trace.Where(x => x.Point == TracePoints.Kit && ((SectionKit)x.Value!).Drums.Contains(DrumDefinitions.Timbale)).Select(x => ((SectionKit)x.Value!).Roles[DrumDefinitions.Timbale]).ToArray();
        }).SelectMany(x => x).ToArray();
        Console.WriteLine($"latin: the timbale in {roles.Length} sections' kits, in the role " + string.Join(", ", roles.GroupBy(x => x).OrderBy(x => x.Key).Select(x => $"{x.Key} {Share(x.Count(), roles.Length)}")));

        await Task.CompletedTask;
    }

    [Test]
    [Explicit]
    public async Task ReportDBeat()
    {
        var ground = GenreChoices.Figures[FigurePlayer.Ground];
        foreach (var genre in new[] { "punk", "blackMetal", "thrash" })
        {
            var (on, off) = (GenrePresets.Genre(genre), Dropping(genre, ground, "dBeat"));
            var songs = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => (On: Sections(TestCorpus.Get(seed, new SongOverrides(Genre: on))), Off: Sections(TestCorpus.Get(seed, new SongOverrides(Genre: off)))));
            string Of((double Energy, ImmutableDictionary<FigurePlayer, string> Figures)[] sections) =>
                string.Join(", ", sections.GroupBy(x => x.Figures.GetValueOrDefault(FigurePlayer.Ground) ?? Figures.Own).OrderBy(x => x.Key)
                    .Select(x => $"{x.Key} {Share(x.Count(), sections.Length)} (energy {x.Average(y => y.Energy):F2})"));
            var (all, without) = (songs.SelectMany(x => x.On).ToArray(), songs.SelectMany(x => x.Off).ToArray());
            Console.WriteLine($"{genre}: the d-beat in {songs.Count(x => x.On.Any(y => y.Figures.GetValueOrDefault(FigurePlayer.Ground) == "dBeat"))} of 64 songs; " +
                              $"the kick's in {all.Length} sections: {Of(all)}; without it: {Of(without)}");
        }

        await Task.CompletedTask;
    }
}

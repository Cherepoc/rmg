using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;

namespace Rmg.Tests.DrumKits;

/// <summary>
///     A section's drums moved from their song's roles by its energy (<see cref="DrumRoles.DrawSection" />,
///     <see cref="GenreChoices.DrumRoleMoves" />): a louder section's time on the ride or the crash, a quieter one's on the
///     hi-hat. A section is louder or quieter by its energy against its song's sections' average, a step of 0.05 either way.
/// </summary>
public sealed class DrumRoleMovesTest
{
    /// <summary>The genre with its sections moving their drums by the energy as given, either way alike.</summary>
    private static Genre Moving(Genre genre, ByConvention chance) => genre with
    {
        Choices = genre.Choices.SetItem(GenreChoices.DrumRoleMoves.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("louder", chance).Add("quieter", chance))
    };

    private sealed record Section(bool Louder, string Time, bool HatBeside, DrumRole? HatRole, bool Moved);

    /// <summary>Every section of a kit away from its song's average energy: louder or quieter, the drum keeping its time, and the hi-hat's beside a crash keeping it.</summary>
    private static IEnumerable<Section> Sections(CorpusSong song)
    {
        var energies = song.Trace.Where(x => x.Point == TracePoints.SectionEnergy).GroupBy(x => x.Section).ToDictionary(x => x.Key, x => ((SectionEnergyTrace)x.First().Value!).Energy);
        if (energies.Count == 0)
            yield break;
        var mean = energies.Values.Average();
        var moved = song.Trace.Where(x => x.Point == TracePoints.DrumRoles).ToDictionary(x => x.Section, x => ((ImmutableDictionary<int, DrumRole>)x.Value!).Count > 0);
        foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.Kit))
        {
            var kit = (SectionKit)entry.Value!;
            if (!energies.TryGetValue(entry.Section, out var energy) || Math.Abs(energy - mean) < 0.05 || !kit.Leads.TryGetValue(DrumRole.Time, out var time))
                continue;
            var hat = kit.Drums.Contains(DrumDefinitions.HiHat);
            yield return new Section(energy > mean, time.Name, time == DrumDefinitions.Cymbal && hat, hat ? kit.Roles[DrumDefinitions.HiHat] : null, moved.GetValueOrDefault(entry.Section));
        }
    }

    private static bool Washed(Section section) => section.Time == DrumDefinitions.Ride.Name || section.Time == DrumDefinitions.Cymbal.Name;

    /// <summary>The share of a genre's louder and quieter sections keeping time on the ride or the crash.</summary>
    private static (double Louder, double Quieter, Section[] Sections) Shares(IEnumerable<CorpusSong> songs)
    {
        var sections = songs.SelectMany(Sections).ToArray();
        double Share(bool louder) => sections.Where(x => x.Louder == louder).Count(Washed) / (double)Math.Max(1, sections.Count(x => x.Louder == louder));
        return (Share(true), Share(false), sections);
    }

    private static CorpusSong[] Songs(Genre genre, int count, double? @base = null) =>
        TestCorpus.InParallel(Enumerable.Range(0, count), seed => TestCorpus.Get(seed, new SongOverrides(Base: @base, Genre: genre)));

    /// <summary>
    ///     Rock's sections moving their drums by the energy, against Rock's moving none, over the same songs: the louder
    ///     sections on the ride or the crash the more against the quieter.
    /// </summary>
    [Test]
    public async Task ALouderSection_KeepsTimeOnTheRideOrTheCrash_TheMoreWhereAGenreMovesItsDrums()
    {
        var rock = Genres.GenrePresets.Genre("rock");
        var (onLouder, onQuieter, _) = Shares(Songs(Moving(rock, new ByConvention(0.15, 0.2, 1)), 64));
        var (offLouder, offQuieter, _) = Shares(Songs(Moving(rock, new ByConvention(0, 0, 0)), 64));
        Console.WriteLine($"Rock's time on the ride or crash: moving {onLouder:P0} louder, {onQuieter:P0} quieter; moving none {offLouder:P0}, {offQuieter:P0}; louder over quieter {onLouder - onQuieter:F3} against {offLouder - offQuieter:F3}");
        // against the mechanism breaking (seen: louder over quieter 7 to 9 points more where they move, 0.273 against 0.192,
        // 0.253 against 0.164 and 0.233 against 0.164 at offsets 0, 153000000 and 621000000; 0.237 against 0.192 at offset 0
        // with a move's chance leaned from the song's sections' mean distance from its energy)
        await Assert.That(onLouder - onQuieter).IsGreaterThan(offLouder - offQuieter + 0.03);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        string[] presets = ["rock", "pop", "ballad", "punk", "surf", "postRock", "funkRock", "ska", "metal", "nuMetal", "djent", "blackMetal", "thrash", "doom", "symphonic"];
        foreach (var name in presets)
        {
            var preset = Genres.GenrePresets.Genre(name);
            var off = Moving(preset, new ByConvention(0, 0, 0));
            var on = Moving(preset, new ByConvention(0.15, 0.2, 1));
            var (offLouder, offQuieter, _) = Shares(Songs(off, 128));
            var (onLouder, onQuieter, sections) = Shares(Songs(on, 128));
            var crashed = sections.Where(x => x.Time == DrumDefinitions.Cymbal.Name).ToArray();
            var plain = Songs(on, 64, 0).Select(x => Sections(x).Any(s => s.Moved)).Count(x => x) / 64.0;
            var plainOff = Songs(off, 64, 0).Select(x => Sections(x).Any(s => s.Moved)).Count(x => x) / 64.0;
            Console.WriteLine($"{name}: ride or crash louder {offLouder:P0} -> {onLouder:P0}, quieter {offQuieter:P0} -> {onQuieter:P0}; on the crash {crashed.Length} of {sections.Length} sections, " +
                              $"the hi-hat beside it in {crashed.Count(x => x.HatBeside)} ({string.Join(", ", crashed.Where(x => x.HatBeside).GroupBy(x => x.HatRole).Select(x => $"{x.Key} {x.Count()}"))}); " +
                              $"plain songs moving a drum {plainOff:P0} -> {plain:P0}");
        }

        await Task.CompletedTask;
    }
}

using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Tests.Rendering;

/// <summary>
///     A section's instruments switched by its energy against the song's (<see cref="InstrumentsOverTime.Plan" />,
///     <see cref="GenreChoices.InstrumentSwitches" />): a louder section's part to a louder sound and a quieter one's to a
///     softer (<see cref="InstrumentTraits.LoudnessOf" />), as a breakdown's tune moves from the saw to the piano.
/// </summary>
public sealed class InstrumentSwitchByEnergyTest
{
    private static Genre Switching(Genre genre, ByConvention louder, ByConvention quieter) => genre with
    {
        Choices = genre.Choices.SetItem(GenreChoices.InstrumentSwitches.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("louder", louder).Add("quieter", quieter))
    };

    private static Genre AsTheSongs(Genre genre) => genre with { Choices = genre.Choices.Remove(GenreChoices.InstrumentSwitches.Name) };

    /// <summary>A part's sound in an appearance: its track, its role, its own program and the one it plays there.</summary>
    private sealed record Sound(int Index, int Track, TrackRole Role, int Own, int Program)
    {
        public double Lean => InstrumentTraits.LoudnessOf(Program) - InstrumentTraits.LoudnessOf(Own);
    }

    /// <summary>Every pitched part's sound in every appearance the trace finds it switched in.</summary>
    private static Sound[] Switched(CorpusSong song) =>
    [
        ..song.Trace.Where(x => x.Point == TracePoints.InstrumentOverTime).Select(x => (x.Track, Value: ((int Index, TrackRole Role, int Program, ArticulationMode, int))x.Value!))
            .Select(x => new Sound(x.Value.Index, x.Track, x.Value.Role, ((PitchInstrumentTrack)song.Song.TrackDefinitions[x.Track]).InstrumentCode, x.Value.Program))
            .Where(x => x.Program != x.Own)
    ];

    /// <summary>
    ///     A plain Trance song whose sections switch every way they may: every switch goes the energy's way, to a louder sound in
    ///     a louder section and a softer in a quieter, but where another part takes the part's own sound there, which it leaves.
    /// </summary>
    [Test]
    public async Task APlainSectionsSwitch_GoesTheEnergysWay()
    {
        var genre = Switching(Genres.GenrePresets.Genre("trance"), new ByConvention(1, 1, 1), new ByConvention(1, 1, 1));
        var songs = TestCorpus.InParallel(Enumerable.Range(0, 32), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Sound, 0)), Genre: genre))));
        var switches = 0;
        foreach (var song in songs)
        {
            var forced = song.Trace.Where(x => x.Point == TracePoints.InstrumentSwitchForced).Select(x => (x.Track, Index: (int)x.Value!)).ToHashSet();
            var switched = Switched(song);
            foreach (var sound in switched)
            {
                // the appearance's energy against the song's as it plays, drawn or set, its own variant's where it has one
                var energy = song.EntriesAt(TracePoints.SectionValue, sound.Index).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Choice == SongSets.Energy.Name).Used.Value!.Value;
                // but a part leaving its own sound to another's taking it there
                if (!forced.Contains((sound.Track, sound.Index)))
                    await Assert.That(sound.Lean * energy).IsGreaterThan(0).Because($"seed {song.Seed}, appearance {sound.Index}, {sound.Role} {sound.Own} to {sound.Program} at {energy:F2}");
                switches++;
            }
        }

        Console.WriteLine($"{switches} switches in {songs.Length} plain songs");
        await Assert.That(switches).IsGreaterThan(songs.Length);
    }

    /// <summary>
    ///     Where it is an appearance away from its song's average, louder or quieter: the share of a role's appearances on a softer
    ///     sound than its own, and on a louder one, of the quieter and the louder ones apart.
    /// </summary>
    private static (double QuieterSofter, double QuieterLouder, double LouderLouder, double LouderSofter) Shares(IEnumerable<Reduced> songs, TrackRole role)
    {
        var (quieter, louder) = (new List<double>(), new List<double>());
        foreach (var song in songs)
            if (song.Leans.TryGetValue(role, out var leans))
            {
                quieter.AddRange(leans.Quieter);
                louder.AddRange(leans.Louder);
            }

        double Share(List<double> leans, int sign) => leans.Count(x => x * sign > 0) / (double)Math.Max(1, leans.Count);
        return (Share(quieter, -1), Share(quieter, 1), Share(louder, 1), Share(louder, -1));
    }

    /// <summary>A song reduced to what <see cref="Shares" /> and the plain-songs count read, so that none is kept: its switches, and each role's leans in its quieter and louder appearances.</summary>
    private sealed record Reduced(int Switches, Dictionary<TrackRole, (double[] Quieter, double[] Louder)> Leans);

    private static Reduced Reduce(CorpusSong song)
    {
        var energies = song.Trace.Where(x => x.Point == TracePoints.AppearanceEnergy).Select(x => ((int Index, double Energy))x.Value!).ToDictionary(x => x.Index, x => x.Energy);
        var switched = Switched(song);
        var leans = new Dictionary<TrackRole, (double[], double[])>();
        if (energies.Count > 0)
        {
            var mean = energies.Values.Average();
            foreach (var role in song.Song.TrackDefinitions.Select(x => x.Value.Role).Distinct())
            {
                var byIndex = switched.Where(x => x.Role == role).ToDictionary(x => x.Index, x => x.Lean);
                var away = energies.Where(x => Math.Abs(x.Value - mean) >= 0.05).ToArray();
                leans[role] = ([..away.Where(x => x.Value <= mean).Select(x => byIndex.GetValueOrDefault(x.Key))], [..away.Where(x => x.Value > mean).Select(x => byIndex.GetValueOrDefault(x.Key))]);
            }
        }

        return new Reduced(switched.Length, leans);
    }

    private static Reduced[] Songs(Genre genre, int count, double? @base = null) =>
        TestCorpus.InParallel(Enumerable.Range(0, count), seed => Reduce(TestCorpus.Get(seed, new SongOverrides(Base: @base, Genre: genre))));

    /// <summary>Trance as its preset has it against its sections switching as the songs do, over the same songs: its quieter sections' tune the oftener on a softer sound.</summary>
    [Test]
    public async Task AQuieterSectionsTune_IsOnASofterSound_TheOftenerWhereAGenreSwitchesItThere()
    {
        var trance = Genres.GenrePresets.Genre("trance");
        // 256 songs, as the tune switches in few sections (none of 64 songs' either way at offset 20786000000)
        var on = Shares(Songs(trance, 256), TrackRole.Melody);
        var off = Shares(Songs(AsTheSongs(trance), 256), TrackRole.Melody);
        Console.WriteLine($"Trance's quieter sections' tune softer: {on.QuieterSofter:P1} as the preset has it, {off.QuieterSofter:P1} as the songs do");
        // against the mechanism breaking (seen over 256 songs 0.4% to 1.0% as the preset has it, 0.2% to 0.5% as the songs do, at
        // offsets 0, 1000000 and 20786000000)
        await Assert.That(on.QuieterSofter).IsGreaterThan(off.QuieterSofter);
    }

    /// <summary>The share of the corpus's pitched parts' appearances switched from their own sound, the songs' own rate (measured 4b6321dd: see the report).</summary>
    [Test]
    [Explicit]
    public async Task CorpusRate()
    {
        var songs = TestCorpus.Range(128);
        var parts = songs.Sum(x => x.Map.Sections.Count() * x.Song.TrackDefinitions.Count(d => d.Value is PitchInstrumentTrack));
        var switched = songs.Sum(x => Switched(x).Length);
        Console.WriteLine($"the corpus's parts switched: {switched} of {parts} appearances, {switched / (double)parts:P2}");
        await Task.CompletedTask;
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var name in new[] { "trance", "psytrance", "dnb", "electronic", "pop", "ballad", "filmPiano", "orchestral", "rock", "synthwave" })
        {
            var preset = Genres.GenrePresets.Genre(name);
            foreach (var (label, genre) in new[] { ("preset", preset), ("songs'", AsTheSongs(preset)) })
            {
                var songs = Songs(genre, 128);
                var melody = Shares(songs, TrackRole.Melody);
                var all = Enum.GetValues<TrackRole>().Where(x => x != TrackRole.Drum).Select(x => Shares(songs, x)).ToArray();
                var plain = Songs(genre, 64, 0).Count(x => x.Switches > 0) / 64.0;
                Console.WriteLine($"{name} {label}: the tune in quieter sections softer {melody.QuieterSofter:P1}, louder {melody.QuieterLouder:P1}; in louder sections louder {melody.LouderLouder:P1}, " +
                                  $"softer {melody.LouderSofter:P1}; every part's switches, quieter {all.Average(x => x.QuieterSofter + x.QuieterLouder):P1}, louder {all.Average(x => x.LouderLouder + x.LouderSofter):P1}; " +
                                  $"plain songs switching {plain:P0}");
            }
        }

        await Task.CompletedTask;
    }
}

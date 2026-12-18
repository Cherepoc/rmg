using System.Collections.Immutable;
using System.Text.Json;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.WebApi;
using Rmg.WebApi.Songs;

namespace Rmg.Tests.WebApi;

/// <summary>What a song drew or was given, as the page shows it (<see cref="SongReport" />), and what it chose where a value was given.</summary>
public sealed class SongReportTest
{
    private static SongReport Report(CorpusSong song) => SongReport.Of(song.Song, song.Rendered, song.Overrides);

    /// <summary>
    ///     Every value given, each alone, reports what the song chose as the song with nothing given has it, the rest of
    ///     the song's values the same; a value drawn chose nothing to report.
    /// </summary>
    [Test]
    public async Task AValueGiven_ReportsWhatTheSongChose_AsTheSongWithNothingGivenHasIt()
    {
        // every value given and its report read, each song's in parallel, the givens of a song in turn
        var checks = TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
        {
            var drawn = TestCorpus.Unset(TestCorpus.Get(seed));
            var draws = drawn.Song.Draws!;
            var plain = Report(drawn);
            var pad = draws.Parts.Contains(TrackRole.Pad);
            (string Name, SongOverrides Given, Func<SongReport, IEnumerable<Drawn<int>>> Read)[] values =
            [
                ("base", new SongOverrides(Base: draws.Unconventionality.Base < 0.5 ? 0.9 : 0.1), x => [x.Unconventionality]),
                ("facets", new SongOverrides(Facets: draws.Unconventionality.Facets.ToImmutableDictionary(x => x.Key, x => x.Value < 0.5 ? 0.9 : 0.1)), x => x.Facets.Values),
                ("mood", new SongOverrides(Darkness: draws.Mood.Darkness > 0 ? -0.8 : 0.8, Intensity: draws.Mood.Intensity > 0 ? -0.8 : 0.8), x => [x.Darkness, x.Intensity]),
                ("mode", new SongOverrides(Scale: Core.Composition.Scales.All.First(x => x != draws.Scale)), x => [x.Mode]),
                ("meter", new SongOverrides(MeterOption: (plain.Meter.Value + 1) % Meter.Options.Length), x => [x.Meter]),
                ("tempo", new SongOverrides(Tempo: draws.Tempo > 1 ? 0.8 : 1.3), x => [x.Tempo]),
                ("key", new SongOverrides(Key: (plain.Key.Value + 5) % 12), x => [x.Key]),
                ("swing", new SongOverrides(Swing: draws.SwingAmount > 0.5 ? 0.2 : 0.8), x => [x.Swing])
            ];
            var given = values.SelectMany(value => value.Read(Report(TestCorpus.Unset(TestCorpus.Get(seed, value.Given with { Form = drawn.Overrides.Form })))).Zip(value.Read(plain),
                (x, unedited) => (Name: $"{value.Name} seed {seed}", x.IsGiven, x.Chose, Unedited: unedited.Value, UneditedChose: unedited.Chose))).ToList();
            // a part given in or out, the pad, which the song can play without and with
            var parts = Report(TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.Pad, !pad), Form: drawn.Overrides.Form))));
            given.Add(($"parts seed {seed}", parts.Parts["pad"].Plays.IsGiven, Chose(parts.Parts["pad"].Plays.Chose), pad ? 1 : 0, Chose(plain.Parts["pad"].Plays.Chose)));
            return given;
        });

        foreach (var (name, isGiven, chose, unedited, uneditedChose) in checks.SelectMany(x => x))
        {
            await Assert.That(isGiven).IsTrue().Because(name);
            await Assert.That(chose).IsEqualTo(unedited).Because(name);
            await Assert.That(uneditedChose).IsNull().Because(name);
        }

        static int? Chose(bool? plays) => plays is { } x ? x ? 1 : 0 : null;
    }

    /// <summary>The report the server writes carries what the song chose for a value given, and nothing for one drawn.</summary>
    [Test]
    public async Task TheReportsJson_CarriesWhatTheSongChose()
    {
        var drawn = TestCorpus.Get(0);
        var given = TestCorpus.Get(0, new SongOverrides(Tempo: drawn.Song.Draws!.Tempo > 1 ? 0.8 : 1.3, Form: drawn.Overrides.Form));
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(Report(given), AppJsonContext.Default.SongReport));

        await Assert.That(json.RootElement.GetProperty("tempo").GetProperty("chose").GetInt32()).IsEqualTo(Report(drawn).Tempo.Value);
        await Assert.That(json.RootElement.GetProperty("key").GetProperty("chose").ValueKind).IsEqualTo(JsonValueKind.Null);
    }
}

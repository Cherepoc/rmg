using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;

namespace Rmg.Tests.SongGenerators;

public sealed class GivenTempoKeyMeterTest
{
    private static StateMap Start(CorpusSong song) => song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetEffectiveStateMapAt(0);

    private static byte[] Write(CorpusSong song)
    {
        using var stream = new MemoryStream();
        song.Rendered.Write(stream, null);
        return stream.ToArray();
    }

    [Test]
    public async Task AGivenTempoKeyAndMeter_AreTheSongs()
    {
        // a tempo the song never draws, as given
        var song = TestCorpus.Get(3, new SongOverrides(Tempo: 0.5, Key: 7, MeterOption: 2));

        await Assert.That(Start(song).GetStateValue(StateKinds.Tempo)).IsEqualTo(0.5);
        await Assert.That(Start(song).GetStateValue(StateKinds.KeyOffset)).IsEqualTo(7);
        await Assert.That(Meter.OptionOf(song.Map.Meter)).IsEqualTo(2);
    }

    [Test]
    public async Task AGivenScaleAndSwing_AreTheSongs_TheRestAsItsSeedMadeIt()
    {
        var swung = 0;
        foreach (var seed in Enumerable.Range(0, 8))
        {
            var drawn = TestCorpus.Get(seed);
            var scale = Core.Composition.Scales.All.First(x => x != drawn.Song.Draws!.Scale);
            var given = TestCorpus.Get(seed, new SongOverrides(Scale: scale, Swing: 0.5));

            var (_, songScale) = ((HarmonicUnconventionality, Scale))given.Trace.Single(x => x.Point == TracePoints.SongHarmony).Value!;
            await Assert.That(songScale).IsEqualTo(scale);
            // swung or lilted half the heaviest exactly where its meters, the song's and its sections', group the notes its
            // tempo swings in pairs or threes, straight elsewhere
            var amount = given.Song.Draws!.SwingAmount;
            var period = Groove.SwungPeriod(Start(given).GetStateValue(StateKinds.Tempo), Genre.None);
            var meters = given.Map.Sections.Select(x => x.Meter).Append(given.Map.Meter);
            var groups = meters.Any(meter => meter.Pairs(period) || meter.SlotGroupsOf((int)Math.Round(period * 2)).Any(x => x.Slots == 2) || Groove.LiltNote(meter, period) is not null);
            await Assert.That(groups ? Math.Abs(amount - 0.5) < 1e-9 : amount is 0).IsTrue().Because($"seed {seed}");
            swung += amount > 0 ? 1 : 0;
            // and the rest drawn as it was: the same form, tempo and instruments
            await Assert.That(given.Map.Sections.Select(x => (x.SectionId, x.Duration))).IsEquivalentTo(drawn.Map.Sections.Select(x => (x.SectionId, x.Duration)), CollectionOrdering.Matching);
            await Assert.That(Start(given).GetStateValue(StateKinds.Tempo)).IsEqualTo(Start(drawn).GetStateValue(StateKinds.Tempo));
            await Assert.That(given.Rendered.Tracks.Select(x => x.PitchInstrumentCode)).IsEquivalentTo(drawn.Rendered.Tracks.Select(x => x.PitchInstrumentCode), CollectionOrdering.Matching);
        }

        await Assert.That(swung).IsGreaterThan(0);
    }

    /// <summary>A swing given as 0 plays the song's pairs and threes straight; a waltz, a decision of its own, is drawn all the same.</summary>
    [Test]
    public async Task ASwingOf0_PlaysItsPairsAndThreesStraight()
    {
        foreach (var seed in Enumerable.Range(0, 8))
            await Assert.That(TestCorpus.Get(seed, new SongOverrides(Swing: 0)).Song.Draws!.Swing with { Waltz = 0 }).IsEqualTo(Swing.None);
    }

    [Test]
    public async Task GivenAsDrawn_LeavesTheSongAsItsSeedMadeIt()
    {
        foreach (var seed in Enumerable.Range(0, 4))
        {
            var drawn = TestCorpus.Get(seed);
            var given = TestCorpus.Get(seed, new SongOverrides(
                Tempo: Start(drawn).GetStateValue(StateKinds.Tempo),
                Key: Start(drawn).GetStateValue(StateKinds.KeyOffset),
                MeterOption: Meter.OptionOf(drawn.Map.Meter),
                Scale: drawn.Song.Draws!.Scale,
                Swing: drawn.Song.Draws.SwingAmount
            ));

            await Assert.That(Write(given)).IsEquivalentTo(Write(drawn), CollectionOrdering.Matching);
        }
    }

    /// <summary>
    ///     A swing given as the song drew it leaves the song as its seed made it in a meter of pairs and threes alike, 7/8's
    ///     2+2+3 and a slow 12/8's 16ths in pairs under its 8ths in threes, as a song swings or not by one chance and warps
    ///     every group by its one amount.
    /// </summary>
    [Test]
    public async Task ASwingGivenAsDrawn_InAMeterOfPairsAndThrees_LeavesTheSongAsItsSeedMadeIt()
    {
        // the pairs' chance and the threes' apart, which a song of both draws as one
        var genre = new Genre(System.Collections.Immutable.ImmutableDictionary<string, System.Collections.Immutable.ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty
            .Add(GenreChoices.FeelChances.Name, System.Collections.Immutable.ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty
                .Add("swing", new(1, 1, 1)).Add("lilt", new(0.5, 0.5, 0.5))));
        var (swung, both) = (0, 0);
        foreach (var (meter, tempo) in new[] { (new Meter([4, 4, 6]), (double?)null), (Meter.TwelveEight, 0.45) })
        foreach (var seed in Enumerable.Range(0, 8))
        {
            var drawn = TestCorpus.Get(seed, new SongOverrides(Meter: meter, Tempo: tempo, Genre: genre));
            var given = TestCorpus.Get(seed, new SongOverrides(Meter: meter, Tempo: tempo, Genre: genre, Swing: drawn.Song.Draws!.SwingAmount));
            (swung, both) = (swung + (drawn.Swing.Plays ? 1 : 0), both + (drawn.Swing is { Delay: > 0, Lilt: > 0 } ? 1 : 0));
            await Assert.That(Write(given)).IsEquivalentTo(Write(drawn), CollectionOrdering.Matching).Because($"{meter} seed {seed}");
        }

        await Assert.That(both).IsGreaterThan(0);
        Console.WriteLine($"{swung} of 16 swinging, {both} their pairs and threes");
    }

    /// <summary>A mood given as the song drew it leaves the song as its seed made it, and one given at its ends is the song's as given.</summary>
    [Test]
    public async Task AGivenMood_IsTheSongs_AndGivenAsDrawn_LeavesTheSongAsItsSeedMadeIt()
    {
        foreach (var seed in Enumerable.Range(0, 4))
        {
            var drawn = TestCorpus.Get(seed);
            var mood = (Mood)drawn.Trace.Single(x => x.Point == TracePoints.Mood).Value!;
            var given = TestCorpus.Get(seed, new SongOverrides(Darkness: mood.Darkness, Intensity: mood.Intensity));
            await Assert.That(Write(given)).IsEquivalentTo(Write(drawn), CollectionOrdering.Matching);

            var ends = TestCorpus.Get(seed, new SongOverrides(Darkness: -1, Intensity: 1));
            await Assert.That((Mood)ends.Trace.Single(x => x.Point == TracePoints.Mood).Value!).IsEqualTo(new Mood(-1, 1));
        }
    }

    /// <summary>A drawn mood lies within its genre's span, the songs' own where it has none.</summary>
    [Test]
    public async Task ADrawnMood_LiesWithinItsGenresSpan()
    {
        foreach (var (id, genre) in new[] { ("songs", (Genre?)null), ("darkJazz", Genres.GenrePresets.Genre("darkJazz")), ("trance", Genres.GenrePresets.Genre("trance")) })
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var mood = (Mood)song.Trace.Single(x => x.Point == TracePoints.Mood).Value!;
            var at = ((Unconventionality)song.Trace.Single(x => x.Point == TracePoints.SongUnconventionality).Value!).Base;
            var (darkness, intensity) = genre is null
                ? (Mood.SongsSpan, Mood.SongsSpan)
                : (genre.Range(GenreChoices.Darkness, at) ?? Mood.SongsSpan, genre.Range(GenreChoices.Intensity, at) ?? Mood.SongsSpan);
            await Assert.That(mood.Darkness).IsBetween(Mood.OfAmount(darkness.From) - 1e-9, Mood.OfAmount(darkness.To) + 1e-9).Because($"{id} seed {song.Seed}");
            await Assert.That(mood.Intensity).IsBetween(Mood.OfAmount(intensity.From) - 1e-9, Mood.OfAmount(intensity.To) + 1e-9).Because($"{id} seed {song.Seed}");
        }
    }

    [Test]
    public async Task TheTempos_RunFrom90ToAbout175BeatsAMinute()
    {
        await Assert.That(SongGenerator.TempoOptions[0] * Meter.BaseTempo).IsEqualTo(90);
        await Assert.That(SongGenerator.TempoOptions[^1] * Meter.BaseTempo).IsEqualTo(174.5).Within(0.1);
        await Assert.That(SongGenerator.TempoOptions.Length).IsLessThanOrEqualTo(64);
    }
}

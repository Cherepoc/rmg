using Rmg.Core.Composition;

namespace Rmg.Tests.Genres;

/// <summary>A song's mood leaning its genre's options (<see cref="Mood.Leans" />): the chord shapes by their darkness, the fast band and the drums' energy by intensity.</summary>
public sealed class MoodLeansTest
{
    /// <summary>An option's weight over another's in a genre at a mood, at the middle conventionality.</summary>
    private static double Ratio(Genre genre, Mood mood, string choice, string option, string against)
    {
        var options = genre.AtMood(mood, 0.5).Choices[choice];
        return options[option].Tuned / options[against].Tuned;
    }

    [Test]
    public async Task ADarkMood_LeansToTheDarkChordShapesAndProgressions_ABrightOneToTheBright()
    {
        var (dark, bright) = (new Mood(1, 0), new Mood(-1, 0));
        var jazz = GenrePresets.Genre("jazz");
        await Assert.That(Ratio(jazz, dark, "chordShape", "alteredDominant", "seventh")).IsGreaterThan(Ratio(jazz, bright, "chordShape", "alteredDominant", "seventh"));
        await Assert.That(Ratio(jazz, dark, "chordShape", "sixNine", "seventh")).IsLessThan(Ratio(jazz, bright, "chordShape", "sixNine", "seventh"));
        // and a named progression by its chords, rock's loop of majors the less likely against the chords drawn the darker
        var rock = GenrePresets.Genre("rock");
        await Assert.That(Ratio(rock, dark, "progression", "rockLoop", "drawn")).IsLessThan(Ratio(rock, bright, "progression", "rockLoop", "drawn"));
    }

    /// <summary>
    ///     A genre given a mood past its span reaching the songs' own scales that lean its way, none leaning the other way;
    ///     inside its span its pool as it names it.
    /// </summary>
    [Test]
    public async Task AMoodPastAGenresSpan_ReachesTheSongsScalesLeaningItsWay()
    {
        var genre = GenrePresets.Genre("blackMetal");
        var own = genre.Choices[GenreChoices.Scale.Name].Where(x => x.Value.Tuned > 0).Select(x => x.Key).ToHashSet();
        var (from, to, _) = genre.Range(GenreChoices.Darkness, 0.5)!.Value;
        double DarknessOf(string name) => Rmg.Core.Composition.Scales.All.Single(x => GenreChoices.Name(x.Name) == name).Darkness;

        var inside = genre.AtMood(new Mood(Mood.OfAmount((from + to) / 2), 0), 0.5).Choices[GenreChoices.Scale.Name];
        await Assert.That(inside.Where(x => x.Value.Tuned > 0).Select(x => x.Key).ToHashSet().SetEquals(own)).IsTrue();
        var brightest = genre.AtMood(new Mood(-1, 0), 0.5).Choices[GenreChoices.Scale.Name].Where(x => x.Value.Tuned > 0).Select(x => x.Key).ToArray();
        await Assert.That(brightest).Contains("major");
        await Assert.That(brightest.Where(x => !own.Contains(x)).All(x => DarknessOf(x) < 0)).IsTrue();
    }

    /// <summary>
    ///     A genre's pool that leaves an end empty, which a pick fills from the nearer end, keeps that end its own a step past
    ///     its span, the songs' scales reaching it only a step, where the blend had handed them the whole end.
    /// </summary>
    [Test]
    public async Task AStepPastAGenresSpan_LeavesAnEndItLeftEmpty_ItsOwn()
    {
        var genre = Genre.Read(new Dictionary<string, IReadOnlyDictionary<string, Rmg.Core.Probabilities.ByConvention>>
        {
            ["scale"] = new Dictionary<string, Rmg.Core.Probabilities.ByConvention> { ["dorian"] = new(0, 1, 1) },
            ["darkness"] = new Dictionary<string, Rmg.Core.Probabilities.ByConvention> { ["from"] = new(0.3, 0.3, 0.3), ["to"] = new(0.6, 0.6, 0.6) }
        }, out var error);
        await Assert.That(genre).IsNotNull().Because(error ?? "");
        var plain = genre!.AtMood(new Mood(Mood.OfAmount(0.62), 0), 0).Choices[GenreChoices.Scale.Name];
        var total = plain.Sum(x => x.Value.Plain);
        Console.WriteLine($"Dorian's share of the plain end: {plain["dorian"].Plain / total:P1}");
        await Assert.That(plain["dorian"].Plain / total).IsGreaterThan(0.9);
    }

    /// <summary>
    ///     A mood past a dark genre's span on its bright side reaches the songs' brighter scales, whatever the mood's sign: a
    ///     darkness above 0 but brighter than the span, and the middle mood, (0, 0), which the page's middle step gives.
    /// </summary>
    [Test]
    public async Task AMoodPastAGenresBrightSide_ReachesTheBrighterScales_EvenAboveTheMiddle()
    {
        var genre = GenrePresets.Genre("blackMetal");
        var own = genre.Choices[GenreChoices.Scale.Name].Where(x => x.Value.Tuned > 0).Select(x => x.Key).ToHashSet();
        var (from, _, _) = genre.Range(GenreChoices.Darkness, 0.5)!.Value;
        double DarknessOf(string name) => Rmg.Core.Composition.Scales.All.Single(x => GenreChoices.Name(x.Name) == name).Darkness;
        var brightest = Mood.OfAmount(from);
        // both brighter than the genre's span, so that each is tested: the middle mood and one above it
        var darknesses = new[] { 0, (brightest + Math.Max(0, brightest - 0.2)) / 2 }.Where(x => x < brightest - 1e-6).ToArray();
        await Assert.That(darknesses.Length).IsEqualTo(2).Because($"the span's brightest darkness {brightest}");
        await Assert.That(darknesses.Any(x => x > 1e-6)).IsTrue();
        foreach (var darkness in darknesses)
        {
            var reached = genre.AtMood(new Mood(darkness, 0), 0.5).Choices[GenreChoices.Scale.Name].Where(x => x.Value.Tuned > 0 && !own.Contains(x.Key)).Select(x => x.Key).ToArray();
            await Assert.That(reached).IsNotEmpty().Because($"darkness {darkness}");
            await Assert.That(reached.All(x => DarknessOf(x) < 0)).IsTrue().Because($"darkness {darkness}");
        }
    }

    /// <summary>A fierce mood leans a genre's tempo to its fast third and its drums to more rolls, ghosts and drops, a calm one away.</summary>
    [Test]
    public async Task AFierceMood_LeansTheFastBand_AndTheDrumsEnergy()
    {
        var (fierce, calm) = (new Mood(0, 1), new Mood(0, -1));
        var synthwave = GenrePresets.Genre("synthwave");
        await Assert.That(Ratio(synthwave, fierce, "tempoBand", "fast", "slow")).IsGreaterThan(Ratio(synthwave, calm, "tempoBand", "fast", "slow"));
        double Chance(Genre genre, Mood mood, string choice, string option) => genre.AtMood(mood, 0.5).Choices[choice][option].Tuned;
        var trap = GenrePresets.Genre("trap");
        await Assert.That(Chance(trap, fierce, "hatRolls", "bars")).IsGreaterThan(Chance(trap, calm, "hatRolls", "bars"));
    }

    /// <summary>A value leaned as a range's lean is: fills the more the fiercer, the songs' own amount too.</summary>
    [Test]
    public async Task AMood_LeansAValue_FillsByIntensity()
    {
        double Value(Mood mood, string choice, string option) => Genre.None.AtMood(mood, 0.5).Choices[choice][option].Tuned;
        await Assert.That(Value(new Mood(0, 1), "fills", "amount")).IsGreaterThan(Value(new Mood(0, -1), "fills", "amount"));
    }

    /// <summary>
    ///     A report: the same songs' drum fills at the calmest and the fiercest mood (measured 19, 30 and 44 hits a song), and
    ///     their melody's average pitch at the brightest and the darkest, which a register leaned in octaves moved too far.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        double Fills(double intensity) => TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Intensity: intensity)))
            .Average(x => x.Trace.Count(t => t.Point == TracePoints.Fill && t.Value is HitKind.Fill));
        double Pitch(double darkness) => TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Darkness: darkness)))
            .SelectMany(x => x.Song.Notes!.TryGetValue(x.Track(Rmg.Core.Songs.TrackRole.Melody), out var melody) ? melody.AsEnumerable() : []).Average(x => x.Value.Pitches[0]);
        Console.WriteLine($"fill hits a song: {Fills(-1):F0} calm, {Fills(0):F0} middling, {Fills(1):F0} fierce; the melody's pitch: {Pitch(-1):F1} bright, {Pitch(0):F1} middling, {Pitch(1):F1} dark");
        await Task.CompletedTask;
    }
}

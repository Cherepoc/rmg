using Rmg.Core.Composition;

namespace Rmg.Tests.Forms;

public sealed class SongLengthTest
{
    [Test]
    [Arguments(120.0)]
    [Arguments(300.0)]
    public async Task ASongGivenALength_ComesWithinAFifthOfItMostly(double target)
    {
        var errors = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Math.Abs(TestCorpus.Get(seed, new SongOverrides(Length: target)).Rendered.Seconds / target - 1));
        Console.WriteLine($"{target} s: {errors.Count(x => x <= 0.2)} of 64 within a fifth");

        // 77% within 15% of two minutes and 92% of five over 128 songs (SongLengthReportTest)
        // seen 54 to 61 of 64 over three corpora, at 120 s and 300 s
        await Assert.That(errors.Count(x => x <= 0.2)).IsGreaterThanOrEqualTo(40);
    }

    /// <summary>
    ///     A song given a length whose cadences deceive, each such section playing its last pass again, comes as near the
    ///     length as one whose cadences never do: the length reckons the pass again, its signed error on the average no more
    ///     than a few hundredths over the other's, a pass unreckoned making the deceiving songs the longer (0.12 against 0.04
    ///     at three minutes over 64 songs when the length did not reckon it, 22 November 2026).
    /// </summary>
    [Test]
    public async Task ASongGivenALength_ReckonsItsDeceptiveCadencesPassesAgain()
    {
        const double target = 180;
        double Error(SongOverrides overrides) => TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, overrides).Rendered.Seconds / target - 1).Average();
        var deceiving = Error(new SongOverrides(Length: target, Genre: TestCorpus.Always(GenreChoices.DeceptiveCadence, "sections")));
        var plain = Error(new SongOverrides(Length: target));
        Console.WriteLine($"{target} s: off by {deceiving:F3} deceiving, {plain:F3} not");
        // one-sided, as the pass unreckoned lengthens the song: seen -0.016 and +0.023 at offsets 0 and a million, and 0.08 apart when the length did not reckon it
        await Assert.That(deceiving - plain).IsLessThan(0.04);
    }

    [Test]
    public async Task ALongerLength_PlaysItsSectionsLonger_AmongThoseTheFormsReach()
    {
        int Plays(CorpusSong song) => song.Trace.Where(x => x.Point == TracePoints.SectionLength).Sum(x => (int)x.Value!);
        double Average(double target) => TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Length: target)))
            .Average(x => Plays(x) / (double)x.Trace.Count(t => t.Point == TracePoints.SectionLength));

        // among the lengths the forms reach: 1.43 plays a section at a minute, 2.81 at three and 3.19 at five; ten, mostly
        // in free forms, as many more sections as longer ones, 2.77
        var (one, three, five) = (Average(60), Average(180), Average(300));
        await Assert.That(one).IsLessThan(three);
        await Assert.That(three).IsLessThan(five);
    }

    /// <summary>
    ///     A length far past every form's reach, as a caller may give it though the page never does, still makes a song, the
    ///     nearest form picked, rather than every form's closeness falling to none and the form's pick to nothing.
    /// </summary>
    [Test]
    [Arguments(0.1)]
    [Arguments(1e6)]
    public async Task ALengthPastEveryFormsReach_StillMakesASong(double target)
    {
        foreach (var seed in Enumerable.Range(0, 8))
            await Assert.That(TestCorpus.Get(seed, new SongOverrides(Length: target)).Rendered.Seconds).IsGreaterThan(0);
    }
}

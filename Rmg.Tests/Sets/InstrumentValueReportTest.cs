namespace Rmg.Tests.Sets;

/// <summary>
///     How a part's instrument set plays, over more songs than the calibration
///     (<see cref="InstrumentValueTest.AnInstrumentSet_HowOftenItPlays_RestsOrMovesTheOthers" />) meets: the target, nearly every
///     set heard as set, a form holding a few in a hundred at most and the part resting in about a fifth, as parts rest in a
///     section now and then; seen at offset 0 of 256 sets, 99% played as set, 1% held, 22% resting there, 2% moving another
///     part apart.
/// </summary>
public sealed class InstrumentValueReportTest
{
    [Test]
    [Explicit]
    public async Task Report()
    {
        var (songs, played, held, resting, moved) = InstrumentValueTest.Measure(TestCorpus.Stream(256).Select(TestCorpus.Unset));
        Console.WriteLine($"of {songs} sets, {played / (double)songs:P0} played as set, {held / (double)songs:P0} held by a form, {resting / (double)songs:P0} resting there, "
                          + $"{moved / (double)songs:P0} moving another part apart");
        await Task.CompletedTask;
    }
}

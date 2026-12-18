namespace Rmg.Tests.Sets;

/// <summary>
///     What a meter set a section neither first nor looping changes, set and unset in the same songs, over more songs than the
///     calibration (<see cref="MeterValueTest.AMeterSet_HowFarItReaches" />) meets: the target, the section's drums heard to
///     strike otherwise nearly every time, as its bar is another; the swing or the waltz moving, a loop starting, a hook intro
///     coming or going and other sections' kits moving now and then, where the song swings, loops, quotes its chorus or spreads
///     its drums over its sections; seen at offset 0 of 256 songs, the drums 91%, the swing or the waltz 10%, a loop 0%, the hook
///     intro 7%, other kits 0%.
/// </summary>
public sealed class MeterValueReportTest
{
    [Test]
    [Explicit]
    public async Task Report()
    {
        var (songs, swings, onsets, loops, hooks, kits) = MeterValueTest.Measure(TestCorpus.Stream(256).Select(TestCorpus.Unset));
        Console.WriteLine($"of {songs} songs a meter set moved the swing or the waltz in {swings / (double)songs:P0}, the section's drums in {onsets / (double)songs:P0}, "
                          + $"started its loop in {loops / (double)songs:P0}, brought or took the hook intro in {hooks / (double)songs:P0} and moved other sections' kits in "
                          + $"{kits / (double)songs:P0}");
        await Task.CompletedTask;
    }
}

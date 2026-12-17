namespace Rmg.Tests.Sets;

/// <summary>
///     How far a mode set moves a section, neither first nor looping, set and unset in the same songs, over more songs than the
///     calibration (<see cref="HarmonyValueTest.AModeSet_MovesTheHomeTheRootsAndTheMelody" />) meets: the target, a mode set
///     heard, its melody's pitches moving in nine songs of ten or more; its home and its roots moving where its mode makes
///     another home or other steps, not a target.
/// </summary>
public sealed class HarmonyValueReportTest
{
    [Test]
    [Explicit]
    public async Task Report()
    {
        var (songs, homes, roots, melodies) = HarmonyValueTest.Moves(TestCorpus.Stream(256).Select(TestCorpus.Unset));
        Console.WriteLine($"of {songs} songs a mode set moved the home in {homes / (double)songs:P0}, the roots in {roots / (double)songs:P0} "
                          + $"and the melody's pitches in {melodies / (double)songs:P0}");
        await Task.CompletedTask;
    }
}

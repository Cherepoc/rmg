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

    /// <summary>
    ///     How the templates set a section, neither first nor looping, play, every one set it in turn, by the section's home,
    ///     over more songs than the calibration (<see cref="HarmonyValueTest.ATemplateSet_PlaysOrIsRefused_ByTheSectionsHome" />)
    ///     meets: the target, a template refused rather than bent, by its mode where the mode lacks a root above the home, as a
    ///     major template over a minor mode, about half, and by the chords' count a fifth of the time or less, so that a
    ///     quarter or more of the templates set play; seen at offset 0 of 2816 set, played 33%, refused by the mode 46%, by the
    ///     count 19%, held by a vamp or planing 2%.
    /// </summary>
    [Test]
    [Explicit]
    public async Task TemplatesReport()
    {
        Console.WriteLine(HarmonyValueTest.Describe(HarmonyValueTest.Templates(Enumerable.Range(0, 256))));
        await Task.CompletedTask;
    }

    /// <summary>
    ///     How far a section's own chords set move the song, over more songs than the calibration
    ///     (<see cref="HarmonyValueTest.ChordsSet_MoveTheOtherSections_AndTheDeceptivePass" />) meets: the target, the other
    ///     sections' notes moving in about half the songs, no more than two in three, as the voicings and the lines after the
    ///     section set lead on from its last chords and into its first, their bars never; and the deceptive pass coming or
    ///     going in songs whose cadences deceive, each told, lost more often than gained, as chords given seldom end on V;
    ///     seen at offset 0 of 512 songs, the others moved in 57%, the pass gained in 10 appearances and lost in 84.
    /// </summary>
    [Test]
    [Explicit]
    public async Task ChordsReport()
    {
        var (songs, others, gained, lost) = await HarmonyValueTest.ChordsMoves(Enumerable.Range(0, 256));
        Console.WriteLine($"of {songs} songs a section's own chords set moved other sections' notes in {others / (double)songs:P0}; its deceptive pass gained in {gained} "
                          + $"appearances and lost in {lost}");
    }
}

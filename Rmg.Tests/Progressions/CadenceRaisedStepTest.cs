using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;

namespace Rmg.Tests.Progressions;

public sealed class CadenceRaisedStepTest
{
    private static Scale ScaleNamed(string name) => Rmg.Core.Composition.Scales.All.Single(x => x.Name == name);

    [Test]
    [Arguments("Natural minor", 6)]
    [Arguments("Dorian", 6)]
    [Arguments("Mixolydian", 6)]
    [Arguments("Major", null)]
    [Arguments("Harmonic minor", null)]
    [Arguments("Phrygian", null)]
    [Arguments("Lydian", null)]
    public async Task CadenceOnTheFifth_RaisesTheSeventh_WhereItMakesTheFifthMajor(string scaleName, int? expected)
    {
        var result = Rmg.Core.Composition.Progressions.GetCadenceRaisedStep(ScaleNamed(scaleName).Offsets, 0, 4);

        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(3)]
    [Arguments(-1)]
    public async Task OtherCadences_RaiseNothing(int cadenceRoot)
    {
        var result = Rmg.Core.Composition.Progressions.GetCadenceRaisedStep(Rmg.Core.Composition.Scales.NaturalMinor.Offsets, 0, cadenceRoot);

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task RelativeMajorHome_RaisesNothing_AndIVHomeOfMajorRaisesItsSeventh()
    {
        var minor = Rmg.Core.Composition.Scales.NaturalMinor.Offsets;
        var major = Rmg.Core.Composition.Scales.Major.Offsets;

        // C minor from E flat is E flat major, whose fifth is major already
        await Assert.That(Rmg.Core.Composition.Progressions.GetCadenceRaisedStep(minor, 2, 4)).IsNull();
        // C major from G is G mixolydian: F, a whole step below G, is raised to F sharp
        await Assert.That(Rmg.Core.Composition.Progressions.GetCadenceRaisedStep(major, 4, 4)).IsEqualTo(3);
    }

    [Test]
    public async Task AlterScaleSteps_RaisesAndLowersTheStepsGiven()
    {
        ImmutableArray<int> minor = [0, 2, 3, 5, 7, 8, 10];

        await Assert.That(Realizer.AlterScaleSteps(minor, StepAlterations.Of([6], [])).ToArray()).IsEquivalentTo([0, 2, 3, 5, 7, 8, 11], CollectionOrdering.Matching);
        await Assert.That(Realizer.AlterScaleSteps(minor, StepAlterations.Of([5, 6], [])).ToArray()).IsEquivalentTo([0, 2, 3, 5, 7, 9, 11], CollectionOrdering.Matching);
        await Assert.That(Realizer.AlterScaleSteps(minor, StepAlterations.Of([2], [1])).ToArray()).IsEquivalentTo([0, 1, 4, 5, 7, 8, 10], CollectionOrdering.Matching);
        await Assert.That(Realizer.AlterScaleSteps(minor, StepAlterations.None)).IsEqualTo(minor);
    }

    [Test]
    [Arguments(new[] { 6 }, new int[0])]
    [Arguments(new[] { 2 }, new int[0])]
    [Arguments(new int[0], new[] { 0 })]
    public async Task AlterScaleSteps_OutOfOrder_ResultsIn_ArgumentException(int[] raised, int[] lowered)
    {
        // past the octave, onto the next step, and below the first note
        ImmutableArray<int> major = [0, 2, 4, 5, 7, 9, 11];

        await Assert.That(() => Realizer.AlterScaleSteps(major, StepAlterations.Of(raised, lowered))).Throws<ArgumentException>();
    }

    [Test]
    public async Task Songs_AlterSteps_OnlyWhereTheChordsChange_RaisingAndLoweringThem()
    {
        int raising = 0, lowering = 0;
        for (var seed = 0; seed < 64; seed++)
        {
            var corpusSong = TestCorpus.Get(seed);
            var common = corpusSong.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            var changes = corpusSong.ChordChanges;

            // a chord in its own scale from its start to the next's (ChordScales): the cadence's raise, an applied
            // dominant's and a borrowed mode's
            foreach (var item in common.GetStateTimeline(StateKinds.ScaleAlterations).Where(x => x.Value.IsSet && x.Value.Value != StepAlterations.None))
            {
                raising += item.Value.Value.Raised != 0 ? 1 : 0;
                lowering += item.Value.Value.Lowered != 0 ? 1 : 0;
                await Assert.That(changes).Contains(item.Position).Because($"seed {seed}");
            }
        }

        await Assert.That(raising).IsGreaterThan(0);
        await Assert.That(lowering).IsGreaterThan(0);
    }

    [Test]
    public async Task ThePlainestCadences_RaiseTheSeventhWhereTheyCan_AndTheWildestNever()
    {
        (int? Raisable, bool IsRaised)[] Raises(double @base) => TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new Rmg.Core.Composition.SongOverrides(Base: @base)))
            .SelectMany(song => song.Trace.Where(x => x.Point == Rmg.Core.Composition.TracePoints.CadenceRaise).Select(x => ((int?, bool))x.Value!))
            .Where(x => x.Item1 is not null)
            .ToArray();

        // over 64 songs at each end, as a raisable cadence at the wild end is rare enough for 16 to find none
        var plain = Raises(0);
        await Assert.That(plain.Length).IsGreaterThan(0);
        await Assert.That(plain.All(x => x.IsRaised)).IsTrue();
        var wild = Raises(1);
        Console.WriteLine($"{plain.Length} raisable cadences at the plain end, {wild.Length} at the wild");
        await Assert.That(wild.Length).IsGreaterThan(0);
        await Assert.That(wild.Any(x => x.IsRaised)).IsFalse();
    }
}

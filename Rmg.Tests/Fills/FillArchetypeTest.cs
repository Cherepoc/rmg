using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;

namespace Rmg.Tests.Fills;

public sealed class FillArchetypeTest
{
    private const double Line = 8;
    private const double MinNote = 0.2;

    private static readonly int Kick = DrumGroups.GetTrackNumber(DrumDefinitions.Kick);
    private static readonly int Tom = DrumGroups.GetTrackNumber(DrumDefinitions.Tom);
    private static readonly int HiHat = DrumGroups.GetTrackNumber(DrumDefinitions.HiHat);
    private static readonly int Cymbal = DrumGroups.GetTrackNumber(DrumDefinitions.Cymbal);

    private static IEnumerable<int> Seeds => Enumerable.Range(0, 12);

    private static readonly Drummer Middle = new(0.5, FillPath.OneWay);

    /// <summary>A middling song's tracks, every draw from the one context, for a fill's tests.</summary>
    internal static SongTracks Tracks(GenerationContext context) =>
        SongTracks.Create(context, context, _ => context, [], new RhythmicUnconventionality(0.5), _ => context, _ => context, _ => context, context, DrumSetup.KitAndPercussion, null, Genre.None, _ => context, 0.5, 0.5, []);

    private sealed record Setup(FillGenerator Generator, TrackEventStateTimelineMap<StateMap> Song, int Snare);

    /// <summary>A groove of kick on the beats, snare on the backbeats and hi-hat in 8ths, for three bars.</summary>
    private static Setup Create(int seed)
    {
        var context = new GenerationContext((ulong)seed);
        var tracks = Tracks(context);
        // the fills play the snare itself, when the song has a sidestick too
        var snare = new[] { DrumDefinitions.AcousticSnare, DrumDefinitions.ElectricSnare, DrumDefinitions.Clap }
            .Where(tracks.SongDrums.Contains)
            .Select(DrumGroups.GetTrackNumber)
            .First();
        EventStateTimelineMap<StateMap> Hits(IEnumerable<double> positions) =>
            EventTimeline.Create(12, positions.Select(x => StateMap.Default.ToTimelineItem(x))).ToEventStateTimelineMap(StateMap.Default);
        var song = TrackEventStateTimelineMap.Create(
            12,
            [
                new KeyValuePair<int, EventStateTimelineMap<StateMap>>(Kick, Hits(Enumerable.Range(0, 12).Select(x => (double)x))),
                new KeyValuePair<int, EventStateTimelineMap<StateMap>>(snare, Hits(Enumerable.Range(0, 6).Select(x => 2.0 * x + 1))),
                new KeyValuePair<int, EventStateTimelineMap<StateMap>>(HiHat, Hits(Enumerable.Range(0, 24).Select(x => 0.5 * x)))
            ],
            StateTimelineMap.Create(12)
        );
        return new Setup(new FillGenerator(context, tracks, new RhythmicUnconventionality(0.5), Meter.FourFour, _ => context, Genre.None, (_, _) => FillFeet.None, (_, seed) => seed), song, snare);
    }

    private static TimelineItem<StateMap>[] Events(TrackEventStateTimelineMap<StateMap> song, int track, double from, double to) =>
        song.TrackTimelineMap.TryGetValue(track, out var timeline)
            ? timeline.EventTimeline.Where(x => x.Position >= from && x.Position < to).ToArray()
            : [];

    private static int Articulation(TimelineItem<StateMap> item) => item.Value.GetStateValue(StateKinds.ArticulationIndex);

    /// <summary>The song's sounds of a role, in the order of their note numbers.</summary>
    private static RunSound[] SoundsOf(FillGenerator generator, FillDrumRole role) =>
        generator.Sounds.Sounds.TryGetValue(role, out var sounds) ? [..sounds.OrderBy(x => x.Code)] : [];

    /// <summary>The state of a groove's rhythm: its cycle's power of two of a bar, its phase's rank, its finest rank, and more.</summary>
    internal static StateMap Groove(int periodPower, int phaseRank, int maxRank, int primeIndex = 0, double fullness = 0.7) =>
        StateMap.FromStates(
            [
                CompositionStateKinds.Rhythm.Period.Power.CreateState(periodPower),
                CompositionStateKinds.Rhythm.Feel.CreateState(new LayerValue<int>(StateDepths.Song, primeIndex)),
                CompositionStateKinds.Rhythm.Phase.Rank.CreateState(phaseRank),
                CompositionStateKinds.Rhythm.MaxRank.CreateState(maxRank),
                CompositionStateKinds.Rhythm.Fullness.CreateState(fullness),
                CompositionStateKinds.Rhythm.Variation.CreateState(0.5)
            ]
        );

    /// <summary>A groove of a beat's cycle down to 8ths, which a plain fill's layer makes full, and 16ths.</summary>
    private static readonly StateMap Beat = Groove(-2, 0, 1);

    /// <summary>A backbeat: a cycle of two beats, its strongest note on the second, down to quarters.</summary>
    private static readonly StateMap Backbeat = Groove(-1, 1, 1);

    /// <summary>A fill's layer of the given ranks finer.</summary>
    private static StateMap Layer(int ranks) => StateMap.FromStates([CompositionStateKinds.Rhythm.MaxRank.CreateState(ranks)]);

    internal static int TripletIndex { get; } =
        Enumerable.Range(-RhythmPeriod.MaxPrimeIndex, 2 * RhythmPeriod.MaxPrimeIndex + 1).First(x => x.ToTuplet() == 3);

    private static FillRun Run(IEnumerable<RunSound> sounds, FillPath path = FillPath.OneWay, int width = 1, FillSpeed speed = FillSpeed.Steady) =>
        new([..sounds], path, width, speed);

    /// <summary>A run of a bar, whose drums leave the groove for it.</summary>
    private static FillPlay Play(FillRun run, double span = 4) => new(span, GrooveTreatment.Played, run, FillRhythm.PlainLayer);

    private static TrackEventStateTimelineMap<StateMap> Apply(Setup setup, FillPlay play, FillGrooves? grooves = null) =>
        setup.Generator.ApplyFill(setup.Song, play, Line, grooves ?? FillGrooves.FromSource(Beat), MinNote);

    private static TrackEventStateTimelineMap<StateMap> ApplyRun(Setup setup, FillRun run, StateMap? groove = null) =>
        Apply(setup, Play(run), FillGrooves.FromSource(groove ?? Beat));

    private static FillRun SnareRun(Setup setup, FillSpeed speed = FillSpeed.Steady) =>
        Run([SoundsOf(setup.Generator, FillDrumRole.Snare).First(x => x.Track == setup.Snare)], speed: speed);

    /// <summary>The velocities of a track's fill notes before the line.</summary>
    private static double[] Velocities(TrackEventStateTimelineMap<StateMap> song, int track) =>
        Events(song, track, 4, Line).Select(x => x.Value.GetStateValue(StateKinds.Velocity)).Where(x => x != 0).ToArray();

    /// <summary>How much louder the second half of a fill's notes is than the first; each note is accented by its rank.</summary>
    private static double Swell(double[] velocities) =>
        velocities[(velocities.Length / 2)..].Average() - velocities[..(velocities.Length / 2)].Average();

    [Test]
    public async Task NamedSounds_AreTheDrumsOwn()
    {
        // the toms' note numbers rise with their pitch, which a run's order of pitch goes by
        await Assert.That(DrumDefinitions.Tom.ArticulationCodes.Order().ToArray()).IsEquivalentTo([41, 43, 45, 47, 48, 50], CollectionOrdering.Matching);
        await Assert.That(DrumDefinitions.HiHat.ArticulationCodes).Contains(DrumSounds.OpenHiHat);
        await Assert.That(DrumDefinitions.Cymbal.ArticulationCodes).Contains(DrumSounds.CrashCymbal1);
        await Assert.That(() => DrumDefinitions.Tom.GetArticulationIndex(DrumSounds.OpenHiHat)).Throws<ArgumentException>();
    }

    [Test]
    public async Task Sounds_AreEverySoundOfTheSongsDrums()
    {
        var (generator, _, _) = Create(1);
        var toms = SoundsOf(generator, FillDrumRole.Toms);

        await Assert.That(toms.Select(x => x.Code).ToArray()).IsEquivalentTo(DrumDefinitions.Tom.ArticulationCodes.Order().ToArray(), CollectionOrdering.Matching);
        await Assert.That(toms.All(x => x.Track == Tom)).IsTrue();
        await Assert.That(SoundsOf(generator, FillDrumRole.Snare)).IsNotEmpty();
    }

    [Test]
    public async Task Run_DownTheToms_ClearsThem_AndTheGroovePlaysOn()
    {
        foreach (var seed in Seeds)
        {
            var setup = Create(seed);
            var filled = ApplyRun(setup, Run(SoundsOf(setup.Generator, FillDrumRole.Toms).Reverse()));
            var toms = Events(filled, Tom, 0, 12);

            // a run of toms to go down, their places and their order checked
            await Assert.That(toms.Length).IsGreaterThan(2);
            await Assert.That(toms.All(x => x.Position is >= 4 and < Line)).IsTrue();
            // down the toms, whose sounds count up with their pitch
            await Assert.That(toms.Select(Articulation).Zip(toms.Skip(1).Select(Articulation)).All(x => x.Second <= x.First)).IsTrue();
            // the drums the run does not play keep the groove
            foreach (var track in new[] { Kick, setup.Snare, HiHat })
                await Assert.That(Events(filled, track, 0, 12).Length).IsEqualTo(Events(setup.Song, track, 0, 12).Length);
        }
    }

    [Test]
    public async Task Run_OnTheSnareAlone_IsARollThatSwells_InPlaceOfTheSnaresGroove()
    {
        var rolls = Seeds.Select(seed =>
            {
                var setup = Create(seed);
                var filled = ApplyRun(setup, SnareRun(setup));
                var roll = Velocities(filled, setup.Snare);
                // the snare's own notes are left out where the roll plays
                var first = Events(filled, setup.Snare, 4, Line).First(x => x.Value.GetStateValue(StateKinds.Velocity) != 0).Position;
                return (Velocities: roll, IsTheRollAlone: Events(filled, setup.Snare, first, Line).Length == Velocities(filled, setup.Snare).Length);
            }
        ).ToArray();

        await Assert.That(rolls.All(x => x.Velocities.Length > 1 && x.IsTheRollAlone)).IsTrue();
        await Assert.That(rolls.Average(x => Swell(x.Velocities))).IsGreaterThan(0.2);
    }

    [Test]
    public async Task Run_PlaysTheGroovesCycle_Finer()
    {
        var offQuarters = 0;
        foreach (var seed in Seeds)
        {
            var setup = Create(seed);
            var toms = Events(ApplyRun(setup, Run([SoundsOf(setup.Generator, FillDrumRole.Toms)[0]]), Backbeat), Tom, 0, 12);

            // 16ths, two ranks finer than the backbeat's quarters, on its cycle
            await Assert.That(toms).IsNotEmpty();
            await Assert.That(toms.All(x => Math.Abs(x.Position * 4 - Math.Round(x.Position * 4)) < 1e-6)).IsTrue();
            offQuarters += toms.Count(x => Math.Abs(x.Position - Math.Round(x.Position)) > 1e-6);
        }

        // and finer than the quarters somewhere
        await Assert.That(offQuarters).IsGreaterThan(0);
    }

    [Test]
    public async Task FillRhythm_KeepsThePhase_AndTheTempoLimitsTheFinestNotes()
    {
        var rhythm = FillRhythm.Of(Backbeat, Layer(2), 0.2, Meter.FourFour);
        var notes = rhythm.Play(new GenerationContext(1), 1, Line, 4, Line, rhythm.MaxRank);

        // 16ths, and at a limit of 16ths a rank finer folds back into 32nds' place, and at 8ths into 8ths
        await Assert.That(rhythm.Fine).IsEqualTo(0.25);
        await Assert.That(FillRhythm.Of(Backbeat, Layer(2), 0.1, Meter.FourFour).Fine).IsEqualTo(0.25);
        await Assert.That(FillRhythm.Of(Backbeat, Layer(2), 0.5, Meter.FourFour).Fine).IsEqualTo(0.5);
        // the strongest notes on the backbeats
        await Assert.That(notes.Where(x => x.Rank == 0).Select(x => x.Position).ToArray()).IsEquivalentTo([5.0, 7.0], CollectionOrdering.Matching);
    }

    [Test]
    public async Task FillRhythm_OverAGrooveAtItsFinest_FoldsBackSparser()
    {
        // a beat's cycle down to 16ths, at a limit of 16ths: a rank finer stays at 16ths, two fold back into 8ths
        var sixteenths = Groove(-2, 0, 2);
        await Assert.That(FillRhythm.Of(sixteenths, Layer(1), 0.25, Meter.FourFour).MaxRank).IsEqualTo(2);
        await Assert.That(FillRhythm.Of(sixteenths, Layer(2), 0.25, Meter.FourFour).MaxRank).IsEqualTo(1);
        // and a slower tempo lets it go finer
        await Assert.That(FillRhythm.Of(sixteenths, Layer(1), 0.1, Meter.FourFour).MaxRank).IsEqualTo(3);
    }

    [Test]
    public async Task ASparseFill_OverAShortSpan_MayKeepNothing()
    {
        // a half-bar cycle, its strongest note on the downbeat, and little kept of the weaker ones
        var sparse = FillRhythm.Of(Groove(-1, 0, 2, fullness: 0.05), StateMap.Default, 0.2, Meter.FourFour);
        var empty = Enumerable.Range(0, 200).Count(x => sparse.Play(new GenerationContext((ulong)x), (ulong)x, Line, Line - 1, Line, sparse.MaxRank).IsEmpty);

        await Assert.That(empty).IsGreaterThan(100);
    }

    [Test]
    public async Task Walks_GoOneWay_Turn_Loop_OrStepAtRandom()
    {
        var context = new GenerationContext(1);

        await Assert.That(FillSounds.Walk(context, FillPath.OneWay, 3, 6)).IsEquivalentTo([0, 0, 1, 1, 2, 2], CollectionOrdering.Matching);
        await Assert.That(FillSounds.Walk(context, FillPath.Turn, 3, 5)).IsEquivalentTo([0, 1, 2, 1, 0], CollectionOrdering.Matching);
        await Assert.That(FillSounds.Walk(context, FillPath.Loop, 3, 7)).IsEquivalentTo([0, 1, 2, 0, 1, 2, 0], CollectionOrdering.Matching);
        await Assert.That(FillSounds.Walk(context, FillPath.Random, 1, 4)).IsEquivalentTo([0, 0, 0, 0], CollectionOrdering.Matching);

        var random = FillSounds.Walk(context, FillPath.Random, 6, 2_000);
        var steps = random.Zip(random.Skip(1), (a, b) => Math.Abs(b - a)).ToArray();
        await Assert.That(random.All(x => x is >= 0 and < 6)).IsTrue();
        await Assert.That(steps.Count(x => x == 1) / (double)steps.Length).IsGreaterThan(FillLayers.NeighbourStepChance * 0.9);
    }

    [Test]
    public async Task AWiderWindow_PlaysSeveralSoundsTogether()
    {
        foreach (var seed in Seeds)
        {
            var setup = Create(seed);
            var tom = SoundsOf(setup.Generator, FillDrumRole.Toms)[0];
            var snare = SoundsOf(setup.Generator, FillDrumRole.Snare).First(x => x.Track == setup.Snare);
            var filled = ApplyRun(setup, Run([tom, snare], FillPath.Loop, 2));
            var toms = Events(filled, Tom, 0, 12).Select(x => x.Position).ToArray();

            // the snare with a tom, a drum a sound at a time
            await Assert.That(toms).IsNotEmpty();
            await Assert.That(toms.All(x => Events(filled, setup.Snare, x, x + 1e-6).Length == 1)).IsTrue();
        }
    }

    [Test]
    public async Task ACymbal_PlaysOnlyTheStrongNotes()
    {
        foreach (var seed in Seeds)
        {
            var setup = Create(seed);
            var crash = SoundsOf(setup.Generator, FillDrumRole.Cymbal).First(x => x.Code == DrumSounds.CrashCymbal1);
            // the cymbal's own rhythm: a bar's cycle, its strongest note alone, as the accents' groove has it
            var grooves = new FillGrooves(Beat, ImmutableDictionary<int, StateMap>.Empty.Add(Cymbal, Groove(0, 0, 0)));
            var filled = Apply(setup, Play(Run([crash, SoundsOf(setup.Generator, FillDrumRole.Toms)[0]], FillPath.Loop, 2)), grooves);

            // a run in 16ths, of which the crash keeps to the beats: its own cycle two ranks finer
            await Assert.That(Events(filled, Cymbal, 0, 12)).IsNotEmpty();
            await Assert.That(Events(filled, Cymbal, 0, 12).All(x => Math.Abs(x.Position - Math.Round(x.Position)) < 1e-6)).IsTrue();
            await Assert.That(Events(filled, Tom, 0, 12).Length).IsGreaterThan(Events(filled, Cymbal, 0, 12).Length);
        }
    }

    [Test]
    public async Task DrawnRuns_MostlyPlayTheSnareAndTheToms_InTheirOrder_WhereTheRhythmIsPlain()
    {
        var setup = Create(1);
        var plain = Enumerable.Range(0, 2_000).Select(_ => setup.Generator.DrawRun(Middle, 0)).ToArray();
        var wild = Enumerable.Range(0, 2_000).Select(_ => setup.Generator.DrawRun(Middle, 1)).ToArray();
        double Conventional(FillRun[] runs) =>
            runs.Count(x => x.Sounds.All(s => s.Role is FillDrumRole.Snare or FillDrumRole.Toms)) / (double)runs.Length;
        double InOrder(FillRun[] runs)
        {
            var codes = runs.Select(x => x.Sounds.Where(s => s.Role == FillDrumRole.Toms).Select(s => s.Code).ToArray()).Where(x => x.Length > 2).ToArray();
            return codes.Count(x => x.Zip(x.Skip(1)).All(p => p.Second < p.First) || x.Zip(x.Skip(1)).All(p => p.Second > p.First)) / (double)codes.Length;
        }

        await Assert.That(plain.All(x => x.Sounds.Length > 0)).IsTrue();
        await Assert.That(Conventional(plain)).IsGreaterThan(0.9);
        await Assert.That(Conventional(wild)).IsLessThan(Conventional(plain) - 0.2);
        await Assert.That(InOrder(plain)).IsGreaterThan(0.95);
        await Assert.That(InOrder(wild)).IsLessThan(InOrder(plain) - 0.3);
        // a roll on the snare alone, now and then
        await Assert.That(plain.Count(x => x.Sounds is [{ Role: FillDrumRole.Snare }]) / (double)plain.Length).IsGreaterThan(0.1);
    }

    [Test]
    public async Task AStopThatRests_SilencesTheDrums_UntilTheLine()
    {
        foreach (var seed in Seeds)
        {
            var setup = Create(seed);
            var (_, _, snare) = setup;
            // a stop of two beats, silent over both, the groove playing on before it
            var filled = Apply(setup, new FillPlay(2, GrooveTreatment.Stop, FillRun.Rest, FillRhythm.PlainLayer));
            var silent = new[] { Kick, snare, HiHat }.Select(x => Events(filled, x, Line - 2, Line).Length).Sum();

            await Assert.That(silent).IsEqualTo(0);
            await Assert.That(Events(filled, Kick, 0, Line - 2).Length).IsEqualTo((int)(Line - 2));
            await Assert.That(Events(filled, Kick, Line, 12).Length).IsEqualTo(4);
        }
    }

    [Test]
    public async Task AStopOnItsStrongestNote_HitsTogetherOnce_ThenStops()
    {
        // a bar's cycle, its strongest note alone, and a layer that leaves it so: stop time
        var bar = Groove(0, 0, 0);
        foreach (var seed in Seeds)
        {
            var setup = Create(seed);
            var (generator, _, snare) = setup;
            var crash = SoundsOf(generator, FillDrumRole.Cymbal).First(x => x.Code == DrumSounds.CrashCymbal1);
            var sounds = new[] { SoundsOf(generator, FillDrumRole.Kick)[0], SoundsOf(generator, FillDrumRole.Snare).First(x => x.Track == snare), crash };
            var filled = Apply(setup, new FillPlay(4, GrooveTreatment.Stop, Run(sounds, width: 3), StateMap.Default), FillGrooves.FromSource(bar));
            // the crash is the fill's own, where the drums stop
            var from = Events(filled, Cymbal, 0, 12).Single().Position;
            var hits = new[] { Kick, snare, HiHat, Cymbal }.SelectMany(x => Events(filled, x, from, Line).Select(e => (x, e.Position))).ToArray();

            await Assert.That(hits.All(x => x.Position.IsEqualToByEpsilon(from))).IsTrue();
            await Assert.That(hits.Select(x => x.x).ToHashSet().SetEquals([Kick, snare, Cymbal])).IsTrue();
        }
    }

    [Test]
    public async Task AHalfBeatOverTheGroove_OnTheOpenHiHat_IsALift()
    {
        var setup = Create(1);
        var open = SoundsOf(setup.Generator, FillDrumRole.HiHat).First(x => x.Code == DrumSounds.OpenHiHat);
        var filled = Apply(setup, new FillPlay(0.5, GrooveTreatment.Keep, Run([open]), FillRhythm.PlainLayer));
        var hiHat = Events(filled, HiHat, Line - 0.5, Line);

        // on the last off-beat, and a 16th after it, as the run's rhythm has it
        await Assert.That(hiHat.Select(x => x.Position).ToArray()).IsEquivalentTo([Line - 0.5, Line - 0.25], CollectionOrdering.Matching);
        await Assert.That(hiHat.All(x => Articulation(x) == DrumDefinitions.HiHat.GetArticulationIndex(DrumSounds.OpenHiHat))).IsTrue();
        // the groove plays on up to it
        await Assert.That(Events(filled, HiHat, 0, Line - 0.5).Length).IsEqualTo(Events(setup.Song, HiHat, 0, Line - 0.5).Length);
    }

    [Test]
    public async Task ATupletGroove_PlaysTheRunOnTheTuplet()
    {
        var triplets = Groove(-2, 0, 2, TripletIndex);
        var toms = Seeds.SelectMany(seed =>
            {
                var setup = Create(seed);
                return Events(ApplyRun(setup, Run(SoundsOf(setup.Generator, FillDrumRole.Toms)), triplets), Tom, 0, 12);
            }
        ).ToArray();

        await Assert.That(toms.All(x => Math.Abs(x.Position * 6 - Math.Round(x.Position * 6)) < 1e-6)).IsTrue();
        await Assert.That(toms.Any(x => Math.Abs(x.Position * 4 - Math.Round(x.Position * 4)) > 1e-6)).IsTrue();
    }

    [Test]
    [Arguments(FillSpeed.SlowsDown)]
    [Arguments(FillSpeed.SpeedsUp)]
    public async Task ChangingSpeed_PlaysTheFinerNotesInItsFasterHalf(FillSpeed speed)
    {
        var finer = 0;
        foreach (var seed in Seeds)
        {
            var setup = Create(seed);
            var roll = Events(ApplyRun(setup, SnareRun(setup, speed)), setup.Snare, 4, Line)
                .Where(x => x.Value.GetStateValue(StateKinds.Velocity) != 0)
                .ToArray();
            var middle = (roll[0].Position + Line) / 2;
            static bool OnAnEighth(double position) => Math.Abs(position * 2 - Math.Round(position * 2)) < 1e-6;
            var (slow, fast) = speed == FillSpeed.SlowsDown
                ? (roll.Where(x => x.Position >= middle), roll.Where(x => x.Position < middle))
                : (roll.Where(x => x.Position < middle), roll.Where(x => x.Position >= middle));

            // the slower half keeps to 8ths, and the faster plays between them
            await Assert.That(slow.All(x => OnAnEighth(x.Position))).IsTrue().Because($"seed {seed}");
            finer += fast.Any(x => !OnAnEighth(x.Position)) ? 1 : 0;
        }

        await Assert.That(finer).IsGreaterThan(Seeds.Count() / 2);
    }

    [Test]
    public async Task Fading_FadesTheRoll()
    {
        var rolls = Seeds.Select(seed =>
            {
                var setup = Create(seed);
                return Velocities(Apply(setup, Play(SnareRun(setup)) with { Fades = true }), setup.Snare);
            }
        ).ToArray();

        // rolls of a few notes, a swell to measure in each
        await Assert.That(rolls.All(x => x.Length > 1)).IsTrue();
        await Assert.That(rolls.Average(Swell)).IsLessThan(-0.2);
    }

    [Test]
    public async Task OddSpan_StartsTheFillOffTheBeat()
    {
        foreach (var seed in Seeds)
        {
            var setup = Create(seed);
            var first = Events(Apply(setup, Play(Run(SoundsOf(setup.Generator, FillDrumRole.Toms)), 2) with { SpanShift = 1 }), Tom, 0, 12)[0];

            await Assert.That(first.Position % 1).IsEqualTo(0.5).Within(1e-9);
        }
    }
}

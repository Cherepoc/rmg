using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.SongGenerators;

public sealed class BassLeadInTest
{
    private const int MaxRank = 2;

    private static readonly Chord Triad = new([0, 2, 4], false, false, ChordShapes.All.First(x => x.Name == "Triad"));
    private static readonly Chord Seventh = new([0, 2, 4, 6], false, false, ChordShapes.All.First(x => x.Name == "Seventh"));

    private static readonly StateMap TrackState = StateMap.FromStates([CompositionStateKinds.NoteDynamics.CreateState(1.0)]);

    /// <summary>The first bar of a pattern, of the chords and roots given at its bar lines and half bars, asking to lead in or not.</summary>
    private static StateTimelineMap BarStates(ChordApproach approach, (double Position, Chord Chord, double Root)[] chords)
    {
        return StateTimelineMap.Create(
            Meter.FourFour.PatternDuration,
            [
                StateTimeline.Create(Meter.FourFour.PatternDuration, StateKinds.ChordApproach, [((int)approach).ToTimelineItem(0.0)]),
                StateTimeline.Create(Meter.FourFour.PatternDuration, CompositionStateKinds.RoleChord, chords.Select(x => ImmutableArray.Create(x.Chord).ToTimelineItem(x.Position))),
                StateTimeline.Create(Meter.FourFour.PatternDuration, StateKinds.ChordRoot, chords.Select(x => ((int)x.Root).ToTimelineItem(x.Position))),
                // the progression's chords change where the root does
                StateTimeline.Create(
                    Meter.FourFour.PatternDuration,
                    StateKinds.ChordChange,
                    chords.Where((x, i) => i == 0 || x.Root != chords[i - 1].Root).Select((x, i) => (i + 1).ToTimelineItem(x.Position))
                )
            ]
        );
    }

    private static EventTimeline<StateMap> Notes(params double[] positions)
    {
        return EventTimeline.Create(
            Meter.FourFour.BarDuration,
            positions.Select(x => StateMap.FromStates([StateKinds.Velocity.CreateState(1.0), CompositionStateKinds.BeatRank.CreateState(0)]).MergeWith(BeatAccent.StateOf(1, MaxRank, 1, 0)).ToTimelineItem(x))
        );
    }

    [Test]
    public async Task ABarThatLeadsIntoAChange_PlaysTheNoteSoundingInItsLastBeat_OverTheChordThere_Lightly()
    {
        var barStates = BarStates(ChordApproach.HalfStepBelow, [(0, Triad, 0), (2, Seventh, 0), (4, Triad, 3)]);

        var notes = PatternGenerator.LeadIn(Notes(0, 1), TrackState, barStates, 0, MaxRank, Meter.FourFour);

        await Assert.That(notes.Select(x => x.Position)).IsEquivalentTo([0.0, 1, 3], CollectionOrdering.Matching);
        var pickup = notes[^1].Value;
        await Assert.That(pickup.GetStateValue(StateKinds.ChordNotePitchOffsets).SequenceEqual(Seventh.Heights)).IsTrue();
        await Assert.That(pickup.GetStateValue(CompositionStateKinds.BeatRank)).IsEqualTo(MaxRank);
        // as lightly as the weakest beat, its drawn velocity its source's and its accent its own beat's, the source's taken out
        await Assert.That(pickup.GetStateValue(StateKinds.Velocity)).IsEqualTo(1).Within(1e-9);
        await Assert.That(BeatAccent.Of(notes[0].Value)).IsEqualTo(BeatAccent.GetAccent(0, MaxRank)).Within(1e-9);
        await Assert.That(BeatAccent.Of(pickup)).IsEqualTo(0).Within(1e-9);
        await Assert.That(pickup.GetStateValue(CompositionStateKinds.LinePickup)).IsEqualTo(1);
    }

    [Test]
    [Arguments(ChordApproach.None, 3.0, 0.0)]
    [Arguments(ChordApproach.ScaleStep, 3.0, 3.5)]
    public async Task ABarThatDoesNotLead_OrHasANoteInItsLastBeat_IsLeftAsItIs(ChordApproach approach, double nextRoot, double lastNote)
    {
        var barStates = BarStates(approach, [(0, Triad, 0), (4, Triad, nextRoot)]);
        var notes = Notes(lastNote == 0 ? [0.0] : [0.0, lastNote]);

        var led = PatternGenerator.LeadIn(notes, TrackState, barStates, 0, MaxRank, Meter.FourFour);

        await Assert.That(led.Select(x => x.Position)).IsEquivalentTo(notes.Select(x => x.Position), CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(3, 3)]
    [Arguments(0, 2)]
    public async Task APickup_StaysWhereTheBassLeadsIntoANewChord_AsTheSongPutTogetherKnows(int nextRoot, int expectedNotes)
    {
        // C, a pickup in the last beat, and the next bar's note over F, or over C again, where no chord changes
        StateMap Note(int root, int pickup) => StateMap.FromStates(
            [
                StateKinds.ChordNotePitchOffsets.CreateState(Triad.Heights),
                StateKinds.ChordRoot.CreateState(root),
                CompositionStateKinds.LinePickup.CreateState(pickup),
                CompositionStateKinds.LineApproach.CreateState(pickup > 0 ? (int)ChordApproach.HalfStepBelow : 0)
            ]
        );
        var bass = new Rmg.Core.Songs.PitchInstrumentTrack(StateMap.Default, 0, -3, -2, Rmg.Core.Songs.TrackRole.Bass, 0);
        var song = TrackEventStateTimelineMap.Create(
            8,
            [
                new KeyValuePair<int, EventStateTimelineMap<StateMap>>(
                    0,
                    EventTimeline.Create(8, [Note(0, 0).ToTimelineItem(0), Note(0, 1).ToTimelineItem(3), Note(nextRoot, 0).ToTimelineItem(4)])
                        .ToEventStateTimelineMap(StateMap.Default)
                )
            ],
            // the chords change on the bar line, whether the chord is another or the same
            StateMap.FromStates([StateKinds.ScaleOffsets.CreateState([0, 2, 4, 5, 7, 9, 11])]).ToStateTimelineMap(8)
                .MergeWith(StateTimelineMap.Create(8, [StateTimeline.Create(8, StateKinds.ChordChange, [1.ToTimelineItem(0.0), 2.ToTimelineItem(4.0)])]))
        );

        // one section of a pattern of one phrase, which restates nothing
        var map = new SongMap(Meter.FourFour, new IntroSpan(IntroKind.Cold, 0), [new SectionSpan(0, 0, 8, Meter.FourFour, 0)], new EndingSpan(EndingKind.Open, 8, 0, 0), [0]);
        var placed = LinePattern.Place(song, 0, bass, BassLeadingLayers.Line, map);

        await Assert.That(placed.TrackTimelineMap[0].EventTimeline.Count).IsEqualTo(expectedNotes);
    }
}

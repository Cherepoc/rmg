using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Rendering;

/// <summary>A riff's or a lead's long notes tremolo-picked (<see cref="Articulations.Tremolo" />), a genre's, at its speed.</summary>
public sealed class TremoloTest
{
    /// <summary>
    ///     In an appearance a part tremolo-picks in, every note of its plucked instrument a beat or longer is picked, but one it
    ///     mutes, bends or ornaments, its strokes no quicker than a picker's hand but at an 8th, a fast genre's at the finest
    ///     step the tempo allows, a measured one's at an 8th or a 16th.
    /// </summary>
    [Test]
    [Arguments("blackMetal", true)]
    [Arguments("thrash", false)]
    public async Task APickingAppearancesNotes_AreTremoloPicked_NoQuickerThanTheHand(string genre, bool fast)
    {
        var picking = GenrePresets.With(genre, GenreChoices.Articulation, ("tremolo", 1));
        var (sections, strokes, picked, rates) = (0, 0, 0, new List<double>());
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: picking))))
        foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.Tremolo))
        {
            sections++;
            var definition = (PitchInstrumentTrack)song.Song.TrackDefinitions[entry.Track];
            var (index, _) = ((int, double))entry.Value!;
            // but in stop time, its phrases, in a bar of ensemble hits and under a drum solo's hits, whose hits a tremolo leaves
            // struck (Articulations.PicksOutOf)
            var stopped = song.Trace.Where(x => x.Point == TracePoints.StopTime).SelectMany(x => (ImmutableArray<double>)x.Value!).ToArray();
            var hits = song.Trace.Where(x => x.Point == TracePoints.EnsembleHits).SelectMany(x => (ImmutableArray<double>)x.Value!).ToArray();
            bool InStopTime(double at) => song.Map.Sections.Any(s => stopped.Any(x => Math.Abs(x - s.Start) < 1e-6) && at >= s.Start - 1e-9 && at < s.Start + s.Meter.PhraseDuration - 1e-9)
                                          || song.Map.Sections.Any(s => hits.Any(x => at >= x - 1e-9 && at < x + s.Meter.BarDuration - 1e-9 && s.IsWithin(x)))
                                          || song.Solos.Any(x => x.Value is { IsDrumSolo: true, HitEvery: > 0 } && song.Map.Sections[x.Key].IsWithin(at));
            // but the ending's final chord, which the band strikes once
            var notes = song.Song.Notes!.GetValueOrDefault(entry.Track)?.Where(x => song.Map.PlayingAt(x.Position) is { Index: var at, IsEnding: var ending } && at == index
                                                                                    && !(ending && FormLayers.HasFinalChord(song.Map.Ending.Kind))).ToArray() ?? [];
            // (but its last stroke where it holds on past its appearance's end, and a solo's)
            foreach (var note in notes.Where(x => !InStopTime(x.Position) && InstrumentTraits.Has(InstrumentsOverTime.ProgramOf(x.Value.State, definition.InstrumentCode), InstrumentTrait.Strums)
                                                  && x.Value.State.GetStateValue(CompositionStateKinds.PalmMute) == 0 && x.Value.State.GetStateValue(CompositionStateKinds.Bend) == 0
                                                  && x.Value.State.GetStateValue(CompositionStateKinds.Ornament).IsDefaultOrEmpty && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0
                                                  && !(x.Value.State.GetStateValue(CompositionStateKinds.Picked) > 0 && x.Position + x.Value.Duration > song.Map.PlayingAt(x.Position)!.Value.Span.End - 1e-9)))
                // as long as it sounds before the part's next note, which the hand moves to
                await Assert.That(Math.Min(note.Value.Duration, notes.Where(x => x.Position > note.Position + 1e-9).Select(x => x.Position - note.Position).DefaultIfEmpty(double.MaxValue).Min()))
                    .IsLessThan(Articulations.TremoloStrokes * Articulations.TremoloSteps[0]).Because($"seed {song.Seed}, track {entry.Track} at {note.Position}");
            // the strokes, each a step after the one before, no quicker than the hand but at a 16th, a fast
            // picker's never slower than it could, a measured one's 16ths
            // (a note's strokes among those of another struck with it apart, by their pitches)
            foreach (var (a, b) in notes.GroupBy(x => string.Join(",", x.Value.Pitches)).SelectMany(x => x.Zip(x.Skip(1)))
                         .Where(x => x.First.Value.State.GetStateValue(CompositionStateKinds.Picked) is var stroke and > 0 && x.Second.Value.State.GetStateValue(CompositionStateKinds.Picked) == stroke + 1))
            {
                strokes++;
                var step = b.Position - a.Position;
                var perSecond = 1 / (song.Rendered.SecondsAt(b.Position) - song.Rendered.SecondsAt(a.Position));
                rates.Add(perSecond);
                await Assert.That(Articulations.TremoloSteps.Take(fast ? 4 : 2).Any(s => Math.Abs(step - s) < 1e-6)).IsTrue().Because($"seed {song.Seed} at {a.Position}");
                // no quicker than the hand, but at an 8th, at a tempo too fast for 16ths
                if (step < Articulations.TremoloSteps[0] - 1e-6)
                    await Assert.That(perSecond).IsLessThanOrEqualTo(Articulations.FastStrokes + 0.01).Because($"seed {song.Seed} at {a.Position}");
            }

            // and a note's strokes outside a build at the finest step its part picks that the hand plays at the quicker tempo
            // of its start and its end, an 8th where none is
            double BeatsPerSecond(double at) => Meter.BeatsPerSecond(song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetEffectiveStateMapAt(at).GetStateValue(StateKinds.Tempo));
            foreach (var group in notes.GroupBy(x => string.Join(",", x.Value.Pitches)))
            {
                var played = group.ToArray();
                for (var i = 0; i < played.Length; i++)
                {
                    if (played[i].Value.State.GetStateValue(CompositionStateKinds.Picked) != 1)
                        continue;
                    var run = played.Skip(i).Select((x, k) => (x, k)).TakeWhile(x => x.x.Value.State.GetStateValue(CompositionStateKinds.Picked) == x.k + 1).Select(x => x.x).ToArray();
                    var choice = run[0].Value.State.GetStateValue(CompositionStateKinds.Articulation).Value;
                    if (run.Length < 2 || choice.BuildFrom > 0)
                        continue;
                    var perSecond = Math.Max(BeatsPerSecond(run[0].Position), BeatsPerSecond(run[^1].Position + run[^1].Value.Duration - 1e-6));
                    var finest = Articulations.TremoloSteps.Where(x => x >= choice.TremoloStep - 1e-9).LastOrDefault(x => perSecond / x <= Articulations.FastStrokes + 1e-9, Articulations.TremoloSteps[0]);
                    picked++;
                    foreach (var (a, b) in run.Zip(run.Skip(1)))
                        await Assert.That(b.Position - a.Position).IsEqualTo(finest).Within(1e-6).Because($"seed {song.Seed} at {a.Position}, picking {choice.TremoloStep} at {perSecond:F2} beats a second");
                }
            }
        }

        rates.Sort();
        Console.WriteLine($"{genre}: {sections} sections picking, {strokes} strokes, a median {rates.ElementAtOrDefault(rates.Count / 2):F1} a second, from {rates.FirstOrDefault():F1} to {rates.LastOrDefault():F1}");
        await Assert.That(sections).IsGreaterThan(3);
        await Assert.That(strokes).IsGreaterThan(100);
        await Assert.That(picked).IsGreaterThan(10);
    }

    /// <summary>The plainest of the songs pick no tremolo, the songs' own chance of it none.</summary>
    [Test]
    public async Task ThePlainestSongs_PickNoTremolo()
    {
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Base: 0))))
            await Assert.That(song.Trace.Any(x => x.Point == TracePoints.Tremolo)).IsFalse().Because($"seed {song.Seed}");
    }

    /// <summary>
    ///     A held line's note runs on to its next within its phrase; one stopping at a change of chord leaves the next note,
    ///     of the chord there, struck at the change; a phrase's end and a stretch held silent stop it, the next phrase after a
    ///     breath.
    /// </summary>
    [Test]
    public async Task AHeldLine_RunsOnToItsNextNote_StrikingItAtAChangeItWaitsAfter()
    {
        var held = Rmg.Core.Events.StateMap.FromStates([CompositionStateKinds.Articulation.CreateState(new Rmg.Core.Events.LayerValue<ArticulationChoice>(Rmg.Core.Events.StateDepths.Note, new(PartArticulation.Holds, 0.25, 0)))]);
        Rmg.Core.Events.TimelineItem<RealizedNote> Note(double at) => new(at, new RealizedNote([40], 0.8, 0.5, held));
        // phrases of four beats, a change of chord at 3, the part held silent from 13, a note there not held, as a stop's hit
        var played = Articulations.Held(Rmg.Core.Events.EventTimeline.Create(16, [Note(0), Note(1), Note(2), Note(3.5), Note(5), Note(8), Note(12.5), Note(14)]), x => x.State.GetStateValue(CompositionStateKinds.Articulation).Value.Articulates.HasFlag(PartArticulation.Holds), [3],
            position => Math.Floor(position / 4) * 4 + 4, position => position < 13 ? 13 : position).Select(x => (x.Position, x.Value.Duration)).ToArray();
        await Assert.That(played).IsEquivalentTo(new[] { (0.0, 1.0), (1.0, 1.0), (2.0, 1.0), (3.0, 1.0), (5.0, 3.0), (8.0, 4.0), (12.5, 0.5), (14.0, 0.5) });
    }

    /// <summary>
    ///     The steps a build can pick faster: from an 8th to a 32nd three at a beat a second, from a sextuplet one, and from a
    ///     16th at two and a half beats a second one, the 32nd too quick for the hand there.
    /// </summary>
    [Test]
    [Arguments(0.5, 0.125, 1.0, 3)]
    [Arguments(1 / 6.0, 0.125, 1.0, 1)]
    [Arguments(0.25, 0.125, 2.5, 1)]
    [Arguments(0.5, 0.25, 1.0, 1)]
    public async Task ABuildsSteps_AreThoseFasterThanItsStart_ThatTheHandPlays(double from, double finest, double beatsPerSecond, int steps) =>
        await Assert.That(Articulations.StepsUp(from, finest, beatsPerSecond)).IsEqualTo(steps);

    /// <summary>
    ///     A build's held note picked faster each quarter of its bar, from an 8th an 8th, a 16th, a sextuplet and a 32nd at a beat
    ///     a second, from a 16th the part picked before never slower than it, and at a tempo too fast for its finest, no quicker
    ///     than the hand.
    /// </summary>
    [Test]
    [Arguments(1.0, 0.5, new[] { 0.5, 0.25, 1 / 6.0, 0.125 })]
    [Arguments(1.0, 0.25, new[] { 0.25, 1 / 6.0, 0.125, 0.125 })]
    [Arguments(3.0, 0.5, new[] { 0.5, 0.25, 0.25, 0.25 })]
    public async Task ABuild_PicksFasterEachQuarterOfItsBar_FromItsStep_NoQuickerThanTheHand(double beatsPerSecond, double from, double[] steps)
    {
        var state = Rmg.Core.Events.StateMap.FromStates([CompositionStateKinds.Articulation.CreateState(new Rmg.Core.Events.LayerValue<ArticulationChoice>(Rmg.Core.Events.StateDepths.Note,
            new(PartArticulation.Holds, Articulations.TremoloSteps[^1], from)))]);
        var picked = Articulations.Tremolo(Rmg.Core.Events.EventTimeline.Create(4, [new Rmg.Core.Events.TimelineItem<RealizedNote>(0, new RealizedNote([40], 0.8, 4, state))]), 29,
            _ => 4, _ => beatsPerSecond, 0.01, position => (int)Math.Floor(position + 1e-9)).ToArray();
        foreach (var (a, b) in picked.Zip(picked.Skip(1)))
            await Assert.That(b.Position - a.Position).IsEqualTo(steps[(int)Math.Floor(a.Position + 1e-9)]).Within(1e-9).Because($"at {a.Position}");
    }

    /// <summary>A genre's preset with an articulation's chance at every end, the rest of its own.</summary>
    private static Genre WithArticulation(string preset, string option)
    {
        var genre = GenrePresets.Genre(preset);
        return genre with
        {
            Choices = genre.Choices.SetItem(GenreChoices.Articulation.Name,
                genre.Choices[GenreChoices.Articulation.Name].SetItem(option, new Rmg.Core.Probabilities.ByConvention(1, 1, 1)))
        };
    }

    /// <summary>
    ///     A build into a louder appearance, every time a part may: its notes only in the last bar of an appearance the song
    ///     lifts out of into the next, or pushed an 8th before it, never a calm one's nor the last before the ending, and some
    ///     in every genre's songs.
    /// </summary>
    [Test]
    [Arguments("postRock")]
    [Arguments("blackMetal")]
    public async Task ABuild_PlaysOnlyInTheLastBar_BeforeALouderAppearance(string preset)
    {
        var genre = WithArticulation(preset, "tremoloBuild");
        var built = 0;
        foreach (var seed in Enumerable.Range(0, 64))
        {
            var song = TestCorpus.Get(seed, new SongOverrides(Genre: genre));
            var decisions = SongDecisions.Draw(TestCorpus.SongSeed(seed), new SongOverrides(Genre: genre), false, CancellationToken.None);
            foreach (var (_, timeline) in song.Song.Notes!)
            foreach (var note in timeline.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Articulation).Value.BuildFrom > 0))
            {
                built++;
                var because = $"seed {seed} at {note.Position}";
                var play = song.Map.PlayingAt(note.Position) ?? throw new InvalidOperationException(because);
                var section = song.Map.Sections[play.Index];
                await Assert.That(play.IsEnding).IsFalse().Because(because);
                // but an 8th early where the section pushes its changes, the bar's first chord with them (Pushes)
                var pushes = song.Trace.Any(x => x.Point == TracePoints.Push && x.Section == section.SectionId && x.Value is true);
                await Assert.That(note.Position).IsGreaterThanOrEqualTo(section.LastBar - (pushes ? Pushes.Early : 0) - 1e-9).Because(because);
                await Assert.That(play.Index + 1).IsLessThan(song.Map.Sections.Length).Because(because);
                await Assert.That(decisions.LiftsInto(play.Index)).IsTrue().Because(because);
                await Assert.That(decisions.SectionOf(section.SectionId).Form.Kind).IsNotEqualTo(SectionFormKind.Calm).Because(because);
            }
        }

        await Assert.That(built).IsGreaterThan(0).Because(preset);
    }

    /// <summary>
    ///     A part picks in its appearances of more energy (<see cref="Articulations.TremoloLean" />): the energy of those it picks
    ///     in above the energy of those it plays plain, on average, over the songs' parts that pick at all; a calibration.
    /// </summary>
    [Test]
    public async Task APart_PicksInItsLouderAppearances()
    {
        var differences = new[] { "postRock", "blackMetal" }.SelectMany(preset => TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
        {
            var song = TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(preset)));
            // every appearance's energy, its section's, as the trace records it
            var bySection = song.Trace.Where(x => x.Point == TracePoints.SectionEnergy).GroupBy(x => x.Section).ToDictionary(x => x.Key, x => ((SectionEnergyTrace)x.First().Value!).Energy);
            double[] energies = [..song.Map.Sections.Select(x => bySection[x.SectionId])];
            return song.Trace.Where(x => x.Point == TracePoints.Tremolo).GroupBy(x => x.Track).Select(track =>
            {
                var picked = track.Select(x => (((int Index, double Step))x.Value!).Index).ToHashSet();
                var plain = Enumerable.Range(0, energies.Length).Where(x => !picked.Contains(x)).ToArray();
                return plain.Length == 0 ? double.NaN : picked.Average(x => energies[x]) - plain.Average(x => energies[x]);
            }).Where(x => !double.IsNaN(x)).ToArray();
        }).SelectMany(x => x)).ToArray();

        var louder = differences.Count(x => x > 0) / (double)Math.Max(1, differences.Length);
        Console.WriteLine($"{differences.Length} picking parts, {louder:P0} picking in appearances of more energy than their plain ones, by {differences.DefaultIfEmpty(0).Average():F3} on average");
        await Assert.That(differences.Length).IsGreaterThan(20);
        // measured over 347 parts: 94%, by 0.866, and 53%, by 0.005, with the lean off (3 November 2026)
        await Assert.That(louder).IsGreaterThan(0.75);
    }
}

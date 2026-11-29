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
            // the strokes, each a step after the one before, no quicker than the hand but at an 8th, a measured one's 16ths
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
        var held = Rmg.Core.Events.StateMap.FromStates([CompositionStateKinds.Articulation.CreateState(new Rmg.Core.Events.LayerValue<ArticulationChoice>(Rmg.Core.Events.StateDepths.Note, new(PartArticulation.Holds, 0.25, 0, 0)))]);
        Rmg.Core.Events.TimelineItem<RealizedNote> Note(double at) => new(at, new RealizedNote([40], 0.8, 0.5, held));
        // phrases of four beats, a change of chord at 3, the part held silent from 13, a note there not held, as a stop's hit
        var played = Articulations.Held(Rmg.Core.Events.EventTimeline.Create(16, [Note(0), Note(1), Note(2), Note(3.5), Note(5), Note(8), Note(12.5), Note(14)]), x => x.State.GetStateValue(CompositionStateKinds.Articulation).Value.Articulates.HasFlag(PartArticulation.Holds), [3],
            position => new Place(0, 0, position % 4, Meter.FourFour, position % 4), position => Math.Floor(position / 4) * 4 + 4, position => position < 13 ? 13 : position).Select(x => (x.Position, x.Value.Duration)).ToArray();
        await Assert.That(played).IsEquivalentTo(new[] { (0.0, 1.0), (1.0, 1.0), (2.0, 1.0), (3.0, 1.0), (5.0, 3.0), (8.0, 4.0), (12.5, 0.5), (14.0, 0.5) });
    }

    /// <summary>
    ///     A held line's next note struck at the change it waits after plays the accent its own rhythm gives the change's
    ///     place in its bar's own meter, not the place it came from: its rank there, its velocity moved by its accent there
    ///     less its accent where it was (<see cref="BeatAccent.RestrikeAt(RealizedNote, Meter, double)" />).
    /// </summary>
    [Test]
    public async Task AHeldLinesNote_StruckAtAChange_PlaysTheAccentOfItsPlaceThere()
    {
        var held = BeatAccent.StateOf(1, 2, 1, 0).With(CompositionStateKinds.BeatRank, 2)
            .MergeWith(StateMap.FromStates([CompositionStateKinds.Articulation.CreateState(new LayerValue<ArticulationChoice>(StateDepths.Note, new(PartArticulation.Holds, 0.25, 0, 0)))]));
        TimelineItem<RealizedNote> Note(double at) => new(at, new RealizedNote([40], 0.8, 0.5, held.With(StateKinds.Velocity, 0.8)));
        // a change of chord at 3 in a bar of 4/4, which the note at 3.5 is struck at
        var played = Articulations.Held(EventTimeline.Create(8, [Note(2), Note(3.5)]), _ => true, [3],
            position => new Place(0, 0, position % 4, Meter.FourFour, position % 4), position => 4, position => 8).ToArray();
        var expected = BeatAccent.RestrikeAt(held, Meter.FourFour, 3);
        await Assert.That(expected.GetStateValue(CompositionStateKinds.BeatRank)).IsNotEqualTo(2);
        await Assert.That(played[1].Position).IsEqualTo(3.0);
        await Assert.That(played[1].Value.State.GetStateValue(CompositionStateKinds.BeatRank)).IsEqualTo(expected.GetStateValue(CompositionStateKinds.BeatRank));
        await Assert.That(played[1].Value.Velocity).IsEqualTo(0.8 + BeatAccent.Of(expected) - BeatAccent.Of(held)).Within(1e-12);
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
        await Assert.That(Articulations.StepsUp(from, finest, beatsPerSecond, true)).IsEqualTo(steps);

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
            new(PartArticulation.Holds, Articulations.TremoloSteps[^1], from, 0)))]);
        var picked = Articulations.Tremolo(Rmg.Core.Events.EventTimeline.Create(4, [new Rmg.Core.Events.TimelineItem<RealizedNote>(0, new RealizedNote([40], 0.8, 4, state))]), 29,
            _ => 4, _ => beatsPerSecond, 0.01, position => (int)Math.Floor(position + 1e-9), _ => []).ToArray();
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
    ///     A build into a drop, every time a part may and at every lift a drop: a stuttered part's strokes only over the drop's
    ///     build bars, the snare roll's, but a note's first pushed an 8th before them where its section pushes, each after a note's first on its bar's grid, 8ths in the first, 16ths and then 32nds
    ///     toward the drop, in a bar the grid does not divide too, never across a bar line but a hand's where it comes sooner
    ///     than the hand plays, a synth's a step of it apart, a hand's no quicker than the hand, and none sounding past the build into the bar before the drop, which a silent drop
    ///     rests and a filtered one plays as the part plays; some in silent drops, and in a genre filtering its drops in filtered.
    /// </summary>
    [Test]
    [Arguments("trance", "4/4", true)]
    [Arguments("trance", "13/16", true)]
    [Arguments("trance", "15/16", true)]
    [Arguments("djent", "4/4", false)]
    public async Task ABuildIntoADrop_StrikesOnTheRollsGrid_OverItsBars_NotIntoTheBarBeforeTheDrop(string preset, string meter, bool filters)
    {
        var genre = WithArticulation(preset, "tremoloBuild");
        genre = genre with
        {
            Choices = genre.Choices.SetItem(GenreChoices.Drop.Name, genre.Choices[GenreChoices.Drop.Name].SetItem("lifts", new Rmg.Core.Probabilities.ByConvention(1, 1, 1)))
                .SetItem(GenreChoices.Meter.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add(meter, new(1, 1, 1)))
        };
        var (strokes, hand, bySilent, byFiltered, steps) = (0, 0, 0, 0, new SortedSet<double>());
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var drops = song.Trace.Where(x => x.Point is TracePoints.Drop or TracePoints.FilteredDrop).ToArray();
            // the builds' bars, each drop's
            var spans = drops.Select(x => (double)x.Value!).Select(drop => FormLayers.BuildOf(song.Map, drop, song.Map.Sections.First(s => Math.Abs(s.End - drop) < 1e-6).Meter.BarDuration)).ToArray();
            // no stroke of a build into a drop outside the bars of one, but a note's first an 8th early where its section pushes
            // its changes, the build's first chord with them (Pushes)
            bool Pushing(double position) => song.Map.PlayingAt(position) is { } play
                                            && song.Trace.Any(x => x.Point == TracePoints.Push && x.Section == song.Map.Sections[play.Index].SectionId && x.Value is true);
            foreach (var (track, timeline) in song.Song.Notes!)
            foreach (var stroke in timeline.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Articulation).Value.BuildTo > 0 && x.Value.State.GetStateValue(CompositionStateKinds.Picked) > 0))
            {
                var early = stroke.Value.State.GetStateValue(CompositionStateKinds.Picked) == 1 && Pushing(stroke.Position) ? Pushes.Early : 0;
                await Assert.That(spans.Any(x => stroke.Position >= x.From - early - 1e-9 && stroke.Position < x.To - 1e-9)).IsTrue().Because($"seed {song.Seed}, track {track} at {stroke.Position}");
            }
            foreach (var entry in drops)
            {
                var drop = (double)entry.Value!;
                var section = song.Map.Sections.First(x => Math.Abs(x.End - drop) < 1e-6);
                var bar = section.Meter.BarDuration;
                var gap = drop - song.Map.BarBefore(drop);
                var first = gap - FormLayers.BuildRollBars * bar;
                double BarLineAfter(double at) => first + (Math.Floor((at - first) / bar + 1e-9) + 1) * bar;
                var stuttered = false;
                foreach (var (track, timeline) in song.Song.Notes!)
                {
                    if (song.Song.TrackDefinitions[track] is not PitchInstrumentTrack definition)
                        continue;
                    var picked = timeline.Where(x => x.Position >= first - 1e-9 && x.Position < gap - 1e-9 && x.Position >= section.Start - 1e-9
                                                     && x.Value.State.GetStateValue(CompositionStateKinds.Picked) > 0).ToArray();
                    foreach (var stroke in picked)
                    {
                        var because = $"seed {song.Seed}, track {track} at {stroke.Position}, the drop at {drop}, {stroke.Value.State.GetStateValue(CompositionStateKinds.Articulation).Value} picked {stroke.Value.State.GetStateValue(CompositionStateKinds.Picked)} for {stroke.Value.Duration}";
                        strokes++;
                        stuttered = true;
                        var k = (int)Math.Floor((stroke.Position - first) / bar + 1e-9);
                        var step = FormLayers.BuildRollStart / Math.Pow(2, k);
                        steps.Add(step);
                        // (but a note's first, struck where the line strikes it)
                        var on = (stroke.Position - (first + k * bar)) / step;
                        if (stroke.Value.State.GetStateValue(CompositionStateKinds.Picked) > 1)
                            await Assert.That(Math.Abs(on - Math.Round(on))).IsLessThan(1e-6).Because(because);
                        await Assert.That(stroke.Position + stroke.Value.Duration).IsLessThanOrEqualTo(gap + 1e-6).Because(because);
                    }

                    // a note's strokes never across a bar line, a synth's a step of its bar's grid apart, a hand's no quicker
                    // than the hand
                    foreach (var (a, b) in picked.GroupBy(x => string.Join(",", x.Value.Pitches)).SelectMany(x => x.Zip(x.Skip(1)))
                                 .Where(x => x.First.Value.State.GetStateValue(CompositionStateKinds.Picked) is var stroke and > 0 && x.Second.Value.State.GetStateValue(CompositionStateKinds.Picked) == stroke + 1))
                    {
                        var because = $"seed {song.Seed}, track {track} at {a.Position}";
                        var byHand = Articulations.ByHand(InstrumentsOverTime.ProgramOf(a.Value.State, definition.InstrumentCode));
                        // (but a hand's where the bar line comes sooner than it plays)
                        if (!byHand || song.Rendered.SecondsAt(BarLineAfter(a.Position)) - song.Rendered.SecondsAt(a.Position) >= 1 / Articulations.FastStrokes)
                            await Assert.That(b.Position).IsLessThanOrEqualTo(BarLineAfter(a.Position) + 1e-6).Because(because);
                        if (byHand)
                        {
                            hand++;
                            await Assert.That(1 / (song.Rendered.SecondsAt(b.Position) - song.Rendered.SecondsAt(a.Position))).IsLessThanOrEqualTo(Articulations.FastStrokes + 0.01).Because(because);
                        }
                        else if (a.Value.State.GetStateValue(CompositionStateKinds.Picked) > 1 && b.Position < BarLineAfter(a.Position) - 1e-6)
                            await Assert.That(b.Position - a.Position).IsEqualTo(FormLayers.BuildRollStart / Math.Pow(2, Math.Floor((a.Position - first) / bar + 1e-9))).Within(1e-6).Because(because);
                    }
                }

                if (stuttered && entry.Point == TracePoints.Drop) bySilent++;
                if (stuttered && entry.Point == TracePoints.FilteredDrop) byFiltered++;
            }
        }

        Console.WriteLine($"{preset} in {meter}: {strokes} strokes into {bySilent} silent drops and {byFiltered} filtered, {hand} of a hand's, at steps {string.Join(", ", steps)}");
        await Assert.That(bySilent).IsGreaterThan(0);
        if (filters)
            await Assert.That(byFiltered).IsGreaterThan(0);
        else
            await Assert.That(hand).IsGreaterThan(0);
        await Assert.That(steps.Count).IsEqualTo(FormLayers.BuildRollBars);
    }

    /// <summary>
    ///     A part given a build plays it: every note a build's, the last bar's or a drop's, on an instrument that strikes a
    ///     build again, a plucked one or a synth, as a part on another would hold its notes through the build's rests and
    ///     strike nothing again; over the genres that build and Trance's, a build every time a part may.
    /// </summary>
    [Test]
    [Arguments("postRock")]
    [Arguments("surf")]
    [Arguments("blackMetal")]
    [Arguments("trance")]
    public async Task APartGivenABuild_PlaysItOnAnInstrumentThatStrikesItAgain(string preset)
    {
        var genre = WithArticulation(preset, "tremoloBuild");
        var built = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        foreach (var (track, timeline) in song.Song.Notes!)
        {
            if (song.Song.TrackDefinitions[track] is not PitchInstrumentTrack definition)
                continue;
            foreach (var note in timeline.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Articulation).Value.BuildFrom > 0))
            {
                built++;
                var program = InstrumentsOverTime.ProgramOf(note.Value.State, definition.InstrumentCode);
                await Assert.That(InstrumentTraits.Has(program, InstrumentTrait.Strums) || InstrumentTraits.Has(program, InstrumentTrait.Filters))
                    .IsTrue().Because($"seed {song.Seed}, track {track} ({definition.Role}, program {program}) at {note.Position}");
            }
        }

        await Assert.That(built).IsGreaterThan(0).Because(preset);
    }

    /// <summary>
    ///     Trance's drops a part stutters into, its own songs with its tremolo build and the same songs without it, none; a
    ///     calibration, its target in <see cref="TremoloBuildReportTest.DropBuilds" />.
    /// </summary>
    [Test]
    public async Task SomeOfTrancesDrops_AreStutteredInto_NoneWithoutItsBuild()
    {
        double Share(Genre genre)
        {
            var drops = TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
            {
                var song = TestCorpus.Get(seed, new SongOverrides(Genre: genre));
                return song.Trace.Where(x => x.Point is TracePoints.Drop or TracePoints.FilteredDrop).Select(x => (double)x.Value!)
                    .Select(drop => song.Song.Notes!.Values.Any(t => t.Any(n => n.Value.State.GetStateValue(CompositionStateKinds.Articulation).Value.BuildTo is var to and > 0
                                                                                 && Math.Abs(to + song.Map.BarBefore(drop) - drop) < 1e-6 && n.Value.State.GetStateValue(CompositionStateKinds.Picked) > 0))).ToArray();
            }).SelectMany(x => x).ToArray();
            return drops.Count(x => x) / (double)Math.Max(1, drops.Length);
        }

        var (on, off) = (Share(GenrePresets.Genre("trance")), Share(TremoloBuildReportTest.Without("trance")));
        Console.WriteLine($"trance: {on:P0} of its drops stuttered into, {off:P0} without its build");
        // measured over 64 songs at five offsets of the corpus, 0 to 4,000,000: 35% to 50% (41% at 0), and none without (22 November 2026)
        await Assert.That(on).IsGreaterThan(0.15);
        await Assert.That(off).IsEqualTo(0);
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

using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using static Rmg.Tests.Lanes.PointsTest;

namespace Rmg.Tests.Lanes;

/// <summary>
///     The parts' lanes given points (<c>plans/track-editor/daw.md</c> §5, step E3a2): landed on the notes by "Points", after their
///     expression, each note in a point's span adjusted where its lane's kind plays on it, clamped to the lane's domain; a doubled
///     note taking its source's points of a lane that follows the line and its own part's of its sound; and the span rule, that a
///     point changes nothing outside its appearance, for every lane that takes points.
/// </summary>
public sealed class NotePointsTest
{
    /// <summary>The parts a test gives a list to, in the order it looks for one playing in an appearance.</summary>
    private static readonly TrackRole[] Parts = [TrackRole.Bass, TrackRole.Melody, TrackRole.Chords, TrackRole.Riff, TrackRole.Rhythm, TrackRole.Pad, TrackRole.CounterMelody];

    private static string Name(TrackRole part) => GenreChoices.Name(part.ToString());

    /// <summary>The drafts after two stages of a song made with its overrides, and the expression chosen for it.</summary>
    private static (SongDraft Before, SongDraft After, ExpressionPlan Plan) Around(CorpusSong song, string before, string after)
    {
        (SongDraft? Before, SongDraft? After, ExpressionPlan? Plan) seen = (null, null, null);
        SongGenerator.GenerateSong(song.SongSeed, song.Overrides, ImmutableHashSet<string>.Empty, (stage, draft) =>
        {
            if (stage == before)
                seen.Before = draft;
            if (stage == after)
                seen.After = draft;
            seen.Plan ??= draft.Expression;
        }, CancellationToken.None);
        return (seen.Before!, seen.After!, seen.Plan!);
    }

    /// <summary>The part a note's line is, its source's where it doubles another's.</summary>
    private static TrackRole LineOf(RealizedNote note, TrackRole role) =>
        note.State.GetStateValue(CompositionStateKinds.Doubled) is var source and > 0 ? (TrackRole)(source - 1) : role;

    /// <summary>A part's tracks in a song, the drums' every drum's.</summary>
    private static int[] TracksOf(Song song, TrackRole part) => [..song.TrackDefinitions.Where(x => x.Value.Role == part).Select(x => x.Key)];

    /// <summary>The first of the parts given that plays a note in a span, none where none does.</summary>
    private static TrackRole? Playing(Song song, SectionSpan span, IEnumerable<TrackRole> parts, Func<int, bool>? suits = null) =>
        parts.Select(x => (TrackRole?)x).FirstOrDefault(part => TracksOf(song, part!.Value).Any(track =>
            (suits?.Invoke(track) ?? true) && song.Notes!.TryGetValue(track, out var notes) && notes.Any(n => n.IsWithin(span.Start, span.End))));

    /// <summary>
    ///     A velocity point +0.3 at an appearance's start raises the sum of each of its part's notes there by 0.3, right after the
    ///     stage, a doubled note's of the part's line among them, clamped to the lane's domain; and leaves every other note as it was.
    /// </summary>
    [Test]
    public async Task AVelocityPoint_RaisesEachOfItsNotesSum_AndLeavesTheRest()
    {
        var raised = 0;
        foreach (var (song, index) in Middles(8))
        {
            var span = song.Map.Sections[index];
            if (Playing(song.Song, span, Parts) is not { } part)
                continue;
            var (before, after, _) = Around(With(song, List(song, index, $"velocity.{Name(part)}", "1:1:+0.3")), "Expression", "Points");
            foreach (var (track, notes) in before.Notes!)
            {
                var role = song.Song.TrackDefinitions[track].Role;
                await Assert.That(after.Notes![track].Count).IsEqualTo(notes.Count).Because($"seed {song.Seed}, track {track}");
                for (var i = 0; i < notes.Count; i++)
                {
                    var (made, played) = (notes[i], after.Notes[track][i]);
                    var takes = LineOf(made.Value, role) == part && made.IsWithin(span.Start, span.End);
                    var expected = takes ? Math.Min(Math.Max(3, made.Value.Velocity), made.Value.Velocity + 0.3) : made.Value.Velocity;
                    await Assert.That(played.Value.Velocity).IsEqualTo(expected).Within(1e-12).Because($"seed {song.Seed}, track {track} at {made.Position}");
                    await Assert.That(played.Value.State.GetStateValue(StateKinds.Velocity)).IsEqualTo(expected).Within(1e-12).Because($"seed {song.Seed}, track {track} at {made.Position}");
                    raised += takes ? 1 : 0;
                }
            }
        }
        Console.WriteLine($"{raised} notes raised");
        await Assert.That(raised).IsGreaterThan(100);
    }

    /// <summary>The value a controller has at a position on a rendered track, the last sent at or before it; none where none is.</summary>
    private static int? InForce(RenderedTrack track, int controller, double position) =>
        track.Controllers.Where(x => x.Controller == controller && x.Position <= position + 1e-9).Select(x => (int?)x.Value).LastOrDefault();

    /// <summary>
    ///     A reverb point on the driest part sends it there, its send in force at each of its notes' onsets raised as far as it may
    ///     go, and nowhere else: its notes before and after the appearance, and every other part, sent as they were.
    /// </summary>
    [Test]
    public async Task AReverbPointOnADryPart_SendsItThere_AndNowhereElse()
    {
        var sent = 0;
        foreach (var (song, index) in Middles(8))
        {
            var span = song.Map.Sections[index];
            // the part sent least reverb, of those playing here
            var playing = Parts.Where(part => Playing(song.Song, span, [part]) is not null).ToArray();
            if (playing.Length == 0)
                continue;
            var part = playing.MinBy(x => song.Song.Notes![TracksOf(song.Song, x)[0]].First(n => n.IsWithin(span.Start, span.End)).Value.State.GetStateValue(CompositionStateKinds.Reverb));
            var given = With(song, List(song, index, $"reverb.{Name(part)}", "1:1:+40"));
            var swing = Render.GetSwing(song.Song);
            var track = TracksOf(song.Song, part)[0];
            RenderedTrack Rendered(CorpusSong made) => made.Rendered.Tracks.First(x => x.Role == part && !x.IsDouble && !x.IsRiser);
            var (unset, played) = (Rendered(song), Rendered(given));
            foreach (var note in song.Song.Notes![track].Where(x => !Risers.IsRiser(x.Value.State)))
            {
                var onset = swing.Apply(note.Position);
                var was = InForce(unset, ExpressionRender.ReverbController, onset);
                var expected = note.IsWithin(span.Start, span.End) && was is { } send ? Math.Min(127, send + 40) : was;
                await Assert.That(InForce(played, ExpressionRender.ReverbController, onset)).IsEqualTo(expected).Because($"seed {song.Seed}, {part} at {note.Position}");
                sent += note.IsWithin(span.Start, span.End) ? 1 : 0;
            }
            // every other part's sends as they were
            foreach (var (other, again) in song.Rendered.Tracks.Zip(given.Rendered.Tracks).Where(x => x.First.Role != part))
                await Assert.That(again.Controllers.Where(x => x.Controller == ExpressionRender.ReverbController))
                    .IsEquivalentTo(other.Controllers.Where(x => x.Controller == ExpressionRender.ReverbController), CollectionOrdering.Matching).Because($"seed {song.Seed}, {other.Role}");
        }
        await Assert.That(sent).IsGreaterThan(50);
    }

    /// <summary>
    ///     A tremolo depth point on a part with none, and no swell, pump or gate, plays a 16th tremolo of its depth there: every
    ///     note of it there trembles at the depth, its expression a 16th's cycle down to half and back, and none before.
    /// </summary>
    [Test]
    public async Task ATremoloPointOnAPartWithNone_PlaysA16thTremoloOfItsDepth()
    {
        var (trembled, deepest) = (0, 1.0);
        foreach (var (song, index) in Middles(16))
        {
            var span = song.Map.Sections[index];
            bool Plain(int track) => song.Song.TrackDefinitions[track] is PitchInstrumentTrack && song.Song.Notes!.TryGetValue(track, out var played) && played.All(n =>
                n.Value.State.GetStateValue(CompositionStateKinds.Tremolo) == 0 && n.Value.State.GetStateValue(CompositionStateKinds.Swell) == 0
                && n.Value.State.GetStateValue(CompositionStateKinds.Pump) == 0 && n.Value.State.GetStateValue(CompositionStateKinds.Gate) == 0);
            if (Playing(song.Song, span, Parts, Plain) is not { } part || TracksOf(song.Song, part).Length != 1)
                continue;
            var given = With(song, List(song, index, $"tremolo.{Name(part)}", "1:1:+50"));
            var track = TracksOf(song.Song, part)[0];
            foreach (var note in given.Song.Notes![track].Where(x => x.IsWithin(span.Start, span.End) && !Risers.IsRiser(x.Value.State)))
                await Assert.That(note.Value.State.GetStateValue(CompositionStateKinds.Tremolo)).IsEqualTo(50).Because($"seed {song.Seed}, at {note.Position}");
            var swing = Render.GetSwing(given.Song);
            var rendered = given.Rendered.Tracks.First(x => x.Role == part && !x.IsDouble && !x.IsRiser);
            await Assert.That(rendered.Expression.Any(x => x.Position < swing.Apply(span.Start) - 1e-9)).IsFalse().Because($"seed {song.Seed}");
            foreach (var (at, value) in rendered.Expression.Where(x => x.Position < swing.Apply(span.End) - 1e-9))
            {
                var shake = 1 - 0.5 * (0.5 + 0.5 * Math.Sin(2 * Math.PI * at / 0.25));
                await Assert.That(Math.Abs(value - shake) < 1e-9 || value == 1).IsTrue().Because($"seed {song.Seed}, at {at}: {value}, not {shake}");
                deepest = Math.Min(deepest, value);
            }
            trembled++;
        }
        Console.WriteLine($"{trembled} parts given a tremolo, the deepest {deepest:F3}");
        await Assert.That(trembled).IsGreaterThan(2);
        await Assert.That(deepest).IsLessThan(0.5 + 1e-6);
    }

    /// <summary>
    ///     A vibrato depth point on a part that sings none sings it there at the section's drawn width's rate, waiting as long as
    ///     its bend and its length leave, as a vibrato the song drew would, and bends the pitch there.
    /// </summary>
    [Test]
    public async Task AVibratoPointOnAPartWithNone_SingsAtTheSectionsRateAndWait()
    {
        var sung = 0;
        foreach (var (song, index) in Middles(16))
        {
            var span = song.Map.Sections[index];
            bool Still(int track) => song.Song.TrackDefinitions[track] is PitchInstrumentTrack && song.Song.Notes!.TryGetValue(track, out var played) && played.All(n =>
                n.Value.State.GetStateValue(CompositionStateKinds.Vibrato) == 0 && n.Value.State.GetStateValue(CompositionStateKinds.WideVibrato) == 0
                && n.Value.State.GetStateValue(CompositionStateKinds.VibratoRate) == 0);
            if (Playing(song.Song, span, Parts, Still) is not { } part || TracksOf(song.Song, part).Length != 1)
                continue;
            var given = With(song, List(song, index, $"vibrato.{Name(part)}", "1:1:+30"));
            var track = TracksOf(song.Song, part)[0];
            var (_, after, plan) = Around(given, "Expression", "Points");
            var rate = plan.Parts[track].Sections[index].Vibrato.Rate;
            var tempo = after.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo);
            var code = ((PitchInstrumentTrack)song.Song.TrackDefinitions[track]).InstrumentCode;
            foreach (var note in after.Notes![track].Where(x => x.IsWithin(span.Start, span.End)))
            {
                var state = note.Value.State;
                var beat = Meter.SecondsPerBeat(tempo.GetEffectiveValueAt(note.Position));
                var wait = Expression.VibratoWait((BendKind)state.GetStateValue(CompositionStateKinds.Bend), state.GetStateValue(CompositionStateKinds.BendRise) / 1000.0,
                    note.Value.Duration * beat, 0.5 * beat, rate, InstrumentTraits.Has(InstrumentsOverTime.ProgramOf(state, code), InstrumentTrait.SingsVibrato));
                await Assert.That((state.GetStateValue(CompositionStateKinds.Vibrato), state.GetStateValue(CompositionStateKinds.VibratoRate), state.GetStateValue(CompositionStateKinds.VibratoDelay)))
                    .IsEqualTo((30, (int)Math.Round(10 * rate), (int)Math.Round(10 * wait))).Because($"seed {song.Seed}, at {note.Position}");
            }
            var swing = Render.GetSwing(given.Song);
            int Bends(CorpusSong made) => made.Rendered.Tracks.First(x => x.Role == part && !x.IsDouble && !x.IsRiser).PitchBends
                .Count(x => x.Position >= swing.Apply(span.Start) - 1e-9 && x.Position < swing.Apply(span.End) - 1e-9);
            await Assert.That(Bends(given)).IsGreaterThan(Bends(song)).Because($"seed {song.Seed}");
            sung++;
        }
        Console.WriteLine($"{sung} parts given a vibrato");
        await Assert.That(sung).IsGreaterThan(2);
    }

    /// <summary>
    ///     A doubled note takes its source's velocity and timing points, at its own place, and its own part's reverb points, its
    ///     part's own velocity points left to the part's own notes; where every note of the part doubles another's, its velocity
    ///     list is not applied, with why.
    /// </summary>
    [Test]
    public async Task ADoubledNote_TakesItsSourcesLineAndItsOwnSound_AndAPartAllDoubledIsNotApplied()
    {
        var (mixed, whole) = (0, 0);
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            if (mixed >= 3 && whole >= 3)
                break;
            // an appearance where a part doubles another's line
            var found = Enumerable.Range(0, song.Map.Sections.Length).SelectMany(index => song.Song.Notes!
                    .Where(x => song.Song.TrackDefinitions[x.Key].Role is var role && role != TrackRole.Drum && role != TrackRole.RiffTwin)
                    .SelectMany(x => x.Value.Where(n => n.IsWithin(song.Map.Sections[index].Start, song.Map.Sections[index].End))
                        .Select(n => n.Value.State.GetStateValue(CompositionStateKinds.Doubled)).Where(d => d > 0)
                        .Select(d => ((int Index, TrackRole Target, TrackRole Source)?)(index, song.Song.TrackDefinitions[x.Key].Role, (TrackRole)(d - 1)))))
                .FirstOrDefault(x => x!.Value.Source != x.Value.Target && x.Value.Source != TrackRole.Drum);
            if (found is not var (index, target, source))
                continue;
            var span = song.Map.Sections[index];
            var own = List(song, index, $"velocity.{Name(target)}", "1:1:-0.3");
            var given = With(song, List(song, index, $"velocity.{Name(source)}", "1:1:+0.3"), List(song, index, $"timing.{Name(source)}", "1:1:+20"),
                List(song, index, $"reverb.{Name(target)}", "1:1:+20"), own);
            var (before, after, _) = Around(given, "Expression", "Points");
            var tempo = after.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo);
            var track = TracksOf(song.Song, target)[0];
            var (made, played) = (before.Notes![track], after.Notes![track]);
            var owns = 0;
            for (var i = 0; i < made.Count; i++)
            {
                if (!made[i].IsWithin(span.Start, span.End))
                    continue;
                var (was, now) = (made[i].Value, played[i].Value);
                var doubles = LineOf(was, target) == source;
                owns += doubles ? 0 : 1;
                await Assert.That(now.Velocity).IsEqualTo(doubles ? Math.Min(Math.Max(3, was.Velocity), was.Velocity + 0.3) : Math.Max(Math.Min(-3, was.Velocity), was.Velocity - 0.3))
                    .Within(1e-12).Because($"seed {song.Seed}, {target} at {made[i].Position}");
                await Assert.That(now.State.GetStateValue(CompositionStateKinds.Reverb)).IsEqualTo(Math.Min(128, was.State.GetStateValue(CompositionStateKinds.Reverb) + 20))
                    .Because($"seed {song.Seed}, {target} at {made[i].Position}");
                // its source's timing, but where it is one of the band's hits
                var beat = Meter.SecondsPerBeat(tempo.GetEffectiveValueAt(made[i].Position));
                var (from, to) = (was.State.GetStateValue(CompositionStateKinds.TimingOffset), now.State.GetStateValue(CompositionStateKinds.TimingOffset));
                var moved = Math.Clamp(1000 * beat * from + 20, Math.Min(-100, 1000 * beat * from), Math.Max(100, 1000 * beat * from)) / (1000 * beat);
                await Assert.That(doubles ? Math.Abs(to - moved) < 1e-12 || to == from && song.InStopTimeOrHits(made[i].Position) : to == from)
                    .IsTrue().Because($"seed {song.Seed}, {target} at {made[i].Position}: {to}, from {from}");
            }
            var reasons = given.Song.Edits!.NotApplied.Where(x => x.Choice == own.Choice).Select(x => x.Reason).ToArray();
            if (owns == 0)
            {
                var where = FormOf(song).Roles[span.SectionId] == SectionRole.Free ? "its section" : $"the {SongDescriptions.RoleName(FormOf(song).Roles[span.SectionId]).ToLowerInvariant()}";
                await Assert.That(reasons).IsEquivalentTo([$"the {SongDescriptions.PartName(target)} doubles the {SongDescriptions.PartName(source)} in {where}; its notes follow the {SongDescriptions.PartName(source)}'s"])
                    .Because($"seed {song.Seed}");
                whole++;
            }
            else
            {
                await Assert.That(reasons).IsEmpty().Because($"seed {song.Seed}");
                mixed++;
            }
        }
        Console.WriteLine($"{mixed} parts doubling another's in part of an appearance, {whole} in all of it");
        await Assert.That(mixed + whole).IsGreaterThan(2);
        await Assert.That(whole).IsGreaterThan(0);
    }

    /// <summary>
    ///     A timing point moves a part's notes by its milliseconds at the tempo where each plays, but the band's hits, stop time's,
    ///     which stay on the beat, as the pocket leaves them. And the final chord, after the last appearance, which no point's span
    ///     there reaches, keeps its place where the last appearance is given one, the ending taking lists of its own (E3d).
    /// </summary>
    [Test]
    public async Task ATimingPoint_MovesANoteByItsMilliseconds_AndLeavesTheHitsAndTheFinalChordOnTheBeat()
    {
        var (moved, kept, finals) = (0, 0, 0);
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            if (kept >= 20 && finals >= 3)
                break;
            var stops = Enumerable.Range(0, song.Map.Sections.Length).Where(i => song.Song.Notes!.Values.Any(t => t.Any(n => n.IsWithin(song.Map.Sections[i].Start, song.Map.Sections[i].End)
                && song.InStopTimeOrHits(n.Position)))).ToArray();
            var last = song.Map.Sections.Length - 1;
            if (stops.Length == 0 && finals >= 3)
                continue;
            var index = stops.Length > 0 ? stops[0] : last;
            var parts = song.Song.TrackDefinitions.Values.Select(x => x.Role).Distinct().Where(x => x != TrackRole.RiffTwin).ToArray();
            var given = With(song, [..parts.Select(x => List(song, index, $"timing.{Name(x)}", "1:1:+30")), ..(index == last ? [] : parts.Select(x => List(song, last, $"timing.{Name(x)}", "1:1:+30")))]);
            var (before, after, _) = Around(given, "Expression", "Points");
            var tempo = after.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo);
            foreach (var (track, notes) in before.Notes!)
                for (var i = 0; i < notes.Count; i++)
                {
                    var (from, to) = (notes[i].Value.State.GetStateValue(CompositionStateKinds.TimingOffset), after.Notes![track][i].Value.State.GetStateValue(CompositionStateKinds.TimingOffset));
                    // the guard: the final chord where it was
                    if (notes[i].Position >= song.Map.Ending.Start - 1e-9)
                    {
                        await Assert.That(to).IsEqualTo(from).Because($"seed {song.Seed}, the final chord's track {track}");
                        finals++;
                        continue;
                    }
                    if (!notes[i].IsWithin(song.Map.Sections[index].Start, song.Map.Sections[index].End))
                        continue;
                    var beat = 1000 * Meter.SecondsPerBeat(tempo.GetEffectiveValueAt(notes[i].Position));
                    var expected = Math.Clamp(beat * from + 30, Math.Min(-100, beat * from), Math.Max(100, beat * from)) / beat;
                    if (Math.Abs(to - expected) < 1e-12)
                        moved++;
                    else
                    {
                        await Assert.That((to, song.InStopTimeOrHits(notes[i].Position))).IsEqualTo((from, true)).Because($"seed {song.Seed}, track {track} at {notes[i].Position}");
                        kept++;
                    }
                }
        }
        Console.WriteLine($"{moved} notes moved, {kept} hits kept on the beat, {finals} final chord notes kept");
        await Assert.That(moved).IsGreaterThan(100);
        await Assert.That(kept).IsGreaterThan(0);
        await Assert.That(finals).IsGreaterThan(0);
    }

    /// <summary>A hook intro plays its chorus's notes' points, as it quotes the chorus's notes as played: a velocity point on the chorus louder in the intro too.</summary>
    [Test]
    public async Task AHookIntro_PlaysItsChorusesNotesPoints()
    {
        var overrides = new SongOverrides(Genre: GenrePresets.With("trap", GenreChoices.Intro, ("hook", 1)));
        // the notes right after the hook intro, and the chorus it quotes where it quotes one
        static (ImmutableSortedDictionary<int, EventTimeline<RealizedNote>> Notes, int? Chorus) Hooked(CorpusSong song)
        {
            (ImmutableSortedDictionary<int, EventTimeline<RealizedNote>>? Notes, int? Chorus) seen = (null, null);
            SongGenerator.GenerateSong(song.SongSeed, song.Overrides, ImmutableHashSet<string>.Empty, (stage, draft) =>
            {
                if (stage == "Hook intro")
                    seen = (draft.Notes, draft.Hook is { Quotes: true } hook ? hook.Chorus : null);
            }, CancellationToken.None);
            return (seen.Notes!, seen.Chorus);
        }

        var hooked = 0;
        foreach (var seed in Enumerable.Range(0, 32))
        {
            var song = TestCorpus.Get(seed, overrides);
            var map = song.Map;
            var lead = map.Origin - map.Meter.BarDuration;
            if (lead < 1.5 || Hooked(song) is not ({ } unset, { } index))
                continue;
            var chorus = map.Sections[index];
            if (Playing(song.Song, chorus with { Duration = lead }, Parts) is not { } part)
                continue;
            var given = With(song, List(song, index, $"velocity.{Name(part)}", "1:1:+0.5"));
            if (Hooked(given) is not ({ } notes, { } again) || again != index)
                continue;
            var track = TracksOf(song.Song, part)[0];
            var (was, played) = (unset[track].Where(x => x.IsWithin(0, lead)).ToArray(), notes[track]);
            var quoted = played.Where(x => x.IsWithin(0, lead)).ToArray();
            await Assert.That(quoted.Select(x => x.Position)).IsEquivalentTo(was.Select(x => x.Position), CollectionOrdering.Matching).Because($"seed {seed}");
            foreach (var (note, before) in quoted.Zip(was))
            {
                var inChorus = played.First(x => Math.Abs(x.Position - (note.Position + chorus.Start)) < 1e-9 && x.Value.Pitches.SequenceEqual(note.Value.Pitches));
                await Assert.That(note.Value.Velocity).IsEqualTo(inChorus.Value.Velocity).Because($"seed {seed}, at {note.Position}");
                if (LineOf(before.Value, part) == part)
                    await Assert.That(note.Value.Velocity).IsEqualTo(Math.Min(Math.Max(3, before.Value.Velocity), before.Value.Velocity + 0.5)).Within(1e-12).Because($"seed {seed}, at {note.Position}");
            }
            if (quoted.Length > 0 && ++hooked == 3)
                break;
        }
        await Assert.That(hooked).IsGreaterThan(0);
    }

    /// <summary>A point's adjustment written in its lane's grammar: signed where it adds, a plain factor where it multiplies.</summary>
    private static string Written(LaneEntry lane, double value) =>
        $"{(lane.Kind.Aggregation == Aggregation.Additive && value >= 0 ? "+" : "")}{value.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

    /// <summary>
    ///     A song of a seed where a lane's kind plays, an appearance of at least two bars and, for a part's lane, a part it is for
    ///     that plays it there: on every note, its own line's where it follows the line, off its default where it plays only so, a
    ///     part played twice left out of a sweep's; none where none does.
    /// </summary>
    private static (CorpusSong Song, int Index, TrackRole? Part)? WherePlays(LaneEntry lane, int seed)
    {
        var song = TestCorpus.Unset(TestCorpus.Get(seed));
        var map = song.Map;
        var middle = map.Sections.Length / 2;
        foreach (var index in Enumerable.Range(0, map.Sections.Length).OrderBy(x => Math.Abs(x - middle)).Where(x => map.Sections[x].BarCount >= 2 && x > 0))
        {
            var span = map.Sections[index];
            if (lane.Owner == LaneOwner.Song)
            {
                // the swing's where the song swings pairs and the appearance's meter holds them
                if (lane.Plays == LanePlays.SwingsPairs && !(song.Swing.Delay > 0 && span.Meter.SwingsPairs(song.Swing.Period)))
                    continue;
                return (song, index, null);
            }
            var parts = SongParts.All.Where(x => !lane.NotFor.Contains(x) && x != TrackRole.RiffTwin).OrderBy(x => ((int)x + seed) % SongParts.All.Length);
            foreach (var part in parts)
            {
                var tracks = TracksOf(song.Song, part).Where(song.Song.Notes!.ContainsKey).ToArray();
                if (tracks.Length == 0 || lane.NotForDoubled && song.Song.TrackDefinitions[tracks[0]] is PitchInstrumentTrack twice
                    && DoubleTracking.PlaysTwice(part, twice.InstrumentCode, tracks.SelectMany(x => song.Song.Notes![x]).Select(x => x.Value)))
                    continue;
                var notes = tracks.SelectMany(x => song.Song.Notes![x]).Where(x => x.IsWithin(span.Start, span.End) && !Risers.IsRiser(x.Value.State)).ToArray();
                if (notes.Any(x => (lane.Follows != LaneFollows.Line || LineOf(x.Value, part) == part) && (lane.Plays != LanePlays.OffDefault || !x.Value.State.GetState(lane.Kind).IsDefault)))
                    return (song, index, part);
            }
        }
        return null;
    }

    /// <summary>
    ///     A rendered note as the span rule compares it: its track's place, pitch, onset in beats, swung, and its shift, its
    ///     velocity, the controllers, the bend and the expression in force at its onset, each at the channel's own where none was
    ///     sent, and the fade and the tempo there; with its onset in seconds, which a point inside its span may move, where asked.
    /// </summary>
    private static string Played(RenderedSong rendered, int place, RenderedTrack track, TimelineItem<RenderedNote> note, bool seconds)
    {
        var at = note.Position + 1e-9;
        var controllers = track.Controllers.Where(x => x.Position <= at).GroupBy(x => x.Controller).OrderBy(x => x.Key).ToDictionary(x => x.Key, x => x.Last().Value);
        controllers.TryAdd(10, (int)Math.Round(64 + 63 * track.Pan));
        controllers.TryAdd(ExpressionRender.BrightnessController, 64);
        controllers.TryAdd(ExpressionRender.ResonanceController, 64);
        var bend = track.PitchBends.Where(x => x.Position <= at).Select(x => x.Value).DefaultIfEmpty(8192).Last();
        var expression = track.Expression.Where(x => x.Position <= at).Select(x => x.Value).DefaultIfEmpty(1).Last();
        return $"{place} {note.Value.Offset} {note.Position:R}+{note.Value.Shift:R} v{note.Value.Velocity:R} c{string.Join(",", controllers.OrderBy(x => x.Key).Select(x => $"{x.Key}={x.Value}"))}"
               + $" b{bend} e{Math.Round(expression, 9):R} f{rendered.FadeTimeline.GetEffectiveValueAt(note.Position):R} t{rendered.TempoTimeline.GetEffectiveValueAt(note.Position):R}"
               + (seconds ? $" s{Math.Round(rendered.SecondsAt(note.Position + note.Value.Shift), 9):R}" : "");
    }

    /// <summary>
    ///     The span rule for a lane: a list of a point at its least and one at its most, in an appearance where its kind plays,
    ///     makes a song that renders; inside the appearance what the lane moves changes, in some of the songs, where the kind's
    ///     value as played differs from the song's without it; and outside, before the appearance and after it, every note plays
    ///     as it did, the song's echo too, the hook intro's window and the risers left out; for the tempo the bar after the appearance, which the tempo
    ///     eases into, and the section's other appearances, which a section decides some things from every play of; and for a
    ///     lane of a part's steady sound on the last appearance the ending, whose notes keep the sound its last notes played in. Of
    ///     the seeds from 1 where the kind plays, as many as asked, a filter's depth playing in one in 50 to 110.
    /// </summary>
    private static async Task<int> SpanRule(LaneEntry lane, int count, int seeds = 1024)
    {
        var (checkedSongs, moved) = (0, 0);
        for (var seed = 1; seed <= seeds && checkedSongs < count; seed++)
        {
            if (WherePlays(lane, seed) is not var (song, index, part))
                continue;
            var (least, most, _) = lane.Adjustment!.Value;
            var choice = part is { } of ? $"{lane.Name}.{Name(of)}" : lane.Name;
            var given = With(song, List(song, index, choice, $"1:1:{Written(lane, least)} 2:1:{Written(lane, most)}"));
            var (map, span) = (song.Map, song.Map.Sections[index]);
            var swing = Render.GetSwing(song.Song);
            var bar = span.Meter.BarDuration;
            // where the rule holds: before the appearance and after it, outside the hook intro's window, for the tempo the bar
            // after it and the section's other appearances, and for a steady sound's lane on the last appearance the ending
            var tempo = lane.Kind == StateKinds.Tempo;
            (double From, double To)[] inside =
            [
                (span.Start, span.End + (tempo ? bar : 0)),
                ..map.Intro.Kind == IntroKind.Hook ? [(0.0, map.Origin - map.Meter.BarDuration)] : Array.Empty<(double, double)>(),
                ..tempo ? map.Sections.Where(x => x.SectionId == span.SectionId).Select(x => (x.Start, x.End + bar)) : [],
                ..index == map.Sections.Length - 1 && Expression.IsSteady(lane.Kind) ? [(map.Ending.Start, double.MaxValue)] : Array.Empty<(double, double)>()
            ];
            bool Outside(double swung) => !inside.Any(x => swung >= swing.Apply(x.From) - 1e-9 && swung < swing.Apply(x.To) - 1e-9);
            bool Within(double swung) => swung >= swing.Apply(span.Start) - 1e-9 && swung < swing.Apply(span.End) - 1e-9;
            // the notes, and inside, every bend, controller and expression of the notes' sounding there, as a vibrato or a filter
            // moves after the onset
            string[] Notes(CorpusSong made, Func<double, bool> where, bool inside) =>
            [
                ..made.Rendered.Tracks.Select((track, place) => (track, place)).Where(x => !x.track.IsRiser)
                    .SelectMany(x => x.track.NoteTimeline.Where(n => where(n.Position)).Select(n => Played(made.Rendered, x.place, x.track, n, inside))
                        .Concat(inside
                            ? x.track.PitchBends.Where(b => where(b.Position)).Select(b => $"{x.place} bend {b.Position:R} {b.Value}")
                                .Concat(x.track.Controllers.Where(c => where(c.Position)).Select(c => $"{x.place} cc {c.Position:R} {c.Controller} {c.Value}"))
                                .Concat(x.track.Expression.Where(e => where(e.Position)).Select(e => $"{x.place} expression {e.Position:R} {Math.Round(e.Value, 9):R}"))
                            : []))
                    .Order(StringComparer.Ordinal)
            ];
            await Assert.That(given.Rendered.Tracks.Select(x => x.Role)).IsEquivalentTo(song.Rendered.Tracks.Select(x => x.Role), CollectionOrdering.Matching).Because($"{choice}, seed {seed}");
            // the song's one echo as it was, its length and whether it is heard once
            await Assert.That((given.Rendered.Echo, given.Rendered.EchoOnce)).IsEqualTo((song.Rendered.Echo, song.Rendered.EchoOnce)).Because($"{choice}, seed {seed}");
            var (before, after) = (Notes(song, Outside, false), Notes(given, Outside, false));
            await Assert.That(after.Length).IsEqualTo(before.Length).Because($"{choice}, seed {seed}");
            var differs = before.Zip(after).Where(x => x.First != x.Second).Take(3).ToArray();
            await Assert.That(differs).IsEmpty().Because($"{choice}, seed {seed}, appearance {index}: {string.Join(" | ", differs.Select(x => $"{x.First} -> {x.Second}"))}");

            // inside, a change wherever the value played differs from the value without the points
            IStateTimeline? Timeline(CorpusSong of) => of.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.StateTimelines.FirstOrDefault(x => x.StateKind == lane.Kind);
            object ValueAt(IStateTimeline? timeline, double at) => timeline?.GetEffectiveStateAt(at).Value ?? lane.Kind.DefaultState.Value;
            var (unadjusted, adjusted) = (Timeline(song), Timeline(given));
            var changes = lane.Owner == LaneOwner.Song
                ? (unadjusted?.Positions ?? []).Concat(adjusted?.Positions ?? []).Append(span.Start).Where(x => x >= span.Start - 1e-9 && x < span.End - 1e-9)
                    .Any(x => !Equals(ValueAt(unadjusted, x), ValueAt(adjusted, x)))
                : song.Song.Notes!.Any(x => given.Song.Notes!.TryGetValue(x.Key, out var notes) && x.Value.Zip(notes).Any(n => n.First.IsWithin(span.Start, span.End)
                    && !Equals(n.First.Value.State.GetState(lane.Kind).Value, n.Second.Value.State.GetState(lane.Kind).Value)));
            // which a filter opening over its section's first pattern alone may not, a depth past it changing nothing heard
            if (changes && !Notes(given, Within, true).SequenceEqual(Notes(song, Within, true)))
                moved++;
            checkedSongs++;
        }
        await Assert.That(checkedSongs).IsEqualTo(count).Because($"{lane.Name} plays in {checkedSongs} of the songs of seeds 1 to {seeds}");
        await Assert.That(moved).IsGreaterThan(0).Because($"{lane.Name} moves nothing inside its appearance");
        return moved;
    }

    /// <summary>The lanes that take points, by their names.</summary>
    public static IEnumerable<string> Taking() => LaneEntries.All.Where(x => x.Adjustment is not null).Select(x => x.Name);

    /// <summary>A rule: a lane's points change what it moves in their appearance alone, on two songs per lane where its kind plays.</summary>
    [Test]
    [MethodDataSource(nameof(Taking))]
    public async Task APoint_ChangesNothingOutsideItsAppearance(string lane)
    {
        var moved = await SpanRule(LaneEntries.Of(lane), 2);
        Console.WriteLine($"{lane}: {moved} of 2 songs moved inside");
    }

    /// <summary>The span rule over 16 songs per lane, a filter's depth's found among more seeds as few songs filter a part, printing how many each changed inside.</summary>
    [Test]
    [Explicit]
    public async Task SpanRuleReport()
    {
        foreach (var lane in Taking())
            Console.WriteLine($"{lane}: {await SpanRule(LaneEntries.Of(lane), 16, 1000)} of 16 songs moved inside");
    }

    /// <summary>
    ///     A tempo point re-composes its section a little, as a tempo edit does: a ×2 point at a chorus's 2nd appearance moves the
    ///     1st's broken-chord pulse, laid at the fastest any play goes, and nothing else of the 1st.
    /// </summary>
    [Test]
    public async Task ATempoPointAtThe2ndChorus_MovesThe1stsBrokenPulse()
    {
        var found = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            var map = song.Map;
            foreach (var pulse in song.Trace.Where(x => x.Point == TracePoints.BrokenPulse))
            {
                var plays = Enumerable.Range(0, map.Sections.Length).Where(i => map.Sections[i].SectionId == pulse.Section).ToArray();
                if (plays.Length < 2)
                    continue;
                var given = With(song, List(song, plays[1], "tempo", "1:1:2"));
                if (given.Trace.FirstOrDefault(x => x.Point == TracePoints.BrokenPulse && x.Section == pulse.Section && x.Track == pulse.Track) is not { } again
                    || (double)again.Value! == (double)pulse.Value!)
                    continue;
                var first = map.Sections[plays[0]];
                string[] Notes(CorpusSong made, bool broken) =>
                [
                    ..made.Song.Notes!.Where(x => (x.Key == pulse.Track) == broken)
                        .SelectMany(x => x.Value.Where(n => n.IsWithin(first.Start, first.End)).Select(n => $"{x.Key} {n.Position:R} {string.Join(",", n.Value.Pitches)} {n.Value.Duration:R} {n.Value.Velocity:R}"))
                ];
                await Assert.That(Notes(given, true).Order().SequenceEqual(Notes(song, true).Order())).IsFalse().Because($"seed {song.Seed}");
                await Assert.That(Notes(given, false)).IsEquivalentTo(Notes(song, false)).Because($"seed {song.Seed}");
                found++;
                break;
            }
            if (found == 2)
                break;
        }
        await Assert.That(found).IsGreaterThan(0);
    }

    /// <summary>
    ///     The edited songs' point lists, but those of choices (<c>ChoicePointsTest</c>) (<see cref="FormEdits.DrawPoints" />, <see cref="FormEdits.DrawBracketPoints" />), drawn from
    ///     streams of their own: how many a song is drawn and the share applied, wholly and in part, and of those in a bracket, of 64
    ///     songs edited from the plain song, the measure printed, its bound wide (seen 22 December 2026: 161 lists, 2.5 a song, 69%
    ///     applied and 4% in part, drawn for the parts the song plays; with those in a bracket, E3d, each drawn into a bracket the song
    ///     plays it in: 197 lists, 3.1 a song, 72% applied and 4% in part, 36 of them in a bracket on 25 songs, 83% of those applied,
    ///     most of the rest on a part that plays no note there, the reasons printed).
    /// </summary>
    [Test]
    public async Task TheEditedSongsPointLists_AreMostlyApplied()
    {
        var measured = TestCorpus.Measure(64, song =>
        {
            var plain = TestCorpus.Unedited(song.Seed, SongOverrides.None);
            var edited = TestCorpus.OfSongSeed(plain.SongSeed, FormEdits.Edit(plain.SongSeed, plain.Overrides, plain.Trace));
            var lists = (edited.Overrides.Sets ?? []).Where(x => SongSets.IsPoints(x.Choice) && !LaneEntries.OfChoice(x.Choice)!.Value.Entry.IsChoice).ToArray();
            var left = edited.Song.Edits!.NotApplied.Where(x => x.Choice is { } choice && SongSets.IsPoints(choice)).ToArray();
            NotApplied? Of(Set list) => left.FirstOrDefault(x => x.Choice == list.Choice && x.Appearance == list.Appearance
                                                                  && (list.Bracket is { } bracket ? x.Bracket == GenreChoices.Name(bracket.ToString()) : x.Section == list.Section.Value));
            // a list left out whole, every one of its points
            bool Whole(Set list) => Of(list) is { } of && of.Points == SongSets.CountOf(list);
            bool Some(Set list) => Of(list) is not null;
            var brackets = lists.Where(x => x.Bracket is not null).ToArray();
            return (Lists: lists.Length, Applied: lists.Count(x => !Some(x)), InPart: lists.Count(x => Some(x) && !Whole(x)), Brackets: brackets.Length, BracketsApplied: brackets.Count(x => !Some(x)),
                Swings: lists.Count(x => x.Choice == "lane.swing"), SwingsLeft: lists.Where(x => x.Choice == "lane.swing").Select(Of).OfType<NotApplied>().Select(x => x.Reason).ToArray(),
                SwingsPairs: plain.Swing.Delay > 0,
                Why: brackets.Select(Of).OfType<NotApplied>().Select(x => x.Reason).ToArray());
        });
        var (lists, applied, inPart) = (measured.Sum(x => x.Lists), measured.Sum(x => x.Applied), measured.Sum(x => x.InPart));
        var (brackets, bracketsApplied) = (measured.Sum(x => x.Brackets), measured.Sum(x => x.BracketsApplied));
        Console.WriteLine($"{lists} point lists drawn on 64 edited songs, {(double)lists / 64:F1} a song: {(double)applied / lists:P0} applied, {(double)inPart / lists:P0} in part");
        Console.WriteLine($"{brackets} of them in a bracket, on {measured.Count(x => x.Brackets > 0)} songs: {(double)bracketsApplied / Math.Max(1, brackets):P0} applied");
        Console.WriteLine($"{measured.Sum(x => x.Swings)} of them of the swing, in the {measured.Count(x => x.SwingsPairs)} songs that swing pairs, but {measured.Sum(x => x.SwingsLeft.Length)}: {string.Join("; ", measured.SelectMany(x => x.SwingsLeft))}");
        await Assert.That(measured.Any(x => x.Swings > 0 && !x.SwingsPairs)).IsFalse();
        foreach (var why in measured.SelectMany(x => x.Why).Select(x => System.Text.RegularExpressions.Regex.Replace(x, "the [a-z -]+ plays", "a part plays")).GroupBy(x => x).OrderByDescending(x => x.Count()))
            Console.WriteLine($"  {why.Count()} not applied: {why.Key}");
        await Assert.That(lists).IsGreaterThan(64);
        await Assert.That((double)applied / lists).IsGreaterThan(0.2);
    }
}

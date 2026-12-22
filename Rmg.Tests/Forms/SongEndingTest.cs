using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Forms;

public sealed class SongEndingTest
{
    // the tracks of the songs this builds itself
    private const int MelodyTrack = 5;
    private const int BassTrack = 6;
    private const int PadTrack = 7;

    private static CorpusSong[] Songs => TestCorpus.Range(32);

    private static EndingSpan Ending(CorpusSong song) => song.Map.Ending;

    /// <summary>The part that plays the song's line at its end: the melody, or the first soloist where the song ends on a pitched solo the melody rests in (Solos).</summary>
    internal static TrackRole LineAtTheEnd(CorpusSong song) =>
        song.Map.Ending.Duration > 1e-9 && song.Solos.TryGetValue(song.Map.Sections.Length - 1, out var solo) && !solo.IsDrumSolo && !solo.Soloists.Contains(TrackRole.Melody)
            ? solo.Soloists[0]
            : TrackRole.Melody;

    // the song's tonic as it ends, which a key change moves
    private static int Tonic(CorpusSong song) =>
        song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.KeyOffset).GetEffectiveValueAt(song.Map.Ending.Start).Mod(12);

    /// <summary>A song's closed ending lands its bass and its line, the melody's or a closing solo's, on the tonic, the key it ends in (seen 44 to 49 of 64 songs closed, at two offsets).</summary>
    [Test]
    public async Task ClosedEndings_LandOnTheTonic()
    {
        var closed = TestCorpus.Range(64).Where(x => FormLayers.HasFinalChord(Ending(x).Kind)).ToArray();
        Console.WriteLine($"{closed.Length} of 64 songs closed");
        var bassOnTonic = closed.Count(x => x.Notes(x.Track(TrackRole.Bass))[^1].Value.Offset.Mod(12) == Tonic(x));
        // the line's last notes, the melody's, or its soloist's where the song ends on a solo, which takes the melody's last note
        var melodyOnTonic = closed.Count(x => x.Notes(x.Track(LineAtTheEnd(x))) is var line && line.Where(n => Math.Abs(n.Position - line[^1].Position) < 1e-6).Any(n => n.Value.Offset.Mod(12) == Tonic(x)));

        await Assert.That(closed.Length).IsGreaterThan(32);
        await Assert.That(bassOnTonic).IsEqualTo(closed.Length);
        await Assert.That(melodyOnTonic).IsEqualTo(closed.Length);
    }

    [Test]
    public async Task AFadingSong_PlaysItsLastSectionOnceMore_AndFadesOutOverIt()
    {
        var fading = TestCorpus.Range(128).Where(x => Ending(x).Kind == EndingKind.Fade).Select(TestCorpus.Unpointed).ToArray();

        await Assert.That(fading.Length).IsGreaterThan(5);
        foreach (var song in fading)
        {
            var sections = song.Map.Sections;
            var fade = song.Rendered.FadeTimeline;
            await Assert.That(sections[^1].SectionId).IsEqualTo(sections[^2].SectionId);
            await Assert.That(Ending(song).Duration).IsEqualTo(0);
            await Assert.That(song.Map.Duration).IsEqualTo(sections[^1].End).Within(1e-9);
            // its first step down a step into the last section, or two plays of its pattern from the end where the section is
            // shorter, as the map plays them, an appearance before cut short among them, as a step of 1, as loud as the band
            // plays, is none
            var fadeStart = Math.Min(sections[^1].Start, sections.SelectMany(x => x.Patterns.Select(p => p.Start)).TakeLast(2).First());
            await Assert.That(fade[0].Position).IsEqualTo(fadeStart + FormLayers.FadeStep).Within(1e-9);
            await Assert.That(fade[0].Value).IsLessThan(1);
            await Assert.That(fade.Zip(fade.Skip(1)).All(x => x.Second.Value < x.First.Value)).IsTrue();
            // a step above silence at the song's end, the steps as many as the fade's span holds
            await Assert.That(fade[^1].Value).IsEqualTo(FormLayers.FadeStep / (sections[^1].End - fadeStart)).Within(1e-9);
        }

        await Assert.That(Songs.Where(x => Ending(x).Kind != EndingKind.Fade).Select(TestCorpus.Unpointed).All(x => x.Rendered.FadeTimeline.Count == 0)).IsTrue();
    }

    [Test]
    public async Task ALinesLastNote_AsksToLandOnTheRoot_GoingOnFromTheNoteBefore_NoPickup()
    {
        var note = StateMap.FromStates([CompositionStateKinds.LinePhraseStart.CreateState((int)PhraseStart.Afresh), CompositionStateKinds.LinePickup.CreateState(1), StateKinds.Velocity.CreateState(0.5)]).ToTimelineItem(0);

        var landed = SongFormGenerator.LandOnRoot(note).Value;
        await Assert.That(landed.GetStateValue(CompositionStateKinds.LineLanding)).IsEqualTo((int)ChordArrival.Root);
        await Assert.That(landed.GetStateValue(CompositionStateKinds.LinePhraseStart)).IsEqualTo((int)PhraseStart.None);
        await Assert.That(landed.GetStateValue(CompositionStateKinds.LinePickup)).IsEqualTo(0);
        await Assert.That(landed.GetStateValue(StateKinds.Velocity)).IsEqualTo(0.5);
    }

    [Test]
    public async Task TheFinalChord_PlaysOnTheLine_AndIsHeld()
    {
        var endings = Songs.Where(x => FormLayers.HasFinalChord(Ending(x).Kind)).ToArray();
        foreach (var song in endings)
        {
            var bass = song.Notes(song.Track(TrackRole.Bass))[^1];

            // as heard, its release where the song's feel plays the place it is held to, as a lilted three's third 8th
            await Assert.That(bass.Position).IsEqualTo(song.Swing.Apply(Ending(song).Start));
            await Assert.That(bass.Value.Duration).IsEqualTo(song.Swing.Apply(Ending(song).Start + Ending(song).Held) - song.Swing.Apply(Ending(song).Start)).Within(1e-9);
            await Assert.That(song.Song.Duration).IsEqualTo(Ending(song).Start + Ending(song).Duration);
        }

        await Assert.That(endings.Length).IsGreaterThan(0);
    }

    /// <summary>
    ///     The final chord struck once by every pitched part, together on the ending's downbeat, a big ending's again on its
    ///     last hit: a broken chord's whole, never rolled nor tremolo-picked, a banjo's roll and a guitar's picking among them,
    ///     where the genres play them.
    /// </summary>
    [Test]
    [Arguments(null)]
    [Arguments("bluegrass")]
    [Arguments("postRock")]
    [Arguments("blackMetal")]
    public async Task TheFinalChord_IsStruckOnce_ByEveryPart(string? genre)
    {
        var overrides = new SongOverrides(Genre: genre is null ? null : GenrePresets.Genre(GenrePresets.All.Single(x => x.Id == genre)));
        var endings = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, overrides)).Where(x => FormLayers.HasFinalChord(Ending(x).Kind)).ToArray();
        var striking = 0;
        foreach (var song in endings)
        {
            var last = song.Map.Sections[^1];
            foreach (var (track, notes) in song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack))
            {
                var final = notes.Where(x => x.Position >= Ending(song).Start - 1e-9).ToArray();
                double[] struck = Ending(song).Kind == EndingKind.Big ? [Ending(song).Start, Ending(song).Start + Ending(song).Held] : [Ending(song).Start];
                await Assert.That(final.All(x => struck.Any(at => Math.Abs(x.Position - at) < 1e-6))).IsTrue().Because($"{genre} seed {song.Seed}, track {track}");
                await Assert.That(final.All(x => x.Value.State.GetStateValue(CompositionStateKinds.Picked) == 0)).IsTrue().Because($"{genre} seed {song.Seed}, track {track}");
                // and every part sounding in the last section, not resting there, striking it at each of its places, but the
                // soloist's own track, which plays the solos alone, not the band's chord
                var role = song.Song.TrackDefinitions[track].Role;
                if (role == TrackRole.Solo || song.Resting(last).Contains(role) || !notes.Any(x => x.IsWithin(last.Start, last.End)))
                    continue;
                striking++;
                foreach (var at in struck)
                    await Assert.That(final.Any(x => Math.Abs(x.Position - at) < 1e-6)).IsTrue().Because($"{genre} seed {song.Seed}, {song.Song.TrackDefinitions[track].Role} striking nothing at {at}, {Ending(song).Kind}");
            }
        }

        Console.WriteLine($"{endings.Length} endings on a final chord, {striking} parts striking it");
        await Assert.That(endings.Length).IsGreaterThan(8);
        await Assert.That(striking).IsGreaterThan(endings.Length);
    }

    /// <summary>
    ///     The song's last chord held as long by every pitched part that strikes it, so that the band lets go of it together:
    ///     a pad's, held to its next change, and a phrase's last note held, not held the longer for it.
    /// </summary>
    [Test]
    [Arguments(null)]
    [Arguments("filmPiano")]
    [Arguments("jazz")]
    public async Task TheLastChord_IsLetGoOfTogether_ByEveryPart(string? genre)
    {
        var overrides = new SongOverrides(Genre: genre is null ? null : GenrePresets.Genre(genre));
        var endings = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, overrides)).Where(x => FormLayers.HasFinalChord(Ending(x).Kind)).ToArray();
        foreach (var song in endings)
        {
            var notes = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack).SelectMany(x => x.Value).ToArray();
            var last = notes.Max(x => x.Position);
            var ends = notes.Where(x => Math.Abs(x.Position - last) < 1e-6).Select(x => Math.Round(x.Position + x.Value.Duration, 6)).Distinct().ToArray();
            await Assert.That(ends).HasSingleItem().Because($"{genre} seed {song.Seed}, {Ending(song).Kind}, ending at {string.Join(", ", ends)}");
            // and none struck before it ringing on past it alone
            var ringing = notes.Where(x => x.Position < last - 1e-6 && x.Position + x.Value.Duration > ends[0] + 1e-6).Select(x => $"{x.Position} to {x.Position + x.Value.Duration}").ToArray();
            await Assert.That(ringing).IsEmpty().Because($"{genre} seed {song.Seed}, {Ending(song).Kind}, the last chord let go of at {ends[0]}");
        }

        await Assert.That(endings.Length).IsGreaterThan(8);
    }

    /// <summary>
    ///     The ending's final chord struck together by the band, as stop time's hits are: no part played ahead or behind
    ///     the beat there, in the genres whose pocket lays back the most and the songs' own.
    /// </summary>
    [Test]
    [Arguments(null)]
    [Arguments("soul")]
    [Arguments("hipHop")]
    public async Task TheFinalChord_IsStruckTogether_OutOfThePocket(string? genre)
    {
        var overrides = new SongOverrides(Genre: genre is null ? null : GenrePresets.Genre(genre));
        var endings = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, overrides)).Where(x => FormLayers.HasFinalChord(Ending(x).Kind)).ToArray();
        foreach (var song in endings)
        foreach (var (track, notes) in song.Song.Notes!)
        foreach (var note in notes.Where(x => x.Position >= Ending(song).Start - 1e-9))
            await Assert.That(note.Value.State.GetStateValue(CompositionStateKinds.TimingOffset)).IsEqualTo(0)
                .Because($"{genre} seed {song.Seed}, {Ending(song).Kind}, {song.Song.TrackDefinitions[track].Role} at {note.Position}");

        await Assert.That(endings.Length).IsGreaterThan(8);
    }

    /// <summary>A stop's silence, over 128 songs, so that the songs, a stop one in eight or so, meet some.</summary>
    [Test]
    public async Task Stops_SilenceTheBand_BeforeTheFinalChord()
    {
        var stops = 0;
        foreach (var song in TestCorpus.Stream(128).Where(x => Ending(x).Kind == EndingKind.Stop))
        {
            stops++;
            // as heard, the silence from where the song's feel plays its start, as a lilted three's third 8th
            var (from, start) = (song.Swing.Apply(Ending(song).Start - Ending(song).Stop), song.Swing.Apply(Ending(song).Start));
            var sounding = song.Rendered.Tracks
                .SelectMany(x => x.NoteTimeline.Select(n => (x.Role, Note: n)))
                // struck in the silence, its first beat too, or a long note ringing into it
                .Where(x => x.Note.Position >= from - 1e-9 && x.Note.Position < start - 1e-9
                            || x.Note.Position < from - 1e-9 && x.Note.Value.Duration > 0.25 && x.Note.Position + x.Note.Value.Duration > from + 1e-9)
                .Select(x => $"{x.Role} at {x.Note.Position:F3} for {x.Note.Value.Duration:F3}")
                .ToArray();

            await Assert.That(sounding).IsEmpty().Because($"seed {song.Seed}, the stop from {from}");
        }

        await Assert.That(stops).IsGreaterThan(0);
    }

    /// <summary>A ritardando into the ending, over 128 songs, so that the songs, one slowing in six or so, meet some.</summary>
    [Test]
    public async Task Ritardandos_SlowTheBarBeforeTheEnding()
    {
        var slowing = 0;
        foreach (var song in TestCorpus.Stream(128).Where(x => Ending(x).SlowsDown).Select(TestCorpus.Unpointed))
        {
            slowing++;
            var tempo = song.Rendered.TempoTimeline;
            // the tempo before the slowing bar, the last section's, whatever its meter
            var before = tempo.GetEffectiveValueAt(Ending(song).Start - song.Map.Sections[^1].Meter.BarDuration - 1e-6);

            await Assert.That(tempo.GetEffectiveValueAt(Ending(song).Start - 1)).IsLessThan(before);
            await Assert.That(tempo.GetEffectiveValueAt(Ending(song).Start)).IsEqualTo(before * FormLayers.Ritardando[^1]).Within(1e-9);
        }

        await Assert.That(slowing).IsGreaterThan(0);
    }

    [Test]
    public async Task WildSongs_EndOpenOrStoppedMoreOften()
    {
        double Share(double unconventionality)
        {
            var weights = FormLayers.WeighEndings(unconventionality, Genre.None);
            return weights.Where(x => FormLayers.AdventurousEndings.Contains(x.Value)).Sum(x => x.Weight) / weights.Sum(x => x.Weight);
        }

        await Assert.That(Share(0)).IsEqualTo(0);
        await Assert.That(Share(0.25)).IsLessThan(Share(0.5));
        await Assert.That(Share(0.75)).IsGreaterThan(Share(0.5));
        // the wildest's share tuned, 0.4 as it is, bounded widely
        Console.WriteLine($"adventurous endings: {Share(0.5):P0} of a middling song's, {Share(1):P0} of the wildest's");
        await Assert.That(Share(1)).IsBetween(0.2, 0.7);
    }

    [Test]
    public async Task EndingBar_HoldsEachPitchedTracksFirstNote_OnTheRoot()
    {
        var velocity = StateMap.FromStates([StateKinds.Velocity.CreateState(0.5)]);
        // each note told apart by its step, its place in its track
        EventStateTimelineMap<StateMap> Track(params double[] positions) =>
            EventTimeline.Create(32, positions.Select((x, i) => StateMap.FromStates([StateKinds.ScaleStep.CreateState(i + 1)]).ToTimelineItem(x))).ToEventStateTimelineMap(velocity);
        var drum = DrumGroups.GetTrackNumber(DrumDefinitions.Kick);
        var roles = new Dictionary<int, TrackRole> { [MelodyTrack] = TrackRole.Melody, [BassTrack] = TrackRole.Bass, [PadTrack] = TrackRole.Pad, [drum] = TrackRole.Drum }.ToImmutableDictionary();
        // the last section, and one before it where alone the pad plays
        var section = Section(
            new KeyValuePair<int, EventStateTimelineMap<StateMap>>(MelodyTrack, Track(1.5, 2, 5)),
            new KeyValuePair<int, EventStateTimelineMap<StateMap>>(BassTrack, Track(6, 7)),
            new KeyValuePair<int, EventStateTimelineMap<StateMap>>(drum, Track(0, 1, 2)));
        var earlier = Section(new KeyValuePair<int, EventStateTimelineMap<StateMap>>(PadTrack, Track(1, 3, 9)));
        GeneratedSection Section(params KeyValuePair<int, EventStateTimelineMap<StateMap>>[] tracks) => new(
            TrackEventStateTimelineMap.Create(
                32,
                tracks,
                StateMap.FromStates([StateKinds.ChordArrival.CreateState((int)ChordArrival.Third)]).ToStateTimelineMap(32)
            ),
            new RhythmicUnconventionality(0.5),
            Unconventionality.Generate(0.5, _ => new GenerationContext(0)),
            FillGrooves.FromSource(ResolvedRhythm.DefaultState),
            0,
            false,
            ImmutableDictionary<int, DrumRole>.Empty,
            [],
            2,
            ImmutableDictionary<int, int>.Empty,
            ImmutableHashSet<TrackRole>.Empty,
            ImmutableHashSet<TrackRole>.Empty,
            SectionRole.Free,
            0,
            roles,
            Meter.FourFour,
            false,
            false,
            false,
            false,
            [],
            false,
            SectionForm.Own,
            0,
            Feels.Straight,
            DrumJob.Groove,
            null,
            Genre.None,
            null
        ) { Patterns = ImmutableDictionary<TrackRole, int>.Empty, HarmonySets = new HarmonySets([], []) { DrawnLooped = false, DrawnDeceives = false }, Devices = [], PartValues = [] };

        var ending = SongFormGenerator.CreateEnding(section, [earlier], 8, 8, roles);
        var melody = ending.TrackTimelineMap[MelodyTrack].EventTimeline.Single();

        await Assert.That(ending.Duration).IsEqualTo(8);
        await Assert.That(melody.Position).IsEqualTo(0);
        await Assert.That(melody.Value.GetStateValue(StateKinds.HeldDuration)).IsEqualTo(8);
        await Assert.That(ending.TrackTimelineMap[drum].EventTimeline).IsEmpty();
        // the bass rests in the home bar, and plays its first note of the section, held as the melody's
        var bass = ending.TrackTimelineMap[BassTrack].EventTimeline.Single();
        await Assert.That(bass.Position).IsEqualTo(0);
        await Assert.That(bass.Value.GetStateValue(StateKinds.ScaleStep)).IsEqualTo(1);
        await Assert.That(bass.Value.GetStateValue(StateKinds.HeldDuration)).IsEqualTo(8);
        // the pad rests all of the last section, and plays its last note of the section before, held
        var pad = ending.TrackTimelineMap[PadTrack].EventTimeline.Single();
        await Assert.That(pad.Position).IsEqualTo(0);
        await Assert.That(pad.Value.GetStateValue(StateKinds.ScaleStep)).IsEqualTo(3);
        await Assert.That(pad.Value.GetStateValue(StateKinds.HeldDuration)).IsEqualTo(8);
        // every line lands on the root, whatever the bar's own arrival
        await Assert.That(bass.Value.GetStateValue(CompositionStateKinds.LineLanding)).IsEqualTo((int)ChordArrival.Root);
        await Assert.That(melody.Value.GetStateValue(CompositionStateKinds.LineLanding)).IsEqualTo((int)ChordArrival.Root);
    }

    /// <summary>
    ///     An intro before the first section in the sound the part plays the song in, not dry and plain before it: its reverb,
    ///     its tape and its filter, which a part keeps through the song (its tone is a section's, the one its intro is made of).
    /// </summary>
    [Test]
    public async Task AnIntro_PlaysInThePartsSound()
    {
        var checkedNotes = 0;
        foreach (var song in TestCorpus.Stream(64).Where(x => x.Origin > 1e-9))
        foreach (var (track, notes) in song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack))
        {
            var played = notes.FirstOrDefault(x => x.Position >= song.Origin - 1e-9);
            if (played.Value is null)
                continue;
            foreach (var note in notes.Where(x => x.Position < song.Origin - 1e-9))
            foreach (var kind in new[] { CompositionStateKinds.Reverb, CompositionStateKinds.Wow, CompositionStateKinds.Filter })
            {
                checkedNotes++;
                await Assert.That(note.Value.State.GetStateValue(kind)).IsEqualTo(played.Value.State.GetStateValue(kind)).Because($"seed {song.Seed}, track {track} at {note.Position}, {kind.Name}");
            }
        }

        await Assert.That(checkedNotes).IsGreaterThan(100);
    }

    /// <summary>
    ///     The final chord in the sound the last section left each part in: its reverb, its tone and its tape, not reset at the
    ///     ending; and where an edited song gives the ending a list of a part's lane that plays there, that list's adjustment on
    ///     top of it, as the ending's own list adds to what its notes carry (daw §5, E3d).
    /// </summary>
    [Test]
    public async Task TheFinalChord_KeepsTheLastSectionsSound()
    {
        var (checkedNotes, adjusted) = (0, 0);
        foreach (var song in TestCorpus.Stream(64).Where(x => x.Map.Ending.Duration > 0))
        foreach (var (track, notes) in song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack))
        {
            var last = notes.LastOrDefault(x => x.IsWithin(song.Map.Sections[^1].Start, song.Map.Ending.Start));
            if (last.Value is null)
                continue;
            foreach (var note in notes.Where(x => x.Position >= song.Map.Ending.Start - 1e-9))
            foreach (var kind in new[] { CompositionStateKinds.Reverb, CompositionStateKinds.Tone, CompositionStateKinds.Wow })
            {
                checkedNotes++;
                var carried = (double)last.Value.State.GetStateValue(kind);
                var played = note.Value.State.GetStateValue(kind);
                if (EndingsOwn(song, song.Song.TrackDefinitions[track].Role, kind, note.Position) is not { } own)
                {
                    await Assert.That(played).IsEqualTo(last.Value.State.GetStateValue(kind)).Because($"seed {song.Seed}, track {track}, {kind.Name}");
                    continue;
                }
                // its own on the carried, within the lane's domain, the kind's whole numbers rounded on each
                var (lowest, highest) = LaneEntries.All.Single(x => x.Kind == kind && x.Owner == LaneOwner.Part).Domain!.Value;
                await Assert.That((double)played).IsEqualTo(Math.Clamp(carried + own, Math.Min(lowest, carried), Math.Max(highest, carried))).Within(1)
                    .Because($"seed {song.Seed}, track {track}, {kind.Name}, its own {own}");
                adjusted++;
            }
        }

        Console.WriteLine($"{checkedNotes} notes' sounds, {adjusted} of them adjusted by the ending's own list");
        await Assert.That(checkedNotes).IsGreaterThan(100);
    }

    /// <summary>
    ///     The adjustment a song's own list in its ending of a part's lane of a kind, an added one, makes at a place, held from its point before;
    ///     none where the song gives the ending no such list, where it is not applied, or where the place is before a point that
    ///     glides, whose steps this leaves out.
    /// </summary>
    private static double? EndingsOwn(CorpusSong song, TrackRole part, IStateKind kind, double position)
    {
        if (LaneEntries.All.SingleOrDefault(x => x.Kind == kind && x.Owner == LaneOwner.Part) is not { } lane
            || song.Overrides.Sets?.SingleOrDefault(x => x.Bracket == Bracket.Ending && x.Choice == LaneEntries.ChoiceOf(lane, part)) is not { } list)
            return null;
        var points = SongSets.PointsOf(list.Option!, lane.Kind.Aggregation == Aggregation.Additive)!.Value;
        if (song.Song.Edits!.NotApplied.Any(x => x.Bracket == "ending" && x.Choice == list.Choice && x.Points == points.Length))
            return null;
        var (start, bar) = (song.Map.Ending.Start, song.Map.Sections[^1].Meter.BarDuration);
        var placed = points.Select(x => (At: start + (x.Bar - 1) * bar + x.Beat - 1, x.Value, x.Glide)).OrderBy(x => x.At).ToArray();
        if (placed.FirstOrDefault(x => x.At > position + 1e-9) is { Glide: true })
            return null;
        // unadjusted, added 0, before its first point
        var held = placed.Where(x => x.At <= position + 1e-9).ToArray();
        return held.Length == 0 ? 0 : held[^1].Value;
    }
}

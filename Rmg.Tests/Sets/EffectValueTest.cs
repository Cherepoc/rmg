using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using static Rmg.Tests.Sets.DrumDeviceValueTest;
using static Rmg.Tests.Sets.LineDeviceValueTest;
using static Rmg.Tests.Sets.SoundValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     A part's effects switched in an appearance (<see cref="SongSets.Effects" />): a filter's wobble, squelch or opening, an
///     echo, a gate and a tape's detune, played in the part's own drawn settings wherever they are switched on, its suitability
///     overridden, and drawn on the edited songs from streams of their own (<see cref="FormEdits.DrawEffects" />). Each song
///     starts as no set has it (<see cref="TestCorpus.Unset" />).
/// </summary>
public sealed class EffectValueTest
{
    /// <summary>A form of a verse, a chorus and a bridge, played verse, chorus, verse, chorus, bridge, chorus.</summary>
    private static readonly GivenForm WithBridge = new(new SongStructure([0, 1, 0, 1, 2, 1],
        ImmutableDictionary<int, SectionRole>.Empty.Add(0, SectionRole.Verse).Add(1, SectionRole.Chorus).Add(2, SectionRole.Bridge)));

    /// <summary>An effect's option as its entry names it.</summary>
    private static string Option(PartEffect effect) => SongSets.NameOfEffect(effect);

    /// <summary>A part's notes and the appearance each plays in, by its place, none outside every appearance; in the order they play.</summary>
    private static (RealizedNote Note, int? Index)[] NotesOf(CorpusSong song, TrackRole role) =>
        song.Song.Notes!.TryGetValue(song.Track(role), out var notes)
            ? [..notes.Select(x => (x.Value, song.Map.PlayingAt(x.Position) is { IsEnding: false } play ? play.Index : (int?)null))]
            : [];

    private static int StateOf(RealizedNote note, StateKind<int> kind) => note.State.GetStateValue(kind);

    // a note's filter and its depth
    private static (int, int) Filtered(RealizedNote note) => (StateOf(note, CompositionStateKinds.Filter), StateOf(note, CompositionStateKinds.FilterDepth));

    // a note's bend, vibrato and echo
    private static (int, int, int, int) Gestures(RealizedNote note) =>
        (StateOf(note, CompositionStateKinds.Bend), StateOf(note, CompositionStateKinds.Vibrato), StateOf(note, CompositionStateKinds.WideVibrato), StateOf(note, CompositionStateKinds.Echo));

    /// <summary>
    ///     A wobble filter switched on for the bridge's chords plays on every chords' note of the bridge, at the part's drawn
    ///     depth, and on no note elsewhere that did not play one before, the notes as they were; on an instrument without the
    ///     Filters trait too, whose suitability the switch overrides.
    /// </summary>
    [Test]
    public async Task AWobbleSwitchedOn_ForTheBridgesChords_PlaysThereOnly()
    {
        var (songs, unsuited) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 24),
                     seed => TestCorpus.Get(seed, new SongOverrides(Parts: PartsOf((TrackRole.Chords, true)), Form: WithBridge, Intro: false))))
        {
            var bridge = Enumerable.Range(0, song.Map.Sections.Length).Single(i => song.Map.Sections[i].SectionId == 2);
            var set = With(song, SetOf(FormOf(song).KeyOf(2), SongSets.Effects[TrackRole.Chords], Option(PartEffect.Wobble), new SetValue(Option(PartEffect.Wobble), 1)));
            var (before, after) = (NotesOf(song, TrackRole.Chords), NotesOf(set, TrackRole.Chords));
            var because = $"seed {song.Seed}";
            await Assert.That(after.Length).IsEqualTo(before.Length).Because(because);
            var inBridge = after.Where(x => x.Index == bridge).ToArray();
            if (inBridge.Length == 0)
                continue;
            songs++;
            await Assert.That(inBridge.All(x => StateOf(x.Note, CompositionStateKinds.Filter) == (int)StrongEffect.Wobble && StateOf(x.Note, CompositionStateKinds.FilterDepth) >= 40))
                .IsTrue().Because(because);
            await Assert.That(after.Zip(before).Where(x => x.First.Index != bridge).All(x => Filtered(x.First.Note) == Filtered(x.Second.Note))).IsTrue().Because(because);
            if (!InstrumentTraits.Has(((PitchInstrumentTrack)song.Song.TrackDefinitions[song.Track(TrackRole.Chords)]).InstrumentCode, InstrumentTrait.Filters))
                unsuited++;
        }
        Console.WriteLine($"{songs} songs' bridges wobble their chords, {unsuited} on an instrument without the Filters trait");
        await Assert.That(songs).IsGreaterThan(16);
        await Assert.That(unsuited).IsGreaterThan(8);
    }

    /// <summary>
    ///     An echo switched on for the melody in an appearance where it bends, slides or sings a vibrato plays its single notes
    ///     echoing there, straight, none of them bent, slid or wavering, and every note elsewhere as it was.
    /// </summary>
    [Test]
    public async Task AnEchoSwitchedOn_PlaysThePartWithoutBendsThere()
    {
        var (songs, straightened) = (0, 0);
        static bool Bent(RealizedNote note) => StateOf(note, CompositionStateKinds.Bend) != 0 || StateOf(note, CompositionStateKinds.Vibrato) != 0 || StateOf(note, CompositionStateKinds.WideVibrato) != 0;
        foreach (var song in TestCorpus.Stream(48).Select(TestCorpus.Unset))
        {
            var before = NotesOf(song, TrackRole.Melody);
            // an appearance where the melody bends and echoes not
            if (Enumerable.Range(0, song.Map.Sections.Length).FirstOrDefault(i => before.Any(x => x.Index == i && Bent(x.Note)) && before.All(x => x.Index != i || StateOf(x.Note, CompositionStateKinds.Echo) == 0), -1)
                is not (>= 0 and var at))
                continue;
            songs++;
            var set = With(song, SoundSet(song, at, SongSets.Effects[TrackRole.Melody], Option(PartEffect.Echo), new SetValue(Option(PartEffect.Echo), 1)));
            var after = NotesOf(set, TrackRole.Melody);
            var because = $"seed {song.Seed} at {at}";
            await Assert.That(after.Length).IsEqualTo(before.Length).Because(because);
            var here = after.Where(x => x.Index == at).Select(x => x.Note).ToArray();
            await Assert.That(here.Any(Bent)).IsFalse().Because(because);
            await Assert.That(here.Where(x => x.Pitches.Length == 1 && StateOf(x, CompositionStateKinds.Octave) == 0).All(x => StateOf(x, CompositionStateKinds.Echo) > 0)).IsTrue().Because(because);
            await Assert.That(after.Zip(before).Where(x => x.First.Index != at && x.First.Index is not null).All(x => Gestures(x.First.Note) == Gestures(x.Second.Note))).IsTrue().Because(because);
            straightened += before.Count(x => x.Index == at && Bent(x.Note));
        }
        Console.WriteLine($"{songs} songs echo their melody where it bent, {straightened} notes played straight");
        await Assert.That(songs).IsGreaterThan(8);
    }

    // songs whose chords carry a gate, a pad beside them
    private static IEnumerable<CorpusSong> Gated(int count) => TestCorpus.Streamed(Enumerable.Range(0, count), seed => TestCorpus.Unset(TestCorpus.Get(seed,
        new SongOverrides(Genre: GenreOf((GenreChoices.StrongEffect, "gate", 1), (GenreChoices.GateParts, "chords", 1)), Parts: PartsOf((TrackRole.Chords, true), (TrackRole.Pad, true))))));

    /// <summary>
    ///     A gate plays the part's drawn pattern wherever it is switched on: the chords that carry it, switched off everywhere and
    ///     back on in one appearance, play there the pattern they play carrying it; and the pad, which carries none, switched on
    ///     in two appearances, plays one pattern in both, its first 16th sounding.
    /// </summary>
    [Test]
    public async Task AGateSwitchedOn_PlaysThePartsDrawnPattern()
    {
        var (songs, padded) = (0, 0);
        var entry = SongSets.Effects[TrackRole.Chords];
        var gate = Option(PartEffect.Gate);
        foreach (var song in Gated(24))
        {
            var carried = NotesOf(song, TrackRole.Chords).Where(x => x.Index is not null).Select(x => StateOf(x.Note, CompositionStateKinds.Gate)).Distinct().ToArray();
            if (carried is not [> 0 and var pattern] || FreeSection(song) is not { } id)
                continue;
            songs++;
            var at = AppearancesOf(song, id)[0];
            var form = FormOf(song);
            var because = $"seed {song.Seed}";
            var set = With(song, [..PlayedOf(song).Select(x => SetOf(form.KeyOf(x), entry, gate, new SetValue(gate, 0))), SoundSet(song, at, entry, gate, new SetValue(gate, 1))]);
            var chords = NotesOf(set, TrackRole.Chords);
            await Assert.That(chords.Where(x => x.Index == at).All(x => StateOf(x.Note, CompositionStateKinds.Gate) == pattern)).IsTrue().Because(because);
            await Assert.That(chords.Where(x => x.Index != at).All(x => StateOf(x.Note, CompositionStateKinds.Gate) == 0)).IsTrue().Because(because);
            var pad = NotesOf(song, TrackRole.Pad);
            var appearances = Enumerable.Range(0, song.Map.Sections.Length).Where(i => pad.Any(x => x.Index == i)).Take(2).ToArray();
            if (appearances.Length < 2)
                continue;
            var padSet = With(song, [..appearances.Select(i => SoundSet(song, i, SongSets.Effects[TrackRole.Pad], gate, new SetValue(gate, 1)))]);
            int[] patterns = [..NotesOf(padSet, TrackRole.Pad).Where(x => x.Index is { } i && appearances.Contains(i)).Select(x => StateOf(x.Note, CompositionStateKinds.Gate)).Distinct()];
            await Assert.That(patterns.Length == 1 && (patterns[0] & 1) == 1).IsTrue().Because(because);
            padded++;
        }
        Console.WriteLine($"{songs} songs' chords gated again in one appearance, {padded} pads gated in two");
        await Assert.That(songs).IsGreaterThan(8);
        await Assert.That(padded).IsGreaterThan(4);
    }

    /// <summary>The riff's twin, which has no effects of its own, plays the riff's as switched: a squelch switched on for the riff in an appearance squelches the twin's notes there too.</summary>
    [Test]
    public async Task TheTwin_FollowsTheRiffs()
    {
        var songs = 0;
        await Assert.That(SongSets.Effects.ContainsKey(TrackRole.RiffTwin)).IsFalse();
        var squelch = Option(PartEffect.Squelch);
        foreach (var song in SongsOf(Halves, Twinned, 48))
        {
            if (FreeSection(song) is not { } id || NotesOf(song, TrackRole.RiffTwin).Length == 0)
                continue;
            var at = AppearancesOf(song, id)[0];
            var set = With(song, SoundSet(song, at, SongSets.Effects[TrackRole.Riff], squelch, new SetValue(squelch, 1)));
            var (riff, twin) = (NotesOf(set, TrackRole.Riff).Where(x => x.Index == at).ToArray(), NotesOf(set, TrackRole.RiffTwin).Where(x => x.Index == at).ToArray());
            if (twin.Length == 0)
                continue;
            songs++;
            var because = $"seed {song.Seed} at {at}";
            await Assert.That(riff.Concat(twin).All(x => StateOf(x.Note, CompositionStateKinds.Filter) == (int)StrongEffect.Squelch)).IsTrue().Because(because);
            await Assert.That(twin.Select(x => StateOf(x.Note, CompositionStateKinds.FilterDepth)).Distinct()).IsEquivalentTo(riff.Select(x => StateOf(x.Note, CompositionStateKinds.FilterDepth)).Distinct())
                .Because(because);
        }
        // seen 17 at offset 0
        Console.WriteLine($"{songs} songs' twins squelch with their riff");
        await Assert.That(songs).IsGreaterThan(8);
    }

    /// <summary>
    ///     Every appearance set every effect at what it drew plays the song as it was, note for note, and is never told played
    ///     otherwise: in songs whose parts carry a strong effect, a gate, an echo or a filter, and in songs off a tape.
    /// </summary>
    [Test]
    public async Task AnEffectSetAtTheDrawn_PlaysTheSongAsItWas()
    {
        var on = 0;
        (Settable Entry, string Option)[] effects = [..SongSets.Effects.Values.SelectMany(e => e.Options.Select(o => (e, o)))];
        var genres = new[] { "gate", "echo", "wobble", "squelch", "opening" }.Select(x => GenreOf((GenreChoices.StrongEffect, x, 1)))
            .Append(GenreOf((GenreChoices.Effects, "tape", 1)));
        foreach (var (genre, g) in genres.Select((x, i) => (x, i)))
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(100 * g, 6), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: genre)))))
        {
            Set[] given =
            [
                ..Enumerable.Range(0, song.Map.Sections.Length).SelectMany(i => effects.Select(x => (x, Value: SoundAt(song, i, x.Entry, x.Option))).Where(x => x.Value is not null)
                    .Select(x => SoundSet(song, i, x.x.Entry, x.x.Option, x.Value!.Drawn)))
            ];
            on += given.Count(x => x.Value == 1);
            var set = With(song, given);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => SongSets.Effects.Values.Any(e => e.Name == x.Choice))).IsEmpty().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{on} effects set on as drawn");
        await Assert.That(on).IsGreaterThan(64);
    }

    /// <summary>The first part with an entry whose notes in an appearance play what <paramref name="plays" /> says, and that appearance; none where none does.</summary>
    private static (TrackRole Role, int At)? Playing(CorpusSong song, Func<RealizedNote, bool> plays) =>
        (from role in SongSets.Effects.Keys.Order()
            let notes = NotesOf(song, role)
            from at in Enumerable.Range(0, song.Map.Sections.Length)
            where notes.Any(x => x.Index == at) && notes.Where(x => x.Index == at).All(x => plays(x.Note))
            select ((TrackRole, int)?)(role, at)).FirstOrDefault();

    /// <summary>
    ///     An effect the song drew switched off in one appearance, an echo and a filter: the part plays none of it there, and
    ///     every note elsewhere as it was.
    /// </summary>
    [Test]
    [Arguments(PartEffect.Echo)]
    [Arguments(PartEffect.Wobble)]
    public async Task AnEffectTheSongDrew_SwitchedOff_PlaysNoneThere(PartEffect effect)
    {
        var songs = 0;
        var kind = effect == PartEffect.Echo ? CompositionStateKinds.Echo : CompositionStateKinds.Filter;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: GenreOf((GenreChoices.StrongEffect, Option(effect), 1)))))))
        {
            if (Playing(song, x => StateOf(x, kind) > 0) is not var (role, at))
                continue;
            songs++;
            var entry = SongSets.Effects[role];
            var set = With(song, SoundSet(song, at, entry, Option(effect), new SetValue(Option(effect), 0)));
            var (before, after) = (NotesOf(song, role), NotesOf(set, role));
            var because = $"seed {song.Seed} {role} at {at}";
            await Assert.That(SoundAt(song, at, entry, Option(effect))!.Drawn.Value).IsEqualTo(1).Because(because);
            await Assert.That(after.Length).IsEqualTo(before.Length).Because(because);
            await Assert.That(after.Where(x => x.Index == at).All(x => StateOf(x.Note, kind) == 0)).IsTrue().Because(because);
            // but the ending's final chord after the last appearance, which keeps the sound its last notes play in
            await Assert.That(after.Zip(before).Where(x => x.First.Index != at && (x.First.Index is not null || at != song.Map.Sections.Length - 1))
                .All(x => StateOf(x.First.Note, kind) == StateOf(x.Second.Note, kind))).IsTrue().Because(because);
        }
        Console.WriteLine($"{songs} songs' {Option(effect)} switched off in an appearance");
        await Assert.That(songs).IsGreaterThan(8);
    }

    /// <summary>
    ///     A tape's detune switched on for the melody in a song off no tape holds its notes there a few cents off, with no wow,
    ///     as the song draws the detune for the part, and every note elsewhere in tune.
    /// </summary>
    [Test]
    public async Task ADetuneSwitchedOn_WithoutATape_HoldsThePartOffThereAlone()
    {
        var songs = 0;
        var detune = Option(PartEffect.Detune);
        foreach (var song in TestCorpus.Stream(32).Select(TestCorpus.Unset))
        {
            var before = NotesOf(song, TrackRole.Melody);
            if (before.Length == 0 || song.Song.Notes!.Values.SelectMany(x => x).Any(x => StateOf(x.Value, CompositionStateKinds.Wow) != 0 || StateOf(x.Value, CompositionStateKinds.Detune) != 0)
                || Enumerable.Range(0, song.Map.Sections.Length).FirstOrDefault(i => before.Any(x => x.Index == i), -1) is not (>= 0 and var at))
                continue;
            songs++;
            var set = With(song, SoundSet(song, at, SongSets.Effects[TrackRole.Melody], detune, new SetValue(detune, 1)));
            var after = NotesOf(set, TrackRole.Melody);
            var because = $"seed {song.Seed} at {at}";
            await Assert.That(after.Where(x => x.Index == at).Select(x => StateOf(x.Note, CompositionStateKinds.Detune)).Distinct().ToArray() is [not 0]).IsTrue().Because(because);
            await Assert.That(after.All(x => StateOf(x.Note, CompositionStateKinds.Wow) == 0)).IsTrue().Because(because);
            await Assert.That(after.Where(x => x.Index != at).All(x => StateOf(x.Note, CompositionStateKinds.Detune) == 0)).IsTrue().Because(because);
        }
        Console.WriteLine($"{songs} songs off no tape detune their melody in one appearance");
        await Assert.That(songs).IsGreaterThan(8);
    }

    /// <summary>
    ///     A dub's snares echo where its rhythm part does: its echo switched off in an appearance it plays in, the snares' strokes
    ///     there echo not, and every other stroke as it was.
    /// </summary>
    [Test]
    public async Task TheSnaresEcho_FollowsTheRhythmPartsEcho_SwitchedOffInAnAppearance()
    {
        var songs = 0;
        var (entry, echo) = (SongSets.Effects[TrackRole.Rhythm], Option(PartEffect.Echo));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: Genres.GenrePresets.Genre("reggae"))))))
        {
            var rhythm = NotesOf(song, TrackRole.Rhythm);
            var snares = DrumGroups.Snare.Drums.Select(DrumGroups.GetTrackNumber).Where(song.Song.Notes!.ContainsKey).ToArray();
            int? Of(double position) => song.Map.PlayingAt(position) is { IsEnding: false } play ? play.Index : null;
            (int? Index, int Echo)[] Strokes(CorpusSong of) =>
                [..snares.SelectMany(x => of.Song.Notes![x]).OrderBy(x => x.Position).ThenBy(x => x.Value.Pitches[0]).Select(x => (Of(x.Position), StateOf(x.Value, CompositionStateKinds.Echo)))];
            var strokes = Strokes(song);
            if (!rhythm.Any(x => StateOf(x.Note, CompositionStateKinds.Echo) > 0)
                || Enumerable.Range(0, song.Map.Sections.Length).FirstOrDefault(i => rhythm.Any(x => x.Index == i) && strokes.Any(x => x.Index == i), -1) is not (>= 0 and var at))
                continue;
            songs++;
            var set = With(song, SoundSet(song, at, entry, echo, new SetValue(echo, 0)));
            var after = Strokes(set);
            var because = $"seed {song.Seed} at {at}";
            await Assert.That(after.Length).IsEqualTo(strokes.Length).Because(because);
            await Assert.That(after.Where(x => x.Index == at).All(x => x.Echo == 0)).IsTrue().Because(because);
            await Assert.That(after.Zip(strokes).Where(x => x.First.Index != at).All(x => x.First.Echo == x.Second.Echo && x.First.Echo > 0)).IsTrue().Because(because);
        }
        Console.WriteLine($"{songs} dubs' snares echo not where their rhythm part's echo is switched off");
        await Assert.That(songs).IsGreaterThan(4);
    }

    /// <summary>
    ///     A filter set on for the part that carries a drawn one plays in its place there, the drawn one kept out, as a set
    ///     filter goes before a drawn one, and a set of it offered kept out, told why.
    /// </summary>
    [Test]
    public async Task AFilterSetOn_PlaysBeforeTheDrawnOne()
    {
        var songs = 0;
        var (wobble, opening) = (Option(PartEffect.Wobble), Option(PartEffect.Opening));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: GenreOf((GenreChoices.StrongEffect, wobble, 1)))))))
        {
            if (Playing(song, x => StateOf(x, CompositionStateKinds.Filter) == (int)StrongEffect.Wobble) is not var (role, at))
                continue;
            songs++;
            var entry = SongSets.Effects[role];
            var set = With(song, SoundSet(song, at, entry, opening, new SetValue(opening, 1)));
            var because = $"seed {song.Seed} {role} at {at}";
            await Assert.That(NotesOf(set, role).Where(x => x.Index == at).All(x => StateOf(x.Note, CompositionStateKinds.Filter) == (int)StrongEffect.Opening)).IsTrue().Because(because);
            // the wobble drawn and kept out, and a set of it offered kept out with why
            var kept = SoundAt(set, at, entry, wobble)!;
            await Assert.That((kept.Drawn.Value, kept.Used.Value)).IsEqualTo(((double?)1, (double?)0)).Because(because);
            await Assert.That(kept.Refused.Any(x => x.Value.Value == 1 && x.Rule == StageRule.Excludes)).IsTrue().Because(because);
            await Assert.That(set.Song.Offers!.Appearances[at].Options.Where(x => x.Choice == entry.Name && x.Option == wobble).Select(x => x.Misfit))
                .Contains("its opening filter plays here: one filter at a time, a set one before a drawn one").Because(because);
        }
        Console.WriteLine($"{songs} songs' drawn wobbles give way to an opening set");
        await Assert.That(songs).IsGreaterThan(8);
    }

    /// <summary>
    ///     Two filters switched on for a part in one appearance play the first alone, the other recorded kept out and told
    ///     so, naming the filter that plays.
    /// </summary>
    [Test]
    public async Task TwoFiltersSwitchedOn_PlayTheFirst()
    {
        var songs = 0;
        var entry = SongSets.Effects[TrackRole.Bass];
        var (wobble, opening) = (Option(PartEffect.Wobble), Option(PartEffect.Opening));
        foreach (var song in TestCorpus.Stream(16).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id || NotesOf(song, TrackRole.Bass).Length == 0)
                continue;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, SetOf(key, entry, opening, new SetValue(opening, 1)), SetOf(key, entry, wobble, new SetValue(wobble, 1)));
            var at = AppearancesOf(song, id)[0];
            if (SoundAt(set, at, entry, opening) is not { } played || NotesOf(set, TrackRole.Bass).All(x => x.Index != at))
                continue;
            songs++;
            var because = $"seed {song.Seed}";
            await Assert.That((played.Used.Value, played.Rule)).IsEqualTo(((double?)0, (StageRule?)StageRule.Excludes)).Because(because);
            await Assert.That(Told(set, key, entry, opening).Select(x => x.Rule)).Contains("its wobble filter plays here: one filter at a time, a set one before a drawn one").Because(because);
            await Assert.That(NotesOf(set, TrackRole.Bass).Where(x => x.Index == at).All(x => StateOf(x.Note, CompositionStateKinds.Filter) == (int)StrongEffect.Wobble)).IsTrue().Because(because);
        }
        Console.WriteLine($"{songs} songs' basses switched two filters on");
        await Assert.That(songs).IsGreaterThan(8);
    }

    /// <summary>
    ///     The effects drawn for the edited songs, over many draws: every option of every part's, on and off, each a value the
    ///     song checks; and a part's draw its own, the others' as they were where a part is left out.
    /// </summary>
    [Test]
    public async Task DrawEffects_DrawsEveryEffect_EachPartFromItsOwnStream()
    {
        var form = FormOf(TestCorpus.Get(0));
        var parts = SongSets.Effects.Keys.ToArray();
        Set[] drawn = [..Enumerable.Range(0, 4000).SelectMany(seed => FormEdits.DrawEffects((ulong)seed, form, parts))];
        SongSets.Check([..drawn.DistinctBy(SongSets.AddressOf)]);
        foreach (var (entry, option) in SongSets.Effects.Values.SelectMany(e => e.Options.Select(o => (e, o))))
            await Assert.That(drawn.Where(x => x.Choice == entry.Name && x.Option == option).Select(x => x.Value).Distinct().Count()).IsEqualTo(2).Because($"{entry.Name} {option}");
        var withoutBass = Enumerable.Range(0, 400).SelectMany(seed => FormEdits.DrawEffects((ulong)seed, form, [..parts.Where(x => x != TrackRole.Bass)])).ToArray();
        await Assert.That(withoutBass).IsEquivalentTo(Enumerable.Range(0, 400).SelectMany(seed => FormEdits.DrawEffects((ulong)seed, form, parts)).Where(x => x.Choice != SongSets.Effects[TrackRole.Bass].Name),
            CollectionOrdering.Matching);
    }

    /// <summary>
    ///     How often the edited songs draw each effect, and how often one plays otherwise than the song drew it, an appearance it
    ///     reaches playing it switched on or off: over the 64 edited songs the edited fingerprint makes, each in a genre in turn
    ///     (<see cref="Rmg.Core.Versions.SongFingerprint" />).
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        var genres = Rmg.WebApi.Genres.GenrePresetFile.Genres();
        var drawn = new Dictionary<string, int>();
        var applied = new Dictionary<string, int>();
        var (songs, appliedSongs) = (0, 0);
        foreach (var seed in Enumerable.Range(0, Rmg.Core.Versions.SongFingerprint.EditedSongCount))
        {
            var overrides = new SongOverrides(Genre: genres[seed % genres.Count].Genre);
            using (var trace = StateTrace.Start(explains: false))
            {
                SongGenerator.GenerateSong((ulong)seed, overrides);
                overrides = FormEdits.Edit((ulong)seed, overrides, [..trace.Entries]);
            }
            var sets = (overrides.Sets ?? []).Where(x => SongSets.Effects.Values.Any(e => e.Name == x.Choice)).ToArray();
            if (sets.Length == 0)
                continue;
            songs++;
            using var edited = StateTrace.Start(explains: false);
            var song = SongGenerator.GenerateSong((ulong)seed, overrides);
            var form = (SongStructure)edited.Entries.First(x => x.Point == TracePoints.SongForm).Value!;
            var values = edited.Entries.Where(x => x.Point == TracePoints.SectionValue).Select(x => (SectionValueTrace)x.Value!).ToArray();
            var changed = false;
            foreach (var set in sets)
            {
                var name = $"{set.Option} {(set.Value == 1 ? "on" : "off")}";
                drawn[name] = drawn.GetValueOrDefault(name) + 1;
                if (!values.Any(x => x.Choice == set.Choice && x.Option == set.Option && x.Appearance is { } i && form.KeyOf(song.Map!.Sections[i].SectionId) == set.Section && x.Used != x.Drawn))
                    continue;
                applied[name] = applied.GetValueOrDefault(name) + 1;
                changed = true;
            }
            appliedSongs += changed ? 1 : 0;
        }
        Console.WriteLine($"{songs} of {Rmg.Core.Versions.SongFingerprint.EditedSongCount} edited songs drawn an effect, {appliedSongs} playing one otherwise than drawn");
        foreach (var (name, count) in drawn.OrderBy(x => x.Key))
            Console.WriteLine($"  {name}: drawn {count}, played otherwise {applied.GetValueOrDefault(name)}");
        await Task.CompletedTask;
    }
}

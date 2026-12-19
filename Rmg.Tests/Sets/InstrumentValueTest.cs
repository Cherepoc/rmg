using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Sets;

/// <summary>
///     A part's instrument set in an appearance (<see cref="SongSets.Instruments" />), as the editor sets it, the record of what
///     it would play and plays (<see cref="SectionValueTrace" />), and a mixer's instrument beside it (<see cref="SongMix" />).
///     Each song starts as no set has it (<see cref="TestCorpus.Unset" />), an edited corpus's own left out.
/// </summary>
public sealed class InstrumentValueTest
{
    private static SongStructure FormOf(CorpusSong song) => (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

    private static ImmutableArray<(int Ordinal, int Copy)> IdentitiesOf(CorpusSong song) =>
        (ImmutableArray<(int Ordinal, int Copy)>)song.Trace.Single(x => x.Point == TracePoints.AppearanceIdentities).Value!;

    /// <summary>An appearance by its place among the song's sections, as a set for it alone names it.</summary>
    private static Appearance AppearanceOf(CorpusSong song, int index) => new(IdentitiesOf(song)[index].Ordinal, IdentitiesOf(song)[index].Copy);

    /// <summary>The song with sets added to those it was made with.</summary>
    private static CorpusSong With(CorpusSong song, params Set[] sets) => TestCorpus.Get(song.Seed, song.Overrides with { Sets = [..song.Overrides.Sets ?? [], ..sets] });

    private static byte[] Midi(CorpusSong song)
    {
        using var stream = new MemoryStream();
        song.Rendered.Write(stream, null);
        return stream.ToArray();
    }

    /// <summary>What an appearance would play and plays of a part's instrument, by its place among the song's sections; none where the part does not play in the song.</summary>
    private static SectionValueTrace? ValueAt(CorpusSong song, int index, TrackRole part) =>
        song.Trace.Concat(song.VariantTrace).Where(x => x.Point == TracePoints.SectionValue).Select(x => (SectionValueTrace)x.Value!)
            .SingleOrDefault(x => x.Appearance == index && x.Choice == SongSets.Instruments[part].Name);

    /// <summary>The program an option of a part's entry names, read from the role's instruments independently of the engine's naming.</summary>
    private static int ProgramOf(TrackRole part, string option) =>
        InstrumentsOverTime.RoleOf(part)!.Everything.Single(x => GenreChoices.Name(x.Name) == option).Program;

    private static string OptionOf(TrackRole part, int program) =>
        GenreChoices.Name(InstrumentsOverTime.RoleOf(part)!.Everything.Single(x => x.Program == program).Name);

    /// <summary>The parts the editor sets an instrument that the song plays, each with its track.</summary>
    private static (TrackRole Part, int Track)[] PartsOf(CorpusSong song) =>
    [
        ..song.Song.TrackDefinitions.Where(x => x.Value is PitchInstrumentTrack && SongSets.Instruments.ContainsKey(x.Value.Role) && !song.Absent.Contains(x.Value.Role))
            .Select(x => (x.Value.Role, x.Key)).OrderBy(x => x.Role)
    ];

    /// <summary>A track's notes in an appearance, as the song's map places them, an intro of it and the ending after the last among them.</summary>
    private static TimelineItem<RealizedNote>[] NotesIn(CorpusSong song, int track, int index) =>
        [..song.Song.Notes!.GetValueOrDefault(track)?.Where(x => song.Map.PlayingAt(x.Position)?.Index == index) ?? []];

    /// <summary>Whether a note plays its part's own line in its part's sound: not a solo's, kept on the instrument it was planned for, nor in another part's sound, nor a riser.</summary>
    private static bool PlaysItsOwn(TimelineItem<RealizedNote> note) =>
        note.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0 && note.Value.State.GetStateValue(CompositionStateKinds.SoundsAs) == 0 && !Risers.IsRiser(note.Value.State);

    /// <summary>The programs a note may sound on where its part plays one: it, or a variant of it the part articulates in.</summary>
    private static ImmutableHashSet<int> PlayedOn(int program) => [program, ..InstrumentsOverTime.Variants.GetValueOrDefault(program, [])];

    /// <summary>
    ///     The programs a part's own instrument colours its notes on, which a mixer's instrument plays: its variants, a clean or
    ///     a jazz guitar's dead notes on the muted guitar, and a driven guitar's pinches on the harmonics, General MIDI's numbers.
    /// </summary>
    private static ImmutableHashSet<int> ColouredOn(int program) =>
    [
        ..PlayedOn(program), ..program is 26 or 27 ? [28] : Array.Empty<int>(), ..InstrumentTraits.Has(program, InstrumentTrait.Driven) ? [31] : Array.Empty<int>()
    ];

    // what the song reports played otherwise of a set, and what it notes of it
    private static Overridden[] Told(CorpusSong song, string what, Set set) =>
        [..song.Song.Edits!.Overridden.Where(x => x.What == what && x.Choice == set.Choice && x.Section == set.Section.Value && x.Appearance == set.Appearance)];

    // every note's program in every appearance but one, by its track, its position and its program
    private static string[] ProgramsBut(CorpusSong song, int index) =>
    [
        ..song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack).SelectMany(x => x.Value.Where(n => song.Map.PlayingAt(n.Position)?.Index != index)
            .Select(n => $"{x.Key} {n.Position:F4} {InstrumentsOverTime.ProgramOf(n.Value.State, ((PitchInstrumentTrack)song.Song.TrackDefinitions[x.Key]).InstrumentCode)}"))
    ];

    /// <summary>
    ///     Every part set in every appearance the instrument it would play there, as recorded, plays the song as it was, note for
    ///     note, as a set lands in a stage and makes no variant; the record is as it was, and nothing is reported or noted.
    /// </summary>
    [Test]
    public async Task AnInstrumentSetAtTheDrawn_PlaysTheSongAsItWas()
    {
        var switched = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            var key = FormOf(song).KeyOf;
            var parts = PartsOf(song);
            Set[] sets =
            [
                ..Enumerable.Range(0, song.Map.Sections.Length).SelectMany(i => parts.Select(x => new Set(key(song.Map.Sections[i].SectionId), SongSets.Instruments[x.Part].Name,
                    ValueAt(song, i, x.Part)!.Drawn.Option, null) { Appearance = AppearanceOf(song, i) }))
            ];
            switched += Enumerable.Range(0, song.Map.Sections.Length).Any(i => parts.Any(x => ValueAt(song, i, x.Part)!.Drawn.Option != OptionOf(x.Part,
                ((PitchInstrumentTrack)song.Song.TrackDefinitions[x.Track]).InstrumentCode))) ? 1 : 0;
            var set = With(song, sets);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Variants.SetEquals(song.Variants)).IsTrue().Because($"seed {song.Seed}");
            for (var i = 0; i < song.Map.Sections.Length; i++)
                foreach (var (part, _) in parts)
                    await Assert.That(ValueAt(set, i, part)).IsEqualTo(ValueAt(song, i, part)).Because($"seed {song.Seed}, appearance {i}, {part}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => SongSets.InstrumentPartOf(x.Choice!) is not null)).IsEmpty().Because($"seed {song.Seed}");
        }
        // seen 33 of 64 songs at offset 0 playing another instrument than a part's own somewhere
        Console.WriteLine($"{switched} of 64 songs play another instrument than a part's own somewhere");
        await Assert.That(switched).IsGreaterThan(0);
    }

    /// <summary>
    ///     A part's instrument set in one appearance is what its notes play there, a variant of it where the part articulates,
    ///     but a solo's notes and those in another part's sound; recorded as played, beside what it would play, unchanged; every
    ///     note of every other appearance on the program it was; and where the appearance plays another than set, a form holding
    ///     the part, reported, and never otherwise. Set the instrument it would play instead, nothing is reported.
    /// </summary>
    [Test]
    public async Task AnInstrumentSet_IsWhatThePartPlaysThere_TheOtherAppearancesAsTheyWere()
    {
        var (played, held, notes) = (0, 0, 0);
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            var spans = song.Map.Sections;
            var at = spans.Length / 2;
            // a part with notes of its own there, by the seed
            var parts = PartsOf(song).Where(x => NotesIn(song, x.Track, at).Any(PlaysItsOwn)).ToArray();
            if (parts.Length == 0)
                continue;
            var (part, track) = parts[song.Seed % parts.Length];
            var before = ValueAt(song, at, part)!;
            var instruments = InstrumentsOverTime.RoleOf(part)!.Instruments.Where(x => OptionOf(part, x.Program) != before.Drawn.Option).ToArray();
            var program = instruments[song.Seed % instruments.Length].Program;
            var given = new Set(FormOf(song).KeyOf(spans[at].SectionId), SongSets.Instruments[part].Name, OptionOf(part, program), null) { Appearance = AppearanceOf(song, at) };
            var set = With(song, given);
            var because = $"seed {song.Seed}, {part} at {at}";
            var record = ValueAt(set, at, part)!;
            await Assert.That(record.Drawn).IsEqualTo(before.Drawn).Because(because);
            var reported = Told(set, "set", given).Select(x => x.Rule).ToArray();
            if (record.Used.Option == given.Option)
            {
                played++;
                await Assert.That(reported).IsEmpty().Because(because);
            }
            else
            {
                // held by the appearance's form to what it would play with none set
                held++;
                await Assert.That(record.Used).IsEqualTo(before.Used).Because(because);
                await Assert.That(reported.Single()).Contains(" holds the ").Because(because);
            }
            var playedOn = ColouredOn(ProgramOf(part, record.Used.Option!));
            var definition = (PitchInstrumentTrack)set.Song.TrackDefinitions[track];
            foreach (var note in NotesIn(set, track, at).Where(PlaysItsOwn))
            {
                notes++;
                await Assert.That(playedOn).Contains(InstrumentsOverTime.ProgramOf(note.Value.State, definition.InstrumentCode)).Because($"{because}, at {note.Position}");
            }
            await Assert.That(ProgramsBut(set, at).Order().SequenceEqual(ProgramsBut(song, at).Order())).IsTrue().Because(because);
            // set back at what it would play, nothing reported
            var back = With(song, given with { Option = before.Drawn.Option });
            await Assert.That(back.Song.Edits!.Overridden.Where(x => x.Choice == given.Choice)).IsEmpty().Because(because);
        }
        // seen 63 played as set and 1 held, 2102 notes, at offset 0
        Console.WriteLine($"{played} played as set, {held} held by the appearance's form, {notes} notes checked");
        await Assert.That(played).IsGreaterThan(32);
        await Assert.That(notes).IsGreaterThan(1000);
    }

    /// <summary>
    ///     A quieter section plucked, the chords' strings held to the pizzicato strings, plays them whatever the chords are set
    ///     there, reported as its form holding them, the record playing the form's; set the pizzicato strings, nothing reported.
    /// </summary>
    [Test]
    public async Task AnInstrumentSetAPartAFormHolds_IsReported_TheFormsPlaying()
    {
        var genre = GenrePresets.Adding("orchestral", GenreChoices.LouderForms, "pizzicato");
        var heldCount = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: genre)))))
        {
            var chords = PartsOf(song).Where(x => x.Part == TrackRole.Chords).ToArray();
            if (chords.Length == 0)
                continue;
            var track = chords[0].Track;
            // strings of the chords' own, which a plucked form plucks
            if (((PitchInstrumentTrack)song.Song.TrackDefinitions[track]).InstrumentCode is not (48 or 49))
                continue;
            // an appearance whose chords play the pizzicato strings, held by its plucked form
            var plucked = Enumerable.Range(0, song.Map.Sections.Length).Where(i => ValueAt(song, i, TrackRole.Chords)!.Drawn.Option == OptionOf(TrackRole.Chords, SectionForm.PizzicatoStrings)
                                                                                   && song.Trace.Any(x => x.Point == TracePoints.SectionForm && x.Section == song.Map.Sections[i].SectionId
                                                                                                          && (SectionFormKind)x.Value! == SectionFormKind.Plucked)).ToArray();
            if (plucked.Length == 0)
                continue;
            var at = plucked[0];
            var given = new Set(FormOf(song).KeyOf(song.Map.Sections[at].SectionId), SongSets.Instruments[TrackRole.Chords].Name, OptionOf(TrackRole.Chords, 0), null)
                { Appearance = AppearanceOf(song, at) };
            var set = With(song, given);
            var because = $"seed {song.Seed}, at {at}";
            heldCount++;
            await Assert.That(ValueAt(set, at, TrackRole.Chords)!.Used.Option).IsEqualTo(OptionOf(TrackRole.Chords, SectionForm.PizzicatoStrings)).Because(because);
            await Assert.That(Told(set, "set", given).Select(x => x.Rule).Single()).EndsWith($"holds the chords on {GeneralMidi.Programs[SectionForm.PizzicatoStrings].ToLowerInvariant()}")
                .Because(because);
            var definition = (PitchInstrumentTrack)set.Song.TrackDefinitions[track];
            foreach (var note in NotesIn(set, track, at).Where(PlaysItsOwn))
                await Assert.That(InstrumentsOverTime.ProgramOf(note.Value.State, definition.InstrumentCode)).IsEqualTo(SectionForm.PizzicatoStrings).Because($"{because}, at {note.Position}");
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because(because);
            var back = With(song, given with { Option = OptionOf(TrackRole.Chords, SectionForm.PizzicatoStrings) });
            await Assert.That(Told(back, "set", given with { Option = OptionOf(TrackRole.Chords, SectionForm.PizzicatoStrings) })).IsEmpty().Because(because);
        }
        // seen 5 of 16 songs at offset 0
        Console.WriteLine($"{heldCount} plucked appearances set the chords a piano");
        await Assert.That(heldCount).IsGreaterThan(0);
    }

    /// <summary>The riff's twin plays the instrument the riff is set in an appearance, as the riff does, its colours too, and the twin's notes there are noted.</summary>
    [Test]
    public async Task TheRiffsTwin_FollowsARiffSet()
    {
        var twins = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(
                     Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.Riff, true).Add(TrackRole.RiffTwin, true))))))
        {
            var twin = song.Song.Track(TrackRole.RiffTwin);
            var at = Enumerable.Range(0, song.Map.Sections.Length).FirstOrDefault(i => NotesIn(song, twin, i).Any(PlaysItsOwn), -1);
            if (at < 0)
                continue;
            var drawn = ValueAt(song, at, TrackRole.Riff)!.Drawn.Option;
            var program = InstrumentsOverTime.RoleOf(TrackRole.Riff)!.Instruments.First(x => OptionOf(TrackRole.Riff, x.Program) != drawn).Program;
            var given = new Set(FormOf(song).KeyOf(song.Map.Sections[at].SectionId), SongSets.Instruments[TrackRole.Riff].Name, OptionOf(TrackRole.Riff, program), null)
                { Appearance = AppearanceOf(song, at) };
            var set = With(song, given);
            var because = $"seed {song.Seed}, at {at}";
            if (ValueAt(set, at, TrackRole.Riff)!.Used.Option != given.Option)
                continue;
            twins++;
            var definition = (PitchInstrumentTrack)set.Song.TrackDefinitions[twin];
            foreach (var note in NotesIn(set, twin, at).Where(PlaysItsOwn))
                // or a colour of it, a driven guitar's pinch on the harmonics (seed 9 at offset 20806000000)
                await Assert.That(ColouredOn(program)).Contains(InstrumentsOverTime.ProgramOf(note.Value.State, definition.InstrumentCode)).Because($"{because}, at {note.Position}");
            await Assert.That(Told(set, "note", given).Select(x => x.Rule)).Contains("the riff's twin plays it too").Because(because);
        }
        // seen 11 of 16 at offset 0
        Console.WriteLine($"{twins} twins followed their riff's set");
        await Assert.That(twins).IsGreaterThan(4);
    }

    /// <summary>
    ///     A rule: every part set in one appearance the instrument of its role's list farthest from its own in register plays
    ///     within it there, a line's every note within the instrument's range as the part tunes it, its top as far up as the
    ///     octaves it is given on it reach, and a chord's lowest no lower than the instrument's, but a raised line's, a solo's
    ///     and a note in another part's sound.
    /// </summary>
    [Test]
    public async Task EveryPartSetTheFarthestInstrument_PlaysWithinIt()
    {
        var checkedNotes = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            var at = song.Map.Sections.Length / 2;
            var key = FormOf(song).KeyOf(song.Map.Sections[at].SectionId);
            static double Middle(int program) => (InstrumentRanges.Of(program).Low + InstrumentRanges.Of(program).High) / 2.0;
            var farthest = PartsOf(song).ToDictionary(x => x.Part, x => InstrumentsOverTime.RoleOf(x.Part)!.Instruments
                .MaxBy(i => Math.Abs(Middle(i.Program) - Middle(((PitchInstrumentTrack)song.Song.TrackDefinitions[x.Track]).InstrumentCode)))!.Program);
            var set = With(song, [..farthest.Select(x => new Set(key, SongSets.Instruments[x.Key].Name, OptionOf(x.Key, x.Value), null) { Appearance = AppearanceOf(song, at) })]);
            foreach (var (part, track) in PartsOf(set))
            {
                if (ValueAt(set, at, part)!.Used.Option != OptionOf(part, farthest[part]))
                    continue;
                var definition = (PitchInstrumentTrack)set.Song.TrackDefinitions[track];
                foreach (var note in NotesIn(set, track, at).Where(x => PlaysItsOwn(x) && x.Value.State.GetStateValue(CompositionStateKinds.LineRaise) == 0
                                                                       && x.Value.State.GetStateValue(CompositionStateKinds.Instrument) is { IsSet: true, Value.Program: var p } && p == farthest[part]))
                {
                    checkedNotes++;
                    var because = $"seed {set.Seed}, {part} on {GeneralMidi.Programs[farthest[part]]} at {note.Position}: {string.Join(" ", note.Value.Pitches)}";
                    var on = note.Value.State.GetStateValue(CompositionStateKinds.Instrument).Value;
                    var tuning = Rmg.Core.Composition.Registers.TuningOn(definition, on.Program);
                    if (part.PlaysLine())
                    {
                        // the instrument's lowest as tuned, and its top, or past it as far as the octaves it is given reach
                        var bottom = InstrumentRanges.Of(on.Program).Low + tuning;
                        var top = TestCorpus.RangeAsPlayed(set, track, note).High;
                        await Assert.That(note.Value.Pitches.All(x => x >= bottom && x <= top)).IsTrue().Because($"{because} in {bottom}-{top}");
                    }
                    else
                        await Assert.That(note.Value.Pitches.Min()).IsGreaterThanOrEqualTo(InstrumentRanges.Of(on.Program).Low + tuning).Because(because);
                }
            }
        }
        // seen 9745 at offset 0
        Console.WriteLine($"{checkedNotes} notes on the farthest instruments");
        await Assert.That(checkedNotes).IsGreaterThan(1000);
    }

    /// <summary>An instrument set a part the song leaves out is not applied, told so, its record none and nothing reported.</summary>
    [Test]
    public async Task AnInstrumentSetAnAbsentPart_IsNotApplied()
    {
        foreach (var song in TestCorpus.Stream(8).Select(TestCorpus.Unset))
        {
            var key = FormOf(song).KeyOf(song.Map.Sections[0].SectionId);
            var given = new Set(key, SongSets.Instruments[TrackRole.Pad].Name, OptionOf(TrackRole.Pad, 0), null);
            var set = TestCorpus.Get(song.Seed, song.Overrides with { Parts = (song.Overrides.Parts ?? ImmutableDictionary<TrackRole, bool>.Empty).SetItem(TrackRole.Pad, false), Sets = [given] });
            await Assert.That(set.Song.Edits!.NotApplied.Single(x => x.Choice == given.Choice).Reason).IsEqualTo("the song has no pad").Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.Choice == given.Choice)).IsEmpty().Because($"seed {song.Seed}");
            await Assert.That(Enumerable.Range(0, set.Map.Sections.Length).All(i => ValueAt(set, i, TrackRole.Pad) is null)).IsTrue().Because($"seed {song.Seed}");
        }
    }

    /// <summary>
    ///     A mixer's instrument plays wherever the part plays its own or a colour of it, and every other it plays, a switch drawn
    ///     or set and a switched instrument's variant, as it is: the rendered track starts on the instrument given and changes in
    ///     the order its notes change their program, its own and its colours given; in wild songs, which switch, a part set
    ///     another instrument in one appearance.
    /// </summary>
    [Test]
    public async Task AMixersInstrument_PlaysWhereThePartPlaysItsOwn_EverySwitchStill()
    {
        var (drawn, setSwitches) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Sound, 1)))))))
        {
            var at = song.Map.Sections.Length / 2;
            var (part, track) = PartsOf(song).First(x => NotesIn(song, x.Track, at).Any(PlaysItsOwn));
            var own = ((PitchInstrumentTrack)song.Song.TrackDefinitions[track]).InstrumentCode;
            var mixed = InstrumentsOverTime.RoleOf(part)!.Instruments.First(x => x.Program != own).Program;
            var other = InstrumentsOverTime.RoleOf(part)!.Instruments.First(x => x.Program != own && x.Program != mixed && OptionOf(part, x.Program) != ValueAt(song, at, part)!.Drawn.Option).Program;
            var set = With(song, new Set(FormOf(song).KeyOf(song.Map.Sections[at].SectionId), SongSets.Instruments[part].Name, OptionOf(part, other), null) { Appearance = AppearanceOf(song, at) });
            foreach (var made in new[] { song, set })
            {
                var because = $"seed {song.Seed}, {part}";
                // the programs its notes play, in order, its own the one given, each where it changes
                var expected = new List<int> { mixed };
                foreach (var note in made.Song.Notes![track].Where(x => !Risers.IsRiser(x.Value.State)))
                    if ((InstrumentsOverTime.ProgramOf(note.Value.State, own) is var program && ColouredOn(own).Contains(program) ? mixed : program) is var sounds && sounds != expected[^1])
                        expected.Add(sounds);
                var rendered = Render.RenderSong(made.Song, SongMix.None with { Parts = ImmutableDictionary<TrackRole, PartMix>.Empty.Add(part, new PartMix(mixed, 1, null)) })
                    .Tracks.Single(x => x.Role == part && !x.IsDouble && !x.IsRiser);
                await Assert.That(rendered.PitchInstrumentCode).IsEqualTo(mixed).Because(because);
                await Assert.That(rendered.ProgramChanges.Select(x => x.Program).Prepend(mixed).SequenceEqual(expected)).IsTrue().Because(because);
                if (made == song)
                    drawn += expected.Skip(1).Any(x => x != mixed) ? 1 : 0;
                else
                    setSwitches += expected.Contains(other) ? 1 : 0;
            }
        }
        // seen 16 and 15 at offset 0
        Console.WriteLine($"{drawn} of 16 wild songs' parts switch drawn under a mixer's instrument, {setSwitches} play their set switch");
        await Assert.That(drawn).IsGreaterThan(0);
        await Assert.That(setSwitches).IsGreaterThan(12);
    }

    /// <summary>
    ///     A part's doubling follows the programs it plays under a mixer's instrument: a wild song's riff on the clean guitar,
    ///     given a piano, plays twice only where a switch drawn takes it to a driven guitar, its second take on the other side
    ///     playing its notes there alone, on the other driven guitar, its first moving to its side there and back.
    /// </summary>
    [Test]
    public async Task AMixersInstrument_DoublesAPartOnlyWhereASwitchDrives()
    {
        const int cleanGuitar = 27, piano = 0, harmonics = 31;
        var genre = GenrePresets.With("rock", GenreChoices.Instruments[TrackRole.Riff], (OptionOf(TrackRole.Riff, cleanGuitar), 1));
        static bool Driven(int program) => InstrumentTraits.Has(program, InstrumentTrait.Driven) || program == harmonics;
        var (songs, doubled) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 24), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre, Facets: TestCorpus.FacetsOf((Facet.Sound, 1)),
                     Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.Riff, true)))))
        {
            songs++;
            var because = $"seed {song.Seed}";
            var definition = (PitchInstrumentTrack)song.Song.TrackDefinitions[song.Song.Track(TrackRole.Riff)];
            // the programs its notes play under the piano, its own and its colours the piano's
            var played = song.Song.Notes![song.Song.Track(TrackRole.Riff)].Where(x => !Risers.IsRiser(x.Value.State))
                .Select(x => InstrumentsOverTime.ProgramOf(x.Value.State, cleanGuitar) is var program && ColouredOn(cleanGuitar).Contains(program) ? piano : program).ToHashSet();
            var tracks = Render.RenderSong(song.Song, SongMix.None with { Parts = ImmutableDictionary<TrackRole, PartMix>.Empty.Add(TrackRole.Riff, new PartMix(piano, 1, null)) })
                .Tracks.Where(x => x.Role == TrackRole.Riff && !x.IsRiser).ToArray();
            var (first, second) = (tracks.Single(x => !x.IsDouble), tracks.SingleOrDefault(x => x.IsDouble));
            await Assert.That(second is not null).IsEqualTo(played.Any(Driven)).Because($"{because}, {string.Join(" ", played.Order())}");
            if (second is null)
                continue;
            doubled++;
            // the other driven guitar's take of every change, on the other side, its notes those its first plays driven
            await Assert.That(second.ProgramChanges.Select(x => x.Program).SequenceEqual(first.ProgramChanges.Select(x => x.Program switch { 29 => 30, 30 => 29, var other => other })))
                .IsTrue().Because(because);
            var side = definition.Pan == 0 ? 1.0 : Math.Sign(definition.Pan);
            await Assert.That(second.Pan).IsEqualTo(-side).Because(because);
            int At(double position) => first.ProgramChanges.LastOrDefault(x => x.Position <= position + 1e-9, (0, piano)).Program;
            await Assert.That(second.NoteTimeline.Count).IsEqualTo(first.NoteTimeline.Count(x => Driven(At(x.Position)))).Because(because);
            await Assert.That(Math.Abs(first.Pan - side) < 1e-9 || first.Controllers.Any(x => x.Controller == 10 && x.Value == (int)Math.Round(64 + 63 * side))).IsTrue().Because(because);
        }

        // seen 18 of 24 at offset 0
        Console.WriteLine($"{doubled} of {songs} wild songs' clean riff guitars given a piano play twice where a switch drives them");
        await Assert.That(doubled).IsGreaterThan(0);
    }

    /// <summary>
    ///     A part's own instrument's colours play the mixer's instrument, as its own does, a switched instrument's as they are: a
    ///     funk clean guitar's rhythm part given a piano plays no dead note on the muted guitar, a string ensemble's pad given a
    ///     flute no bar in tremolo; and the same pad set a cello in one appearance, a switch, plays its tremolo there given the
    ///     flute, the bars its own ensemble plays in tremolo elsewhere on the flute.
    /// </summary>
    [Test]
    public async Task AMixersInstrument_PlaysTheOwnInstrumentsColours_ASwitchesAsTheyAre()
    {
        // General MIDI's clean and muted guitars, piano, string ensemble, cello, tremolo strings and flute
        const int cleanGuitar = 27, mutedGuitar = 28, piano = 0, strings = 48, cello = 42, tremolo = 44, flute = 73;
        RenderedTrack? Mixed(CorpusSong song, TrackRole part, int? given) =>
            Render.RenderSong(song.Song, given is { } program ? SongMix.None with { Parts = ImmutableDictionary<TrackRole, PartMix>.Empty.Add(part, new PartMix(program, 1, null)) } : SongMix.None)
                .Tracks.SingleOrDefault(x => x.Role == part && !x.IsDouble && !x.IsRiser);

        // a funk rhythm part on the clean guitar, playing dead notes
        var funk = GenrePresets.With("funk", (GenreChoices.Articulation, [("deadNotes", 1)]), (GenreChoices.Instruments[TrackRole.Rhythm], [(OptionOf(TrackRole.Rhythm, cleanGuitar), 1)]));
        var muted = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: funk,
                     Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.Rhythm, true)))))
        {
            if (Mixed(song, TrackRole.Rhythm, null)?.ProgramChanges.Any(x => x.Program == mutedGuitar) != true)
                continue;
            muted++;
            var rendered = Mixed(song, TrackRole.Rhythm, piano)!;
            await Assert.That(rendered.ProgramChanges.Select(x => x.Program)).DoesNotContain(mutedGuitar).Because($"seed {song.Seed}");
        }

        // a pad on the string ensemble, and set the cello in one appearance
        var ensemble = GenrePresets.With("orchestral", GenreChoices.Instruments[TrackRole.Pad], (OptionOf(TrackRole.Pad, strings), 1));
        var (inTremolo, switched) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: ensemble,
                     Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.Pad, true)))))
        {
            var at = song.Map.Sections.Length / 2;
            var set = With(song, new Set(FormOf(song).KeyOf(song.Map.Sections[at].SectionId), SongSets.Instruments[TrackRole.Pad].Name, OptionOf(TrackRole.Pad, cello), null) { Appearance = AppearanceOf(song, at) });
            foreach (var made in new[] { song, set })
            {
                // a pad that plays no note, which writes no track
                if (!made.Song.Notes!.TryGetValue(made.Song.Track(TrackRole.Pad), out var notes))
                    continue;
                var track = made.Song.Track(TrackRole.Pad);
                var programs = notes.Where(x => !Risers.IsRiser(x.Value.State)).Select(x => InstrumentsOverTime.ProgramOf(x.Value.State, strings)).ToHashSet();
                inTremolo += made == song && programs.Contains(tremolo) ? 1 : 0;
                switched += made == set && NotesIn(made, track, at).Any(x => PlaysItsOwn(x) && InstrumentsOverTime.ProgramOf(x.Value.State, strings) == tremolo) ? 1 : 0;
                // the flute where the ensemble plays, or a bar of it in tremolo, every other program as its notes play it
                var rendered = Mixed(made, TrackRole.Pad, flute)!;
                await Assert.That(rendered.ProgramChanges.Select(x => x.Program).Prepend(flute).ToHashSet().SetEquals(programs.Select(x => ColouredOn(strings).Contains(x) ? flute : x).Append(flute)))
                    .IsTrue().Because($"seed {song.Seed}, {string.Join(" ", programs.Order())}, rendered {string.Join(" ", rendered.ProgramChanges.Select(x => x.Program))}");
            }
        }

        // seen 12, 11 and 2 at offset 0
        Console.WriteLine($"{muted} of 16 funk songs' clean rhythm guitars play dead notes on the muted guitar, {inTremolo} of 16 string pads bars in tremolo, {switched} set a cello play its tremolo");
        await Assert.That(muted).IsGreaterThan(0);
        await Assert.That(inTremolo).IsGreaterThan(0);
    }
    /// <summary>
    ///     How a part's instrument set plays, per song one part set in one appearance of a section neither first nor looping, by
    ///     the seed, an instrument of its role's list other than it would play: how many play as set, how many a form holds,
    ///     how many rest there, unheard, and in how many another part, set none, moves off it, keeping apart.
    /// </summary>
    internal static (int Songs, int Played, int Held, int Resting, int Moved) Measure(IEnumerable<CorpusSong> songs)
    {
        var (count, played, held, resting, moved) = (0, 0, 0, 0, 0);
        foreach (var song in songs)
        {
            var spans = song.Map.Sections;
            var first = spans[0].SectionId;
            var places = Enumerable.Range(0, spans.Length).Where(i => spans[i].SectionId != first && song.EntryAt(TracePoints.LinesFrom, i) is null).ToArray();
            var parts = PartsOf(song);
            if (places.Length == 0 || parts.Length == 0)
                continue;
            var at = places[song.Seed % places.Length];
            var (part, track) = parts[song.Seed / 7 % parts.Length];
            var drawn = ValueAt(song, at, part)!.Drawn.Option;
            var instruments = InstrumentsOverTime.RoleOf(part)!.Instruments.Where(x => OptionOf(part, x.Program) != drawn).ToArray();
            var program = instruments[song.Seed % instruments.Length].Program;
            var set = With(song, new Set(FormOf(song).KeyOf(spans[at].SectionId), SongSets.Instruments[part].Name, OptionOf(part, program), null) { Appearance = AppearanceOf(song, at) });
            count++;
            var record = ValueAt(set, at, part)!;
            played += record.Used.Option == OptionOf(part, program) ? 1 : 0;
            held += record.Used.Option != OptionOf(part, program) ? 1 : 0;
            resting += NotesIn(set, track, at).Any(PlaysItsOwn) ? 0 : 1;
            moved += PartsOf(set).Any(x => x.Part != part && ValueAt(set, at, x.Part)!.Used != ValueAt(song, at, x.Part)!.Used) ? 1 : 0;
        }
        return (count, played, held, resting, moved);
    }

    /// <summary>
    ///     A calibration: of a part's instrument set in an appearance neither first nor looping, nearly every one plays as set,
    ///     a form holding few, some resting there; others moving off it now and then; its target in
    ///     <see cref="InstrumentValueReportTest" />.
    /// </summary>
    [Test]
    public async Task AnInstrumentSet_HowOftenItPlays_RestsOrMovesTheOthers()
    {
        var (songs, played, held, resting, moved) = Measure(TestCorpus.Stream(64).Select(TestCorpus.Unset));
        // seen of 64 sets, 64 played as set, none held, 11 resting there and 2 moving another part, at offset 0
        Console.WriteLine($"of {songs} sets, {played} played as set, {held} held, {resting} resting there, {moved} moving another part apart");
        await Assert.That(songs).IsGreaterThan(48);
        await Assert.That(played).IsGreaterThan(songs * 3 / 4);
        await Assert.That(resting).IsLessThan(songs / 2);
    }
}

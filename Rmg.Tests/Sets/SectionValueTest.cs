using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Sets;

/// <summary>
///     A value of a section's own set (<see cref="SongSets.Settable" />), its energy, its length, its drums' time feel, who
///     plays and its texture, as the editor sets it, and the record of what it drew and played (<see cref="SectionValueTrace" />).
/// </summary>
public sealed class SectionValueTest
{
    private static readonly string Energy = SongSets.Energy.Name;
    private static readonly string Length = SongSets.Length.Name;
    private static readonly string TimeFeel = SongSets.TimeFeel.Name;
    private static readonly string Plays = SongSets.Plays.Name;
    private static readonly string TextureChoice = SongSets.Texture.Name;

    private static SongStructure FormOf(CorpusSong song) => (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

    private static ImmutableArray<(int Ordinal, int Copy)> IdentitiesOf(CorpusSong song) =>
        (ImmutableArray<(int Ordinal, int Copy)>)song.Trace.Single(x => x.Point == TracePoints.AppearanceIdentities).Value!;

    /// <summary>What an appearance drew and played of a value, by its place among the song's sections, its own variant's or its section's.</summary>
    private static SectionValueTrace ValueAt(CorpusSong song, int index, string choice) =>
        song.EntriesAt(TracePoints.SectionValue, index).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Choice == choice);

    /// <summary>A section's energy against the song's as it drew it, as the section itself records it.</summary>
    private static double DrawnOf(CorpusSong song, int id) => DrawnOf(song, id, Energy).Value!.Value;

    /// <summary>What a section drew of a value, as the section itself records it.</summary>
    private static SetValue DrawnOf(CorpusSong song, int id, string choice) =>
        song.Trace.Where(x => x.Point == TracePoints.SectionValue && x.Section == id).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Choice == choice).Drawn;

    /// <summary>An appearance by its place among the song's sections, as a set for it alone names it.</summary>
    private static Appearance AppearanceOf(CorpusSong song, int index) => new(IdentitiesOf(song)[index].Ordinal, IdentitiesOf(song)[index].Copy);

    /// <summary>The song's sections whose energy the tests set, its middle's.</summary>
    private static int MiddleOf(CorpusSong song) => FormOf(song).SectionIds[FormOf(song).SectionIds.Length / 2];

    /// <summary>The song with sets added to those it was made with, an edited corpus's edits kept.</summary>
    private static CorpusSong With(CorpusSong song, params Set[] sets) => TestCorpus.Get(song.Seed, song.Overrides with { Sets = [..song.Overrides.Sets ?? [], ..sets] });

    private static byte[] Midi(CorpusSong song)
    {
        using var stream = new MemoryStream();
        song.Rendered.Write(stream, null);
        return stream.ToArray();
    }

    /// <summary>
    ///     Every section set the energy it drew, for every appearance, plays the song as it was, note for note, as a set at the
    ///     drawn lands as the drawn layers; and the last appearance set it alone, made as a variant of its section, plays as the
    ///     same variant made by a set that changes nothing, its bass's speed at what it inherits, as a variant itself may play
    ///     otherwise than its section (seed 4's rhythm part at offset 0, at the committed code before section values too).
    /// </summary>
    [Test]
    public async Task AnEnergySetAtTheDrawn_PlaysTheSongAsItWas()
    {
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var set = With(song, [..form.SectionIds.Distinct().Select(id => new Set(form.KeyOf(id), Energy, null, DrawnOf(song, id)))]);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            var at = song.Map.Sections.Length - 1;
            var identity = IdentitiesOf(song)[at];
            var (key, appearance) = (form.KeyOf(song.Map.Sections[at].SectionId), new Appearance(identity.Ordinal, identity.Copy));
            var own = With(song, new Set(key, Energy, null, DrawnOf(song, song.Map.Sections[at].SectionId)) { Appearance = appearance });
            var inherited = (ImmutableDictionary<string, ImmutableDictionary<string, double>>)song.Trace.Single(x => x.Point == TracePoints.PartRhythms).Value!;
            var bass = GenreChoices.Rhythms[RhythmPart.Bass].Name;
            var nothing = With(song, new Set(key, bass, "speed", inherited[bass]["speed"]) { Appearance = appearance });
            await Assert.That(own.Variants.Contains(at) && nothing.Variants.Contains(at)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Midi(own).SequenceEqual(Midi(nothing))).IsTrue().Because($"seed {song.Seed}, its last appearance alone");
        }
    }

    /// <summary>
    ///     A section's energy set for every appearance is its energy against the song's in every appearance of it, each still
    ///     stepped by its place (<see cref="TracePoints.AppearanceEnergy" />); set for one, in that one alone; every other
    ///     appearance's as it was; and the record says what the section drew and what it played.
    /// </summary>
    [Test]
    public async Task AnEnergySet_IsTheAppearancesEnergy_SteppedByItsPlace_TheOthersAsTheyWere()
    {
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var id = MiddleOf(song);
            var drawn = DrawnOf(song, id);
            var value = drawn > 0 ? -1.0 : 1.0;
            var spans = song.Map.Sections;
            var at = Enumerable.Range(0, spans.Length).Last(i => spans[i].SectionId == id);
            var identity = IdentitiesOf(song)[at];
            var appearance = new Appearance(identity.Ordinal, identity.Copy);
            foreach (var (set, reached) in new[]
                     {
                         (With(song, new Set(form.KeyOf(id), Energy, null, value)), (Func<int, bool>)(i => spans[i].SectionId == id)),
                         (With(song, new Set(form.KeyOf(id), Energy, null, value) { Appearance = appearance }), i => i == at)
                     })
            {
                await Assert.That(set.Map.Sections.Length).IsEqualTo(spans.Length).Because($"seed {song.Seed}");
                for (var i = 0; i < spans.Length; i++)
                {
                    var expected = reached(i) ? song.AppearanceEnergies[i] - drawn + value : song.AppearanceEnergies[i];
                    await Assert.That(set.AppearanceEnergies[i]).IsEqualTo(expected).Within(1e-9).Because($"seed {song.Seed}, appearance {i}");
                    var record = ValueAt(set, i, Energy);
                    await Assert.That(record.Drawn.Value!.Value).IsEqualTo(DrawnOf(song, spans[i].SectionId)).Because($"seed {song.Seed}, appearance {i}");
                    await Assert.That(record.Used.Value!.Value).IsEqualTo(reached(i) ? value : record.Drawn.Value!.Value).Because($"seed {song.Seed}, appearance {i}");
                }
            }
        }
    }

    /// <summary>
    ///     A value set for one appearance that lands where the section is made, its energy, makes that appearance a variant of
    ///     its section and no other; one that lands in the appearance or a stage, its texture or its key, makes none.
    /// </summary>
    [Test]
    public async Task AnAppearancesOwnEnergy_MakesItAVariant_AndAValueLandingLaterNone()
    {
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var spans = song.Map.Sections;
            var at = spans.Length - 1;
            var key = form.KeyOf(spans[at].SectionId);
            var identity = IdentitiesOf(song)[at];
            var appearance = new Appearance(identity.Ordinal, identity.Copy);
            var energy = With(song, new Set(key, Energy, null, 1) { Appearance = appearance });
            await Assert.That(energy.Variants.SetEquals(song.Variants.Add(at))).IsTrue().Because($"seed {song.Seed}");
            var later = With(song, new Set(key, GenreChoices.Texture.Name, GenreChoices.Texture.Options[0].Name, null) { Appearance = appearance },
                new Set(key, SongSets.Key.Name, null, 2) { Appearance = appearance });
            await Assert.That(later.Variants.SetEquals(song.Variants)).IsTrue().Because($"seed {song.Seed}");
        }
    }

    /// <summary>
    ///     A set of a section's own value is checked by its entry's kind: an option of a pool's, a switch's or a setting's, an
    ///     amount none; a value from the entry's least to its most, whole where it must be, a pool's none; one at an address.
    /// </summary>
    [Test]
    public async Task ASectionsValue_IsCheckedByItsEntry()
    {
        var key = new SectionKey(~(long)SectionRole.Chorus);
        var second = new Appearance(1, 0);
        void Check(params Set[] sets) => new SongOverrides(Sets: [..sets]).Check();
        Set Plays(string part, double value) => new(key, SongSets.Plays.Name, part, value);

        await Assert.That(() => Check(new Set(key, SongSets.TimeFeel.Name, "triple", null))).Throws<ArgumentException>();
        await Assert.That(() => Check(new Set(key, Energy, "louder", 1))).Throws<ArgumentException>();
        await Assert.That(() => Check(new Set(key, Energy, null, 2.5))).Throws<ArgumentException>();
        await Assert.That(() => Check(new Set(key, Energy, null, null))).Throws<ArgumentException>();
        await Assert.That(() => Check(new Set(key, Energy, null, double.NaN))).Throws<ArgumentException>();
        await Assert.That(() => Check(new Set(key, GenreChoices.Rhythms[RhythmPart.Bass].Name, "speed", double.NaN))).Throws<ArgumentException>();
        await Assert.That(() => Check(new Set(key, SongSets.Key.Name, null, 7))).Throws<ArgumentException>();
        await Assert.That(() => Check(new Set(key, SongSets.Key.Name, null, 1.5))).Throws<ArgumentException>();
        await Assert.That(() => Check(Plays("bass", 0.5))).Throws<ArgumentException>();
        await Assert.That(() => Check(Plays("kazoo", 1))).Throws<ArgumentException>();
        await Assert.That(() => Check(new Set(key, SongSets.Tempo.Name, "3:2", 1))).Throws<ArgumentException>();
        await Assert.That(() => Check(new Set(key, Energy, null, 1), new Set(key, Energy, null, -1))).Throws<ArgumentException>();
        await Assert.That(() => Check(new Set(key, SongSets.TimeFeel.Name, "half", null), new Set(key, SongSets.TimeFeel.Name, "double", null))).Throws<ArgumentException>();

        Check(new Set(key, Energy, null, 1), new Set(key, Energy, null, -1.25) { Appearance = second }, Plays("bass", 0), Plays("drum", 1), new Set(key, SongSets.Key.Name, null, -5),
            new Set(key, SongSets.Tempo.Name, "3:2", null), new Set(key, SongSets.TimeFeel.Name, "half", null), new Set(key, GenreChoices.SectionLength.Name, GenreChoices.SectionLength.Options[0].Name, null),
            new Set(key, GenreChoices.Texture.Name, GenreChoices.Texture.Options[0].Name, null) { Appearance = second });
        // a tempo each of the engine's factors and the song's own, as ratios; who plays each part with notes of its own, not the
        // riff's twin, which follows the riff, nor the soloist
        await Assert.That(SongSets.Tempo.Options).IsEquivalentTo(["2:3", "3:4", "4:5", "9:10", "1:1", "10:9", "5:4", "4:3", "3:2"]);
        await Assert.That(SongSets.Plays.Options).IsEquivalentTo(["melody", "chords", "bass", "pad", "counterMelody", "drum", "riff", "rhythm"]);
    }

    /// <summary>
    ///     A set of a value this version does not play yet is reported played otherwise where its appearance plays, and not where
    ///     its appearance is not played, which is not applied; an energy set is never reported, as it lands.
    /// </summary>
    [Test]
    public async Task AValueNotPlayedYet_IsReportedWhereItsAppearancePlays()
    {
        foreach (var song in TestCorpus.Stream(16))
        {
            var form = FormOf(song);
            var key = form.KeyOf(MiddleOf(song));
            var missing = new Appearance(99, 0);
            var set = With(song, new Set(key, SongSets.Tempo.Name, "3:2", null), new Set(key, SongSets.Key.Name, null, 2) { Appearance = missing }, new Set(key, Energy, null, 1));
            var reported = set.Song.Edits!.Overridden.Except(song.Song.Edits!.Overridden).ToArray();
            await Assert.That(reported.Select(x => (x.Choice, x.Option, x.Section))).IsEquivalentTo([((string?)SongSets.Tempo.Name, (string?)null, (long?)key.Value)])
                .Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.NotApplied.Except(song.Song.Edits!.NotApplied).Select(x => (x.Choice, x.Appearance))).IsEquivalentTo([(SongSets.Key.Name, (Appearance?)missing)])
                .Because($"seed {song.Seed}");
        }
    }

    /// <summary>
    ///     A section's energy set a step above the drawn, for every appearance, plays it busier and fuller in most songs, more
    ///     notes and their velocities summed higher, and keeps its harmony as drawn, every point of it, as the harmony reads
    ///     the drawn energy; and how far a set reaches beyond its loudness: each note's own velocity, the chords as they sound,
    ///     other sections' kits, the lifts into it and the parts entering late, measured against the same songs unset.
    /// </summary>
    [Test]
    public async Task AnEnergySetAStepUp_PlaysTheSectionBusierAndFuller_ItsHarmonyAsDrawn()
    {
        var (songs, fuller, busier, harder, sounded, kits, lifts, late) = (0, 0, 0, 0, 0, 0, 0, 0);
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var id = MiddleOf(song);
            var set = With(song, new Set(form.KeyOf(id), Energy, null, Math.Min(DrawnOf(song, id) + 1, SongSets.Energy.Max!.Value)));
            songs++;
            await Assert.That(Harmony(set, id).SequenceEqual(Harmony(song, id))).IsTrue().Because($"seed {song.Seed}");
            var (before, after) = (NotesIn(song, id), NotesIn(set, id));
            fuller += after.Sum() > before.Sum() + 1e-9 ? 1 : 0;
            busier += after.Length > before.Length ? 1 : 0;
            harder += after.DefaultIfEmpty().Average() > before.DefaultIfEmpty().Average() + 1e-9 ? 1 : 0;
            sounded += Sounded(song, id).SequenceEqual(Sounded(set, id)) ? 0 : 1;
            kits += Kits(song, id).SequenceEqual(Kits(set, id)) ? 0 : 1;
            lifts += Lifts(song, id).SequenceEqual(Lifts(set, id)) ? 0 : 1;
            late += Late(song).SequenceEqual(Late(set)) ? 0 : 1;
        }
        Console.WriteLine($"{busier} of {songs} songs' set sections busier, {fuller} fuller, {harder} with louder notes on the average; {sounded} sound other chord names there, "
                          + $"{kits} moved another section's kit, {lifts} moved a lift into the section, {late} moved a late entry");
        // seen 56 busier and 49 fuller of 64 at offset 0, and 33 with louder notes on the average; 2 sound other chord names
        // with the harmony drawn as it was, as the chords are named from the notes the parts sound, which the bar states and the
        // song's devices move by the energy, as with Keep the chords; 17 moved another section's kit, 45 a lift into it, 4 a
        // late entry
        await Assert.That(fuller).IsGreaterThan(songs / 2);
        await Assert.That(busier).IsGreaterThan(songs / 2);
    }

    // every note's velocity in a section's appearances, every part's
    private static double[] NotesIn(CorpusSong song, int id) =>
    [
        ..song.Song.Notes!.Values.SelectMany(x => x).Where(n => song.Map.Sections.Any(s => s.SectionId == id && s.IsWithin(n.Position))).Select(n => n.Value.Velocity)
    ];

    // a section's harmony, every point of it as drawn (SectionGenerator.RecordHarmony), its chords' changes by where they fall
    private static IEnumerable<string> Harmony(CorpusSong song, int id) => song.Trace
        .Where(x => x.Section == id && x.Track == SectionGenerator.SectionTrace && x.Point is TracePoints.Loop or TracePoints.SectionHome or TracePoints.Turnaround or TracePoints.Vamp
            or TracePoints.Planing or TracePoints.SectionScale or TracePoints.HarmonicRhythm or TracePoints.Progression or TracePoints.NamedProgression or TracePoints.CadenceRaise
            or TracePoints.CadentialSixFour or TracePoints.ChordScales)
        .Select(x => $"{x.Point}: " + x.Value switch
        {
            HarmonicRhythm rhythm => string.Join(",", rhythm.Changes),
            Scale scale => scale.Name,
            string text => text,
            System.Collections.IEnumerable values => string.Join(",", values.Cast<object>()),
            var value => $"{value}"
        });

    // the chords the song sounds in a section's appearances, by their names, where they change
    private static IEnumerable<string> Sounded(CorpusSong song, int id) =>
        song.Rendered.Harmony.Where(x => song.Map.Sections.Any(s => s.SectionId == id && s.IsWithin(x.Position))).Select(x => $"{x.Position:F3} {x.Chord}");

    // every other section's kit, its drums
    private static IEnumerable<string> Kits(CorpusSong song, int id) => song.Trace.Where(x => x.Point == TracePoints.Kit && x.Section != id)
        .Select(x => $"{x.Section}: {string.Join(",", ((SectionKit)x.Value!).Drums.Select(d => d.Name))}");

    // the lines the drums cue a lift at into a section
    private static IEnumerable<double> Lifts(CorpusSong song, int id) => song.Trace.Where(x => x.Point == TracePoints.LiftCue && x.Section == id).Select(x => (double)x.Value!);

    // the parts entering late and where
    private static IEnumerable<string> Late(CorpusSong song) =>
        ((ImmutableDictionary<TrackRole, int>)song.Trace.Single(x => x.Point == TracePoints.LateEntries).Value!).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}");

    // how many times an appearance plays its section's pattern, a deceiving cadence's last pass again aside, and with it
    private static int PassesAt(CorpusSong song, int index) => (int)song.EntryAt(TracePoints.SectionLength, index)!.Value!;
    private static int PlaysAt(CorpusSong song, int index) => PassesAt(song, index) + (song.EntryAt(TracePoints.DeceptiveCadence, index)!.Value is null ? 0 : 1);

    // how an appearance's drums keep time, 1 in half time, -1 in double, and whether it is a breakdown
    private static int TimeFeelAt(CorpusSong song, int index) => (int)song.EntryAt(TracePoints.TimeFeel, index)!.Value!;
    private static bool BreaksDownAt(CorpusSong song, int index) => (bool)song.EntryAt(TracePoints.Breakdown, index)!.Value!;

    /// <summary>A section other than the song's last, whose length moves no fade nor a last repeat: the middle one of the others.</summary>
    private static int NotLastOf(CorpusSong song)
    {
        var ids = FormOf(song).SectionIds;
        var others = ids.Where(x => x != ids[^1]).ToArray();
        return others[others.Length / 2];
    }

    // what the song reports played otherwise of a set of a choice of a section's, by its appearance, and what it notes of it
    private static Overridden[] ReportedOf(CorpusSong song, SectionKey key, string choice, Appearance? appearance) => Told(song, "set", key, choice, appearance);
    private static Overridden[] NotedOf(CorpusSong song, SectionKey key, string choice, Appearance? appearance) => Told(song, "note", key, choice, appearance);

    private static Overridden[] Told(CorpusSong song, string what, SectionKey key, string choice, Appearance? appearance) =>
        [..song.Song.Edits!.Overridden.Where(x => x.What == what && x.Choice == choice && x.Section == key.Value && x.Appearance == appearance)];

    // the passes and the records of the length of every section but one, by its id
    private static IEnumerable<string> LengthsBut(CorpusSong song, int id) => song.Trace
        .Where(x => x.Section != id && (x.Point == TracePoints.SectionLength || x.Point == TracePoints.SectionValue && ((SectionValueTrace)x.Value!).Choice == Length))
        .Select(x => $"{x.Section} {x.Point} {x.Value}");

    /// <summary>
    ///     Every section set the length and the time feel it drew, for every appearance, plays the song as it was, note for
    ///     note; and the last appearance set them alone plays as the same variant made by a set that changes nothing, as a
    ///     variant itself may play otherwise than its section (<see cref="AnEnergySetAtTheDrawn_PlaysTheSongAsItWas" />).
    /// </summary>
    [Test]
    public async Task ALengthAndATimeFeelSetAtTheDrawn_PlayTheSongAsItWas()
    {
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            Set[] AtDrawn(int id, Appearance? appearance) =>
                [..new[] { Length, TimeFeel }.Select(x => new Set(form.KeyOf(id), x, DrawnOf(song, id, x).Option, null) { Appearance = appearance })];
            var set = With(song, [..form.SectionIds.Distinct().SelectMany(id => AtDrawn(id, null))]);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            var at = song.Map.Sections.Length - 1;
            var (id, appearance) = (song.Map.Sections[at].SectionId, AppearanceOf(song, at));
            var own = With(song, AtDrawn(id, appearance));
            var inherited = (ImmutableDictionary<string, ImmutableDictionary<string, double>>)song.Trace.Single(x => x.Point == TracePoints.PartRhythms).Value!;
            var bass = GenreChoices.Rhythms[RhythmPart.Bass].Name;
            var nothing = With(song, new Set(form.KeyOf(id), bass, "speed", inherited[bass]["speed"]) { Appearance = appearance });
            await Assert.That(own.Variants.Contains(at) && nothing.Variants.Contains(at)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Midi(own).SequenceEqual(Midi(nothing))).IsTrue().Because($"seed {song.Seed}, its last appearance alone");
            await Assert.That(own.Song.Edits!.Overridden.Concat(set.Song.Edits!.Overridden).Any(x => (x.Choice == Length || x.Choice == TimeFeel) && x.Rule.Contains("no such value set yet")))
                .IsFalse().Because($"seed {song.Seed}");
        }
    }

    /// <summary>
    ///     A section's length set for every appearance is how many times each appearance of it plays its pattern, a pattern of
    ///     several phrases as near as it plays them, its span in the map as long, and reported where its pattern cannot play
    ///     it, never otherwise, and noted where a deceptive cadence plays it once more; set for one, in that one alone; every
    ///     other appearance's passes and span as they were; and the record says what it drew and played.
    /// </summary>
    [Test]
    public async Task ALengthSet_IsTheAppearancesPasses_OrReported_TheOthersAsTheyWere()
    {
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var id = NotLastOf(song);
            var key = form.KeyOf(id);
            var drawn = DrawnOf(song, id, Length).Option!;
            var plays = SectionLength.PlaysOf(drawn) == 2 ? 4 : 2;
            var option = SectionLength.NameOf(plays);
            var spans = song.Map.Sections;
            var at = Enumerable.Range(0, spans.Length).Last(i => spans[i].SectionId == id);
            var appearance = AppearanceOf(song, at);
            foreach (var (set, reached, own) in new[]
                     {
                         (With(song, new Set(key, Length, option, null)), (Func<int, bool>)(i => spans[i].SectionId == id), (Appearance?)null),
                         (With(song, new Set(key, Length, option, null) { Appearance = appearance }), i => i == at, appearance)
                     })
            {
                await Assert.That(set.Map.Sections.Length).IsEqualTo(spans.Length).Because($"seed {song.Seed}");
                var (rounds, deceives) = (false, false);
                for (var i = 0; i < spans.Length; i++)
                {
                    var because = $"seed {song.Seed}, appearance {i}";
                    var (record, before) = (ValueAt(set, i, Length), ValueAt(song, i, Length));
                    await Assert.That(record.Drawn).IsEqualTo(before.Drawn).Because(because);
                    if (reached(i))
                    {
                        var phrases = set.Map.Sections[i].Meter.Phrases;
                        var passes = phrases == 1 ? plays : Math.Max(1, (int)Math.Round(plays / (double)phrases));
                        rounds |= passes * phrases != plays;
                        deceives |= PlaysAt(set, i) > passes;
                        await Assert.That(record.Used.Option).IsEqualTo(option).Because(because);
                        await Assert.That(PassesAt(set, i)).IsEqualTo(passes).Because(because);
                        await Assert.That(set.Map.Sections[i].Duration - spans[i].Duration)
                            .IsEqualTo((PlaysAt(set, i) - PlaysAt(song, i)) * spans[i].Meter.PatternDuration).Within(1e-6).Because(because);
                    }
                    else
                    {
                        await Assert.That(record.Used).IsEqualTo(before.Used).Because(because);
                        await Assert.That(PlaysAt(set, i)).IsEqualTo(PlaysAt(song, i)).Because(because);
                        await Assert.That(set.Map.Sections[i].Duration).IsEqualTo(spans[i].Duration).Within(1e-6).Because(because);
                    }
                }
                var reported = ReportedOf(set, key, Length, own);
                await Assert.That(reported.Length).IsEqualTo(rounds ? 1 : 0).Because($"seed {song.Seed}");
                await Assert.That(reported.All(x => x.Rule.StartsWith("its pattern is"))).IsTrue().Because($"seed {song.Seed}");
                await Assert.That(NotedOf(set, key, Length, own).Select(x => x.Rule)).IsEquivalentTo(deceives ? ["a deceptive cadence plays it once more"] : Array.Empty<string>())
                    .Because($"seed {song.Seed}");
            }
        }
    }

    /// <summary>
    ///     A section's drums' time feel set for every appearance is how they keep time in each appearance of it, but a
    ///     breakdown's, in half time, as the record has it played; set for one, in that one alone; every other appearance's as
    ///     it was; and the set reported where a breakdown plays it otherwise or where no drums keep it, no drums playing there,
    ///     the song's marking its form or soloing, and never otherwise.
    /// </summary>
    [Test]
    public async Task ATimeFeelSet_IsTheAppearancesTimeFeel_OrReported_TheOthersAsTheyWere()
    {
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var id = MiddleOf(song);
            var key = form.KeyOf(id);
            var option = SongSets.TimeFeelOf(DrawnOf(song, id, TimeFeel).Option!) == 1 ? "double" : "half";
            var spans = song.Map.Sections;
            var at = Enumerable.Range(0, spans.Length).Last(i => spans[i].SectionId == id);
            var appearance = AppearanceOf(song, at);
            var marks = (DrumJob)song.Trace.Single(x => x.Point == TracePoints.DrumJob).Value! == DrumJob.Marks;
            foreach (var (set, reached, own) in new[]
                     {
                         (With(song, new Set(key, TimeFeel, option, null)), (Func<int, bool>)(i => spans[i].SectionId == id), (Appearance?)null),
                         (With(song, new Set(key, TimeFeel, option, null) { Appearance = appearance }), i => i == at, appearance)
                     })
            {
                var rests = set.Trace.Where(x => x.Point == TracePoints.Arrangement).Select(x => (ImmutableHashSet<TrackRole>)x.Value!).ToArray();
                await Assert.That(rests.Length).IsEqualTo(spans.Length).Because($"seed {song.Seed}");
                var rules = new HashSet<string>();
                for (var i = 0; i < spans.Length; i++)
                {
                    var because = $"seed {song.Seed}, appearance {i}";
                    if (reached(i))
                    {
                        await Assert.That(ValueAt(set, i, TimeFeel).Used.Option).IsEqualTo(BreaksDownAt(set, i) ? "half" : option).Because(because);
                        await Assert.That(TimeFeelAt(set, i)).IsEqualTo(BreaksDownAt(set, i) ? 1 : SongSets.TimeFeelOf(option)).Because(because);
                        if (!set.PlaysDrums || rests[i].Contains(TrackRole.Drum))
                            rules.Add("no drums");
                        else if (marks)
                            rules.Add("mark its form");
                        else if (set.Solos.TryGetValue(i, out var solo) && solo.IsDrumSolo)
                            rules.Add("a drum solo");
                        else if (BreaksDownAt(set, i) && option != "half")
                            rules.Add("a breakdown");
                    }
                    else
                        await Assert.That(TimeFeelAt(set, i)).IsEqualTo(TimeFeelAt(song, i)).Because(because);
                }
                var reported = ReportedOf(set, key, TimeFeel, own);
                await Assert.That(reported.Length).IsEqualTo(rules.Count > 0 ? 1 : 0).Because($"seed {song.Seed}");
                foreach (var rule in rules)
                    await Assert.That(reported.Single().Rule).Contains(rule).Because($"seed {song.Seed}");
            }
        }
    }

    /// <summary>
    ///     Each rule that plays a length or a time feel set otherwise, or unheard, reported where it does: a pattern of three
    ///     phrases set sixteen bars, which it plays once, twelve, or set the length it drew, which it plays as near; a breakdown
    ///     set double time, which plays in half, its record so, and unset recorded as the song chose half; a drum solo, over
    ///     which the drums keep no time; and a song whose drums are left out.
    /// </summary>
    [Test]
    public async Task ALengthOrATimeFeelARulePlaysOtherwise_IsReported()
    {
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: TestCorpus.PhrasesOnly(3)))))
        {
            var id = NotLastOf(song);
            var key = FormOf(song).KeyOf(id);
            var set = With(song, new Set(key, Length, SectionLength.NameOf(4), null));
            var index = Enumerable.Range(0, song.Map.Sections.Length).First(i => song.Map.Sections[i].SectionId == id);
            await Assert.That(set.Map.Sections[index].Meter.Phrases).IsEqualTo(3).Because($"seed {song.Seed}");
            await Assert.That(PassesAt(set, index)).IsEqualTo(1).Because($"seed {song.Seed}");
            await Assert.That(ReportedOf(set, key, Length, null).Single().Rule).IsEqualTo($"its pattern is {set.Map.Sections[index].Meter.PatternBarCount} bars, played 1 time, "
                                                                                       + $"{set.Map.Sections[index].Meter.PatternBarCount} bars").Because($"seed {song.Seed}");
            // its drawn length, as near as a pattern of three phrases plays it, which no length of four-bar phrases fills
            var drawn = With(song, new Set(key, Length, DrawnOf(song, id, Length).Option, null));
            await Assert.That(PassesAt(drawn, index)).IsEqualTo(PassesAt(song, index)).Because($"seed {song.Seed}");
            await Assert.That(ReportedOf(drawn, key, Length, null).Single().Rule).StartsWith("its pattern is").Because($"seed {song.Seed}");
        }
        var breakdowns = 0;
        var heavy = GenrePresets.With("djent", GenreChoices.Breakdown, ("sections", 1));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: heavy))))
        {
            var spans = song.Map.Sections;
            var rests = song.Trace.Where(x => x.Point == TracePoints.Arrangement).Select(x => (ImmutableHashSet<TrackRole>)x.Value!).ToArray();
            // a section breaking down every time it plays, its drums playing and keeping time
            var breakdown = spans.Select(x => x.SectionId).Distinct().Cast<int?>().FirstOrDefault(id => Enumerable.Range(0, spans.Length).Where(i => spans[i].SectionId == id)
                .All(i => BreaksDownAt(song, i) && !rests[i].Contains(TrackRole.Drum)));
            if (breakdown is not { } id || !song.PlaysDrums || (DrumJob)song.Trace.Single(x => x.Point == TracePoints.DrumJob).Value! != DrumJob.Groove)
                continue;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, new Set(key, TimeFeel, "double", null));
            await Assert.That(ReportedOf(set, key, TimeFeel, null).Single().Rule).IsEqualTo("a breakdown plays in half time").Because($"seed {song.Seed}");
            var index = Enumerable.Range(0, spans.Length).First(i => spans[i].SectionId == id);
            await Assert.That(ValueAt(set, index, TimeFeel)).IsEqualTo(new SectionValueTrace(TimeFeel, null, new SetValue("half", null), new SetValue("half", null), null)).Because($"seed {song.Seed}");
            await Assert.That(ValueAt(song, index, TimeFeel)).IsEqualTo(new SectionValueTrace(TimeFeel, null, new SetValue("half", null), new SetValue("half", null), null)).Because($"seed {song.Seed}");
            breakdowns++;
        }
        foreach (var song in TestCorpus.Stream(8))
        {
            var key = FormOf(song).KeyOf(MiddleOf(song));
            var set = TestCorpus.Get(song.Seed, song.Overrides with { Parts = (song.Overrides.Parts ?? ImmutableDictionary<TrackRole, bool>.Empty).SetItem(TrackRole.Drum, false),
                Sets = [new Set(key, TimeFeel, "half", null)] });
            await Assert.That(ReportedOf(set, key, TimeFeel, null).Single().Rule).IsEqualTo("no drums play here to keep its time").Because($"seed {song.Seed}");
        }
        // a drum solo, its section set double time
        var drumSolos = 0;
        var soloing = Rmg.Tests.Genres.GenrePresets.With("rock", GenreChoices.Solos, ("sections", 1));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Form, 1), (Facet.Melody, 1)), Genre: soloing))))
        {
            if (song.Solos.Where(x => x.Value.IsDrumSolo).Select(x => (int?)x.Key).FirstOrDefault() is not { } index || !song.PlaysDrums
                || (DrumJob)song.Trace.Single(x => x.Point == TracePoints.DrumJob).Value! != DrumJob.Groove)
                continue;
            var key = FormOf(song).KeyOf(song.Map.Sections[index].SectionId);
            var set = With(song, new Set(key, TimeFeel, "double", null));
            await Assert.That(ReportedOf(set, key, TimeFeel, null).Single().Rule).Contains("a drum solo plays here").Because($"seed {song.Seed}");
            drumSolos++;
        }
        Console.WriteLine($"{breakdowns} of 16 songs breaking down set double time in a breakdown, {drumSolos} of 32 soloing in a drum solo");
        await Assert.That(breakdowns).IsGreaterThan(0);
        await Assert.That(drumSolos).IsGreaterThan(0);
    }

    /// <summary>
    ///     A section's time feel set otherwise than drawn, for every appearance, moves its drums' onsets in most songs whose
    ///     drums keep its time.
    /// </summary>
    [Test]
    public async Task ATimeFeelSet_MovesTheSectionsDrums()
    {
        var (keeping, moved) = (0, 0);
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var id = MiddleOf(song);
            var spans = song.Map.Sections;
            var reached = Enumerable.Range(0, spans.Length).Where(i => spans[i].SectionId == id).ToArray();
            var rests = song.Trace.Where(x => x.Point == TracePoints.Arrangement).Select(x => (ImmutableHashSet<TrackRole>)x.Value!).ToArray();
            if (!song.PlaysDrums || (DrumJob)song.Trace.Single(x => x.Point == TracePoints.DrumJob).Value! != DrumJob.Groove
                                 || !reached.Any(i => !rests[i].Contains(TrackRole.Drum) && !BreaksDownAt(song, i)))
                continue;
            var option = SongSets.TimeFeelOf(DrawnOf(song, id, TimeFeel).Option!) == 0 ? "half" : "written";
            var set = With(song, new Set(form.KeyOf(id), TimeFeel, option, null));
            keeping++;
            moved += DrumOnsets(song, id).SequenceEqual(DrumOnsets(set, id)) ? 0 : 1;
        }
        Console.WriteLine($"{moved} of {keeping} songs whose drums keep the set section's time moved its drums' onsets");
        // seen 59 of 61 at offset 0
        await Assert.That(moved).IsGreaterThan(keeping / 2);
    }

    /// <summary>
    ///     Under a length given (<see cref="SongOverrides.Length" />), a section set a length other than drawn plays its set's,
    ///     and every other section plays as many passes, recorded as before, as the song's length is planned at every section's
    ///     drawn length; and every section set the length it drew plays the song as it was, note for note.
    /// </summary>
    [Test]
    public async Task ALengthSetUnderALengthGiven_LeavesTheOthersAsTheyWere()
    {
        foreach (var song in TestCorpus.Stream(64))
        {
            var plain = TestCorpus.Get(song.Seed, song.Overrides with { Length = 180 });
            var form = FormOf(plain);
            var id = NotLastOf(plain);
            var plays = SectionLength.PlaysOf(DrawnOf(plain, id, Length).Option!) == 2 ? 4 : 2;
            var set = With(plain, new Set(form.KeyOf(id), Length, SectionLength.NameOf(plays), null));
            var index = Enumerable.Range(0, plain.Map.Sections.Length).First(i => plain.Map.Sections[i].SectionId == id);
            var phrases = plain.Map.Sections[index].Meter.Phrases;
            await Assert.That(PassesAt(set, index)).IsEqualTo(phrases == 1 ? plays : Math.Max(1, (int)Math.Round(plays / (double)phrases))).Because($"seed {plain.Seed}");
            await Assert.That(LengthsBut(set, id).SequenceEqual(LengthsBut(plain, id))).IsTrue().Because($"seed {plain.Seed}");
            var drawn = With(plain, [..form.SectionIds.Distinct().Select(x => new Set(form.KeyOf(x), Length, DrawnOf(plain, x, Length).Option, null))]);
            await Assert.That(Midi(drawn).SequenceEqual(Midi(plain))).IsTrue().Because($"seed {plain.Seed}");
        }
    }

    /// <summary>
    ///     A section whose course turns its drums' time feel (<see cref="SectionCourses.Turn" />), set another time feel, keeps
    ///     the set one, its course turning none of its bars; set the one it drew, turned as before.
    /// </summary>
    [Test]
    public async Task ATimeFeelSet_IsNotTurnedByTheSectionsCourse()
    {
        var turning = 0;
        var genre = GenrePresets.With("postRock", (GenreChoices.Course, [(GenreChoices.Name(SectionCourse.Rising.ToString()), 1)]), (GenreChoices.TimeChanges, [("songs", 1)]));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var spans = song.Map.Sections;
            var turned = Turned(song);
            // a section its course turns, in a feel of its own, never breaking down
            var id = spans.Select(x => x.SectionId).Distinct().Cast<int?>().FirstOrDefault(x => spans.Where(s => s.SectionId == x).Any(s => turned.Any(s.IsWithin))
                                                                                              && SongSets.TimeFeelOf(DrawnOf(song, x!.Value, TimeFeel).Option!) != 0
                                                                                              && Enumerable.Range(0, spans.Length).Where(i => spans[i].SectionId == x).All(i => !BreaksDownAt(song, i)));
            if (id is not { } section)
                continue;
            turning++;
            var key = FormOf(song).KeyOf(section);
            var drawn = DrawnOf(song, section, TimeFeel).Option!;
            var other = With(song, new Set(key, TimeFeel, drawn == "half" ? "double" : "half", null));
            await Assert.That(spans.Where(s => s.SectionId == section).Any(s => Turned(other).Any(s.IsWithin))).IsFalse().Because($"seed {song.Seed}");
            var same = With(song, new Set(key, TimeFeel, drawn, null));
            await Assert.That(Turned(same).SequenceEqual(turned)).IsTrue().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{turning} of 32 songs with a section its course turns");
        await Assert.That(turning).IsGreaterThan(0);
    }

    // where the song's courses turn a bar's time feel (TracePoints.FeelTurns)
    private static double[] Turned(CorpusSong song) =>
        [..((ImmutableArray<(double Start, int Step)>)song.Trace.Single(x => x.Point == TracePoints.FeelTurns).Value!).Select(x => x.Start)];

    // where the drums strike in a section's appearances, by their place in it
    private static IEnumerable<string> DrumOnsets(CorpusSong song, int id) =>
        song.Map.Sections.Where(s => s.SectionId == id).SelectMany(s => song.Song.Notes!.Where(x => song.IsDrum(x.Key)).SelectMany(x => x.Value)
            .Where(n => s.IsWithin(n.Position)).Select(n => $"{n.Position - s.Start:F4}").Order());

    // what an appearance drew and played of a value that lands in it, who plays or its texture, by its place among the song's
    // sections, in whichever trace it was recorded
    private static SectionValueTrace[] OwnValuesAt(CorpusSong song, int index, string choice) =>
    [
        ..song.Trace.Concat(song.VariantTrace).Where(x => x.Point == TracePoints.SectionValue).Select(x => (SectionValueTrace)x.Value!)
            .Where(x => x.Appearance == index && x.Choice == choice)
    ];

    // the parts each appearance rests and how it brings them in, by its place among the song's sections
    private static string[] ArrangementsOf(CorpusSong song) =>
    [
        ..song.Map.Sections.Select(span => (song.Resting(span), song.Texture(span)))
            .Select(x => $"{string.Join(",", x.Item1.Order())} {x.Item2.Kind} {string.Join("|", x.Item2.PhraseSilent.Select(p => string.Join(",", p.Order())))} {string.Join(",", x.Item2.Alone.Order())}")
    ];

    // whether a part strikes a note in an appearance
    private static bool Sounds(CorpusSong song, int index, TrackRole part) => Sounds(song, part, song.Map.Sections[index].Start, song.Map.Sections[index].End);

    // whether a part strikes a note in an appearance but in its last bar, where a fill or a pickup may lead into the next
    private static bool SoundsBeforeItsLastBar(CorpusSong song, int index, TrackRole part) =>
        Sounds(song, part, song.Map.Sections[index].Start, song.Map.Sections[index].End - song.Map.Sections[index].Meter.BarDuration);

    private static bool Sounds(CorpusSong song, TrackRole part, double from, double to) =>
        song.Song.TrackDefinitions.Where(x => x.Value.Role == part).Any(x => song.Song.Notes!.GetValueOrDefault(x.Key)?.Any(n => n.Position >= from - 1e-9 && n.Position < to - 1e-9) ?? false);

    // what the song reports played otherwise of a who-plays set of a part
    private static Overridden[] PartReportedOf(CorpusSong song, SectionKey key, string part, Appearance? appearance) =>
        [..Told(song, "set", key, Plays, appearance).Where(x => x.Option == part)];

    // a value set at what an appearance played of it, a part's who plays by its option
    private static Set AtPlayed(SectionKey key, SectionValueTrace played) => new(key, played.Choice, played.Option ?? played.Used.Option, played.Used.Value);

    /// <summary>
    ///     With nothing set, who plays and the texture each appearance records are what it plays, its parts resting or not and
    ///     its texture, as drawn and as played alike.
    /// </summary>
    [Test]
    public async Task WhoPlaysAndATexture_AreRecordedAsTheyPlay()
    {
        foreach (var song in TestCorpus.Stream(64))
        {
            for (var i = 0; i < song.Map.Sections.Length; i++)
            {
                var because = $"seed {song.Seed}, appearance {i}";
                var plays = OwnValuesAt(song, i, Plays);
                await Assert.That(plays.Select(x => SongSets.PartOf(x.Option!))).IsEquivalentTo(SongSets.Plays.Options.Select(SongSets.PartOf).Where(x => !song.Absent.Contains(x))).Because(because);
                foreach (var record in plays)
                {
                    await Assert.That(record.Drawn).IsEqualTo(record.Used).Because(because);
                    await Assert.That(record.Used.Value).IsEqualTo(song.Resting(song.Map.Sections[i]).Contains(SongSets.PartOf(record.Option!)) ? 0 : 1).Because($"{because}, the {record.Option}");
                }
                var texture = OwnValuesAt(song, i, TextureChoice).Single();
                await Assert.That(texture.Drawn).IsEqualTo(texture.Used).Because(because);
                await Assert.That(texture.Used.Option).IsEqualTo(SongSets.NameOfTexture(song.Texture(song.Map.Sections[i]).Kind)).Because(because);
            }
        }
    }

    /// <summary>
    ///     Every appearance's section set who plays and the texture it played, for every appearance where they all played them
    ///     alike, plays the song as it was, note for note, and so does the last appearance set them alone; and none is reported
    ///     played otherwise, but a part set to play with no notes in the section, which is not to be heard, nor makes a variant.
    /// </summary>
    [Test]
    public async Task WhoPlaysAndATextureSetAsTheyPlay_PlayTheSongAsItWas()
    {
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var spans = song.Map.Sections;
            // the values each appearance played, by its section, a part's by its option
            var records = Enumerable.Range(0, spans.Length).SelectMany(i => OwnValuesAt(song, i, Plays).Concat(OwnValuesAt(song, i, TextureChoice)).Select(x => (Index: i, Value: x))).ToArray();
            var every = records.GroupBy(x => (spans[x.Index].SectionId, x.Value.Choice, x.Value.Option)).Where(x => x.Select(y => y.Value.Used).Distinct().Count() == 1)
                .Select(x => AtPlayed(form.KeyOf(x.Key.SectionId), x.First().Value)).ToArray();
            await Assert.That(every.Length).IsGreaterThan(0).Because($"seed {song.Seed}");
            var set = With(song, every);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            var at = spans.Length - 1;
            var one = With(song, [..records.Where(x => x.Index == at).Select(x => AtPlayed(form.KeyOf(spans[at].SectionId), x.Value) with { Appearance = AppearanceOf(song, at) })]);
            await Assert.That(Midi(one).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}, its last appearance alone");
            await Assert.That(one.Variants.SetEquals(song.Variants)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Concat(one.Song.Edits!.Overridden).Where(x => x.What == "set").Select(x => x.Rule).All(x => x.EndsWith("no notes here")))
                .IsTrue().Because($"seed {song.Seed}");
        }
    }

    /// <summary>
    ///     A part set to play or to rest in a section, for every appearance, for its first, or for a later one followed by
    ///     another, rests there, striking no note but in its last bar, where the next may be led into, or plays, striking notes,
    ///     as the record has it played, or is reported played otherwise, once, and reported only where it plays otherwise or a
    ///     part set to play has no notes there; and every other appearance plays its parts and its texture as it did, or a note
    ///     on the set says that the section's later ones follow it.
    /// </summary>
    [Test]
    public async Task WhoPlaysSet_IsWhatPlays_OrReported_TheOthersAsTheyWere()
    {
        var (sets, played, heard, noted, followed, later) = (0, 0, 0, 0, 0, 0);
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var spans = song.Map.Sections;
            var before = ArrangementsOf(song);
            // the middle section for every appearance and for its first, and the second appearance of a section played three
            // times or more, each a part the song has, by the seed, set otherwise than that appearance played it
            var id = MiddleOf(song);
            var first = Enumerable.Range(0, spans.Length).First(i => spans[i].SectionId == id);
            var thrice = spans.Select(x => x.SectionId).Distinct().Cast<int?>().FirstOrDefault(x => spans.Count(s => s.SectionId == x) >= 3);
            var second = thrice is { } again ? Enumerable.Range(0, spans.Length).Where(i => spans[i].SectionId == again).Skip(1).First() : (int?)null;
            later += second is null ? 0 : 1;
            foreach (var (at, own) in second is { } other ? [(first, false), (first, true), (other, true)] : new[] { (first, false), (first, true) })
            {
                var records = OwnValuesAt(song, at, Plays);
                var record = records[song.Seed % records.Length];
                var (part, value) = (SongSets.PartOf(record.Option!), record.Used.Value == 1 ? 0.0 : 1.0);
                var key = form.KeyOf(spans[at].SectionId);
                var appearance = own ? AppearanceOf(song, at) : (Appearance?)null;
                var set = With(song, new Set(key, Plays, record.Option, value) { Appearance = appearance });
                bool Reached(int i) => own ? i == at : spans[i].SectionId == spans[at].SectionId;
                sets++;
                var because = $"seed {song.Seed}, the {part} set {value} at {at}{(own ? " alone" : "")}";
                var reported = PartReportedOf(set, key, record.Option!, appearance);
                var notes = NotedOf(set, key, Plays, appearance);
                var after = ArrangementsOf(set);
                await Assert.That(reported.Length).IsLessThanOrEqualTo(1).Because(because);
                await Assert.That(after.Length).IsEqualTo(before.Length).Because(because);
                var missed = false;
                for (var i = 0; i < spans.Length; i++)
                {
                    if (Reached(i))
                    {
                        var rests = set.Resting(set.Map.Sections[i]).Contains(part);
                        await Assert.That(OwnValuesAt(set, i, Plays).Single(x => x.Option == record.Option).Used.Value).IsEqualTo(rests ? 0 : 1).Because($"{because}, appearance {i}");
                        missed |= rests != (value == 0);
                        if (!rests && value == 1 && reported.Length == 0)
                        {
                            await Assert.That(Sounds(set, i, part)).IsTrue().Because($"{because}, appearance {i}");
                            heard++;
                        }
                        if (rests)
                            await Assert.That(SoundsBeforeItsLastBar(set, i, part)).IsFalse().Because($"{because}, appearance {i}");
                    }
                    else if (notes.Length == 0 || spans[i].SectionId != spans[at].SectionId || i < at)
                        await Assert.That(after[i]).IsEqualTo(before[i]).Because($"{because}, appearance {i}");
                }
                // reported where it plays otherwise, or where a part set to play has no notes, never otherwise
                if (missed)
                    await Assert.That(reported.Length).IsEqualTo(1).Because(because);
                else if (reported.Length > 0)
                    await Assert.That(reported.Single().Rule).EndsWith("no notes here").Because(because);
                played += reported.Length == 0 ? 1 : 0;
                noted += notes.Length > 0 ? 1 : 0;
                followed += Enumerable.Range(at + 1, spans.Length - at - 1).Any(i => !Reached(i) && spans[i].SectionId == spans[at].SectionId && after[i] != before[i]) ? 1 : 0;
            }
        }
        Console.WriteLine($"{played} of {sets} who-plays sets played as set, {heard} appearances heard a part set to play; {noted} noted that later appearances follow, "
                          + $"{followed} with a later appearance played otherwise; {later} songs set a later appearance");
        // seen 176 of 188 at offset 0, 40 heard; 17 noted, 12 of them with a later appearance played otherwise, as a note is
        // told where what the set changes is what the next appearance's own draws rest, which its rules may play alike
        await Assert.That(played).IsGreaterThan(sets / 2);
        await Assert.That(later).IsGreaterThan(0);
    }

    /// <summary>
    ///     A section's texture set for every appearance or for its first is the texture each appearance it reaches plays, as
    ///     the record has it played, or reported played otherwise, once, and only then; every other appearance plays its parts
    ///     and its texture as it did, or a note on the set says that the section's later ones follow it.
    /// </summary>
    [Test]
    public async Task ATextureSet_IsTheAppearancesTexture_OrReported_TheOthersAsTheyWere()
    {
        var (sets, played, noted, followed) = (0, 0, 0, 0);
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var id = MiddleOf(song);
            var key = form.KeyOf(id);
            var spans = song.Map.Sections;
            var first = Enumerable.Range(0, spans.Length).First(i => spans[i].SectionId == id);
            // a texture other than its first appearance played, by the seed
            var others = SongSets.Texture.Options.Where(x => x != OwnValuesAt(song, first, TextureChoice).Single().Used.Option).ToArray();
            var option = others[song.Seed % others.Length];
            var appearance = AppearanceOf(song, first);
            var before = ArrangementsOf(song);
            foreach (var (set, reached, own) in new[]
                     {
                         (With(song, new Set(key, TextureChoice, option, null)), (Func<int, bool>)(i => spans[i].SectionId == id), (Appearance?)null),
                         (With(song, new Set(key, TextureChoice, option, null) { Appearance = appearance }), i => i == first, appearance)
                     })
            {
                sets++;
                var because = $"seed {song.Seed}, set {option}";
                var reported = Told(set, "set", key, TextureChoice, own);
                var notes = NotedOf(set, key, TextureChoice, own);
                var after = ArrangementsOf(set);
                var missed = false;
                for (var i = 0; i < spans.Length; i++)
                {
                    if (reached(i))
                    {
                        var kind = set.Texture(set.Map.Sections[i]).Kind;
                        await Assert.That(OwnValuesAt(set, i, TextureChoice).Single().Used.Option).IsEqualTo(SongSets.NameOfTexture(kind)).Because($"{because}, appearance {i}");
                        missed |= kind != SongSets.TextureOf(option);
                    }
                    else if (notes.Length == 0 || spans[i].SectionId != id || i < first)
                        await Assert.That(after[i]).IsEqualTo(before[i]).Because($"{because}, appearance {i}");
                }
                await Assert.That(reported.Length).IsEqualTo(missed ? 1 : 0).Because(because);
                played += missed ? 0 : 1;
                noted += notes.Length > 0 ? 1 : 0;
                followed += Enumerable.Range(first + 1, spans.Length - first - 1).Any(i => !reached(i) && spans[i].SectionId == id && after[i] != before[i]) ? 1 : 0;
            }
        }
        Console.WriteLine($"{played} of {sets} texture sets played as set; {noted} noted that later appearances follow, {followed} with a later appearance played otherwise");
        // seen 79 of 128 at offset 0, the others an appearance of one phrase, a pre-chorus, a solo or the song's opening; 5
        // noted, 1 with a later appearance played otherwise
        await Assert.That(played).IsGreaterThan(0);
    }

    /// <summary>
    ///     Each rule that plays who plays or a texture set otherwise reported where it does: a part the song leaves out, not
    ///     applied; a breakdown, which leaves out its lines, plays its riff, bass and drums and plays every part through; a calm
    ///     section's guitars; the chords holding the harmony where the bass rests; a section of no chords set to rest every part,
    ///     which would fall silent; a solo; a pre-chorus, which never thins; an appearance of one phrase, too few to build; a
    ///     breakdown chorus, built up from the voice; and an appearance set to play one part alone where none can. And a part set
    ///     to rest where the song brings it in rests there, noted as coming in after it.
    /// </summary>
    [Test]
    public async Task WhoPlaysOrATextureARulePlaysOtherwise_IsReported()
    {
        var counts = new Dictionary<string, int>();
        void Count(string rule) => counts[rule] = counts.GetValueOrDefault(rule) + 1;
        SongOverrides Without(CorpusSong song, TrackRole part) => song.Overrides with { Parts = (song.Overrides.Parts ?? ImmutableDictionary<TrackRole, bool>.Empty).SetItem(part, false) };
        foreach (var song in TestCorpus.Stream(8))
        {
            var key = FormOf(song).KeyOf(MiddleOf(song));
            // a part the song leaves out
            var set = TestCorpus.Get(song.Seed, Without(song, TrackRole.Pad) with { Sets = [new Set(key, Plays, "pad", 1)] });
            await Assert.That(set.Song.Edits!.NotApplied.Single(x => x.Choice == Plays).Reason).IsEqualTo("the song has no pad").Because($"seed {song.Seed}");
            await Assert.That(PartReportedOf(set, key, "pad", null)).IsEmpty().Because($"seed {song.Seed}");
            // and one for an appearance not played, told so alone
            var missing = TestCorpus.Get(song.Seed, Without(song, TrackRole.Pad) with { Sets = [new Set(key, Plays, "pad", 1) { Appearance = new Appearance(99, 0) }] });
            await Assert.That(missing.Song.Edits!.NotApplied.Where(x => x.Choice == Plays).Select(x => x.Reason)).IsEquivalentTo(["its appearance is not in the song now"]).Because($"seed {song.Seed}");
            Count("absent");
        }
        // a breakdown: its melody set to play, its bass to rest and its texture to build
        var heavy = GenrePresets.With("djent", GenreChoices.Breakdown, ("sections", 1));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: heavy))))
        {
            var spans = song.Map.Sections;
            var breakdown = spans.Select(x => x.SectionId).Distinct().Cast<int?>().FirstOrDefault(id => Enumerable.Range(0, spans.Length).Where(i => spans[i].SectionId == id).All(i => BreaksDownAt(song, i)));
            if (breakdown is not { } id)
                continue;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, new Set(key, Plays, "melody", 1), new Set(key, Plays, "bass", 0), new Set(key, TextureChoice, "build", null));
            if (PartReportedOf(set, key, "melody", null).SingleOrDefault()?.Rule is "a breakdown leaves out its lines and its pad")
                Count("breakdown rests");
            if (PartReportedOf(set, key, "bass", null).SingleOrDefault()?.Rule is "a breakdown plays its riff, its bass and its drums")
                Count("breakdown plays");
            await Assert.That(Told(set, "set", key, TextureChoice, null).Single().Rule).IsEqualTo("a breakdown plays every part through").Because($"seed {song.Seed}");
            Count("breakdown steady");
        }
        // a calm section's riff set to play
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("metal")))))
        {
            if (song.Absent.Contains(TrackRole.Riff) || song.Trace.Where(t => t.Point == TracePoints.SectionForm).FirstOrDefault(t => (SectionFormKind)t.Value! == SectionFormKind.Calm)?.Section is not { } id)
                continue;
            var key = FormOf(song).KeyOf(id);
            if (PartReportedOf(With(song, new Set(key, Plays, "riff", 1)), key, "riff", null).SingleOrDefault()?.Rule is "a calm section leaves out its guitars but the one breaking its chords")
                Count("calm");
        }
        foreach (var song in TestCorpus.Stream(32))
        {
            var form = FormOf(song);
            var key = form.KeyOf(MiddleOf(song));
            var spans = song.Map.Sections;
            // its chords and its bass set to rest
            if (!song.Absent.Contains(TrackRole.Chords) && !song.Absent.Contains(TrackRole.Bass)
                && PartReportedOf(With(song, new Set(key, Plays, "chords", 0), new Set(key, Plays, "bass", 0)), key, "chords", null).SingleOrDefault()?.Rule is "some part must hold the harmony")
                Count("harmony");
            // every part set to rest in a song with no chords to hold the harmony, which leaves the section silent but where a
            // solo plays it
            var silent = TestCorpus.Get(song.Seed, Without(song, TrackRole.Chords));
            var all = With(silent, [..SongSets.Plays.Options.Where(x => !silent.Absent.Contains(SongSets.PartOf(x))).Select(x => new Set(key, Plays, x, 0))]);
            if (!Enumerable.Range(0, spans.Length).Any(i => all.Map.Sections[i].SectionId == MiddleOf(song) && all.Solos.ContainsKey(i)))
            {
                await Assert.That(all.Song.Edits!.Overridden.Any(x => x.Choice == Plays && x.Rule.Contains("the section would fall silent"))).IsTrue().Because($"seed {song.Seed}");
                Count("silent");
            }
            // its texture set to thin where it is a pre-chorus, and to build where it plays one phrase
            if (spans.Select(x => x.SectionId).Distinct().Cast<int?>().FirstOrDefault(id => form.Roles[id!.Value] == SectionRole.PreChorus) is { } chorus
                && Told(With(song, new Set(form.KeyOf(chorus), TextureChoice, "thin", null)), "set", form.KeyOf(chorus), TextureChoice, null).Any(x => x.Rule.StartsWith("a pre-chorus")))
                Count("pre-chorus");
            if (Enumerable.Range(0, spans.Length).Cast<int?>().FirstOrDefault(i => song.Texture(spans[i!.Value]).PhraseSilent.Length == 1 && !song.Solos.ContainsKey(i.Value) && !BreaksDownAt(song, i.Value)) is { } single
                && Told(With(song, new Set(form.KeyOf(spans[single].SectionId), TextureChoice, "build", null) { Appearance = AppearanceOf(song, single) }), "set",
                    form.KeyOf(spans[single].SectionId), TextureChoice, AppearanceOf(song, single)).Any(x => x.Rule.StartsWith("it plays one phrase")))
                Count("one phrase");
            // a part the song brings in late set to rest where it enters, which rests there and is noted to come in after it
            foreach (var (part, at) in Late(song).Take(1).Select(x => x.Split(' ')).Select(x => (Enum.Parse<TrackRole>(x[0]), int.Parse(x[1]))))
            {
                var enters = form.KeyOf(spans[at].SectionId);
                var name = SongSets.NameOfPart(part);
                var set = With(song, new Set(enters, Plays, name, 0) { Appearance = AppearanceOf(song, at) });
                if (set.Solos.ContainsKey(at) || !OwnValuesAt(song, at, Plays).Any(x => x.Option == name && x.Used.Value == 1))
                    continue;
                await Assert.That(set.Resting(set.Map.Sections[at]).Contains(part) || PartReportedOf(set, enters, name, AppearanceOf(song, at)).Length == 1).IsTrue().Because($"seed {song.Seed}");
                if (NotedOf(set, enters, Plays, AppearanceOf(song, at)).Any(x => x.Rule.Contains("in after it instead")))
                    Count("entering");
            }
        }
        // a breakdown chorus, its texture set to thin
        var building = GenrePresets.With("rock", GenreChoices.LastRepeat, ("songs", 1), ("breakdown", 1));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Form, 1)), Genre: building))))
        {
            if (!(bool)song.Trace.Single(x => x.Point == TracePoints.BreakdownChorus).Value!)
                continue;
            var at = FormOf(song).SectionIds.Length - 1;
            var key = FormOf(song).KeyOf(song.Map.Sections[at].SectionId);
            var set = With(song, new Set(key, TextureChoice, "thin", null) { Appearance = AppearanceOf(song, at) });
            if (Told(set, "set", key, TextureChoice, AppearanceOf(song, at)).SingleOrDefault()?.Rule is "a breakdown chorus builds up from the voice")
                Count("breakdown chorus");
        }
        // one part alone set where the genre's only part alone is the riddim and the song has no bass
        var riddim = GenrePresets.With("rock", GenreChoices.Alone, ("riddim", 1));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 8), seed => TestCorpus.Get(seed, new SongOverrides(Genre: riddim, Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.Bass, false)))))
        {
            var spans = song.Map.Sections;
            if (Enumerable.Range(0, spans.Length).Cast<int?>().FirstOrDefault(i => !song.Solos.ContainsKey(i!.Value) && !BreaksDownAt(song, i.Value) && i > 0) is not { } at)
                continue;
            var key = FormOf(song).KeyOf(spans[at].SectionId);
            var set = With(song, new Set(key, TextureChoice, "alone", null) { Appearance = AppearanceOf(song, at) });
            if (Told(set, "set", key, TextureChoice, AppearanceOf(song, at)).SingleOrDefault()?.Rule is "none of its parts can play it alone")
                Count("none alone");
        }
        // a soloist set to rest in its solo
        var soloing = GenrePresets.With("rock", GenreChoices.Solos, ("sections", 1));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Form, 1), (Facet.Melody, 1)), Genre: soloing))))
        {
            if (song.Solos.FirstOrDefault(x => x.Value.Soloists.Any(p => SongSets.Plays.Options.Contains(SongSets.NameOfPart(p)))) is not { Value: not null } solo)
                continue;
            var key = FormOf(song).KeyOf(song.Map.Sections[solo.Key].SectionId);
            var name = SongSets.NameOfPart(solo.Value.Soloists.First(p => SongSets.Plays.Options.Contains(SongSets.NameOfPart(p))));
            var set = With(song, new Set(key, Plays, name, 0) { Appearance = AppearanceOf(song, solo.Key) }, new Set(key, TextureChoice, "thin", null) { Appearance = AppearanceOf(song, solo.Key) });
            await Assert.That(PartReportedOf(set, key, name, AppearanceOf(song, solo.Key)).Single().Rule).IsEqualTo("a solo plays here").Because($"seed {song.Seed}");
            Count("solo");
        }
        Console.WriteLine(string.Join(", ", counts.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}")));
        // seen absent 8, breakdown chorus 7, breakdown plays 7, breakdown rests 5, breakdown steady 7, calm 3, entering 5, harmony
        // 31, none alone 7, one phrase 20, pre-chorus 8, silent 26, solo 12 at offset 0
        foreach (var rule in new[] { "absent", "breakdown rests", "breakdown plays", "breakdown steady", "calm", "harmony", "silent", "pre-chorus", "one phrase", "entering", "breakdown chorus", "none alone", "solo" })
            await Assert.That(counts.GetValueOrDefault(rule)).IsGreaterThan(0).Because(rule);
    }

    /// <summary>
    ///     How often each rule plays a who-plays or a texture set otherwise: the same songs' middle section set, for every
    ///     appearance, a part, by the seed, otherwise than its first appearance drew it, and a texture by the seed, each rule
    ///     counted by the sets it plays otherwise.
    /// </summary>
    [Test]
    public async Task WhoPlaysAndATextureSet_HowOftenARulePlaysThemOtherwise()
    {
        var counts = new Dictionary<string, int>();
        var (sets, played) = (0, 0);
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var id = MiddleOf(song);
            var key = form.KeyOf(id);
            var first = Enumerable.Range(0, song.Map.Sections.Length).First(i => song.Map.Sections[i].SectionId == id);
            var records = OwnValuesAt(song, first, Plays);
            var record = records[song.Seed % records.Length];
            var option = SongSets.Texture.Options[song.Seed / records.Length % SongSets.Texture.Options.Length];
            var set = With(song, new Set(key, Plays, record.Option, record.Drawn.Value == 1 ? 0 : 1), new Set(key, TextureChoice, option, null));
            var reported = set.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Section == key.Value).ToArray();
            sets += 2;
            played += 2 - reported.Length;
            foreach (var rule in reported.SelectMany(x => x.Rule.Split("; ")))
                counts[Named(rule)] = counts.GetValueOrDefault(Named(rule)) + 1;
        }
        Console.WriteLine($"{played} of {sets} sets played as set; played otherwise: " + string.Join(", ", counts.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}")));
        // seen 103 of 128 at offset 0: a pre-chorus 8, a solo 7, one phrase 6, the harmony held 2, the song's opening 2
        await Assert.That(played).IsGreaterThan(sets / 3);
        return;

        // a rule by its words, a part's name left out
        static string Named(string rule) => rule.StartsWith("the song brings") ? "the song brings a part in here" : rule.EndsWith("no notes here") ? "a part has no notes here" : rule;
    }
}

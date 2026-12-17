using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Sets;

/// <summary>A value of a section's own set (<see cref="SongSets.Settable" />), its energy, as the editor sets it, and the record of what it drew and played (<see cref="SectionValueTrace" />).</summary>
public sealed class SectionValueTest
{
    private static readonly string Energy = SongSets.Energy.Name;

    private static SongStructure FormOf(CorpusSong song) => (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

    private static ImmutableArray<(int Ordinal, int Copy)> IdentitiesOf(CorpusSong song) =>
        (ImmutableArray<(int Ordinal, int Copy)>)song.Trace.Single(x => x.Point == TracePoints.AppearanceIdentities).Value!;

    /// <summary>What an appearance drew and played of a value, by its place among the song's sections, its own variant's or its section's.</summary>
    private static SectionValueTrace ValueAt(CorpusSong song, int index, string choice) =>
        song.EntriesAt(TracePoints.SectionValue, index).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Choice == choice);

    /// <summary>A section's energy against the song's as it drew it, as the section itself records it.</summary>
    private static double DrawnOf(CorpusSong song, int id) =>
        song.Trace.Where(x => x.Point == TracePoints.SectionValue && x.Section == id).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Choice == Energy).Drawn.Value!.Value;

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
    ///     A set of a value this version does not play yet is reported played otherwise where its appearance plays, each part's
    ///     who-plays set apart by its option, and not where its appearance is not played, which is not applied; an energy set
    ///     is never reported, as it lands.
    /// </summary>
    [Test]
    public async Task AValueNotPlayedYet_IsReportedWhereItsAppearancePlays_ByItsOption()
    {
        foreach (var song in TestCorpus.Stream(16))
        {
            var form = FormOf(song);
            var key = form.KeyOf(MiddleOf(song));
            var missing = new Appearance(99, 0);
            var set = With(song, new Set(key, SongSets.Plays.Name, "bass", 0), new Set(key, SongSets.Plays.Name, "drum", 1), new Set(key, SongSets.Key.Name, null, 2) { Appearance = missing },
                new Set(key, Energy, null, 1));
            var reported = set.Song.Edits!.Overridden.Except(song.Song.Edits!.Overridden).ToArray();
            await Assert.That(reported.Select(x => (x.Choice, x.Option, x.Section))).IsEquivalentTo([(SongSets.Plays.Name, (string?)"bass", (long?)key.Value), (SongSets.Plays.Name, "drum", key.Value)])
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
}

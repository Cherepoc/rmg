using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using static Rmg.Tests.Sets.DrumDeviceValueTest;
using static Rmg.Tests.Sets.LineDeviceValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     A part's sound set in an appearance (<see cref="SongSets.SoundDevices" />): its articulations, its tremolo and its build,
///     its instrument's variant, and the parts' levels, as the editor sets them, and the record of what it drew and played and
///     the rule that played a set otherwise (<see cref="SectionValueTrace" />). Each song starts as no set has it
///     (<see cref="TestCorpus.Unset" />), an edited corpus's own left out; each rule's case made by the song given, another set
///     or the genre, never found among songs.
/// </summary>
public sealed class SoundValueTest
{
    /// <summary>Every option of the sound's entries, a switch's and a setting's each, a variant's by none, as its record names it.</summary>
    internal static readonly (Settable Entry, string? Option)[] Devices =
        [..SongSets.SoundDevices.SelectMany(e => e.Kind == SetKind.Pool ? [(e, (string?)null)] : e.Options.Select(o => (e, (string?)o)))];

    /// <summary>What an appearance drew and played of an entry of a part's sound, by its place; none where the song leaves its part out.</summary>
    internal static SectionValueTrace? SoundAt(CorpusSong song, int index, Settable entry, string? option) =>
        song.Trace.Concat(song.VariantTrace).Where(x => x.Point == TracePoints.SectionValue).Select(x => (SectionValueTrace)x.Value!)
            .SingleOrDefault(x => x.Choice == entry.Name && x.Option == option && x.Appearance == index);

    /// <summary>A value other than the one drawn: a switch's the other, a variant's next option, a level's far end.</summary>
    internal static SetValue OtherSound(Settable entry, string? option, SetValue drawn) => entry.Kind switch
    {
        SetKind.Setting => new SetValue(option, drawn.Value < 0.5 ? 1 : 0),
        _ => Other(entry, option, drawn)
    };

    /// <summary>A sound's entry set one appearance at a value.</summary>
    internal static Set SoundSet(CorpusSong song, int index, Settable entry, string? option, SetValue value) =>
        SetOf(FormOf(song).KeyOf(song.Map.Sections[index].SectionId), entry, option, value) with { Appearance = AppearanceOf(song, index) };

    /// <summary>A genre whose parts play every articulation, tremolo and build half the time, and their variants in bars or on accents as often as not.</summary>
    internal static readonly Genre SoundHalves = GenrePresets.Checked(new(new (GenreChoice Choice, string Option, double Chance)[]
        {
            (GenreChoices.Articulation, "legato", 0.5), (GenreChoices.Articulation, "roll", 0.5), (GenreChoices.Articulation, "stabs", 0.5), (GenreChoices.Articulation, "letRing", 0.5),
            (GenreChoices.Articulation, "frames", 0.5), (GenreChoices.Articulation, "deadNotes", 0.5), (GenreChoices.Articulation, "tremolo", 0.5),
            (GenreChoices.Articulation, "tremoloBuild", 0.5), (GenreChoices.ArticulationModes, "none", 1), (GenreChoices.ArticulationModes, "bars", 0.5),
            (GenreChoices.ArticulationModes, "accents", 0.5)
        }.GroupBy(x => x.Choice.Name).ToImmutableDictionary(x => x.Key, x => x.ToImmutableDictionary(o => o.Option, o => new ByConvention(o.Chance, o.Chance, o.Chance)))));

    /// <summary>The parts every sound plays on: the chords, the melody, the bass, the pad, a riff and a rhythm part.</summary>
    internal static readonly ImmutableDictionary<TrackRole, bool> Sounding = PartsOf((TrackRole.Riff, true), (TrackRole.Rhythm, true), (TrackRole.Melody, true), (TrackRole.Bass, true),
        (TrackRole.Chords, true), (TrackRole.Pad, true));

    // the corpus's songs and songs playing every sound half the time
    internal static IEnumerable<CorpusSong> Mixed(int corpus, int halves) => TestCorpus.Stream(corpus).Select(TestCorpus.Unset).Concat(SongsOf(SoundHalves, Sounding, halves));

    // a part's own notes in an appearance's own stretch: none doubling another's line, which plays as its source does, nor one
    // its form or a soloist keeps on an instrument of its own, or, where its programs are read, any its part switched, a
    // soloist's alone left out
    private static TimelineItem<RealizedNote>[] OwnNotes(CorpusSong song, TrackRole role, int index, bool switched = false)
    {
        if (!song.Song.Notes!.TryGetValue(song.Track(role), out var notes))
            return [];
        var span = song.Map.Plays.Single(x => x.Index == index && x.IsOwn && !x.IsEnding).Span;
        return
        [
            ..notes.Where(x => x.IsWithin(span.Start, span.End) && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0
                               && (switched ? x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0 : !InstrumentsOverTime.Keeps(x.Value.State, default)))
        ];
    }

    private static ArticulationChoice ChoiceOf(TimelineItem<RealizedNote> note) => note.Value.State.GetStateValue(CompositionStateKinds.Articulation).Value;

    /// <summary>
    ///     Every appearance set every entry of its parts' sound at what it drew plays the song as it was, note for note, and is
    ///     never told played otherwise: in the corpus's songs and in songs that play every sound half the time.
    /// </summary>
    [Test]
    public async Task ASoundSetAtTheDrawn_PlaysTheSongAsItWas()
    {
        var (sets, on) = (0, 0);
        foreach (var song in Mixed(24, 16))
        {
            Set[] given =
            [
                ..Enumerable.Range(0, song.Map.Sections.Length).SelectMany(i => Devices.Select(x => (x, Value: SoundAt(song, i, x.Entry, x.Option)))
                    .Where(x => x.Value is not null).Select(x => SoundSet(song, i, x.x.Entry, x.x.Option, x.Value!.Drawn)))
            ];
            sets += given.Length;
            on += given.Count(x => x.Value == 1 || x.Option is "bars" or "accents");
            var set = With(song, given);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => SongSets.SoundDevices.Any(e => e.Name == x.Choice)).Select(x => $"{x.Choice}: {x.Rule}")).IsEmpty().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{sets} sounds set as drawn, {on} of them on or a variant played");
        await Assert.That(on).IsGreaterThan(100);
    }

    /// <summary>
    ///     An appearance, of a section neither the first nor a loop, set every entry of its parts' sound otherwise than it drew,
    ///     plays each as set or by the rule its record names, told where it does; each articulation as its record has it on
    ///     every note of the part's own in the appearance, its tremolo on its notes but a build's, a build on its last bar's where
    ///     it plays one and none elsewhere, a variant's mode as the instruments play it; and every other appearance draws and plays
    ///     its sound as it did: in the corpus's songs and in songs that play every sound half the time.
    /// </summary>
    [Test]
    public async Task EverySoundSetOtherwise_PlaysAsSet_OrByItsRecordedRule_InItsNotes()
    {
        var (songs, sets, ruled, read, built, variants) = (0, 0, 0, 0, 0, 0);
        foreach (var song in Mixed(24, 24))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var at = AppearancesOf(song, id)[0];
            var key = FormOf(song).KeyOf(id);
            var given = Devices.Select(x => (x.Entry, x.Option, Value: SoundAt(song, at, x.Entry, x.Option))).Where(x => x.Value is not null)
                .ToDictionary(x => (x.Entry, x.Option), x => OtherSound(x.Entry, x.Option, x.Value!.Drawn));
            var set = With(song, [..given.Select(x => SoundSet(song, at, x.Key.Entry, x.Key.Option, x.Value))]);
            var instruments = set.Trace.Where(x => x.Point == TracePoints.InstrumentOverTime).Select(x => ((int Index, TrackRole Role, int Program, ArticulationMode Mode, int Variant))x.Value!)
                .Where(x => x.Index == at).ToArray();
            foreach (var ((entry, option), value) in given)
            {
                var because = $"seed {song.Seed}, {entry.Name} {option} at {at}";
                var played = SoundAt(set, at, entry, option)!;
                sets++;
                if (played.Rule is not null)
                {
                    ruled++;
                    await Assert.That(Told(set, key, entry, option).Length).IsEqualTo(1).Because(because);
                }
                // the levels' notes measured on their own (ALevelSetAtItsEnds_MovesThePartInItsAppearanceAlone)
                if (entry == SongSets.Levels)
                    continue;
                var part = SongSets.PartOfEntry(entry.Name, option)!.Value;
                var notes = OwnNotes(set, part, at);
                if (SongSets.Articulations.Values.Contains(entry))
                {
                    var flag = Articulations.Flags.Single(x => x.Option == option).Flag;
                    await Assert.That(notes.All(x => ChoiceOf(x).Articulates.HasFlag(flag) == (played.Used.Value == 1))).IsTrue().Because(because);
                    read += notes.Length > 0 ? 1 : 0;
                }
                else if (option == "picked")
                    await Assert.That(notes.Where(x => ChoiceOf(x).BuildFrom == 0).All(x => ChoiceOf(x).TremoloStep > 0 == (played.Used.Value == 1))).IsTrue().Because(because);
                else if (option == "built")
                {
                    // a build on its last bar's notes, or over a drop's build; none where it plays none
                    var span = set.Map.Plays.Single(x => x.Index == at && x.IsOwn && !x.IsEnding).Span;
                    var builds = played.Used.Value == 1 && notes.Any(x => x.Position >= span.LastBar - 1e-9);
                    await Assert.That(notes.Any(x => ChoiceOf(x).BuildFrom > 0)).IsEqualTo(builds).Because(because);
                    built += builds ? 1 : 0;
                }
                else if (SongSets.ArticulationModes.Values.Contains(entry))
                {
                    // a variant played as its mode has it, the instruments tracing it where a note takes it, and on the notes
                    // its accents' share, or its bars' where it drew any; none where it plays none
                    var traced = instruments.Where(x => x.Role == part).ToArray();
                    var code = ((PitchInstrumentTrack)set.Song.TrackDefinitions[set.Track(part)]).InstrumentCode;
                    var onVariant = traced.Length == 0 ? 0 : OwnNotes(set, part, at, switched: true).Count(x => InstrumentsOverTime.ProgramOf(x.Value.State, code) == traced[0].Variant && traced[0].Variant != traced[0].Program);
                    var mode = SongSets.ModeOf(played.Used.Option!);
                    if (mode == ArticulationMode.None)
                        await Assert.That(onVariant).IsEqualTo(0).Because(because);
                    else if (notes.Length > 0)
                    {
                        await Assert.That(traced.Select(x => x.Mode)).IsEquivalentTo([mode]).Because(because);
                        variants += onVariant > 0 ? 1 : 0;
                    }
                }
            }
            foreach (var index in Enumerable.Range(0, song.Map.Sections.Length).Where(i => i != at))
            foreach (var (entry, option) in Devices)
                await Assert.That(SoundAt(set, index, entry, option)).IsEqualTo(SoundAt(song, index, entry, option)).Because($"seed {song.Seed}, {entry.Name} {option} at {index}");
        }
        Console.WriteLine($"{songs} songs set an appearance every sound otherwise: {sets} sets, {ruled} played otherwise by a rule, {read} articulations read on notes, "
                          + $"{built} builds and {variants} variants heard");
        await Assert.That(songs).IsGreaterThan(32);
        await Assert.That(read).IsGreaterThan(100);
        // seen 0 builds and 2 variants heard at offset 0; a build heard measured in ABuildSet_IntoALouderSection_Climbs,
        // a variant on its accents in AVariantSet_PlaysWhereTheInstrumentHasOne
        await Assert.That(variants).IsGreaterThan(0);
    }

    /// <summary>
    ///     A part's level set at its quietest and at its loudest moves every one of its notes in the appearance by the genre's
    ///     level times how far the set is from the genre's own, as their velocity sums, and no note of any other appearance; the
    ///     drums as one alike: in the corpus's songs.
    /// </summary>
    [Test]
    public async Task ALevelSetAtItsEnds_MovesThePartInItsAppearanceAlone()
    {
        var (moved, steps) = (0, new List<double>());
        foreach (var song in TestCorpus.Stream(32).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id)
                continue;
            var at = AppearancesOf(song, id)[0];
            foreach (var part in new[] { TrackRole.Melody, TrackRole.Drum })
            {
                if (SoundAt(song, at, SongSets.Levels, GenreChoices.Name(part.ToString())) is not { } drawn)
                    continue;
                var tracks = song.Song.TrackDefinitions.Where(x => x.Value.Role == part).Select(x => x.Key).Where(song.Song.Notes!.ContainsKey).ToArray();
                // every stretch the appearance plays as, an intro's and the ending among them
                double[] Velocities(CorpusSong of, bool inside) => [..tracks.SelectMany(t => of.Song.Notes![t]).Where(x => (song.Map.PlayingAt(x.Position)?.Index == at) == inside).Select(x => x.Value.Velocity)];
                var means = new List<double>();
                foreach (var end in new[] { 0.0, 1.0 })
                {
                    var because = $"seed {song.Seed}, {part} at {end}";
                    var set = With(song, SoundSet(song, at, SongSets.Levels, drawn.Option, new SetValue(drawn.Option, end)));
                    var offset = VelocityLayers.GenreLevel * (2 * end - 1 - (2 * drawn.Drawn.Value!.Value - 1));
                    var (before, after) = (Velocities(song, true), Velocities(set, true));
                    await Assert.That(Velocities(set, false)).IsEquivalentTo(Velocities(song, false), CollectionOrdering.Matching).Because(because);
                    await Assert.That(after.Length).IsEqualTo(before.Length).Because(because);
                    await Assert.That(after.Zip(before).All(x => Math.Abs(x.First - x.Second - offset) < 1e-6)).IsTrue().Because(because);
                    means.Add(after.Select(Render.ToMidiVelocity).DefaultIfEmpty(double.NaN).Average());
                    moved += after.Length > 0 ? 1 : 0;
                }
                if (!double.IsNaN(means[0]))
                    steps.Add(means[1] - means[0]);
            }
        }
        Console.WriteLine($"{moved} levels set at an end moved; MIDI steps between the ends: mean {127 * steps.Average():F1}, from {127 * steps.Min():F1} to {127 * steps.Max():F1}");
        await Assert.That(moved).IsGreaterThan(32);
        await Assert.That(steps.All(x => x > 0)).IsTrue();
    }

    /// <summary>A hook intro, which plays its chorus's first phrase, plays every part's roll as the chorus is set it, on and off: in songs that open on a hook.</summary>
    [Test]
    public async Task AHookIntro_PlaysItsChorusesArticulationAsSet()
    {
        var (songs, read) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: TestCorpus.Always(GenreChoices.Intro, "hook"))))))
        {
            if (song.Map.Intro.Kind != IntroKind.Hook)
                continue;
            songs++;
            var chorus = song.Map.Intro.Source;
            var key = FormOf(song).KeyOf(song.Map.Sections[chorus].SectionId);
            var entries = SongSets.Articulations.Where(x => SoundAt(song, chorus, x.Value, "roll") is not null).ToArray();
            var set = With(song, [..entries.Select(x => SetOf(key, x.Value, "roll", OtherSound(x.Value, "roll", SoundAt(song, chorus, x.Value, "roll")!.Drawn)))]);
            foreach (var (role, entry) in entries)
            {
                var played = SoundAt(set, chorus, entry, "roll")!;
                if (!set.Song.Notes!.TryGetValue(set.Track(role), out var notes))
                    continue;
                var intro = notes.Where(x => x.Position < song.Map.Intro.Duration - 1e-9 && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0).ToArray();
                read += intro.Length > 0 ? 1 : 0;
                await Assert.That(intro.All(x => ChoiceOf(x).Articulates.HasFlag(PartArticulation.Rolls) == (played.Used.Value == 1))).IsTrue().Because($"seed {song.Seed}, {role}");
            }
        }
        Console.WriteLine($"{songs} songs open on a hook, {read} parts' rolls read in it");
        await Assert.That(read).IsGreaterThan(8);
    }

    /// <summary>A genre whose quieter sections turn calm, breaking their chords, and whose parts pick a tremolo and build always, a black metal band's.</summary>
    private static readonly Genre CalmPicking = GenrePresets.With("blackMetal", (GenreChoices.LouderForms, new[] { ("quieter", 1.0) }), (GenreChoices.Articulation, new[] { ("tremolo", 1.0), ("tremoloBuild", 1.0) }));

    /// <summary>
    ///     In a calm section a tremolo and a build set on play none, and the broken chords set not to ring ring, each the calm
    ///     section's rule recorded and told, and offered before it is set: in songs whose quieter sections turn calm.
    /// </summary>
    [Test]
    public async Task ACalmSection_RingsAndPicksNone_WhateverIsSet()
    {
        var calm = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 48), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: CalmPicking)))))
        {
            var calms = song.Trace.Where(x => x.Point == TracePoints.SectionForm && (SectionFormKind)x.Value! == SectionFormKind.Calm).Select(x => x.Section).ToHashSet();
            var index = Enumerable.Range(0, song.Map.Sections.Length).FirstOrDefault(i => calms.Contains(song.Map.Sections[i].SectionId), -1);
            if (index < 0)
                continue;
            (Settable Entry, string Option, double Value)[] given =
            [
                ..SongSets.Tremolos.Values.SelectMany(x => x.Options.Select(o => (x, o, 1.0))),
                ..SongSets.Articulations.Values.Where(x => x.Options.Contains("letRing")).Select(x => (x, "letRing", 0.0))
            ];
            // the parts it plays, not those it leaves out, whose sound plays none
            given = [..given.Where(x => SoundAt(song, index, x.Entry, x.Option) is { } drawn && drawn.Refused.All(r => r.Rule != StageRule.Absent))];
            if (given.Length == 0)
                continue;
            calm++;
            foreach (var x in given)
                await Assert.That(SoundAt(song, index, x.Entry, x.Option)!.Refused).IsEquivalentTo([new RefusedValue(new SetValue(x.Option, x.Value), StageRule.Calm)])
                    .Because($"seed {song.Seed}, {x.Entry.Name} {x.Option} offered");
            var set = With(song, [..given.Select(x => SoundSet(song, index, x.Entry, x.Option, new SetValue(x.Option, x.Value)))]);
            foreach (var x in given)
            {
                var because = $"seed {song.Seed}, {x.Entry.Name} {x.Option} at {index}";
                var played = SoundAt(set, index, x.Entry, x.Option)!;
                await Assert.That((played.Used.Value, played.Rule)).IsEqualTo((1 - x.Value, StageRule.Calm)).Because(because);
                await Assert.That(Told(set, FormOf(song).KeyOf(song.Map.Sections[index].SectionId), x.Entry, x.Option).Length).IsEqualTo(1).Because(because);
            }
        }
        Console.WriteLine($"{calm} songs set a calm section's sound");
        await Assert.That(calm).IsGreaterThan(4);
    }

    /// <summary>
    ///     A build set on where the next section is no louder, a verse into a chorus set quieter, or into the ending, plays none,
    ///     its cause recorded and told: in songs of a verse and a chorus whose melody would build always.
    /// </summary>
    [Test]
    public async Task ABuildSet_IntoNoLouderSection_PlaysNone()
    {
        var builds = SongSets.Tremolos[TrackRole.Melody];
        var genre = GenrePresets.With("postRock", GenreChoices.Articulation, ("tremoloBuild", 1));
        var told = 0;
        foreach (var song in SongsOf(genre, PartsOf((TrackRole.Melody, true)), 16, form: VerseChorus))
        {
            var (verse, chorus) = (FormOf(song).KeyOf(0), FormOf(song).KeyOf(1));
            var last = song.Map.Sections.Length - 1;
            var set = With(song, new Set(verse, SongSets.Energy.Name, null, 2), new Set(chorus, SongSets.Energy.Name, null, -2), SoundSet(song, 0, builds, "built", new SetValue("built", 1)),
                SoundSet(song, last, builds, "built", new SetValue("built", 1)));
            foreach (var (index, cause) in new[] { (0, "no louder"), (last, "ends") })
            {
                var because = $"seed {song.Seed} at {index}";
                var played = SoundAt(set, index, builds, "built")!;
                await Assert.That((played.Used.Value, played.Rule)).IsEqualTo((0.0, StageRule.Requires)).Because(because);
                var words = set.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Choice == builds.Name && x.Appearance == AppearanceOf(song, index)).Select(x => x.Rule).ToArray();
                await Assert.That(words.Length == 1 && words[0].Contains(cause)).IsTrue().Because($"{because}: {string.Join("; ", words)}");
                await Assert.That(OwnNotes(set, TrackRole.Melody, index).Any(x => ChoiceOf(x).BuildFrom > 0)).IsFalse().Because(because);
                told++;
            }
        }
        await Assert.That(told).IsEqualTo(32);
    }

    /// <summary>
    ///     A build set on where the next section is louder, a verse into a chorus set louder, climbs on the notes of the part's
    ///     last bar, from the step it picks or an 8th, unless its instrument or its steps cannot, the cause recorded and told: in
    ///     post-rock songs of a verse and a chorus whose riff would build always, its quieter sections never calm.
    /// </summary>
    [Test]
    public async Task ABuildSet_IntoALouderSection_Climbs()
    {
        var builds = SongSets.Tremolos[TrackRole.Riff];
        var genre = GenrePresets.With("postRock", (GenreChoices.Articulation, new[] { ("tremoloBuild", 1.0) }), (GenreChoices.LouderForms, new[] { ("guitars", 0.0) }));
        var (climbs, kept) = (0, 0);
        foreach (var song in SongsOf(genre, PartsOf((TrackRole.Riff, true)), 32, form: VerseChorus))
        {
            var (verse, chorus) = (FormOf(song).KeyOf(0), FormOf(song).KeyOf(1));
            var set = With(song, new Set(verse, SongSets.Energy.Name, null, 0), new Set(chorus, SongSets.Energy.Name, null, 2), SoundSet(song, 2, builds, "built", new SetValue("built", 1)));
            var because = $"seed {song.Seed}";
            var played = SoundAt(set, 2, builds, "built")!;
            // the riff resting there plays none (ASoundSet_WhereThePartRests_PlaysNone)
            if (played.Rule == StageRule.Absent)
                continue;
            if (played.Used.Value != 1)
            {
                await Assert.That(played.Rule).IsEqualTo(StageRule.Requires).Because(because);
                await Assert.That(set.Song.Edits!.Overridden.Count(x => x.What == "set" && x.Choice == builds.Name)).IsEqualTo(1).Because(because);
                kept++;
                continue;
            }
            var span = set.Map.Plays.Single(x => x.Index == 2 && x.IsOwn).Span;
            var last = OwnNotes(set, TrackRole.Riff, 2).Where(x => x.Position >= span.LastBar - 1e-9).ToArray();
            if (last.Length == 0)
                continue;
            climbs++;
            await Assert.That(last.Any(x => ChoiceOf(x).BuildFrom > 0)).IsTrue().Because(because);
        }
        // seen 14 at offset 0
        Console.WriteLine($"{climbs} builds set climbed on their last bar's notes, {kept} kept out by their instrument or steps");
        await Assert.That(climbs).IsGreaterThan(4);
    }

    /// <summary>
    ///     A riff's picking set otherwise than drawn where it would build into a louder section, finer or coarser, turns its
    ///     build off or on where its steps can climb no longer or now, nothing set of the build there, told on the picking's set,
    ///     and nowhere it moves none: in post-rock songs of a verse and a chorus whose riff would build always.
    /// </summary>
    [Test]
    public async Task APickingSet_MovingTheBuild_IsToldOnTheSet()
    {
        var tremolo = SongSets.Tremolos[TrackRole.Riff];
        var genre = GenrePresets.With("postRock", (GenreChoices.Articulation, new[] { ("tremoloBuild", 1.0), ("tremolo", 0.5) }), (GenreChoices.LouderForms, new[] { ("guitars", 0.0) }));
        var (moved, still) = (0, 0);
        foreach (var song in SongsOf(genre, PartsOf((TrackRole.Riff, true)), 48, form: VerseChorus))
        {
            var (verse, chorus) = (FormOf(song).KeyOf(0), FormOf(song).KeyOf(1));
            Set[] energies = [new(verse, SongSets.Energy.Name, null, 0), new(chorus, SongSets.Energy.Name, null, 2)];
            var louder = With(song, energies);
            if (SoundAt(louder, 2, tremolo, "picked") is not { } picked || picked.Rule == StageRule.Absent)
                continue;
            var set = With(song, [..energies, SoundSet(song, 2, tremolo, "picked", OtherSound(tremolo, "picked", picked.Drawn))]);
            var built = SoundAt(set, 2, tremolo, "built")!;
            var moves = built.Used.Value != built.Drawn.Value;
            string[] words = moves ? [built.Used.Value == 1 ? "its coarser picking leaves the build room to climb" : "its finer picking leaves the build no room to climb"] : [];
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == tremolo.Name && x.Option == "picked").Select(x => x.Rule)).IsEquivalentTo(words)
                .Because($"seed {song.Seed}");
            (moved, still) = moves ? (moved + 1, still) : (moved, still + 1);
        }
        Console.WriteLine($"{moved} pickings set moved the riff's build, {still} did not");
        await Assert.That(moved).IsGreaterThan(2);
    }

    /// <summary>
    ///     A bass set its variant on its accents plays it there on a finger bass, as the instruments play it, unless the genre
    ///     leaves it out, and on a synth bass, which has none, plays none, its rule recorded, told and offered: in the corpus's
    ///     songs.
    /// </summary>
    [Test]
    public async Task AVariantSet_PlaysWhereTheInstrumentHasOne()
    {
        var mode = SongSets.ArticulationModes[TrackRole.Bass];
        var (played, refused, heard, tied) = (0, 0, 0, 0);
        foreach (var song in TestCorpus.Stream(32).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id || SoundAt(song, AppearancesOf(song, id)[0], mode, null) is null)
                continue;
            var at = AppearancesOf(song, id)[0];
            var instrument = SongSets.Instruments[TrackRole.Bass];
            foreach (var (program, plays) in new[] { (33, true), (38, false) })
            {
                var because = $"seed {song.Seed}, program {program}";
                var set = With(song, SoundSet(song, at, instrument, null, new SetValue(SongSets.NameOfProgram(TrackRole.Bass, program), null)),
                    SoundSet(song, at, mode, null, new SetValue("accents", null)));
                var value = SoundAt(set, at, mode, null)!;
                // a bass resting there plays no variant (ASoundSet_WhereThePartRests_PlaysNone)
                if (value.Rule == StageRule.Absent)
                    continue;
                if (!plays)
                {
                    await Assert.That((value.Used.Option, value.Rule)).IsEqualTo(("none", StageRule.Requires)).Because(because);
                    await Assert.That(value.Refused.Select(x => x.Value.Option)).IsEquivalentTo(["bars", "accents"]).Because(because);
                    var words = set.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Choice == mode.Name).Select(x => x.Rule).ToArray();
                    await Assert.That(words.Length == 1 && words[0].Contains("has no other articulation")).IsTrue().Because($"{because}: {string.Join("; ", words)}");
                    refused++;
                    continue;
                }
                if (value.Used.Option != "accents")
                    continue;
                played++;
                var traced = set.Trace.Where(x => x.Point == TracePoints.InstrumentOverTime).Select(x => ((int Index, TrackRole Role, int Program, ArticulationMode Mode, int Variant))x.Value!)
                    .Where(x => x.Index == at && x.Role == TrackRole.Bass).ToArray();
                await Assert.That(traced.All(x => x.Mode == ArticulationMode.Accents)).IsTrue().Because(because);
                // its accents on a variant of the finger bass's where they stand out of its notes there, above the share of them the
                // loudest are (InstrumentsOverTime.AccentShare); none where as many or more are as loud as the loudest
                // its notes on the finger bass or its variants, not one in another part's sound or a form holds on another
                int[] family = [program, ..InstrumentsOverTime.Variants[program]];
                var notes = OwnNotes(set, TrackRole.Bass, at, switched: true)
                    .Where(x => x.Value.State.GetStateValue(CompositionStateKinds.SoundsAs) == 0 && family.Contains(InstrumentsOverTime.ProgramOf(x.Value.State, program))).ToArray();
                double[] accents = [..set.Song.Notes![set.Track(TrackRole.Bass)].Where(x => set.Map.PlayingAt(x.Position)?.Index == at).Select(x => BeatAccent.Of(x.Value.State)).OrderDescending()];
                var stand = notes.Any(x => BeatAccent.Of(x.Value.State) > accents[(int)(accents.Length * InstrumentsOverTime.AccentShare)] + 1e-9);
                var on = notes.Any(x => InstrumentsOverTime.Variants[program].Contains(InstrumentsOverTime.ProgramOf(x.Value.State, program)));
                // read off the notes as they end, which a later edit may cut, the share counted rather than asserted
                (heard, tied) = (heard + (on ? 1 : 0), tied + (!on && !stand ? 1 : 0));
            }
        }
        // seen 31 played, 5 heard and 26 with no accent standing out at offset 0
        Console.WriteLine($"{played} finger basses on their accents' variant, {heard} heard on their notes, {tied} with no accent standing out, {refused} synth basses refused it");
        await Assert.That(played).IsGreaterThan(8);
        await Assert.That(heard).IsGreaterThan(2);
        await Assert.That(refused).IsGreaterThan(16);
    }

    /// <summary>
    ///     An intro of entries over bars of their own, which plays bars of the first section before it, plays every part's roll
    ///     as the first section's first appearance alone is set it, on and off: in songs opening on entries.
    /// </summary>
    [Test]
    public async Task AnIntrosWindow_PlaysItsAppearancesArticulationAsSet()
    {
        var (songs, read) = (0, 0);
        var entering = GenreOf((GenreChoices.Intro, "entries", 1), (GenreChoices.IntroWindow, "fourBars", 1));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 24), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: entering, Form: VerseChorus, Intro: true)))))
        {
            await Assert.That(song.Map.Intro is { Kind: IntroKind.Entries, Window.IsBefore: true }).IsTrue().Because($"seed {song.Seed}");
            songs++;
            var window = song.Map.Plays.Single(x => x.Index == 0 && !x.IsOwn && !x.IsEnding).Span;
            var entries = SongSets.Articulations.Where(x => SoundAt(song, 0, x.Value, "roll") is not null).ToArray();
            var set = With(song, [..entries.Select(x => SoundSet(song, 0, x.Value, "roll", OtherSound(x.Value, "roll", SoundAt(song, 0, x.Value, "roll")!.Drawn)))]);
            foreach (var (role, entry) in entries)
            {
                var played = SoundAt(set, 0, entry, "roll")!;
                if (!set.Song.Notes!.TryGetValue(set.Track(role), out var notes))
                    continue;
                var intro = notes.Where(x => x.IsWithin(window.Start, window.End) && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0).ToArray();
                read += intro.Length > 0 ? 1 : 0;
                await Assert.That(intro.All(x => ChoiceOf(x).Articulates.HasFlag(PartArticulation.Rolls) == (played.Used.Value == 1))).IsTrue().Because($"seed {song.Seed}, {role}");
            }
        }
        Console.WriteLine($"{songs} songs open on entries, {read} parts' rolls read in its window");
        await Assert.That(read).IsGreaterThan(8);
    }

    /// <summary>
    ///     A variant set in a calm section, whose form holds its guitars to an acoustic or a clean one, plays none on a part it
    ///     holds, the rule recorded and told, and offered before it is set: in songs whose quieter sections turn calm.
    /// </summary>
    [Test]
    public async Task AVariantSet_WhereTheSectionHoldsThePart_PlaysNone()
    {
        var held = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 48), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: CalmPicking)))))
        {
            var calms = song.Trace.Where(x => x.Point == TracePoints.SectionForm && (SectionFormKind)x.Value! == SectionFormKind.Calm).Select(x => x.Section).ToHashSet();
            var index = Enumerable.Range(0, song.Map.Sections.Length).FirstOrDefault(i => calms.Contains(song.Map.Sections[i].SectionId), -1);
            if (index < 0)
                continue;
            var entries = SongSets.ArticulationModes.Values.Where(x => SoundAt(song, index, x, null) is not null).ToArray();
            var set = With(song, [..entries.Select(x => SoundSet(song, index, x, null, new SetValue("accents", null)))]);
            var key = FormOf(song).KeyOf(song.Map.Sections[index].SectionId);
            foreach (var entry in entries.Where(x => SoundAt(set, index, x, null)!.Rule == StageRule.Held))
            {
                var because = $"seed {song.Seed}, {entry.Name} at {index}";
                held++;
                await Assert.That(SoundAt(set, index, entry, null)!.Used.Option).IsEqualTo("none").Because(because);
                await Assert.That(SoundAt(song, index, entry, null)!.Refused.Select(x => (x.Value.Option, x.Rule))).IsEquivalentTo([("bars", StageRule.Held), ("accents", StageRule.Held)])
                    .Because(because);
                await Assert.That(Told(set, key, entry, null).Single().Rule).Contains("holds the").Because(because);
            }
        }
        Console.WriteLine($"{held} variants set where a calm section holds the part");
        await Assert.That(held).IsGreaterThan(4);
    }

    /// <summary>
    ///     A plucked section's chords, broken on its strings, ring set not to, the rule recorded and told, and offered before it is
    ///     set, though the section is not calm: in an orchestra's songs whose quieter sections are plucked.
    /// </summary>
    [Test]
    public async Task APluckedSection_RingsItsBrokenChords_WhateverIsSet()
    {
        var plucked = 0;
        var genre = GenrePresets.Adding("orchestral", GenreChoices.LouderForms, "pizzicato");
        var entry = SongSets.Articulations[TrackRole.Chords];
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: genre, Parts: PartsOf((TrackRole.Chords, true)))))))
        {
            var plucks = song.Trace.Where(x => x.Point == TracePoints.SectionForm && (SectionFormKind)x.Value! == SectionFormKind.Plucked).Select(x => x.Section).ToHashSet();
            var index = Enumerable.Range(0, song.Map.Sections.Length).FirstOrDefault(i => plucks.Contains(song.Map.Sections[i].SectionId), -1);
            if (index < 0 || SoundAt(song, index, entry, "letRing") is not { } drawn || drawn.Rule is StageRule.Absent || drawn.Used.Value != 1)
                continue;
            var because = $"seed {song.Seed} at {index}";
            plucked++;
            await Assert.That(drawn.Refused).IsEquivalentTo([new RefusedValue(new SetValue("letRing", 0), StageRule.Calm)]).Because(because);
            var set = With(song, SoundSet(song, index, entry, "letRing", new SetValue("letRing", 0)));
            var played = SoundAt(set, index, entry, "letRing")!;
            await Assert.That((played.Used.Value, played.Rule)).IsEqualTo((1.0, StageRule.Calm)).Because(because);
            await Assert.That(Told(set, FormOf(song).KeyOf(song.Map.Sections[index].SectionId), entry, "letRing").Single().Rule).Contains("plucked section").Because(because);
            await Assert.That(OwnNotes(set, TrackRole.Chords, index).All(x => ChoiceOf(x).Articulates.HasFlag(PartArticulation.LetsRing))).IsTrue().Because(because);
        }
        Console.WriteLine($"{plucked} songs set a plucked section's chords not to ring");
        await Assert.That(plucked).IsGreaterThan(4);
    }

    /// <summary>A genre whose riff plays a muted guitar, whose variant is the clean one, whose rhythm part a clean or an acoustic guitar, naming no favourite, so that it keeps apart from either, whose melody a saxophone, and no variant drawn.</summary>
    private static readonly Genre MutedRiff = GenrePresets.With("funk",
        (GenreChoices.Instruments[TrackRole.Riff], new[] { (GenreChoices.Name("Electric Guitar (muted)"), 1.0), (GenreChoices.Name("Electric Guitar (clean)"), 0.01) }),
        (GenreChoices.Instruments[TrackRole.Rhythm], new[] { (GenreChoices.Name("Electric Guitar (clean)"), 1.0), (GenreChoices.Name("Acoustic Guitar (steel)"), 1.0) }),
        (GenreChoices.Instruments[TrackRole.Melody], new[] { (GenreChoices.Name("Alto Sax"), 1.0) }), (GenreChoices.ArticulationModes, new[] { ("none", 1.0) }));

    /// <summary>
    ///     A riff's variant set, its muted guitar's clean one, moves a rhythm part on the clean guitar, which keeps apart from
    ///     it, off it, told on the riff's set, and nowhere it moves nothing: in songs of a muted riff and a clean or an acoustic
    ///     rhythm guitar.
    /// </summary>
    [Test]
    public async Task AVariantSet_MovesAPartKeepingApart_ToldOnTheSet()
    {
        var (moved, still) = (0, 0);
        var entry = SongSets.ArticulationModes[TrackRole.Riff];
        foreach (var song in SongsOf(MutedRiff, PartsOf((TrackRole.Riff, true), (TrackRole.Rhythm, true), (TrackRole.Chords, false), (TrackRole.CounterMelody, false)), 32))
        {
            if (FreeSection(song) is not { } id)
                continue;
            var at = AppearancesOf(song, id)[0];
            var set = With(song, SoundSet(song, at, entry, null, new SetValue("accents", null)));
            if (SoundAt(set, at, entry, null)!.Used.Option != "accents")
                continue;
            var instrument = SongSets.Instruments[TrackRole.Rhythm];
            var moves = SoundAt(set, at, instrument, null)!.Used != SoundAt(song, at, instrument, null)!.Used;
            var notes = set.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == entry.Name).Select(x => x.Rule).ToArray();
            await Assert.That(notes).IsEquivalentTo(moves ? new[] { $"the {SongDescriptions.PartName(TrackRole.Rhythm)} plays another instrument than it would, keeping apart" } : [])
                .Because($"seed {song.Seed} at {at}");
            (moved, still) = moves ? (moved + 1, still) : (moved, still + 1);
        }
        Console.WriteLine($"{moved} riffs' variants set moved the rhythm guitar, {still} did not");
        await Assert.That(moved).IsGreaterThan(4);
    }

    /// <summary>
    ///     Every entry of a part's sound set where the part is set to rest plays none of it, its level the genre's, the rule
    ///     recorded and told: in songs that play every sound half the time, each part resting in turn.
    /// </summary>
    [Test]
    public async Task ASoundSet_WhereThePartRests_PlaysNone()
    {
        var (songs, absent) = (0, 0);
        foreach (var song in SongsOf(SoundHalves, Sounding, 24))
        {
            if (FreeSection(song) is not { } id)
                continue;
            var at = AppearancesOf(song, id)[0];
            var key = FormOf(song).KeyOf(id);
            var part = new[] { TrackRole.Riff, TrackRole.Rhythm, TrackRole.Melody, TrackRole.Bass, TrackRole.Chords, TrackRole.Pad }[song.Seed % 6];
            (Settable Entry, string? Option, SetValue Value)[] given =
            [
                ..Devices.Where(x => SongSets.PartOfEntry(x.Entry.Name, x.Option) == part && SoundAt(song, at, x.Entry, x.Option) is not null)
                    .Select(x => (x.Entry, x.Option, x.Entry.Kind switch
                    {
                        SetKind.Pool => new SetValue("accents", null),
                        SetKind.Setting => new SetValue(x.Option, 1 - Math.Round(SoundAt(song, at, x.Entry, x.Option)!.Drawn.Value!.Value)),
                        _ => new SetValue(x.Option, 1)
                    }))
            ];
            var set = With(song, [new Set(key, SongSets.Plays.Name, GenreChoices.Name(part.ToString()), 0) { Appearance = AppearanceOf(song, at) },
                ..given.Select(x => SoundSet(song, at, x.Entry, x.Option, x.Value))]);
            // the part resting there, no rule of its own playing it, nor the ending or an intro playing the appearance
            if (set.Song.Edits!.Overridden.Any(x => x.Choice == SongSets.Plays.Name) || set.Map.Plays.Any(x => x.Index == at && !x.IsOwn))
                continue;
            songs++;
            foreach (var (entry, option, value) in given)
            {
                var because = $"seed {song.Seed}, {entry.Name} {option} at {at}";
                var played = SoundAt(set, at, entry, option)!;
                var none = entry.Kind switch
                {
                    SetKind.Pool => new SetValue("none", null),
                    SetKind.Setting => SoundAt(song, at, entry, option)!.Drawn,
                    _ => new SetValue(option, 0)
                };
                await Assert.That((played.Used, played.Rule)).IsEqualTo((none, StageRule.Absent)).Because(because);
                await Assert.That(Told(set, key, entry, option).Single().Rule).Contains("throughout here").Because(because);
                absent++;
            }
        }
        Console.WriteLine($"{songs} songs set a resting part's sound, {absent} sets played none");
        await Assert.That(songs).IsGreaterThan(8);
        await Assert.That(absent).IsGreaterThan(24);
    }

    /// <summary>
    ///     A value set drawn of every sound's kind but an effect's, among the others, over many draws: each a value of its entry the song checks,
    ///     a switch's on and off, a variant's every option, a level's quarters; and a tremolo a part does not pick refused.
    /// </summary>
    [Test]
    public async Task DrawSet_DrawsEverySound_AndCheckRefusesAnOptionItsPartHasNot()
    {
        var form = FormOf(TestCorpus.Get(0));
        var chords = form.SectionIds.Distinct().ToDictionary(x => x, _ => 4);
        Set[] drawn = [..Enumerable.Range(0, 20000).Select(seed => FormEdits.DrawSet(new GenerationContext((ulong)seed), form, chords, SongSets.DrumRoleDevices))];
        foreach (var set in drawn)
            SongSets.Check([set]);
        // but a part's effects, drawn from streams of their own (EffectValueTest)
        foreach (var (entry, option) in Devices.Where(x => !SongSets.Effects.ContainsValue(x.Entry)))
            await Assert.That(drawn.Where(x => x.Choice == entry.Name && (option is null || x.Option == option)).Select(x => entry.Kind == SetKind.Pool ? x.Option : $"{x.Value}").Distinct().Count())
                .IsEqualTo(entry.Kind switch { SetKind.Pool => entry.Options.Length, SetKind.Setting => 5, _ => 2 }).Because($"{entry.Name} {option}");
        await Assert.That(() => SongSets.Check([new Set(form.KeyOf(0), SongSets.Tremolos[TrackRole.Chords].Name, "picked", 1)])).Throws<ArgumentException>();
        await Assert.That(() => SongSets.Check([new Set(form.KeyOf(0), SongSets.Articulations[TrackRole.Bass].Name, "legato", 1)])).Throws<ArgumentException>();
        await Assert.That(() => SongSets.Check([new Set(form.KeyOf(0), SongSets.Levels.Name, "solo", 0.5)])).Throws<ArgumentException>();
    }
}

using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using static Rmg.Tests.Lanes.PointsTest;

namespace Rmg.Tests.Lanes;

/// <summary>
///     The choice points (<c>plans/track-editor/daw.md</c> §5, step E6a): a part's instrument changed at any beat of an appearance
///     by a list of its options (<see cref="LaneEntry.IsChoice" />), laid over what the instruments' plan has there, each held to the
///     next, the riff's twin with the riff; played over a form's hold and beside a part kept apart, both told; and the span
///     rule, that a point moves no other part, no choice of the song's, and of its own part outside its stretch the pitches of
///     its chords alone. Each song starts as no set has it (<see cref="TestCorpus.Unset" />).
/// </summary>
public sealed class ChoicePointsTest
{
    private const int Organ = 16, Flute = 73, Distortion = 30, Strings = 48, Piano = 0, CleanGuitar = 27;

    private static string Name(TrackRole part) => GenreChoices.Name(part.ToString());

    /// <summary>A program as a point names it.</summary>
    private static string Option(int program) => GenreChoices.Name(GeneralMidi.Programs[program]);

    /// <summary>A part's list of choices in an appearance, by its place.</summary>
    private static Set Choose(CorpusSong song, int index, TrackRole part, string points, bool own = true) => List(song, index, $"instrument.{Name(part)}", points, own);

    /// <summary>A part's instrument set an appearance from its start, its value entry's.</summary>
    private static Set Instrument(CorpusSong song, int index, TrackRole part, int program) =>
        new(FormOf(song).KeyOf(song.Map.Sections[index].SectionId), SongSets.Instruments[part].Name, Option(program), null) { Appearance = AppearanceAt(song, index) };

    /// <summary>A track's notes, its riser's left out.</summary>
    private static TimelineItem<RealizedNote>[] NotesOf(CorpusSong song, int track) => [..song.Song.Notes!.GetValueOrDefault(track)?.Where(x => !Risers.IsRiser(x.Value.State)) ?? []];

    private static TimelineItem<RealizedNote>[] NotesOf(CorpusSong song, TrackRole part) => song.Absent.Contains(part) ? [] : NotesOf(song, song.Song.Track(part));

    private static int State(TimelineItem<RealizedNote> note, StateKind<int> kind) => note.Value.State.GetStateValue(kind);

    private static int ProgramOf(CorpusSong song, int track, TimelineItem<RealizedNote> note) =>
        InstrumentsOverTime.ProgramOf(note.Value.State, ((PitchInstrumentTrack)song.Song.TrackDefinitions[track]).InstrumentCode);

    /// <summary>Whether a note plays in its part's own sound, not in another part's.</summary>
    private static bool Sounds(TimelineItem<RealizedNote> note) => State(note, CompositionStateKinds.SoundsAs) == 0;

    /// <summary>The program a rendered track sounds at a place, the last sent at or before it, or its own.</summary>
    private static int Sounding(RenderedTrack track, double at) =>
        track.ProgramChanges.Where(x => x.Position <= at + 1e-9).Select(x => x.Program).LastOrDefault(track.PitchInstrumentCode);

    private static RenderedTrack Rendered(CorpusSong song, TrackRole part) => song.Rendered.Tracks.First(x => x.Role == part && !x.IsDouble && !x.IsRiser);

    /// <summary>The stretches the song's points played, as its trace records them.</summary>
    private static PlayedChoice[] Told(CorpusSong song) => [..song.Trace.Where(x => x.Point == TracePoints.InstrumentPoint).Select(x => (PlayedChoice)x.Value!)];

    private static string[] Left(CorpusSong song) => [..song.Song.Edits!.NotApplied.Where(x => x.Choice?.StartsWith("lane.instrument.") == true).Select(x => x.Reason)];

    private static string[] Noted(CorpusSong song) => [..song.Song.Edits!.Overridden.Where(x => x.Choice?.StartsWith("lane.instrument.") == true && x.What == "note").Select(x => x.Rule)];

    /// <summary>What a section value an appearance is recorded with drew and played.</summary>
    private static SectionValueTrace Recorded(CorpusSong song, int index, Settable entry) => song.Trace.Concat(song.VariantTrace)
        .Where(x => x.Point == TracePoints.SectionValue).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Appearance == index && x.Choice == entry.Name);

    /// <summary>What a section value an appearance is recorded with played.</summary>
    private static SetValue Used(CorpusSong song, int index, Settable entry) => Recorded(song, index, entry).Used;

    private static double Bar(CorpusSong song, int index, int bar) => song.Map.Sections[index].Start + (bar - 1) * song.Map.Sections[index].Meter.BarDuration;

    /// <summary>
    ///     The first songs, of the seeds asked, with an appearance after the first, the nearest the middle, where the part given
    ///     strikes a note of its own sound in each of the bars given and the appearance is long enough, as asked.
    /// </summary>
    private static IEnumerable<(CorpusSong Song, int Index)> Playing(TrackRole part, int count, int seeds, SongOverrides? overrides = null, int bars = 5, int[]? strikes = null, Func<CorpusSong, int, bool>? suits = null) =>
        TestCorpus.Streamed(Enumerable.Range(0, seeds), seed => TestCorpus.Unset(TestCorpus.Get(seed, overrides ?? SongOverrides.None)))
            .Where(x => !x.Absent.Contains(part))
            .Select(song => (Song: song, Index: Enumerable.Range(1, Math.Max(0, song.Map.Sections.Length - 1)).OrderBy(x => Math.Abs(x - song.Map.Sections.Length / 2))
                .Where(x => song.Map.Sections[x].BarCount >= bars && (suits?.Invoke(song, x) ?? true)
                            && (strikes ?? [3, 4]).All(bar => NotesOf(song, part).Any(n => Sounds(n) && n.IsWithin(Bar(song, x, bar), Bar(song, x, bar + 1)))))
                .Select(x => (int?)x).FirstOrDefault() ?? -1))
            .Where(x => x.Index >= 0).Take(count);

    // a note as the span rule compares it: its place, its velocity and its program, and its length and its pitches where asked
    private static string Written(CorpusSong song, int track, TimelineItem<RealizedNote> note, bool pitches, bool lengths) =>
        $"{track} {note.Position:R} {note.Value.Velocity:R} {(song.Song.TrackDefinitions[track] is PitchInstrumentTrack ? ProgramOf(song, track, note) : 0)}"
        + (lengths ? $" {note.Value.Duration:R}" : "") + (pitches ? $" {string.Join(",", note.Value.Pitches)}" : "");

    // a value as read whole, a collection's items each
    private static string Text(object? value) => value is System.Collections.IEnumerable items and not string ? string.Join(",", items.Cast<object?>().Select(Text)) : $"{value}";

    // the song-wide entries of a song's trace and its rendering's, by what they are, but the streams asked, which decide nothing
    private static Dictionary<string, string> SongWide(CorpusSong song)
    {
        var points = song.Trace.Where(x => x.Track == StateTrace.SongTrack && x.Point is not (TracePoints.SongStage or TracePoints.SectionValue or TracePoints.TakenStream)).GroupBy(x => x.Point)
            .ToDictionary(x => x.Key, x => string.Join("|", x.Select(e => $"{e.Position:R} {Text(e.Value)}")));
        points["echo"] = $"{song.Rendered.Echo} {song.Rendered.EchoOnce}";
        points["insertion"] = $"{song.Rendered.Insertion}";
        points["room"] = $"{song.Rendered.Room}";
        points["kit"] = $"{song.Song.Draws!.Kit}";
        points["duration"] = $"{song.Rendered.SecondsAt(song.Map.Duration):R}";
        return points;
    }

    // the parts whose instrument a list changes, the riff's twin with the riff
    public static IEnumerable<TrackRole> Pointed() => SongSets.Instruments.Keys.Order();

    /// <summary>
    ///     Every option of every part's list is read back as it is given, the appearance's own among them; and a list is refused
    ///     that glides, names an option there is not, is of a part with no list, the drums or the riff's twin, which follows the
    ///     riff's, gives two points at a place, a place below 1 or a value, or names a section in a bracket.
    /// </summary>
    [Test]
    public async Task AListOfChoices_IsReadByItsGrammar_AndRefusedWithWhy()
    {
        var lane = LaneEntries.Of("instrument");
        foreach (var part in Pointed())
            foreach (var option in SongSets.OptionsOf(lane, part))
                await Assert.That(SongSets.ChoicesOf($"5:1:{option} 7:2.25:own")!.Value).IsEquivalentTo([new ChoicePoint(5, 1, option), new ChoicePoint(7, 2.25, "own")], CollectionOrdering.Matching);
        await Assert.That(LaneEntries.OfChoice("lane.instrument.chords")).IsEqualTo((lane, (TrackRole?)TrackRole.Chords));

        var section = new SectionKey(~(long)SectionRole.Chorus);
        Set Of(string part, string? option) => new(section, $"lane.instrument{part}", option, null);
        SongSets.Check([Of(".chords", "5:1:drawbarOrgan 7:1:own"), Of(".chords", "1:1:flute") with { Appearance = new Appearance(0, 0) }]);
        (Set List, string Why)[] refused =
        [
            (Of(".chords", "5:1:drawbarOrgang"), "none glides, as 5:1's g asks"),
            (Of(".chords", "5:1:owng"), "none glides"),
            (Of(".chords", "5:1:theremin"), "given theremin, which is none of its options"),
            (Of(".chords", "5:1:+0.3"), "each bar:beat:option"),
            (Of(".chords", "0:1:flute"), "each bar:beat:option"),
            (Of(".chords", null), "each bar:beat:option"),
            (Of(".chords", "5:1:flute") with { Value = 1 }, "each bar:beat:option"),
            (Of(".chords", "5:1:flute 5:1:own"), "one point at a place"),
            (Of(".riffTwin", "5:1:flute"), "takes no points: it follows the riff's"),
            (Of(".drum", "5:1:flute"), "is not a lane of the drums"),
            (Of("", "5:1:flute"), "is not a lane of the song"),
            (Of(".chords", "1:1:flute") with { Bracket = Bracket.Ending }, "in a bracket names no section")
        ];
        foreach (var (list, why) in refused)
            await Assert.That(() => SongSets.Check([list])).Throws<ArgumentException>().WithMessageContaining(why);
        await Assert.That(() => SongSets.Check([Of(".chords", "5:1:flute"), Of(".chords", "6:1:own")])).Throws<ArgumentException>();
    }

    /// <summary>
    ///     The chords' strings of an appearance, playing their variant in some of its bars, given the organ from bar 5 and the
    ///     appearance's own from bar 7: the program changes to the organ at the first chord struck from bar 5, sent once, placed in
    ///     the organ's register, and from bar 7 every chord sounds what it did, its variant bars again, as it does before bar 5.
    /// </summary>
    [Test]
    public async Task AnOrganPoint_PlaysFromItsBar_AndTheAppearancesOwnFromTheNext_ItsVariantBarsAgain()
    {
        var (played, organs, placed, variants) = (0, 0, 0, 0);
        foreach (var (plain, index) in Playing(TrackRole.Chords, 12, 128, bars: 8, strikes: [4, 5, 6, 7, 8]))
        {
            var key = FormOf(plain).KeyOf(plain.Map.Sections[index].SectionId);
            var song = With(plain, Instrument(plain, index, TrackRole.Chords, Strings),
                new Set(key, SongSets.ArticulationModes[TrackRole.Chords].Name, SongSets.NameOfMode(ArticulationMode.Bars), null) { Appearance = AppearanceAt(plain, index) });
            if (Used(song, index, SongSets.Instruments[TrackRole.Chords]).Option != Option(Strings))
                continue;
            var given = With(song, Choose(song, index, TrackRole.Chords, $"5:1:{Option(Organ)} 7:1:own"));
            var (from, to, track) = (Bar(song, index, 5), Bar(song, index, 7), song.Song.Track(TrackRole.Chords));
            var because = $"seed {song.Seed}, appearance {index}";
            var (was, now) = (NotesOf(song, track), NotesOf(given, track));
            await Assert.That(now.Select(x => x.Position)).IsEquivalentTo(was.Select(x => x.Position), CollectionOrdering.Matching).Because(because);
            foreach (var (before, note) in was.Zip(now).Where(x => Sounds(x.First)))
            {
                var isOrgans = note.IsWithin(from, to);
                await Assert.That(ProgramOf(given, track, note)).IsEqualTo(isOrgans ? Organ : ProgramOf(song, track, before)).Because($"{because}, at {note.Position}");
                variants += note.IsWithin(to, song.Map.Sections[index].End) && ProgramOf(given, track, note) is 44 or 45 ? 1 : 0;
                if (!isOrgans)
                    continue;
                organs++;
                // but the chord of bar 7 pushed ahead of it, which plays where it is struck as it was placed, on the strings
                var on = note.Value.State.GetStateValue(CompositionStateKinds.Instrument);
                if (on.Value.Program != Organ && note.Position >= to - 1)
                    continue;
                placed++;
                await Assert.That((on.Depth, on.Value.Program)).IsEqualTo((StateDepths.SectionTrack, Organ)).Because(because);
                await Assert.That(Rmg.Core.Composition.Registers.OctavesOf(Organ) is var (low, high) && on.Value.MinOctave >= low - 1 && on.Value.MaxOctave <= high + 1).IsTrue().Because(because);
                await Assert.That(note.Value.Pitches.Min()).IsGreaterThanOrEqualTo(InstrumentRanges.Of(Organ).Low).Because($"{because}, at {note.Position}");
            }
            // sent at the first chord struck from the bar, once
            var swing = Render.GetSwing(given.Song);
            var first = swing.Apply(now.First(x => x.IsWithin(from, to) && Sounds(x)).Position);
            await Assert.That(Rendered(given, TrackRole.Chords).ProgramChanges.Where(x => x.Position >= swing.Apply(from) - 1e-9 && x.Position < swing.Apply(to) - 1e-9).ToArray())
                .IsEquivalentTo([(first, Organ)]).Because(because);
            await Assert.That(Told(given).Select(x => (x.Index, x.Part, x.Program, x.From))).IsEquivalentTo([(index, TrackRole.Chords, Organ, 4 * song.Map.Sections[index].Meter.BarDuration)]).Because(because);
            await Assert.That(Left(given)).IsEmpty().Because(because);
            played++;
        }
        Console.WriteLine($"{played} songs, {organs} chords on the organ, {placed} placed in its register, {variants} on the strings' variants from bar 7");
        await Assert.That(played).IsGreaterThan(3);
        await Assert.That(placed).IsGreaterThan(organs / 2);
        await Assert.That(variants).IsGreaterThan(0);
    }

    /// <summary>
    ///     A line's stacked notes are given up in the stretch a flute plays, and nowhere else; and the bars that start in the
    ///     chords' flute play no strummed figure, their own rhythm in place of it, the others the figure still.
    /// </summary>
    [Test]
    public async Task AFlutePoint_GivesUpALinesStackedNotes_AndItsBarsTheStrummedFigure()
    {
        var stacked = 0;
        foreach (var (plain, index) in Playing(TrackRole.Melody, 48, 192, suits: (x, _) => Rmg.Core.Composition.InstrumentRoles.PlaysChords(((PitchInstrumentTrack)x.Song.TrackDefinitions[x.Song.Track(TrackRole.Melody)]).InstrumentCode)))
        {
            var song = With(plain, new Set(FormOf(plain).KeyOf(plain.Map.Sections[index].SectionId), SongSets.LineChords.Name, "melody", 1) { Appearance = AppearanceAt(plain, index) });
            var (from, to) = (Bar(song, index, 3), Bar(song, index, 5));
            // the melody's double stops, but a solo's, whose line plays them on whatever instrument
            int[] Stacks(CorpusSong of, bool within) => [..NotesOf(of, TrackRole.Melody).Where(x => State(x, CompositionStateKinds.LineSolo) == 0 && State(x, CompositionStateKinds.LineVoices) > 1
                                                                                                     && Sounds(x) && x.IsWithin(from, to) == within).Select(x => x.Value.Pitches.Length)];
            if (Stacks(song, true).Length == 0)
                continue;
            var given = With(song, Choose(song, index, TrackRole.Melody, $"3:1:{Option(Flute)} 5:1:own"));
            await Assert.That(Stacks(given, true)).IsEmpty().Because($"seed {song.Seed}");
            await Assert.That(NotesOf(given, TrackRole.Melody).Where(x => x.IsWithin(from, to) && Sounds(x) && State(x, CompositionStateKinds.LineSolo) == 0 && State(x, CompositionStateKinds.Octave) == 0).All(x => x.Value.Pitches.Length == 1)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Stacks(given, false)).IsEquivalentTo(Stacks(song, false), CollectionOrdering.Matching).Because($"seed {song.Seed}");
            if (++stacked == 4)
                break;
        }
        await Assert.That(stacked).IsGreaterThan(1);

        var strummed = 0;
        foreach (var (plain, index) in Playing(TrackRole.Chords, 24, 128))
        {
            var strum = new Set(FormOf(plain).KeyOf(plain.Map.Sections[index].SectionId), SongSets.FigureOf(FigurePlayer.Chords).Name, "strum", null) { Appearance = AppearanceAt(plain, index) };
            // the strum on a guitar, and on a flute throughout, which plays the chords' own rhythm
            var (song, own) = (With(plain, Instrument(plain, index, TrackRole.Chords, CleanGuitar), strum), With(plain, Instrument(plain, index, TrackRole.Chords, Flute), strum));
            double[] Onsets(CorpusSong of, int bar) => [..NotesOf(of, TrackRole.Chords).Where(x => x.IsWithin(Bar(song, index, bar), Bar(song, index, bar + 1))).Select(x => x.Position)];
            // the figure laid in the bars asked, otherwise than the chords' own rhythm
            // and no chords broken at a steady pulse, which a section whose figure is laid in some bar lays in none (seed 3 at offset 0)
            if (!new[] { 2, 3 }.All(bar => !Onsets(song, bar).SequenceEqual(Onsets(own, bar)))
                || own.Trace.Concat(own.VariantTrace).Any(x => x.Point == TracePoints.BrokenPulse && x.Section == plain.Map.Sections[index].SectionId))
                continue;
            var given = With(song, Choose(song, index, TrackRole.Chords, $"3:1:{Option(Flute)} 4:1:own"));
            await Assert.That(Onsets(given, 3)).IsEquivalentTo(Onsets(own, 3), CollectionOrdering.Matching).Because($"seed {song.Seed}");
            foreach (var bar in new[] { 1, 2, 4 })
                await Assert.That(Onsets(given, bar)).IsEquivalentTo(Onsets(song, bar), CollectionOrdering.Matching).Because($"seed {song.Seed}, bar {bar}");
            if (++strummed == 4)
                break;
        }
        await Assert.That(strummed).IsGreaterThan(1);
    }

    /// <summary>
    ///     A strum set the chords of an appearance on a piano is played on the guitar a point gives them, from its start as on the
    ///     guitar set by value, and told nowhere; from bar 3 to bar 4 in those bars alone, the others in their own rhythm; and the
    ///     section's other appearances play as they did, their broken chords' steady pulse too.
    /// </summary>
    [Test]
    public async Task AGuitarPoint_StrumsAsTheGuitarSetDoes_ItsBarsAlone()
    {
        var (strummed, pulsed) = (0, 0);
        foreach (var (plain, index) in Playing(TrackRole.Chords, 40, 160))
        {
            var id = plain.Map.Sections[index].SectionId;
            var piano = With(plain, Instrument(plain, index, TrackRole.Chords, Piano), new Set(FormOf(plain).KeyOf(id), SongSets.FigureOf(FigurePlayer.Chords).Name, "strum", null));
            // every appearance on the piano, as its section's
            var pianos = With(plain, new Set(FormOf(plain).KeyOf(id), SongSets.Instruments[TrackRole.Chords].Name, Option(Piano), null), new Set(FormOf(plain).KeyOf(id), SongSets.FigureOf(FigurePlayer.Chords).Name, "strum", null));
            var set = With(plain, Instrument(plain, index, TrackRole.Chords, CleanGuitar), new Set(FormOf(plain).KeyOf(id), SongSets.FigureOf(FigurePlayer.Chords).Name, "strum", null));
            double[] Onsets(CorpusSong of, double from, double to) => [..NotesOf(of, TrackRole.Chords).Where(x => x.IsWithin(from, to)).Select(x => x.Position)];
            var span = plain.Map.Sections[index];
            if (Used(pianos, index, SongSets.Instruments[TrackRole.Chords]).Option != Option(Piano) || Onsets(set, span.Start, span.End).SequenceEqual(Onsets(piano, span.Start, span.End)))
                continue;
            var whole = With(pianos, Choose(plain, index, TrackRole.Chords, $"1:1:{Option(CleanGuitar)}"));
            await Assert.That(Onsets(whole, span.Start, span.End)).IsEquivalentTo(Onsets(set, span.Start, span.End), CollectionOrdering.Matching).Because($"seed {plain.Seed}");
            // but an edited song's other appearance made apart, whose own piano strums none
            if (!whole.Variants.Any(i => plain.Map.Sections[i].SectionId == id))
                await Assert.That(whole.Song.Edits!.Overridden.Where(x => x.Choice == SongSets.FigureOf(FigurePlayer.Chords).Name)).IsEmpty().Because($"seed {plain.Seed}");
            var some = With(pianos, Choose(plain, index, TrackRole.Chords, $"3:1:{Option(CleanGuitar)} 4:1:own"));
            await Assert.That(Onsets(some, Bar(plain, index, 3), Bar(plain, index, 4) - 0.5)).IsEquivalentTo(Onsets(set, Bar(plain, index, 3), Bar(plain, index, 4) - 0.5), CollectionOrdering.Matching).Because($"seed {plain.Seed}");
            foreach (var given in new[] { whole, some })
            {
                var (from, to) = given == whole ? (span.Start, span.End) : (Bar(plain, index, 3), Bar(plain, index, 4));
                // but a chord pushed ahead of the first bar, and one sounding over the last's end, struck again on the change there
                double[] Outside(CorpusSong of) => [..Onsets(of, 0, from - 0.5), ..Onsets(of, to + 0.25, double.MaxValue)];
                await Assert.That(Outside(given)).IsEquivalentTo(Outside(pianos), CollectionOrdering.Matching)
                    .Because($"seed {plain.Seed}, outside {from} to {to}: {string.Join(" ", Outside(given).Except(Outside(pianos)))} for {string.Join(" ", Outside(pianos).Except(Outside(given)))}");
            }
            pulsed += pianos.Trace.Any(x => x.Point == TracePoints.BrokenPulse && x.Section == id && plain.Song.TrackDefinitions[x.Track].Role == TrackRole.Chords) ? 1 : 0;
            strummed++;
        }
        Console.WriteLine($"{strummed} strums taken up on the guitar, {pulsed} in a section whose chords break at a steady pulse");
        await Assert.That(strummed).IsGreaterThan(4);
        await Assert.That(pulsed).IsGreaterThan(0);
    }

    /// <summary>
    ///     The melody's stacked notes set on in an appearance are refused only where its points let none of them stack, and by the
    ///     instrument that keeps them out: a flute from its start, told; one in some bars, not told, the others stacking; and a
    ///     violin's melody on the piano a point gives it stacking there.
    /// </summary>
    [Test]
    public async Task ALinesStacks_AreRefusedOnlyWhereNoStretchStacks_ByItsInstrument()
    {
        var (told, taken) = (0, 0);
        foreach (var (plain, index) in Playing(TrackRole.Melody, 64, 192, strikes: [1, 3], suits: (x, i) => NotesOf(x, TrackRole.Melody).All(n => State(n, CompositionStateKinds.LineSolo) == 0 || !n.IsWithin(Bar(x, i, 1), x.Map.Sections[i].End))))
        {
            var stacks = new Set(FormOf(plain).KeyOf(plain.Map.Sections[index].SectionId), SongSets.LineChords.Name, "melody", 1) { Appearance = AppearanceAt(plain, index) };
            var song = With(plain, stacks);
            string[] Rules(CorpusSong of) => [..of.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Choice == SongSets.LineChords.Name).Select(x => x.Rule)];
            int Stacks(CorpusSong of) => NotesOf(of, TrackRole.Melody).Count(x => x.IsWithin(plain.Map.Sections[index].Start, plain.Map.Sections[index].End) && State(x, CompositionStateKinds.LineVoices) > 1);
            if (Stacks(song) > 1 && Rules(song).Length == 0)
            {
                var flute = With(song, Choose(song, index, TrackRole.Melody, $"1:1:{Option(Flute)}"));
                await Assert.That((Stacks(flute), string.Join(";", Rules(flute)))).IsEqualTo((0, "a flute plays one note at a time")).Because($"seed {song.Seed}");
                var some = With(song, Choose(song, index, TrackRole.Melody, $"2:1:{Option(Flute)} 3:1:own"));
                await Assert.That(Rules(some)).IsEmpty().Because($"seed {song.Seed}");
                await Assert.That(Stacks(some)).IsLessThanOrEqualTo(Stacks(song)).Because($"seed {song.Seed}");
                told++;
            }
            else if (!Rmg.Core.Composition.InstrumentRoles.PlaysChords(((PitchInstrumentTrack)song.Song.TrackDefinitions[song.Song.Track(TrackRole.Melody)]).InstrumentCode))
            {
                await Assert.That(Rules(song)).HasCount().EqualTo(1).Because($"seed {song.Seed}");
                var piano = With(song, Choose(song, index, TrackRole.Melody, $"1:1:{Option(Piano)}"));
                await Assert.That(Rules(piano)).IsEmpty().Because($"seed {song.Seed}");
                taken += Stacks(piano) > 0 ? 1 : 0;
                // and none where the piano comes in after the bars it would stack on begin, every other bar the line's own
                await Assert.That(NotesOf(piano, TrackRole.Melody).Where(x => song.Map.PlayingAt(x.Position)?.Index != index).All(x => State(x, CompositionStateKinds.LineVoices) <= 1)).IsTrue().Because($"seed {song.Seed}");
            }
        }
        Console.WriteLine($"{told} flutes told, {taken} pianos stacking");
        await Assert.That(told).IsGreaterThan(3);
        await Assert.That(taken).IsGreaterThan(3);
    }

    /// <summary>A soloist plays its solo on the instrument its part's point gives it, note for note as it played it, and on its own outside the stretch.</summary>
    [Test]
    public async Task ASoloist_PlaysItsSoloOnThePointsInstrument()
    {
        var solos = 0;
        foreach (var part in new[] { TrackRole.Solo, TrackRole.Melody, TrackRole.Riff })
            foreach (var (song, index) in Playing(part, 4, 256, suits: (x, i) => new[] { 3, 4 }.All(bar =>
                         NotesOf(x, part).Any(n => State(n, CompositionStateKinds.LineSolo) > 0 && n.IsWithin(Bar(x, i, bar), Bar(x, i, bar + 1))))))
            {
                var given = With(song, Choose(song, index, part, $"3:1:{Option(Organ)} 5:1:own"));
                var (from, to, track) = (Bar(song, index, 3), Bar(song, index, 5), song.Song.Track(part));
                foreach (var note in NotesOf(given, track).Where(x => Sounds(x) && State(x, CompositionStateKinds.LineSolo) > 0))
                    await Assert.That(ProgramOf(given, track, note) == Organ).IsEqualTo(note.IsWithin(from, to)).Because($"seed {song.Seed}, {part} at {note.Position}");
                await Assert.That(NotesOf(given, track).Select(x => (x.Position, Pitches: string.Join(",", x.Value.Pitches))))
                    .IsEquivalentTo(NotesOf(song, track).Select(x => (x.Position, Pitches: string.Join(",", x.Value.Pitches))), CollectionOrdering.Matching).Because($"seed {song.Seed}, {part}");
                solos++;
            }
        Console.WriteLine($"{solos} solos");
        await Assert.That(solos).IsGreaterThan(4);
    }

    /// <summary>
    ///     A point over the instrument an appearance's form holds the chords to, a plucked section's pizzicato, plays its own, from
    ///     its bar to the next point's, in its register, told and recorded as over the form; the form's plays on around it.
    /// </summary>
    [Test]
    public async Task APointOverAFormsHold_Plays_AndIsTold()
    {
        var held = 0;
        var genre = GenrePresets.Adding("orchestral", GenreChoices.LouderForms, "pizzicato");
        foreach (var (song, index) in Playing(TrackRole.Chords, 3, 96, new SongOverrides(Genre: genre), suits: (x, i) =>
                     x.Trace.Any(t => t.Point == TracePoints.SectionForm && t.Section == x.Map.Sections[i].SectionId && (SectionFormKind)t.Value! == SectionFormKind.Plucked)
                     && Used(x, i, SongSets.Instruments[TrackRole.Chords]).Option == Option(SectionForm.PizzicatoStrings)
                     && ((PitchInstrumentTrack)x.Song.TrackDefinitions[x.Song.Track(TrackRole.Chords)]).InstrumentCode is 48 or 49))
        {
            var track = song.Song.Track(TrackRole.Chords);
            // another instrument, and the part's own, which the form holds it off
            foreach (var program in new[] { Organ, ((PitchInstrumentTrack)song.Song.TrackDefinitions[track]).InstrumentCode })
            {
                var list = Choose(song, index, TrackRole.Chords, $"3:1:{Option(program)} 5:1:own");
                var given = With(song, list);
                var (from, to) = (Bar(song, index, 3), Bar(song, index, 5));
                foreach (var note in NotesOf(given, track).Where(x => Sounds(x) && x.IsWithin(song.Map.Sections[index].Start, song.Map.Sections[index].End)))
                {
                    await Assert.That(ProgramOf(given, track, note)).IsEqualTo(note.IsWithin(from, to) ? program : SectionForm.PizzicatoStrings).Because($"seed {song.Seed}, at {note.Position}");
                    await Assert.That(Realizer.PlaysSwitch(note.Value.State.With(CompositionStateKinds.Program, InstrumentsOverTime.Stated(SectionForm.PizzicatoStrings)))).IsEqualTo(note.IsWithin(from, to));
                }
                var told = Told(given).Single();
                await Assert.That((told.Index, told.Part, told.Program, told.OverForm)).IsEqualTo((index, TrackRole.Chords, program, true)).Because($"seed {song.Seed}");
                var overForm = given.Song.Edits!.Overridden.Single(x => x.Choice == list.Choice && x.What == "note" && x.Rule.Contains("form"));
                await Assert.That((overForm.At!.Appearance, overForm.At.Points.Single())).IsEqualTo((index, new PointPlace(3, 1))).Because($"seed {song.Seed}");
                await Assert.That(Noted(given).Single(x => x.Contains("form"))).Contains($"{GeneralMidi.Programs[program].ToLowerInvariant()} plays over").Because($"seed {song.Seed}");
                await Assert.That(Left(given)).IsEmpty();
                // its entry's record as its form holds it, where the list starts later
                await Assert.That(Used(given, index, SongSets.Instruments[TrackRole.Chords]).Option).IsEqualTo(Option(SectionForm.PizzicatoStrings));
            }
            // one from its start hides what the form holds it to, its own there
            var started = Recorded(With(song, Choose(song, index, TrackRole.Chords, $"1:1:{Option(Organ)}")), index, SongSets.Instruments[TrackRole.Chords]);
            await Assert.That((started.Used.Option, started.Own?.Option)).IsEqualTo((Option(Organ), Option(SectionForm.PizzicatoStrings))).Because($"seed {song.Seed}");
            held++;
        }
        await Assert.That(held).IsGreaterThan(0);
    }

    /// <summary>
    ///     The chords given the instrument the melody plays there, which they keep apart from, play it, told and recorded with the
    ///     melody, whose every note is as it was, as every other part's instrument is.
    /// </summary>
    [Test]
    public async Task APointOnTheInstrumentAPartKeptApartPlays_Plays_AndIsTold_TheOtherUnchanged()
    {
        var clashed = 0;
        foreach (var (song, index) in Playing(TrackRole.Chords, 8, 64, suits: (x, i) => NotesOf(x, TrackRole.Melody).Any(n => Sounds(n) && n.IsWithin(Bar(x, i, 3), Bar(x, i, 5)))))
        {
            var (from, to, melody, chords) = (Bar(song, index, 3), Bar(song, index, 5), song.Song.Track(TrackRole.Melody), song.Song.Track(TrackRole.Chords));
            var sung = ProgramOf(song, melody, NotesOf(song, melody).First(x => Sounds(x) && x.IsWithin(from, to)));
            var given = With(song, Choose(song, index, TrackRole.Chords, $"3:1:{Option(sung)} 5:1:own"));
            await Assert.That(NotesOf(given, chords).Where(x => Sounds(x) && x.IsWithin(from, to) && State(x, CompositionStateKinds.PalmMute) == 0).All(x => ProgramOf(given, chords, x) == sung)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Told(given).Single().Clashes).Contains(TrackRole.Melody).Because($"seed {song.Seed}");
            await Assert.That(Noted(given)).Contains(x => x.StartsWith("the melody also plays the ")).Because($"seed {song.Seed}");
            // but its notes in the chords' own sound
            string[] Sung(CorpusSong of) => [..NotesOf(of, melody).Where(x => State(x, CompositionStateKinds.SoundsAs) != (int)TrackRole.Chords + 1).Select(x => Written(of, melody, x, true, true))];
            await Assert.That(Sung(given)).IsEquivalentTo(Sung(song), CollectionOrdering.Matching).Because($"seed {song.Seed}");
            clashed++;
        }
        await Assert.That(clashed).IsGreaterThan(3);
    }

    /// <summary>
    ///     A point in the last appearance holds through the ending: the final chord is placed in its instrument's register and
    ///     plays on it; and a list in the ending itself is not applied, as the final chord plays what the song ends on.
    /// </summary>
    [Test]
    public async Task APointInTheLastAppearance_PlaysAndVoicesTheFinalChord()
    {
        var ended = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 24), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.With("rock", GenreChoices.Ending, ("ringOut", 1)))))))
        {
            var last = song.Map.Sections.Length - 1;
            TimelineItem<RealizedNote>[] Final(CorpusSong of) => [..NotesOf(of, TrackRole.Chords).Where(x => x.Position >= of.Map.Ending.Start - 1e-9 && Sounds(x))];
            if (song.Map.Ending.Duration < 1e-9 || Final(song).Length == 0 || song.Map.Sections[last].BarCount < 3)
                continue;
            var track = song.Song.Track(TrackRole.Chords);
            var given = With(song, Choose(song, last, TrackRole.Chords, $"1:1:{Option(Organ)} 3:1:{Option(Strings)}"),
                new Set(default, "lane.instrument.chords", $"1:1:{Option(Flute)}", null) { Bracket = Bracket.Ending });
            foreach (var note in Final(given))
            {
                await Assert.That(ProgramOf(given, track, note)).IsEqualTo(Strings).Because($"seed {song.Seed}");
                var on = note.Value.State.GetStateValue(CompositionStateKinds.Instrument);
                await Assert.That((on.Depth, on.Value.Program)).IsEqualTo((StateDepths.SectionTrack, Strings)).Because($"seed {song.Seed}");
                await Assert.That(note.Value.Pitches.Min()).IsGreaterThanOrEqualTo(InstrumentRanges.Of(Strings).Low).Because($"seed {song.Seed}");
            }
            // told in the list of the ending, beside a first point whose bars strike no chord
            await Assert.That(Left(given)).Contains("the final chord plays the instrument the song ends on").Because($"seed {song.Seed}");
            ended++;
        }
        await Assert.That(ended).IsGreaterThan(3);
    }

    /// <summary>The riff's twin plays the riff's points in its own notes' place, and a note in a pointed part's sound the instrument that part plays the note it copies on.</summary>
    [Test]
    public async Task TheRiffsTwin_FollowsTheRiffsPoints()
    {
        var twins = 0;
        var overrides = new SongOverrides(Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.Riff, true).Add(TrackRole.RiffTwin, true));
        foreach (var (song, index) in Playing(TrackRole.Riff, 6, 64, overrides, suits: (x, i) => NotesOf(x, TrackRole.RiffTwin).Any(n => n.IsWithin(Bar(x, i, 3), Bar(x, i, 5)))))
        {
            var given = With(song, Choose(song, index, TrackRole.Riff, $"3:1:{Option(Organ)} 5:1:own"));
            var (from, to, twin) = (Bar(song, index, 3), Bar(song, index, 5), song.Song.Track(TrackRole.RiffTwin));
            foreach (var note in NotesOf(given, twin).Where(x => Sounds(x) && song.Map.PlayingAt(x.Position)?.Index == index && State(x, CompositionStateKinds.Picked) <= 1))
                await Assert.That(ProgramOf(given, twin, note) == Organ).IsEqualTo(note.IsWithin(from, to)).Because($"seed {song.Seed}, at {note.Position}");
            twins++;
        }
        await Assert.That(twins).IsGreaterThan(1);
    }

    /// <summary>
    ///     A chord sounding over a point's place rings on: struck before it, it keeps its length and the instrument it was struck
    ///     on, no program change sent under it, and the next one struck plays the point's.
    /// </summary>
    [Test]
    public async Task ANoteSoundingOverAPointsPlace_RingsOnInItsInstrument_TheNextStruckChanging()
    {
        var rung = 0;
        foreach (var (song, index) in Playing(TrackRole.Chords, 64, 128, suits: (x, i) => NotesOf(x, TrackRole.Chords).Any(n => n.Value.Duration >= 1.5 && n.IsWithin(Bar(x, i, 2), Bar(x, i, 4)))))
        {
            var (span, track, swing) = (song.Map.Sections[index], song.Song.Track(TrackRole.Chords), Render.GetSwing(song.Song));
            // a chord of two beats or more struck on a beat of the second or the third bar, the point a beat after it
            var over = NotesOf(song, track).FirstOrDefault(x => Sounds(x) && x.Value.Duration >= 1.5 && x.IsWithin(Bar(song, index, 2), Bar(song, index, 4)) && Math.Abs(x.Position - Math.Round(x.Position)) < 1e-9
                                                                && x.Position - span.Start - span.Meter.BarDuration * span.BarOf(x.Position) + 1 < span.Meter.BarDuration - 1e-9
                                                                && NotesOf(song, track).Any(n => n.Position > x.Position + 1 && n.IsWithin(span.Start, span.End)));
            if (over is not { Value: not null })
                continue;
            var beat = over.Position - Bar(song, index, span.BarOf(over.Position) + 1) + 2;
            var given = With(song, Choose(song, index, TrackRole.Chords, $"{span.BarOf(over.Position) + 1}:{beat.ToString(System.Globalization.CultureInfo.InvariantCulture)}:{Option(Organ)}"));
            var (at, notes, rendered) = (over.Position + 1, NotesOf(given, track), Rendered(given, TrackRole.Chords));
            var held = notes.Single(x => x.Position == over.Position);
            await Assert.That((held.Value.Duration, ProgramOf(given, track, held))).IsEqualTo((over.Value.Duration, ProgramOf(song, track, over))).Because($"seed {song.Seed}");
            var next = notes.First(x => x.Position >= at - 1e-9 && Sounds(x));
            await Assert.That(ProgramOf(given, track, next)).IsEqualTo(Organ).Because($"seed {song.Seed}");
            await Assert.That(rendered.ProgramChanges.Any(x => x.Position > swing.Apply(over.Position) + 1e-9 && x.Position < swing.Apply(next.Position) - 1e-9)).IsFalse().Because($"seed {song.Seed}");
            await Assert.That((Sounding(rendered, swing.Apply(at) - 1e-3), Sounding(rendered, swing.Apply(next.Position)))).IsEqualTo((ProgramOf(song, track, over), Organ)).Because($"seed {song.Seed}");
            rung++;
        }
        Console.WriteLine($"{rung} chords ringing over the point");
        await Assert.That(rung).IsGreaterThan(2);
    }

    /// <summary>
    ///     A value set and a list both given: the value is what the appearance plays before the list's first point and from one of
    ///     its own, and the list's from each point on, from 1:1 the whole of it, told on the value's set, its record the list's; and
    ///     an appearance's own list plays in place of its section's for every appearance, which the others play.
    /// </summary>
    [Test]
    public async Task AListWinsOverTheValueSet_AndAnAppearancesOwnOverEveryAppearances()
    {
        var (won, every) = (0, 0);
        foreach (var (song, index) in Playing(TrackRole.Chords, 8, 64, strikes: [1, 2, 3], suits: (x, i) => x.Map.Plays.Where(p => p.Index == i).All(p => NotesOf(x, TrackRole.Chords).All(n => !n.IsWithin(p.Span.Start, p.Span.End) || State(n, CompositionStateKinds.LineSolo) == 0))))
        {
            var track = song.Song.Track(TrackRole.Chords);
            var valued = Instrument(song, index, TrackRole.Chords, Piano);
            var set = With(song, valued);
            if (Used(set, index, SongSets.Instruments[TrackRole.Chords]).Option != Option(Piano))
                continue;
            int[] In(CorpusSong of, int at, int bar) =>
                [..NotesOf(of, track).Where(x => Sounds(x) && State(x, CompositionStateKinds.LineSolo) == 0 && x.IsWithin(Bar(song, at, bar), Bar(song, at, bar + 1))).Select(x => ProgramOf(of, track, x)).Distinct()];
            string[] Rules(CorpusSong of) => [..of.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Choice == valued.Choice).Select(x => x.Rule)];

            var both = With(set, Choose(song, index, TrackRole.Chords, $"1:1:{Option(Organ)} 3:1:own"));
            string Bars(CorpusSong of, params int[] bars) => string.Join(" ", bars.Select(bar => string.Join(",", In(of, index, bar))));
            await Assert.That(Bars(both, 1, 2, 3)).IsEqualTo($"{Organ} {Organ} {Piano}").Because($"seed {song.Seed}");
            await Assert.That(Rules(both)).IsEquivalentTo([$"its points play the {GeneralMidi.Programs[Organ].ToLowerInvariant()} from its start"]).Because($"seed {song.Seed}");
            await Assert.That(Used(both, index, SongSets.Instruments[TrackRole.Chords]).Option).IsEqualTo(Option(Organ)).Because($"seed {song.Seed}");
            // and the set it hides recorded as the appearance's own
            await Assert.That(Recorded(both, index, SongSets.Instruments[TrackRole.Chords]).Own?.Option).IsEqualTo(Option(Piano)).Because($"seed {song.Seed}");
            var later = With(set, Choose(song, index, TrackRole.Chords, $"2:1:{Option(Organ)}"));
            await Assert.That(Recorded(later, index, SongSets.Instruments[TrackRole.Chords]).Own).IsNull().Because($"seed {song.Seed}");
            await Assert.That(Bars(later, 1, 2)).IsEqualTo($"{Piano} {Organ}").Because($"seed {song.Seed}");
            await Assert.That(Rules(later)).IsEmpty().Because($"seed {song.Seed}");
            await Assert.That(Used(later, index, SongSets.Instruments[TrackRole.Chords]).Option).IsEqualTo(Option(Piano)).Because($"seed {song.Seed}");
            won++;

            // the section's list in its other appearances, the one's own in place of it
            var others = Enumerable.Range(0, song.Map.Sections.Length).Where(i => i != index && song.Map.Sections[i].SectionId == song.Map.Sections[index].SectionId && In(song, i, 2).Length > 0).ToArray();
            var lists = With(song, Choose(song, index, TrackRole.Chords, $"2:1:{Option(Organ)}", false), Choose(song, index, TrackRole.Chords, $"2:1:{Option(Strings)}"));
            await Assert.That(In(lists, index, 2)).IsEquivalentTo([Strings]).Because($"seed {song.Seed}");
            foreach (var other in others)
            {
                await Assert.That(In(lists, other, 2)).IsEquivalentTo([Organ]).Because($"seed {song.Seed}, appearance {other}");
                every++;
            }
        }
        await Assert.That(won).IsGreaterThan(2);
        await Assert.That(every).IsGreaterThan(2);
    }

    /// <summary>
    ///     A list's points past the appearance's end or its bar's, a list on a part that plays no note there, and a point naming an
    ///     instrument whose stretch strikes none before the next, are not applied, with why, the points that fit playing; and a list in the intro of any kind is not.
    /// </summary>
    [Test]
    public async Task WhatOfAListPlaysNowhere_IsNotApplied_WithWhy()
    {
        var (past, resting, late, silent) = (0, 0, 0, 0);
        var intros = new HashSet<string>();
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset).Where(x => !x.Absent.Contains(TrackRole.Chords)))
        {
            var track = song.Song.Track(TrackRole.Chords);
            var intro = Left(With(song, new Set(default, "lane.instrument.chords", $"1:1:{Option(Organ)}", null) { Bracket = Bracket.Intro })).Single();
            await Assert.That(intro).IsEqualTo(song.Map.Intro.Kind switch
            {
                IntroKind.Entries => "the intro plays as the first section: its points are its",
                _ when song.Map.Origin < 1e-9 => "the song has no intro now",
                IntroKind.Hook => "the hook intro plays its chorus's",
                _ => "the count-in plays the drums alone"
            }).Because($"seed {song.Seed}");
            intros.Add(intro);
            for (var index = 0; index < song.Map.Sections.Length && (past < 4 || resting < 4 || late < 4); index++)
            {
                var span = song.Map.Sections[index];
                var notes = NotesOf(song, track).Where(x => song.Map.PlayingAt(x.Position)?.Index == index).ToArray();
                if (notes.Length == 0)
                {
                    await Assert.That(Left(With(song, Choose(song, index, TrackRole.Chords, $"1:1:{Option(Organ)}"))).Single()).StartsWith("the chords play no note in").Because($"seed {song.Seed}");
                    resting++;
                }
                else if (notes.All(Sounds) && past < 4)
                {
                    var given = With(song, Choose(song, index, TrackRole.Chords, $"1:1:{Option(Organ)} {span.BarCount + 1}:1:{Option(Flute)} 1:{1 + span.Meter.BarDuration}:{Option(Flute)}"));
                    await Assert.That(Left(given).Single()).Contains("1 of 3 points past its bar's end in").And.Contains("; 1 of 3 points past ").Because($"seed {song.Seed}");
                    await Assert.That(given.Song.Edits!.NotApplied.Single(x => x.Choice == "lane.instrument.chords").Points).IsEqualTo(2);
                    await Assert.That(NotesOf(given, track).Where(x => song.Map.PlayingAt(x.Position)?.Index == index).All(x => ProgramOf(given, track, x) == Organ)).IsTrue().Because($"seed {song.Seed}");
                    past++;
                }
                if (notes.Length > 0 && index < song.Map.Sections.Length - 1 && notes[^1].Position < span.LastBar - 1e-9)
                {
                    await Assert.That(Left(With(song, Choose(song, index, TrackRole.Chords, $"{span.BarCount}:1:{Option(Organ)}"))).Single()).StartsWith("1 of 1 points where the chords strike no note before the next in ").Because($"seed {song.Seed}");
                    late++;
                    // and one of two, the first between two chords struck
                    var gap = notes.Zip(notes.Skip(1)).FirstOrDefault(x => x.First.IsWithin(span.Start, span.End) && x.First.Position == Math.Floor(x.First.Position) && x.Second.Position - x.First.Position >= 1.5 && x.Second.IsWithin(span.Start, span.End)
                                                                      && span.BarOf(x.First.Position + 1) == span.BarOf(x.First.Position));
                    if (gap.First is { Value: not null } && gap.Second.Position is var next && notes.All(Sounds) && Math.Abs(next * 4 - Math.Round(next * 4)) < 1e-9)
                    {
                        string Place(double at) => FormattableString.Invariant($"{span.BarOf(at) + 1}:{Math.Round(at - span.Start - span.BarOf(at) * span.Meter.BarDuration + 1, 6)}");
                        var given = With(song, Choose(song, index, TrackRole.Chords, $"{Place(gap.First.Position + 1)}:{Option(Organ)} {Place(next)}:{Option(Flute)}"));
                        await Assert.That(Left(given).Single()).StartsWith("1 of 2 points where the chords strike no note before the next in ").Because($"seed {song.Seed}");
                        await Assert.That(given.Song.Edits!.NotApplied.Single(x => x.Choice == "lane.instrument.chords").Points).IsEqualTo(1);
                        silent++;
                    }
                }
            }
        }
        Console.WriteLine($"{past} past the end, {resting} resting, {late} with none from the point on, {silent} points between two chords; {string.Join("; ", intros)}");
        await Assert.That(past).IsGreaterThan(0);
        await Assert.That(resting + late).IsGreaterThan(0);
    }

    /// <summary>
    ///     A list for every appearance of a section that rests its chords in some and plays them in others, on the instrument and on
    ///     a lane of numbers alike: each reason said of the appearance it is of, by its place, and of the whole list there; and none
    ///     of its points counted as left out, as they play in the others, where an own list the same appearance leaves out counts all.
    ///     And the points of two instruments, one never struck, each told by its place alone.
    /// </summary>
    [Test]
    public async Task WhatAListLeavesOut_IsSaidOfItsAppearanceAndItsPoints_AndNotOfThoseThatPlay()
    {
        var (some, silent) = (0, 0);
        foreach (var song in TestCorpus.Stream(96).Select(TestCorpus.Unset).Where(x => !x.Absent.Contains(TrackRole.Chords)))
        {
            var notes = NotesOf(song, TrackRole.Chords);
            bool Plays(int index) => notes.Any(x => song.Map.PlayingAt(x.Position)?.Index == index);
            var all = Enumerable.Range(0, song.Map.Sections.Length).ToArray();
            NotApplied Of(CorpusSong given, string choice) => given.Song.Edits!.NotApplied.Single(x => x.Choice == choice);
            if (some < 6 && all.GroupBy(x => song.Map.Sections[x].SectionId).FirstOrDefault(x => x.Any(Plays) && x.Any(i => !Plays(i))) is { } section)
            {
                int[] resting = [..section.Where(x => !Plays(x))];
                var given = With(song, Choose(song, section.First(), TrackRole.Chords, $"1:1:{Option(Organ)}", false), List(song, section.First(), "reverb.chords", "1:1:+10", false));
                foreach (var choice in new[] { "lane.instrument.chords", "lane.reverb.chords" })
                {
                    var left = Of(given, choice);
                    await Assert.That(left.Points).IsEqualTo(0).Because($"seed {song.Seed}, {choice}");
                    await Assert.That(left.At!.Value.Select(x => x.Appearance)).IsEquivalentTo(resting.Select(x => (int?)x)).Because($"seed {song.Seed}, {choice}");
                    await Assert.That(left.At!.Value.All(x => x.Points is null)).IsTrue().Because($"seed {song.Seed}, {choice}");
                    await Assert.That(string.Join("; ", left.At!.Value.Select(x => x.Reason).Distinct())).IsEqualTo(left.Reason);
                }
                await Assert.That(Of(With(song, Choose(song, resting[0], TrackRole.Chords, $"1:1:{Option(Organ)}")), "lane.instrument.chords").Points).IsEqualTo(1);
                some++;
            }
            // a point past the end beside one that plays
            if (silent < 4 && all.FirstOrDefault(x => notes.Any(n => Sounds(n) && n.IsWithin(song.Map.Sections[x].Start, song.Map.Sections[x].End)), -1) is >= 0 and var index)
            {
                var past = new PointPlace(song.Map.Sections[index].BarCount + 1, 1);
                var left = Of(With(song, Choose(song, index, TrackRole.Chords, $"1:1:{Option(Organ)} {past.Bar}:1:{Option(Flute)}")), "lane.instrument.chords");
                var at = left.At!.Value.Single(x => x.Reason.Contains(" points past "));
                await Assert.That((at.Appearance, at.Points!.Value.Single())).IsEqualTo((index, past)).Because($"seed {song.Seed}");
                silent++;
            }
        }
        await Assert.That(some).IsGreaterThan(1);
        await Assert.That(silent).IsEqualTo(4);
    }

    /// <summary>
    ///     The bass under a driven riff asks the riff's instrument where each phrase starts: in an appearance whose riff is set a
    ///     driven guitar, its bass left nothing of its own but its first phrase, the stage gives it the riff in the phrases that
    ///     start on the guitar, and nothing in the one that starts on the organ a point gives the riff.
    /// </summary>
    [Test]
    public async Task ABassUnderADrivenRiff_AsksItsInstrumentWhereEachPhraseStarts()
    {
        var (played, silent) = (0, 0);
        foreach (var (song, index) in Playing(TrackRole.Riff, 16, 192, strikes: [1], suits: (x, i) => x.Map.Sections[i].Phrases.Count() >= 3 && NotesOf(x, TrackRole.Bass).Any(n => n.IsWithin(Bar(x, i, 1), Bar(x, i, 2)))))
        {
            var span = song.Map.Sections[index];
            Span[] phrases = [..span.Phrases];
            var given = With(song, Instrument(song, index, TrackRole.Riff, Distortion),
                Choose(song, index, TrackRole.Riff, $"{span.BarOf(phrases[1].Start) + 1}:1:{Option(Organ)} {span.BarOf(phrases[2].Start) + 1}:1:own"));
            SongDraft? chosen = null;
            SongGenerator.GenerateSong(given.SongSeed, given.Overrides, ImmutableHashSet<string>.Empty, (stage, draft) => chosen = stage == "Instrument choices" ? draft : chosen, CancellationToken.None);
            var decisions = SongDecisions.Draw(given.SongSeed, given.Overrides, false, CancellationToken.None);
            var (riff, bass) = (given.Song.Track(TrackRole.Riff), given.Song.Track(TrackRole.Bass));
            if (decisions.Sections[index].TwinLead || !decisions.Sections[index].PhraseSilent.All(x => !x.Contains(TrackRole.Bass)))
                continue;
            var left = chosen! with
            {
                Timeline = chosen.Timeline.MapTrackEvents(new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>>
                    { [bass] = notes => EventTimeline.Create(notes.Duration, notes.Where(x => !x.IsWithin(phrases[1].Start, span.End))) })
            };
            var filled = SongStages.BassUnderDrivenRiff(decisions, left).Timeline.TrackTimelineMap;
            foreach (var phrase in phrases.Skip(1))
            {
                double[] Onsets(int track) => [..filled[track].EventTimeline.Where(x => x.IsWithin(phrase.Start, phrase.End) && x.Value.GetStateValue(CompositionStateKinds.LineSolo) == 0).Select(x => x.Position)];
                await Assert.That(Onsets(bass)).IsEquivalentTo(phrase.Index == 1 ? [] : Onsets(riff), CollectionOrdering.Matching).Because($"seed {song.Seed}, phrase at {phrase.Start}");
                (played, silent) = (played + (phrase.Index != 1 && Onsets(riff).Length > 0 ? 1 : 0), silent + (phrase.Index == 1 && Onsets(riff).Length > 0 ? 1 : 0));
            }
        }
        Console.WriteLine($"{played} phrases on the guitar played, {silent} on the organ not");
        await Assert.That(played).IsGreaterThan(0);
        await Assert.That(silent).IsGreaterThan(0);
    }

    /// <summary>Pop songs whose last return sings its melody an octave up, with the last of its appearances, one of four bars or more.</summary>
    private static IEnumerable<(CorpusSong Song, int Index)> Raised(int count, Genre? genre = null) =>
        TestCorpus.Streamed(Enumerable.Range(0, 160), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: genre ?? GenrePresets.With("pop", GenreChoices.LouderForms, ("melody", 1))))))
            .Where(x => !x.Absent.Contains(TrackRole.Melody)).Select(x => (Song: x, Returns: Returns(x)))
            .Where(x => x.Returns.Length > 0 && x.Returns.All(r => r.Raised) && x.Song.Map.Sections[x.Returns[^1].Index].BarCount >= 5).Select(x => (x.Song, x.Returns[^1].Index)).Take(count);

    private static (int Index, bool Raised)[] Returns(CorpusSong song) => [..song.Trace.Where(x => x.Point == TracePoints.OctaveUp).Select(x => ((int Index, bool Raised))x.Value!)];

    /// <summary>
    ///     A last return whose melody sings an octave up is raised around a point that gives the melody another instrument, whose
    ///     notes alone are sung as written; a point at its last beat leaves every note before it, and
    ///     one on the melody's own instrument, where it is raised still.
    /// </summary>
    [Test]
    public async Task ARaisedReturn_IsRaisedAroundAPoint_WhoseNotesAreSungAsWritten()
    {
        var (raised, written) = (0, 0);
        const int violin = 40;
        foreach (var (song, index) in Raised(8))
        {
            var melody = song.Song.Track(TrackRole.Melody);
            var own = ((PitchInstrumentTrack)song.Song.TrackDefinitions[melody]).InstrumentCode;
            var (from, to) = (Bar(song, index, 3), Bar(song, index, 5));
            var other = own == violin ? Flute : violin;
            int RaiseOf(TimelineItem<RealizedNote> note) => State(note, CompositionStateKinds.LineRaise);
            foreach (var (points, start, end) in new[] { ($"3:1:{Option(other)} 5:1:own", from, to), ($"{song.Map.Sections[index].BarCount}:{song.Map.Sections[index].Meter.BarDuration.ToString(System.Globalization.CultureInfo.InvariantCulture)}:{Option(other)}",
                         song.Map.Sections[index].End - 1, double.MaxValue), ($"3:1:{Option(own)}", 0, 0) })
            {
                var given = With(song, Choose(song, index, TrackRole.Melody, points));
                await Assert.That(Returns(given)).IsEquivalentTo(Returns(song)).Because($"seed {song.Seed}, {points}");
                var (was, now) = (NotesOf(song, melody), NotesOf(given, melody));
                await Assert.That(now.Length).IsEqualTo(was.Length).Because($"seed {song.Seed}, {points}");
                foreach (var (before, note) in was.Zip(now).Where(x => State(x.First, CompositionStateKinds.LineSolo) == 0))
                {
                    var pointed = note.IsWithin(start, end);
                    await Assert.That(RaiseOf(note)).IsEqualTo(pointed ? 0 : RaiseOf(before)).Because($"seed {song.Seed}, {points} at {note.Position}");
                    if (!pointed)
                        await Assert.That(string.Join(",", note.Value.Pitches)).IsEqualTo(string.Join(",", before.Value.Pitches)).Because($"seed {song.Seed}, {points} at {note.Position}");
                    written += pointed && RaiseOf(before) > 0 ? 1 : 0;
                }
            }
            raised++;
        }
        Console.WriteLine($"{raised} returns raised, {written} of their notes sung as written");
        await Assert.That(raised).IsGreaterThan(1);
        await Assert.That(written).IsGreaterThan(8);
    }

    /// <summary>A copy of a raised melody, an echo's or a unison's, goes up with the note it copies: over a point's stretch where its source is sung as written, it plays as written too, and around it raised.</summary>
    [Test]
    public async Task ACopyOfARaisedMelody_GoesWithItsSourcesNotes()
    {
        var (around, over) = (0, 0);
        foreach (var (song, index) in new[] { "channelEcho", "unison" }.SelectMany(option => Raised(6, GenrePresets.With("pop", (GenreChoices.LouderForms, [("melody", 1)]), (GenreChoices.Doubling, [(option, 1)])))))
        {
            // the plan of the melody's copies there, each its delay after it
            ImmutableArray<DoubledLine> copies = [];
            SongGenerator.GenerateSong(song.SongSeed, song.Overrides, ImmutableHashSet<string>.Empty, (_, draft) => copies = draft.Doublings, CancellationToken.None);
            foreach (var copy in copies.Where(x => x.Index == index && x.Unison.IsSet && LineDoubling.Pairs[x.Pair].Source == TrackRole.Melody))
            {
                var given = With(song, Choose(song, index, TrackRole.Melody, $"3:1:{Option(Flute)} 5:1:own"));
                foreach (var note in NotesOf(given, copy.Target).Where(x => copy.Span.IsWithin(x.Position) && State(x, CompositionStateKinds.Doubled) == (int)TrackRole.Melody + 1))
                {
                    var written = Bar(song, index, 3) - 1e-9 <= copy.Copies(note.Position) && copy.Copies(note.Position) < Bar(song, index, 5) - 1e-9;
                    await Assert.That(State(note, CompositionStateKinds.LineRaise)).IsEqualTo(written ? 0 : 1).Because($"seed {song.Seed}, {copy.Target} at {note.Position}");
                    (around, over) = (around + (written ? 0 : 1), over + (written ? 1 : 0));
                }
            }
        }
        Console.WriteLine($"{over} copies as written, {around} raised");
        await Assert.That(over).IsGreaterThan(0);
        await Assert.That(around).IsGreaterThan(0);
    }

    /// <summary>An intro of entries' window plays the first section's points as it plays its bars, and a hook intro its chorus's.</summary>
    [Test]
    [Arguments("entries")]
    [Arguments("hook")]
    public async Task AnIntroThatPlaysAsASection_PlaysItsPoints(string kind)
    {
        var windowed = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 48), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.With("trap", GenreChoices.Intro, (kind, 1)))))))
        {
            if (song.Absent.Contains(TrackRole.Chords) || song.Map.Origin < 1e-9 || song.Map.PlayingAt(0) is not { } intro)
                continue;
            var track = song.Song.Track(TrackRole.Chords);
            var (length, bar) = (Math.Min(intro.Span.Duration, intro.Source.Duration), intro.Source.Meter.BarDuration);
            var given = With(song, Choose(song, intro.Index, TrackRole.Chords, $"1:1:{Option(Organ)} 2:1:{Option(Strings)}"));
            var notes = NotesOf(given, track).Where(x => Sounds(x) && x.Position < length - 1e-9).ToArray();
            foreach (var note in notes)
                await Assert.That(ProgramOf(given, track, note)).IsEqualTo(note.Position < bar - 1e-9 ? Organ : Strings).Because($"seed {song.Seed}, at {note.Position}");
            windowed += notes.Length > 0 && notes[^1].Position >= bar ? 1 : 0;
            if (windowed == 4)
                break;
        }
        await Assert.That(windowed).IsGreaterThan(0);
    }

    /// <summary>
    ///     A rule: the song's insertion effect is drawn by the instruments its parts are planned, so that a point giving the part it
    ///     is on an instrument it does not suit, or any part one it does, leaves it, as it leaves every choice of the whole song's.
    /// </summary>
    [Test]
    public async Task APoint_LeavesTheSongsInsertionEffect()
    {
        var inserted = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 96), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("funk"))))))
        {
            if (song.Song.Draws!.Insertion is not { } insertion)
                continue;
            var index = Enumerable.Range(0, song.Map.Sections.Length).FirstOrDefault(i => NotesOf(song, insertion.Part).Any(x => song.Map.PlayingAt(x.Position)?.Index == i), -1);
            var given = With(song, Choose(song, index, insertion.Part, $"1:1:{Option(Flute)}"));
            await Assert.That(NotesOf(given, insertion.Part).Any(x => ProgramOf(given, song.Song.Track(insertion.Part), x) == Flute)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(given.Song.Draws!.Insertion).IsEqualTo(insertion).Because($"seed {song.Seed}");
            if (++inserted == 6)
                break;
        }
        await Assert.That(inserted).IsGreaterThan(1);
    }

    /// <summary>
    ///     The span rule of one list, from bar 3 to bar 5 of an appearance, as the notes play it: every other part as it was, whole,
    ///     but the notes that copy the part's, its twin's, a doubling's and those in its sound, over the stretch and a phrase after
    ///     it, a later copy's, and the bass under a riff there; the part itself outside the stretch as it was, a line's pitches too, but a chords part's
    ///     pitches, a note picked on from inside it and a phrase's pinch left out; and every choice of the whole song's as it was, but that a part's own
    ///     carried echo, which a stacked note does not play, is heard on single notes of the stretch where the song played none.
    /// </summary>
    /// <returns>How many of the part's notes outside the stretch are placed otherwise, of how many.</returns>
    private static async Task<(int Revoiced, int Notes)> SpanRule(CorpusSong song, int index, TrackRole part, int program)
    {
        var given = With(song, Choose(song, index, part, $"3:1:{Option(program)} 5:1:own"));
        var because = $"seed {song.Seed}, {part} on {GeneralMidi.Programs[program]} in appearance {index}";
        var (phrase, source) = (song.Map.Sections[index].Meter.PhraseDuration, song.Map.Sections[index].Start);
        // the stretch, wherever the song plays the appearance, an intro made of it too
        (double From, double To)[] stretches = [..song.Map.Plays.Where(x => x.Index == index && !x.IsEnding).Select(x => (x.Span.Start + Bar(song, index, 3) - source, x.Span.Start + Bar(song, index, 5) - source))];
        bool Inside(double at, double after = 0) => stretches.Any(x => at >= x.From - 1e-9 && at < x.To + after - 1e-9);
        var (wide, again) = (SongWide(song), SongWide(given));
        if (song.Rendered.Echo is null && given.Rendered.Echo is not null)
        {
            await Assert.That(given.Song.Notes!.All(x => x.Value.All(n => State(n, CompositionStateKinds.Echo) == 0 || song.Song.TrackDefinitions[x.Key].Role.Source() == part && Inside(n.Position)))).IsTrue().Because(because);
            wide.Remove("echo");
        }
        await Assert.That(wide.Where(x => again.GetValueOrDefault(x.Key) != x.Value).Select(x => $"{x.Key}: {x.Value} -> {again.GetValueOrDefault(x.Key)}")).IsEmpty().Because(because);
        foreach (var track in song.Song.Notes!.Keys.Union(given.Song.Notes!.Keys))
        {
            var role = song.Song.TrackDefinitions[track].Role;
            var isParts = role.Source() == part;
            // a line placed as it was, a chord led on from the one before it otherwise; its last note before the stretch as long as
            // its next lets it ring
            var pitched = !isParts || part is not (TrackRole.Chords or TrackRole.Pad or TrackRole.Rhythm);
            // a guitar's one pinch a phrase, which it takes on another held note where the stretch gives up the one it took, or strikes
            // fewer notes in the beat after it
            var pinched = song.Song.Notes!.GetValueOrDefault(track, given.Song.Notes![track]).Concat(given.Song.Notes!.GetValueOrDefault(track, song.Song.Notes![track]))
                .Where(x => State(x, CompositionStateKinds.Pinch) > 0).Select(x => x.Position).ToHashSet();
            // and a note pushed ahead of the stretch, placed in its instrument's register, which it plays before
            var pushed = given.Song.Notes!.GetValueOrDefault(track)?.Where(x => isParts && Inside(x.Position + Pushes.Early) && x.Value.State.GetStateValue(CompositionStateKinds.Instrument).Depth == StateDepths.SectionTrack)
                .Select(x => x.Position).ToHashSet() ?? [];
            bool Compared(TimelineItem<RealizedNote> x) => isParts
                ? !Inside(x.Position) && !pushed.Contains(x.Position) && !(State(x, CompositionStateKinds.Picked) > 1 && Inside(x.Position, phrase)) && !(pinched.Contains(x.Position) && (Inside(x.Position, phrase) || Inside(x.Position + 1)))
                : !((State(x, CompositionStateKinds.Doubled) == (int)part + 1 || State(x, CompositionStateKinds.SoundsAs) == (int)part + 1) && Inside(x.Position, phrase));
            string[] Of(CorpusSong of) => [..NotesOf(of, track).Where(Compared).Select(x => Written(of, track, x, pitched, !isParts))];
            var (was, now) = (Of(song), Of(given));
            await Assert.That(was.Except(now).Take(2).Concat(now.Except(was).Take(2))).IsEmpty().Because($"{because}, the {role}");
        }
        var pitches = NotesOf(given, part).ToLookup(x => x.Position, x => string.Join(",", x.Value.Pitches));
        var outside = NotesOf(song, part).Where(x => !Inside(x.Position) && pitches.Contains(x.Position)).ToArray();
        return (outside.Count(x => !pitches[x.Position].Contains(string.Join(",", x.Value.Pitches))), outside.Length);
    }

    /// <summary>A rule: a choice point changes nothing but its part, in its stretch (<see cref="SpanRule" />), on four songs a part, and the melody's in two raised returns, each on an instrument of one note at a time and a driven guitar.</summary>
    [Test]
    [MethodDataSource(nameof(Pointed))]
    public async Task AChoicePoint_ChangesNothingButItsPart_InItsStretch(TrackRole part)
    {
        var songs = 0;
        foreach (var (song, index) in Playing(part, 2, 64).Concat(Playing(part, 2, 64, new SongOverrides(Genre: GenrePresets.Genre("metal"))))
                     .Concat(part == TrackRole.Melody ? Raised(2) : []))
        {
            foreach (var program in new[] { Flute, Distortion })
                await SpanRule(song, index, part, program);
            songs++;
        }
        await Assert.That(songs).IsGreaterThan(2);
    }

    /// <summary>
    ///     How a choice point re-voices its part's chords outside its stretch, an explicit report over the first 64 songs whose
    ///     chords play there: the share of the chords' notes outside it placed otherwise, as voices are led for each instrument's
    ///     range along the whole song, on the organ, the strings, the piano and a clean guitar, and how far the chords and the
    ///     melody leap at the stretch's start, beside the same place without it; the span rule held on each.
    /// </summary>
    [Test]
    [Explicit]
    public async Task RevoicingReport()
    {
        foreach (var part in new[] { TrackRole.Chords, TrackRole.Melody })
            foreach (var program in new[] { Organ, Strings, Piano, CleanGuitar, Flute })
            {
                var (songs, some, revoiced, notes) = (0, 0, 0, 0);
                var leaps = new List<(double Was, double Now)>();
                foreach (var (song, index) in Playing(part, 64, 160))
                {
                    var (otherwise, of) = await SpanRule(song, index, part, program);
                    (songs, some, revoiced, notes) = (songs + 1, some + (otherwise > 0 ? 1 : 0), revoiced + otherwise, notes + of);
                    // from the middle of the last note before the stretch to the first in it
                    double? Leap(CorpusSong of)
                    {
                        var (played, from) = (NotesOf(of, part), Bar(song, index, 3));
                        var (before, first) = (played.LastOrDefault(x => x.Position < from - 1e-9), played.FirstOrDefault(x => x.Position >= from - 1e-9));
                        return before is { Value: not null } && first is { Value: not null } ? Math.Abs(first.Value.Pitches.Average() - before.Value.Pitches.Average()) : null;
                    }
                    if (Leap(song) is { } was && Leap(With(song, Choose(song, index, part, $"3:1:{Option(program)} 5:1:own"))) is { } now)
                        leaps.Add((was, now));
                }
                double Median(IEnumerable<double> values) => values.Order().ElementAt(leaps.Count / 2);
                Console.WriteLine($"{part} on the {GeneralMidi.Programs[program]}: {songs} songs, {revoiced} of {notes} notes outside the stretch placed otherwise ({(double)revoiced / notes:P2}), in {some} songs; "
                                  + $"the leap at its start a median {Median(leaps.Select(x => x.Was)):F1} semitones without it, {Median(leaps.Select(x => x.Now)):F1} with it, over an octave in {leaps.Count(x => x.Was > 12)} and {leaps.Count(x => x.Now > 12)}");
            }
    }

    /// <summary>
    ///     The edited songs' lists of choices (<see cref="FormEdits.DrawChoices" />), drawn from streams of their own: how many of 64
    ///     songs edited from the plain song are drawn, the share applied and why the rest are not, the measure printed, its bound
    ///     wide; and every other set drawn as it is without them.
    /// </summary>
    [Test]
    public async Task TheEditedSongsLists_AreMostlyApplied()
    {
        var measured = TestCorpus.Measure(128, song =>
        {
            var plain = TestCorpus.Unedited(song.Seed, SongOverrides.None);
            var edited = TestCorpus.OfSongSeed(plain.SongSeed, FormEdits.Edit(plain.SongSeed, plain.Overrides, plain.Trace));
            var lists = edited.Overrides.Sets!.Value.Where(x => LaneEntries.OfChoice(x.Choice)?.Entry.IsChoice == true).ToArray();
            var left = edited.Song.Edits!.NotApplied.Where(x => lists.Any(l => l.Choice == x.Choice)).ToArray();
            return (song.Seed, Lists: lists.Length, Whole: left.Count(x => x.Points == null || x.Points == SongSets.CountOf(lists.First(l => l.Choice == x.Choice))), Left: left.Length,
                Why: left.Select(x => x.Reason).ToArray(), Notes: Noted(edited));
        });
        foreach (var some in new[] { 64, 128 }.Select(x => measured.Take(x).ToArray()))
            Console.WriteLine($"{some.Sum(x => x.Lists)} lists of choices drawn on {some.Count(x => x.Lists > 0)} of {some.Length} edited songs: {some.Sum(x => x.Lists - x.Left)} applied, {some.Sum(x => x.Left - x.Whole)} in part, {some.Sum(x => x.Whole)} not");
        foreach (var x in measured.Where(x => x.Why.Length + x.Notes.Length > 0))
            Console.WriteLine($"  seed {x.Seed}: {string.Join("; ", x.Why.Select(w => $"not applied: {w}").Concat(x.Notes))}");
        await Assert.That(measured.Sum(x => x.Lists)).IsGreaterThan(8);
        await Assert.That(measured.Sum(x => x.Lists - x.Whole)).IsGreaterThan(measured.Sum(x => x.Lists) / 5);
    }
}

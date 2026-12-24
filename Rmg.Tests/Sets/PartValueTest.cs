using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Sets;

/// <summary>
///     A part's rhythm, feel, figure or arpeggio set that a rule of its section plays otherwise (<see cref="SongSets.PartEntries" />),
///     recorded where the rule applies with its rule typed (<see cref="SectionValueTrace.Rule" />) and told from the record: a
///     pinned part's rhythm, a loop's bass and riff, a heavy appearance's whole chords, a drum doubling another's or on its
///     feel, a drum role no drum plays, and a figure its section lays otherwise. Each song starts as no set has it
///     (<see cref="TestCorpus.Unset" />); each rule's case made by the song given, or a section picked by what it plays.
/// </summary>
public sealed class PartValueTest
{
    // what a section recorded of a part's entry it played otherwise, by the entry's name and a setting's option, as the
    // section itself records it; none where it played it as set
    private static SectionValueTrace? RecordOf(CorpusSong song, int id, string choice, string? option) =>
        song.Trace.Where(x => x.Point == TracePoints.SectionValue && x.Section == id).Select(x => (SectionValueTrace)x.Value!)
            .SingleOrDefault(x => x.Choice == choice && x.Option == option && x.Appearance is null);

    // what the song tells of a part's entry set a section, a setting's by its option
    private static string[] Told(CorpusSong song, SectionKey key, string choice, string? option) =>
        [..song.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Choice == choice && x.Section == key.Value && x.Option == option).Select(x => x.Rule)];

    // the drums in a section's groove, by the part each plays there, as the section records each one's feel: the groove's drums
    // alone, a fill playing by its drum's own rhythm
    private static ILookup<RhythmPart, int> Groove(CorpusSong song, int id)
    {
        var parts = Enum.GetValues<RhythmPart>().ToDictionary(x => SongSets.FeelOf(x).Name);
        return song.Trace.Where(x => x.Point == TracePoints.PartFeel && x.Section == id && song.Song.TrackDefinitions[x.Track] is PercussionInstrumentTrack)
            .Select(x => (Part: parts[(((string, string))x.Value!).Item1], x.Track)).Distinct().ToLookup(x => x.Part, x => x.Track);
    }

    // whether the song has drums, not leaving them out
    private static bool HasDrums(CorpusSong song) => song.Song.Draws!.Parts.Contains(TrackRole.Drum);

    // a section's value at a point, as the section records it
    private static T? At<T>(CorpusSong song, string point, int id) => song.Trace.FirstOrDefault(x => x.Point == point && x.Section == id)?.Value is T value ? value : default;

    // a part's rhythm setting set the other way from the genre's, at its end
    private static Set Away(CorpusSong song, SectionKey key, RhythmPart part, string setting)
    {
        var inherited = song.Overrides.Genre is { } genre ? GenreRhythm.ValueOf(genre, part, setting) : 0.5;
        return new Set(key, SongSets.RhythmOf(part).Name, setting, inherited < 0.5 ? 1 : 0);
    }

    // a feel other than the one given, the first of the entry's that is not
    private static string OtherFeel(RhythmPart part, string feel) => SongSets.Settable[GenreChoices.PartFeels[part].Name].Options.First(x => x != feel);

    // a section of the song's that plays its drums' groove and its figures as drawn: not its first, no loop, no breakdown, its
    // own form, holding no instrument, its drums in the song's time and running no cycle across the bar lines
    private static int? PlainSection(CorpusSong song) => LineDeviceValueTest.FreeSection(song, id => IsPlain(song, id));

    private static bool IsPlain(CorpusSong song, int id) =>
        !LineDeviceValueTest.BreaksDown(song, id) && At<SectionFormKind>(song, TracePoints.SectionForm, id) is SectionFormKind.Own
                                                  && At<int>(song, TracePoints.TimeFeel, id) == 0
                                                  && song.PolymeterAt(IndexOf(song, id)) is null;

    // a section's first appearance, by its place among the song's sections
    private static int IndexOf(CorpusSong song, int id) => Enumerable.Range(0, song.Map.Sections.Length).First(i => song.Map.Sections[i].SectionId == id);

    /// <summary>
    ///     A part the song pins plays its genre's rhythm in every bar, whatever its section is set: a bass's speed and fullness set
    ///     away from the genre's in a free section of songs whose genre pins the bass, each recorded held at the genre's and told,
    ///     its feel set playing as set.
    /// </summary>
    [Test]
    public async Task APinnedPartsRhythm_PlaysItsGenres_Held()
    {
        var genre = GenrePresets.With("rock", GenreChoices.Pins, ("bass", 1));
        var songs = 0;
        foreach (var song in LineDeviceValueTest.SongsOf(genre, LineDeviceValueTest.PartsOf((TrackRole.Bass, true)), 16))
        {
            await Assert.That((ImmutableHashSet<RhythmPart>)song.Trace.Single(x => x.Point == TracePoints.PinnedDrums).Value!).Contains(RhythmPart.Bass).Because($"seed {song.Seed}");
            if (LineDeviceValueTest.FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = LineDeviceValueTest.FormOf(song).KeyOf(id);
            var (speed, fullness) = (Away(song, key, RhythmPart.Bass, "speed"), Away(song, key, RhythmPart.Bass, "fullness"));
            var feel = new Set(key, GenreChoices.PartFeels[RhythmPart.Bass].Name, OtherFeel(RhythmPart.Bass, Feels.NameOf(Feels.Straight)), null);
            var set = LineDeviceValueTest.With(song, speed, fullness, feel);
            foreach (var given in new[] { speed, fullness })
            {
                var because = $"seed {song.Seed}, {given.Option}";
                var value = RecordOf(set, id, given.Choice, given.Option);
                await Assert.That(value?.Rule).IsEqualTo(StageRule.Held).Because(because);
                await Assert.That(value!.Used).IsEqualTo(value.Drawn).Because(because);
                await Assert.That(Told(set, key, given.Choice, given.Option)).IsEquivalentTo(["the song pins the bass to its genre's rhythm in every section"]).Because(because);
            }
            await Assert.That(RecordOf(set, id, feel.Choice, null)).IsNull().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs set a pinned bass's rhythm");
        await Assert.That(songs).IsGreaterThan(12);
    }

    /// <summary>
    ///     A loop's bass and riff play its source's lines, in their rhythm, feel and figures, whatever the loop is set: each
    ///     song's chorus looping its verse, set its bass's and riff's speed away from the genre's and their feels and figures
    ///     other than its verse plays them, each recorded a loop's, what it plays its verse's, and told so.
    /// </summary>
    [Test]
    public async Task ALoopsBassAndRiff_PlayItsSources_Loop()
    {
        var songs = 0;
        foreach (var song in LineDeviceValueTest.SongsOf(LineDeviceValueTest.Looping, LineDeviceValueTest.Twinned, 16, form: LineDeviceValueTest.VerseChorus))
        {
            var (first, id) = (0, 1);
            await Assert.That(song.Trace.Any(x => x.Point == TracePoints.LinesFrom && x.Section == id)).IsTrue().Because($"seed {song.Seed}");
            songs++;
            var key = LineDeviceValueTest.FormOf(song).KeyOf(id);
            var roles = song.Song.TrackDefinitions.ToDictionary(x => x.Key, x => x.Value.Role);
            // the feel and the figure each plays in the verse
            string FeelOf(TrackRole part) => song.Trace.Where(x => x.Point == TracePoints.PartFeel && x.Section == first && roles.GetValueOrDefault(x.Track) == part)
                .Select(x => (((string, string))x.Value!).Item2).Single();
            var figures = (ImmutableDictionary<FigurePlayer, string>)song.Trace.Single(x => x.Point == TracePoints.Figures && x.Section == first).Value!;
            // its own rhythm where the verse lays a figure, a figure where it lays none
            string Figure(FigurePlayer player) => figures.ContainsKey(player) ? Figures.Own : player == FigurePlayer.Bass ? "eighths" : "gallop";
            Set[] sets =
            [
                ..new[] { (Part: TrackRole.Bass, Rhythm: RhythmPart.Bass, Player: FigurePlayer.Bass), (Part: TrackRole.Riff, Rhythm: RhythmPart.Riff, Player: FigurePlayer.Riff) }.SelectMany(x => new[]
                {
                    Away(song, key, x.Rhythm, "speed"),
                    new Set(key, GenreChoices.PartFeels[x.Rhythm].Name, OtherFeel(x.Rhythm, FeelOf(x.Part)), null),
                    new Set(key, GenreChoices.Figures[x.Player].Name, Figure(x.Player), null)
                })
            ];
            var set = LineDeviceValueTest.With(song, sets);
            foreach (var given in sets)
            {
                var because = $"seed {song.Seed}, {given.Choice} {given.Option}";
                var value = RecordOf(set, id, given.Choice, SongSets.Settable[given.Choice].ByOption ? given.Option : null);
                await Assert.That(value?.Rule).IsEqualTo(StageRule.Loop).Because(because);
                await Assert.That(Told(set, key, given.Choice, SongSets.Settable[given.Choice].ByOption ? given.Option : null))
                    .IsEquivalentTo(["follows the section it loops: set the first section's"]).Because(because);
            }
        }
        Console.WriteLine($"{songs} songs set a loop's bass and riff");
        await Assert.That(songs).IsEqualTo(16);
    }

    /// <summary>
    ///     A heavy appearance strikes its clean guitars' chords whole on driven guitars, whatever their arpeggio is set: in rock
    ///     songs whose sections turn their guitars heavy, a heavy appearance's section set its chords part's arpeggio on a clean
    ///     guitar, recorded held, whole, as that appearance's own, and told.
    /// </summary>
    [Test]
    public async Task AHeavyAppearancesArpeggio_StrikesWholeChords_Held()
    {
        var appearances = 0;
        var entry = SongSets.Settable[GenreChoices.PartArpeggios[TrackRole.Chords].Name];
        var up = entry.Options.First(x => x != GenreChoices.Name(nameof(ArpeggioPattern.None)));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 96),
                     seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Adding("rock", GenreChoices.LouderForms, "guitars"), Parts: LineDeviceValueTest.PartsOf((TrackRole.Chords, true))))))
        {
            var heavy = song.Trace.Single(t => t.Point == TracePoints.HeavyAppearances).Value is ImmutableArray<int> indices ? indices : [];
            // a heavy appearance whose chords part plays a clean guitar, which its form drives
            if (song.Song.TrackDefinitions.Values.OfType<PitchInstrumentTrack>().SingleOrDefault(x => x.Role == TrackRole.Chords) is not { InstrumentCode: 26 or 27 or 28 }
                || heavy.Length == 0)
                continue;
            var index = heavy[0];
            var key = LineDeviceValueTest.FormOf(song).KeyOf(song.Map.Sections[index].SectionId);
            var set = LineDeviceValueTest.With(song, new Set(key, entry.Name, up, null));
            appearances++;
            var because = $"seed {song.Seed}, appearance {index}";
            var value = set.Trace.Concat(set.VariantTrace).Where(x => x.Point == TracePoints.SectionValue).Select(x => (SectionValueTrace)x.Value!)
                .SingleOrDefault(x => x.Choice == entry.Name && x.Appearance == index);
            await Assert.That(value?.Rule).IsEqualTo(StageRule.Held).Because(because);
            await Assert.That(value!.Used.Option).IsEqualTo(GenreChoices.Name(nameof(ArpeggioPattern.None))).Because(because);
            await Assert.That(Told(set, key, entry.Name, null).Any(x => x.StartsWith("the heavy ") && x.Contains(" strikes every chord whole, the chords on "))).IsTrue().Because(because);
        }
        Console.WriteLine($"{appearances} heavy appearances set their clean chords' arpeggio");
        // 7 at the corpus's offset 0, 10 at 20806000000, of 96 songs
        await Assert.That(appearances).IsGreaterThan(2);
    }

    /// <summary>
    ///     A drum that doubles a drum of another role plays the other's rhythm and feel, and one on another's feel that feel, so
    ///     that a role whose every drum in the groove does so plays its set of neither: sections picked where every drum of a role
    ///     doubles another role's, or plays on its feel, set the role's speed and a feel other than the drum it follows plays,
    ///     recorded excluded and told by the drums.
    /// </summary>
    [Test]
    public async Task ADrumOnAnothers_PlaysNoneOfItsRolesSet_Excludes()
    {
        var (rhythms, feels) = (0, 0);
        // songs with drums, a drum role's set in one that leaves them out not applied however its percussion plays
        foreach (var song in TestCorpus.Stream(96).Select(TestCorpus.Unset).Where(HasDrums))
        {
            var form = LineDeviceValueTest.FormOf(song);
            var songRoles = song.Song.TrackDefinitions.Where(x => x.Value is PercussionInstrumentTrack)
                .ToDictionary(x => x.Key, x => (DrumRole)x.Value.StateMap.GetStateValue(CompositionStateKinds.DrumRole).Value);
            var sets = new List<(Set Set, int Id, string Drum)>();
            foreach (var id in LineDeviceValueTest.PlayedOf(song).Where(x => x != song.Map.Sections[0].SectionId && !song.Trace.Any(e => e.Point == TracePoints.LinesFrom && e.Section == x)))
            {
                var moved = At<ImmutableDictionary<int, DrumRole>>(song, TracePoints.DrumRoles, id) ?? ImmutableDictionary<int, DrumRole>.Empty;
                var doubles = At<ImmutableDictionary<int, Doubling>>(song, TracePoints.Doubles, id) ?? ImmutableDictionary<int, Doubling>.Empty;
                var leads = At<ImmutableDictionary<int, int>>(song, TracePoints.FeelLeads, id) ?? ImmutableDictionary<int, int>.Empty;
                RhythmPart PartOf(int track) => DrumRoles.PartOf(moved.TryGetValue(track, out var role) ? role : songRoles[track]);
                foreach (var drums in Groove(song, id))
                {
                    int[] tracks = [..drums.Order()];
                    if (tracks.All(x => doubles.TryGetValue(x, out var doubling) && PartOf(doubling.Lead) != drums.Key && !Pinned(song, x)))
                        sets.Add((Away(song, form.KeyOf(id), drums.Key, "speed"), id, DrumGroups.GetDrum(tracks[0]).Name.ToLowerInvariant()));
                    if (tracks.All(x => leads.TryGetValue(x, out var lead) && PartOf(lead) != drums.Key))
                    {
                        var lead = leads[tracks[0]];
                        if (song.Trace.Where(x => x.Point == TracePoints.PartFeel && x.Section == id && x.Track == lead).Select(x => (((string, string))x.Value!).Item2).FirstOrDefault() is not { } feel)
                            continue;
                        sets.Add((new Set(form.KeyOf(id), GenreChoices.PartFeels[drums.Key].Name, OtherFeel(drums.Key, feel), null), id, DrumGroups.GetDrum(tracks[0]).Name.ToLowerInvariant()));
                    }
                }
            }
            // one set of each section's at a time, so that none moves another's drums
            foreach (var (given, id, drum) in sets.DistinctBy(x => x.Id))
            {
                var set = LineDeviceValueTest.With(song, given);
                var option = SongSets.Settable[given.Choice].ByOption ? given.Option : null;
                var because = $"seed {song.Seed}, section {id}, {given.Choice} {given.Option}";
                await Assert.That(RecordOf(set, id, given.Choice, option)?.Rule).IsEqualTo(StageRule.Excludes).Because(because);
                await Assert.That(Told(set, given.Section, given.Choice, option).Any(x => x.StartsWith($"the {drum} ") && (x.Contains(" doubles the ") || x.Contains(" plays on the ")))).IsTrue().Because(because);
                (rhythms, feels) = option is null ? (rhythms, feels + 1) : (rhythms + 1, feels);
            }
        }
        Console.WriteLine($"{rhythms} rhythms and {feels} feels set a role whose drums play another's");
        await Assert.That(rhythms).IsGreaterThan(0);
        await Assert.That(feels).IsGreaterThan(0);
    }

    // whether the song pins a track's part to its genre's rhythm, as its definition holds it
    private static bool Pinned(CorpusSong song, int track) => song.Song.TrackDefinitions[track].StateMap.GetStateValue(CompositionStateKinds.Pinned) > 0;

    /// <summary>
    ///     A drum role no drum plays in a section's groove plays nothing it is set but a fill, which plays by its drum's own
    ///     rhythm: sections picked where no drum of the colour is in the groove set the colour's speed, recorded absent, nothing
    ///     played, and told.
    /// </summary>
    [Test]
    public async Task ADrumRoleNoDrumPlays_PlaysNothing_Absent()
    {
        var idle = 0;
        foreach (var song in TestCorpus.Stream(48).Select(TestCorpus.Unset).Where(HasDrums))
        {
            var songRoles = song.Song.TrackDefinitions.Where(x => x.Value is PercussionInstrumentTrack)
                .ToDictionary(x => x.Key, x => (DrumRole)x.Value.StateMap.GetStateValue(CompositionStateKinds.DrumRole).Value);
            if (songRoles.Count == 0)
                continue;
            // a section whose groove no drum of the colour plays in
            if (LineDeviceValueTest.FreeSection(song, id => !Groove(song, id).Contains(RhythmPart.Colour)) is not { } id)
                continue;
            idle++;
            var key = LineDeviceValueTest.FormOf(song).KeyOf(id);
            var speed = Away(song, key, RhythmPart.Colour, "speed");
            var set = LineDeviceValueTest.With(song, speed);
            await Assert.That(RecordOf(set, id, speed.Choice, speed.Option)?.Rule).IsEqualTo(StageRule.Absent).Because($"seed {song.Seed}, section {id}");
            await Assert.That(Told(set, key, speed.Choice, speed.Option)).IsEquivalentTo(["no drum of the colour (toms) plays in the groove here"]).Because($"seed {song.Seed}, section {id}");
        }
        Console.WriteLine($"{idle} sections with no colour set it");
        await Assert.That(idle).IsGreaterThan(4);
    }

    /// <summary>
    ///     A part's rhythm, feel, figure or arpeggio set of a part the song leaves out is not applied, its reason the part, and
    ///     neither recorded nor told otherwise: songs given no bass, no chords and no drums set each in a free section.
    /// </summary>
    [Test]
    public async Task AnAbsentPartsSet_IsNotApplied()
    {
        var songs = 0;
        var parts = LineDeviceValueTest.PartsOf((TrackRole.Bass, false), (TrackRole.Chords, false), (TrackRole.Drum, false));
        foreach (var song in LineDeviceValueTest.SongsOf(GenrePresets.Genre("rock"), parts, 16))
        {
            if (LineDeviceValueTest.FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = LineDeviceValueTest.FormOf(song).KeyOf(id);
            (Set Set, string Part)[] sets =
            [
                (Away(song, key, RhythmPart.Bass, "speed"), "bass"),
                (new Set(key, SongSets.FeelOf(RhythmPart.Bass).Name, OtherFeel(RhythmPart.Bass, Feels.NameOf(Feels.Straight)), null), "bass"),
                (new Set(key, SongSets.FigureOf(FigurePlayer.Bass).Name, "eighths", null), "bass"),
                (new Set(key, SongSets.ArpeggioOf(TrackRole.Chords)!.Name, SongSets.ArpeggioOf(TrackRole.Chords)!.Options.First(x => x != GenreChoices.Name(nameof(ArpeggioPattern.None))), null), "chords"),
                (Away(song, key, RhythmPart.Ground, "speed"), "drums"),
                (new Set(key, SongSets.FeelOf(RhythmPart.Ground).Name, OtherFeel(RhythmPart.Ground, Feels.NameOf(Feels.Straight)), null), "drums"),
                (new Set(key, SongSets.FigureOf(FigurePlayer.Ground).Name, "blast", null), "drums")
            ];
            var set = LineDeviceValueTest.With(song, [..sets.Select(x => x.Set)]);
            foreach (var (given, part) in sets)
            {
                var because = $"seed {song.Seed}, {given.Choice} {given.Option}";
                string[] reasons = [..set.Song.Edits!.NotApplied.Where(x => x.Edit == "set" && x.Choice == given.Choice && x.Section == key.Value).Select(x => x.Reason)];
                await Assert.That(reasons).IsEquivalentTo([$"the song has no {part}"]).Because(because);
                await Assert.That(set.Song.Edits!.Overridden.Any(x => x.Choice == given.Choice)).IsFalse().Because(because);
                await Assert.That(set.Trace.Concat(set.VariantTrace).Any(x => x.Point == TracePoints.SectionValue && ((SectionValueTrace)x.Value!).Choice == given.Choice)).IsFalse().Because(because);
            }
        }
        Console.WriteLine($"{songs} songs set an absent part's");
        await Assert.That(songs).IsGreaterThan(12);
    }

    /// <summary>
    ///     Every figure set laid otherwise is laid so by a rule the figures' stage names: no record over the corpus carries the
    ///     cause it records where none does (<see cref="Figures.UnexplainedCause" />), each song set in its middle section a
    ///     figure of each player's in turn, its own rhythm among them, and the edited songs with their own sets.
    /// </summary>
    [Test]
    public async Task EveryFigureLaidOtherwise_HasARule()
    {
        var (records, unexplained) = (0, new List<string>());
        var players = Enum.GetValues<FigurePlayer>();
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 256), seed =>
                 {
                     var song = TestCorpus.Get(seed);
                     var key = LineDeviceValueTest.FormOf(song).KeyOf(song.Map.Sections[song.Map.Sections.Length / 2].SectionId);
                     // a figure of each player's, by the song's seed, its own rhythm among them
                     string FigureOf(FigurePlayer player) => Figures.All.Where(x => x.Player == player).Select(x => x.Name).Prepend(Figures.Own).ToArray() is var names ? names[seed % names.Length] : Figures.Own;
                     return LineDeviceValueTest.With(song, [..players.Select(x => new Set(key, SongSets.FigureOf(x).Name, FigureOf(x), null))]);
                 }))
        {
            var figures = players.Select(x => SongSets.FigureOf(x).Name).ToHashSet();
            foreach (var entry in song.Trace.Concat(song.VariantTrace).Where(x => x.Point == TracePoints.SectionValue))
                if (entry.Value is SectionValueTrace value && figures.Contains(value.Choice) && value.Rule is not null)
                {
                    records++;
                    if (song.Song.Edits!.Overridden.Any(x => x.Choice == value.Choice && x.Rule.Split("; ").Contains(Figures.UnexplainedCause)))
                        unexplained.Add($"seed {song.Seed}, section {entry.Section}, {value.Choice} {value.Used.Option}");
                }
        }
        Console.WriteLine($"{records} figure records, {unexplained.Count} by no rule");
        await Assert.That(unexplained).IsEmpty();
        await Assert.That(records).IsGreaterThan(64);
    }

    /// <summary>
    ///     A figure set that its section lays otherwise is recorded by the rule that did and told: one that does not fit the
    ///     section's meter, a calm section's parts' own rhythms, a breakdown's kick with its riff, a snare sharing the kick's
    ///     blast, a snare's figure in half time, a kick's under a cycle across the bar lines, the clave's other side in a song
    ///     that keeps its first, and a strum on an instrument that strums none, each case made by the sets and songs given or
    ///     picked by what its section plays.
    /// </summary>
    [Test]
    public async Task AFigureLaidOtherwise_IsRecordedByItsRule()
    {
        var counts = new Dictionary<string, int>();
        async Task Check(CorpusSong song, int id, FigurePlayer player, StageRule rule, string told, params Set[] sets)
        {
            var set = LineDeviceValueTest.With(song, sets);
            var choice = GenreChoices.Figures[player].Name;
            var because = $"seed {song.Seed}, section {id}, {choice}";
            // recorded by the section, or by an appearance of its own where an edited song plays one in its every appearance
            var rules = set.Trace.Concat(set.VariantTrace).Where(x => x.Point == TracePoints.SectionValue && x.Section == id).Select(x => (SectionValueTrace)x.Value!).Where(x => x.Choice == choice).Select(x => x.Rule);
            await Assert.That(rules.Contains(rule)).IsTrue().Because(because);
            // told of the section, beside what an appearance of its own plays otherwise, as an edited song's may rest its drums
            await Assert.That(Told(set, LineDeviceValueTest.FormOf(song).KeyOf(id), choice, null).SelectMany(x => x.Split("; ")).Contains(told)).IsTrue().Because(because);
            counts[told] = counts.GetValueOrDefault(told) + 1;
        }

        var fourFour = Meter.NameOf(Meter.FourFour);
        var parts = LineDeviceValueTest.PartsOf((TrackRole.Chords, true), (TrackRole.Bass, true), (TrackRole.Drum, true));
        foreach (var song in LineDeviceValueTest.SongsOf(GenrePresets.Genre("rock"), parts, 16))
        {
            if (PlainSection(song) is not { } id)
                continue;
            var key = LineDeviceValueTest.FormOf(song).KeyOf(id);
            Set Figure(FigurePlayer player, string name) => new(key, GenreChoices.Figures[player].Name, name, null);
            // a section whose kick lays a blast as set, its drums playing there
            if (RecordOf(LineDeviceValueTest.With(song, Figure(FigurePlayer.Ground, "blast")), id, GenreChoices.Figures[FigurePlayer.Ground].Name, null) is not null)
                continue;
            // the 6/8 bell in 4/4
            await Check(song, id, FigurePlayer.Claves, StageRule.Fit, "it does not fit the section's meter", Figure(FigurePlayer.Claves, "bell68"), new Set(key, SongSets.Meter.Name, fourFour, null));
            // the snare playing the blast it shares with the kick, set its own rhythm
            await Check(song, id, FigurePlayer.Backbeat, StageRule.Excludes, "it plays the kick's figure, which it shares", Figure(FigurePlayer.Ground, "blast"), Figure(FigurePlayer.Backbeat, Figures.Own));
            // a snare's blast in half time
            await Check(song, id, FigurePlayer.Backbeat, StageRule.Excludes, "the drums play in half time here", Figure(FigurePlayer.Ground, Figures.Own), Figure(FigurePlayer.Backbeat, "blast"),
                new Set(key, SongSets.TimeFeel.Name, "half", null));
            // a strum on a piano
            await Check(song, id, FigurePlayer.Chords, StageRule.Requires, "an acoustic grand piano strums no figure, keeping its usual rhythm", Figure(FigurePlayer.Chords, "strum"),
                new Set(key, SongSets.Instruments[TrackRole.Chords].Name, SongSets.NameOfProgram(TrackRole.Chords, 0), null));
            // a kick's blast under a cycle across the bar lines, where the section plays the cycle as set
            var cycle = new Set(key, SongSets.Polymeter.Name, "cycle", 1);
            if (LineDeviceValueTest.With(song, cycle).PolymeterAt(IndexOf(song, id)) is not null)
                await Check(song, id, FigurePlayer.Ground, StageRule.Excludes, "its parts play a cycle across the bar lines here", cycle, Figure(FigurePlayer.Ground, "blast"));
            // the clave's other side in a second plain section, one of the two keeping the side the song plays first
            if (LineDeviceValueTest.PlayedOf(song).FirstOrDefault(x => x != id && x != song.Map.Sections[0].SectionId && !song.Trace.Any(e => e.Point == TracePoints.LinesFrom && e.Section == x) && IsPlain(song, x)) is var other
                && other != id && IsPlain(song, other))
            {
                var otherKey = LineDeviceValueTest.FormOf(song).KeyOf(other);
                Set[] sides = [Figure(FigurePlayer.Claves, "clave23"), new Set(key, SongSets.Meter.Name, fourFour, null),
                    new(otherKey, SongSets.FigureOf(FigurePlayer.Claves).Name, "clave32", null), new(otherKey, SongSets.Meter.Name, fourFour, null)];
                var kept = LineDeviceValueTest.With(song, sides);
                // held by the section, or by an appearance of its own where an edited song plays one
                var held = new[] { id, other }.Where(x => kept.Trace.Concat(kept.VariantTrace).Any(e => e.Point == TracePoints.SectionValue && e.Section == x
                    && e.Value is SectionValueTrace { Rule: StageRule.Held } value && value.Choice == SongSets.FigureOf(FigurePlayer.Claves).Name)).ToArray();
                await Assert.That(held.Length).IsEqualTo(1).Because($"seed {song.Seed}, sections {id} and {other}");
                await Check(song, held[0], FigurePlayer.Claves, StageRule.Held, "the song keeps its clave's side", sides);
            }
        }
        // a breakdown's kick with its riff, set a blast
        var breaking = GenrePresets.With("djent", (GenreChoices.Breakdown, [("sections", 1)]), (GenreChoices.TimeChanges, [("songs", 1)]), (GenreChoices.Loop, [("sections", 0)]));
        var bridged = new GivenForm(new SongStructure([0, 1, 0, 1, 2, 1],
            ImmutableDictionary<int, SectionRole>.Empty.Add(0, SectionRole.Verse).Add(1, SectionRole.Chorus).Add(2, SectionRole.Bridge)));
        foreach (var song in LineDeviceValueTest.SongsOf(breaking, LineDeviceValueTest.Twinned, 8, form: bridged))
        {
            await Assert.That(LineDeviceValueTest.BreaksDown(song, 2)).IsTrue().Because($"seed {song.Seed}");
            await Check(song, 2, FigurePlayer.Ground, StageRule.Breakdown, "a breakdown's kick plays with its riff", new Set(LineDeviceValueTest.FormOf(song).KeyOf(2), GenreChoices.Figures[FigurePlayer.Ground].Name, "blast", null));
        }
        // a calm section's bass, set a pulse in 8ths
        var calm = GenrePresets.With("blackMetal", GenreChoices.LouderForms, ("quieter", 1));
        foreach (var song in LineDeviceValueTest.SongsOf(calm, null, 24))
            if (LineDeviceValueTest.FreeSection(song, id => At<SectionFormKind>(song, TracePoints.SectionForm, id) == SectionFormKind.Calm) is { } id)
                await Check(song, id, FigurePlayer.Bass, StageRule.Calm, "a calm section plays its parts' usual rhythms", new Set(LineDeviceValueTest.FormOf(song).KeyOf(id), GenreChoices.Figures[FigurePlayer.Bass].Name, "eighths", null));
        foreach (var (told, count) in counts)
            Console.WriteLine($"{count}: {told}");
        await Assert.That(counts.Count).IsEqualTo(8);
        await Assert.That(counts.Values.Min()).IsGreaterThan(3);
    }
}

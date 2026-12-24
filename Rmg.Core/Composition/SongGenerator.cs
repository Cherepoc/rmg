using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     Generates songs, in stages that each draw from the song's seed in turn: the tracks and their instruments
///     (<see cref="SongTracks" />), the song's harmony and state, its structure of parts and sections, and every
///     section (<see cref="SectionGenerator" />) with its bar state (<see cref="BarStateGenerator" />) and its tracks'
///     patterns (<see cref="PatternGenerator" />). A section that comes back is played as it was first generated.
/// </summary>
public static class SongGenerator
{
    // the song's speed as a multiple of 120 BPM, from 90 to about 175 BPM: 120 itself is the likeliest, and the finer
    // a multiplier's fraction, the less likely it is
    internal static readonly Func<IGenerationContext, double> TempoGenerator = Generators.DyadicMultiplier(
        WeightUtil.CreateGeometricRankWeightFunc(0, 0.75),
        4,
        0.75,
        1.5
    );

    public static Song GenerateSong()
    {
        return GenerateSong(Seeds.Random());
    }

    /// <summary>
    ///     Generates a song. The same seed always results in the same song in this version; changes to the generator
    ///     may turn a seed into a different song, which is accepted to keep the generator simple.
    /// </summary>
    public static Song GenerateSong(ulong seed) => GenerateSong(seed, SongOverrides.None);

    /// <summary>
    ///     Generates a song with what is given used as given, such as its unconventionality's base, from 0 for the
    ///     plainest to 1 for the wildest, or the parts it has, and the rest drawn as <see cref="GenerateSong(ulong)" />
    ///     draws it.
    /// </summary>
    public static Song GenerateSong(ulong seed, SongOverrides overrides) => GenerateSong(seed, overrides, CancellationToken.None);

    /// <summary>
    ///     Generates a song as <see cref="GenerateSong(ulong, SongOverrides)" /> does, given up at the next stage once
    ///     nobody waits for it any more.
    /// </summary>
    public static Song GenerateSong(ulong seed, SongOverrides overrides, CancellationToken cancellation) =>
        GenerateSong(seed, overrides, ImmutableHashSet<string>.Empty, cancellation);

    /// <summary>The stages a song may be made without, by their names (<see cref="SongStages" />), as a listening test hears one with and without.</summary>
    public static ImmutableArray<string> SkippableStages { get; } = [..SongStages.All.Where(x => x.CanSkip).Select(x => x.Name)];

    /// <summary>The song of the seed as <see cref="GenerateSong(ulong, SongOverrides, CancellationToken)" /> makes it, the stages named left out.</summary>
    /// <param name="skipped">Stages of <see cref="SkippableStages" /> to leave out, as a listening test compares a song with and without one.</param>
    public static Song GenerateSong(ulong seed, SongOverrides overrides, IReadOnlySet<string> skipped, CancellationToken cancellation) =>
        GenerateSong(seed, overrides, skipped, (_, _) => { }, cancellation);

    /// <summary>
    ///     The song of the seed, the stages given left out (<see cref="SongStages" />), as a test measures what one does, and
    ///     the song after each stage observed, as a test checks it.
    /// </summary>
    /// <param name="overrides">What is set in place of the song's own draws, each checked (<see cref="SongOverrides.Check" />).</param>
    /// <param name="cancellation">Gives the song up between its stages, which draw nothing to check it.</param>
    internal static Song GenerateSong(ulong seed, SongOverrides overrides, IReadOnlySet<string> skipped, Action<string, SongDraft> observe, CancellationToken cancellation)
    {
        if (skipped.FirstOrDefault(x => !SkippableStages.Contains(x)) is { } unknown)
            throw new ArgumentOutOfRangeException(nameof(skipped), unknown, $"A stage left out is one of {string.Join(", ", SkippableStages)}.");
        overrides.Check();

        var song = SongDecisions.Draw(seed, overrides, skipped.Contains("Stop time"), cancellation);
        var (genre, tracks, form, songUnconventionality) = (song.Genre, song.Tracks, song.Form, song.Facets);
        IGenerationContext Stream(SongStream stream) => CreateStream(seed, stream);
        // the song put together as planned, then every stage after it in its order
        var staged = SongStages.Run(song, new SongDraft(form.Edits.ApplyTo(form.Blocks.Unroll()), null, [], [], ImmutableDictionary<SectionVariant, ImmutableDictionary<FigurePlayer, string>>.Empty, []), skipped, observe, cancellation);
        var (songTrackNoteTimelineMap, notes) = (staged.Timeline, staged.Notes!);

        // the drum kit's sound, the standard kit's, or one of a genre's pool of them, from a stream of its own; drums marking the
        // form on a kit that colours, of the genre's pool, or the orchestra's where it has none (DrumMarks.Kits)
        var pool = genre.Pool<int>(GenreChoices.Kit, GenreChoices.KitNameOf);
        if (song.DrumJob == DrumJob.Marks)
            pool = pool is { } named && DrumMarks.Kits.Any(x => named(x) is not null)
                ? program => DrumMarks.Kits.Contains(program) ? named(program) : null
                : program => program == DrumMarks.Kits[0] ? new ByConvention(1, 1, 1) : null;
        var kit = pool is { } kits
            ? Stream(SongStream.Kit).Pick(ByConvention.Weigh(GenreChoices.Kits.Select(x => (x.Program, GenreChoices.Kit[x.Name].Own)), songUnconventionality[Facet.Sound], kits))
            : 0;
        // and its reverb's room, one of a genre's pool of them, the player's own where it names none, from a stream of its own
        var room = genre.Pool<int>(GenreChoices.Room, GenreChoices.RoomNameOf) is { } rooms
            ? Stream(SongStream.Room).Pick(ByConvention.Weigh(GenreChoices.Rooms.Select(x => (x.Macro, GenreChoices.Room[x.Name].Own)), songUnconventionality[Facet.Sound], rooms))
            : (int?)null;
        // and the effect it plays one part through, if any, from a stream of its own, on a part every instrument of which, its
        // own and those its notes switch to, suits it; by the instruments planned, not
        // those a choice point gives a part along the song, so that a point moves no choice of the whole song's
        var insertion = Insertions.Draw(Stream(SongStream.Insertion), songUnconventionality[Facet.Sound], genre,
            tracks.Definitions.Where(x => x.Value is PitchInstrumentTrack && !song.Absent.Contains(x.Value.Role)).Select(x => (x.Key, Part: (PitchInstrumentTrack)x.Value))
                .Select(x => (x.Part.Role, (IEnumerable<int>)[x.Part.InstrumentCode, ..staged.PlannedPrograms.GetValueOrDefault(x.Key, [])])));

        return new Song(songTrackNoteTimelineMap.Duration, song.Meter, tracks.Definitions, songTrackNoteTimelineMap, form.Map, notes, new SongDraws(songUnconventionality,
            [..SongParts.All.Except(song.Absent)], tracks.DrumSetup, [..tracks.SongDrums.Select(DrumPieces.NameOf)], song.Scale, song.Swing, kit, room, insertion,
            [..form.Map.Sections.Select((x, i) => (song.Structure.Roles[x.SectionId], song.Solos.TryGetValue(i, out var solo) ? solo.Soloists : []))], song.Mood,
            song.CommonStateMap.GetStateValue(StateKinds.Tempo), song.Chose)) { Edits = song.Edits with { NotApplied = [..song.Edits.NotApplied, ..staged.NotApplied],
                Overridden = [..song.Edits.Overridden, ..SectionValuesOverridden(song, staged), ..SectionValuesNoted(song, staged), ..staged.Overridden] },
            Offers = OffersOf(song, staged), Unadjusted = staged.Unadjusted, UnadjustedNotes = staged.UnadjustedNotes };
    }

    /// <summary>
    ///     What the editor may set the song's sections (<see cref="SongOffers" />): the options of the harmony's values the
    ///     song's genre names, those its pool weighs at some end, the songs' own where it gives none; and what each template and
    ///     each chords' pace would do in each appearance, as its harmony offers them, a template's chords named and a misfit
    ///     worded in the appearance's key as it starts, a loop's every one its loop's rule, which a set of it there meets; whether
    ///     its chords are held on its home, a vamp or planing; the tonic it is named in, its key's lift included; each degree's
    ///     chord and numeral in its mode as it plays and as it drew it; and the counts of degrees its own chords are given in,
    ///     those that divide its chords', the most first, as a count that does not is told.
    /// </summary>
    private static SongOffers OffersOf(SongDecisions song, SongDraft staged)
    {
        var genre = song.Genre;
        ImmutableArray<string> Named(GenreChoice choice) => genre.Gives(choice) && genre.Pool<string>(choice, x => x) is { } pool
            ? [..choice.Options.Select(x => x.Name).Distinct().Where(x => pool(x) is not null)]
            : [..choice.Options.Where(x => x.IsPlayed).Select(x => x.Name).Distinct()];
        var named = new Dictionary<string, ImmutableArray<string>>
        {
            [SongSets.Mode.Name] = Named(GenreChoices.Scale),
            [SongSets.Progression.Name] = Named(GenreChoices.Progression),
            [SongSets.HarmonicRhythm.Name] = Named(GenreChoices.HarmonicRhythm)
        }.Concat(SongSets.Devices.Select(entry => KeyValuePair.Create(entry.Name, Drawn(entry)))).ToImmutableDictionary();
        // a device's options its genre may draw, a chance of the genre's above 0 at an end drawing it, an option no chance draws
        // every genre's (Settable.Chances)
        ImmutableArray<string> Drawn(Settable entry) => [..entry.Options.Where(option => !entry.Chances.TryGetValue(option, out var chances)
            || chances.Any(x => genre.Chance(x) is not { } chance || chance.Plain > 0 || chance.Tuned > 0 || chance.Wild > 0))];
        var key = song.CommonStateMap.GetStateValue(StateKinds.KeyOffset);
        return new SongOffers(named, [
            ..Enumerable.Range(0, song.Played.Count).Select(index =>
            {
                var tonic = (key + staged.Keys[index].Starts).Mod(12);
                var made = song.SectionAt(index);
                var harmony = made.HarmonySets;
                // a loop's harmony its source's, which no set of its own moves
                var loop = made.LinesFrom is null ? null : SectionValueRuleTable.LoopRule(song, index);
                ImmutableArray<DegreeName> Degrees(string mode)
                {
                    var offsets = SongSets.ScaleOf(mode).Offsets;
                    return
                    [
                        ..Enumerable.Range(0, Scales.StepCount).Select(step => (Step: step, Quality: ChordNames.Of(ChordNames.Triad(step, offsets))))
                            .Select(x => new DegreeName(ChordNames.Numeral(x.Step, offsets, x.Quality), ChordNames.KeyNames[(tonic + offsets[x.Step]).Mod(12)] + x.Quality.Suffix))
                    ];
                }
                var chords = SongSets.DegreesOf(harmony.Of(SongSets.Chords).Used.Option!)!.Value.Length;
                return new AppearanceOffers([
                    ..harmony.Offers.Select(x => new SetOffer(x.Entry.Name, x.Option,
                        loop is null && !x.Chords.IsEmpty ? string.Join("–", x.Chords.Select(c => ChordNames.KeyNames[(tonic + c.Semitones).Mod(12)] + c.Suffix)) : null,
                        loop ?? (x.Misfit is null ? null : Words(x.Misfit, tonic)), loop is not null ? "follows the loop" : x.Misfit is null ? null : ShortWords(x.Misfit))),
                    ..DeviceOffers(song, staged, index)
                ], harmony.Held switch { StageRule.Vamp => "vamp", StageRule.Planing => "planing", _ => null }, tonic,
                    Degrees(harmony.Of(SongSets.Mode).Used.Option!), Degrees(harmony.Of(SongSets.Mode).Drawn.Option!),
                    [..Enumerable.Range(1, Math.Min(chords, SongSets.Chords.MaxCount!.Value)).Where(x => chords % x == 0).Reverse()]);
            })
        ]);
    }

    /// <summary>
    ///     Each value of a device that a rule of an appearance would play otherwise were it set there, as the appearance plays
    ///     its other values (<see cref="SectionValueTrace.Refused" />): a switch's on or off, a setting's most, a pool's option,
    ///     off, by its rule in words and in short; none where the stage that decides it was left out.
    /// </summary>
    private static IEnumerable<SetOffer> DeviceOffers(SongDecisions song, SongDraft staged, int index) =>
        from entry in SongSets.Devices
        from option in entry.Kind == SetKind.Pool ? [null] : entry.Options.Select(x => (string?)x)
        let device = DeviceAt(song, staged, entry, option, index)
        where device.Value is not null
        from refused in device.Value.Refused
        select new SetOffer(entry.Name, refused.Value.Option!, null, device.Words(refused.Rule), ShortRule(refused.Rule))
            { Value = entry.Kind == SetKind.Pool ? null : refused.Value.Value };

    // what an appearance drew and played of a device, as the place that decides it recorded it, and its rules in words, by the
    // devices it is among: a line's or the harmony's its section's, the drums' and the stages' as their stages decided them;
    // none where the stage that decides it was left out
    private static (SectionValueTrace? Value, Func<StageRule, string> Words) DeviceAt(SongDecisions song, SongDraft staged, Settable entry, string? option, int index) =>
        SongSets.LineDevices.Contains(entry) ? (song.SectionAt(index).DeviceOf(entry, option), rule => SectionValueRuleTable.DeviceWords(song, entry, option, rule, index))
        : SongSets.HarmonyDevices.Contains(entry) ? (song.SectionAt(index).DeviceOf(entry, option), rule => SectionValueRuleTable.HarmonyDeviceWords(song, entry, rule, index))
        : SongSets.DrumDevices.Contains(entry) ? (SectionValueRuleTable.DrumDeviceValue(song, staged, entry, index).Value, rule => SectionValueRuleTable.DrumDeviceWords(song, staged, entry, rule, index))
        : SongSets.StageDevices.Contains(entry) ? (staged.StageDevice(song, entry, option, index).Value, rule => SectionValueRuleTable.StageDeviceWords(song, staged, entry, option, rule, index))
        : SongSets.SoundDevices.Contains(entry) ? (staged.StageDevice(song, entry, option, index).Value, rule => SectionValueRuleTable.SoundDeviceWords(song, staged, entry, option, rule, index))
        : SongSets.SoloDevices.Contains(entry) ? (song.Soloing.Values.GetValueOrDefault((index, entry.Name, option!)), _ => SectionValueRuleTable.SoloCause(song, entry, option!, index))
        : SongSets.DrumRoleDevices.Contains(entry) ? (song.DrumRoleAt(song.Played[index], entry), rule => SectionValueRuleTable.DrumRoleWords(song, entry, rule, index))
        : throw new InvalidOperationException($"{entry.Name} is no device.");

    // a device's rule in short, as an option it keeps out is marked
    private static string ShortRule(StageRule rule) => rule switch
    {
        StageRule.First => "plays first",
        StageRule.Loop => "follows the loop",
        StageRule.Breakdown => "a breakdown",
        StageRule.Twin => "the twin leads",
        StageRule.Excludes => "kept out here",
        StageRule.Absent => "not played here",
        StageRule.Marks => "the drums mark the form",
        StageRule.Requires => "not here",
        StageRule.Vamp => "a vamp",
        StageRule.Planing => "planing",
        StageRule.Calm => "a calm section",
        StageRule.Held => "held here",
        StageRule.Points => "its points play here",
        _ => throw new InvalidOperationException($"{rule} keeps no device's value out.")
    };

    /// <summary>
    ///     Each value the editor set a section, of its own or a part's, that the section plays otherwise, or not to be heard,
    ///     where an appearance it reaches plays, one set for every appearance in any that sets none of its own at its address;
    ///     each rule that does so named once. A set whose appearance the song does not play, or of who plays or the instrument of
    ///     a part the song leaves out, is not applied, told already.
    /// </summary>
    private static IEnumerable<Overridden> SectionValuesOverridden(SongDecisions song, SongDraft staged) =>
        from set in song.Sets.All
        where set.Choice != SongSets.Plays.Name || !song.Absent.Contains(SongSets.PartOf(set.Option!))
        where SongSets.PartOfEntry(set.Choice, set.Option) is not { } part || !song.Absent.Contains(part)
        let entry = SongSets.Settable[set.Choice]
        let rules = Reached(song, set).Select(index => SectionValueOverridden(song, staged, set, index)).OfType<string>().Distinct().ToArray()
        where rules.Length > 0
        select new Overridden("set", string.Join("; ", rules))
        {
            Section = set.Section.Value, Choice = set.Choice, Option = entry.ByOption ? set.Option : null, Appearance = set.Appearance
        };

    /// <summary>
    ///     The appearances a value set of a section's own reaches, by their places among the song's sections: its own one, or,
    ///     set for every appearance, each of the section's that sets none of its own at its address.
    /// </summary>
    private static IEnumerable<int> Reached(SongDecisions song, Set set) =>
        Enumerable.Range(0, song.Played.Count).Where(index => song.KeyOf(song.Played[index]) == set.Section && (set.Appearance is { } own
            ? song.AppearancesAt[index] == own
            : !song.Sets.All.Any(x => x.Section == set.Section && x.Choice == set.Choice && (!SongSets.Settable[set.Choice].ByOption || x.Option == set.Option)
                                     && x.Appearance == song.AppearancesAt[index])));

    /// <summary>
    ///     Each value the editor set a section of its own that an appearance it reaches plays as set and something more, told
    ///     as a note rather than an override (<c>note</c>): a length a deceptive cadence plays once more, its last pass again;
    ///     what who plays or a texture set reaches beyond the appearances it is set (<see cref="Reach" />); the solo part set not to
    ///     solo where the song placed its own solo, which it places nowhere else; a key and a tempo's
    ///     (<see cref="KeyNotes" />, <see cref="TempoNotes" />); a part's instrument's (<see cref="InstrumentNotes" />), and the parts a variant set moves, keeping apart (<see cref="KeptApart" />); the
    ///     harmony's (<see cref="HarmonyNotes" />); a meter's (<see cref="MeterNotes" />); a riff's device set otherwise than drawn
    ///     in a song with no riff: its chugs, which mute the other guitars' and a picked bass's repeats where one plays, and its
    ///     others, heard only where the riff plays as a section would otherwise be silent, where it plays in none; what a device
    ///     set moves of the others or of a loop (<see cref="DeviceReach" />), and a drum's role set's (<see cref="DrumRoleReach" />); and a bass's octaves set where an appearance's bass
    ///     plays them on no note, as they move only a weak note after another of its chord on its own line, not one doubling a
    ///     line, a walk's or one leading into the next chord, told why where one thing alone held them back
    ///     (<see cref="OctavesNote" />), and nothing where the articulations, which play them, were left out.
    /// </summary>
    private static IEnumerable<Overridden> SectionValuesNoted(SongDecisions song, SongDraft staged) =>
        (from set in song.Sets.All
            where set.Choice == SongSets.Length.Name
            where Reached(song, set).Any(index => song.Sections[index].Deceptive is not null)
            select new Overridden("note", "a deceptive cadence plays it once more") { Section = set.Section.Value, Choice = set.Choice, Appearance = set.Appearance })
        .Concat(from set in song.Sets.All
            where set.Choice == SongSets.Plays.Name || set.Choice == SongSets.Texture.Name
            where set.Choice != SongSets.Plays.Name || !song.Absent.Contains(SongSets.PartOf(set.Option!))
            from note in Reach(song, set)
            select new Overridden("note", note)
            {
                Section = set.Section.Value, Choice = set.Choice, Option = SongSets.Settable[set.Choice].ByOption ? set.Option : null, Appearance = set.Appearance
            })
        .Concat(from set in song.Sets.All
            where set.Choice == SongSets.Soloing.Name
            where SoloReach(song, set)
            select new Overridden("note", "the section's later appearances follow the parts it plays, as parts only join")
                { Section = set.Section.Value, Choice = set.Choice, Option = set.Option, Appearance = set.Appearance })
        .Concat(from set in song.Sets.All
            where set.Choice == SongSets.Soloing.Name && set.Option == SongSets.NameOfPart(TrackRole.Solo) && set.Value == 0
            where song.Soloing.SoloistPlace is { } place && Reached(song, set).Contains(place)
            select new Overridden("note", "the song placed its solo part here; it is not placed elsewhere")
                { Section = set.Section.Value, Choice = set.Choice, Option = set.Option, Appearance = set.Appearance })
        .Concat(from set in song.Sets.All
            from note in set.Choice == SongSets.Key.Name ? KeyNotes(song, staged, set) : set.Choice == SongSets.Tempo.Name ? TempoNotes(song, staged, set) : []
            select new Overridden("note", note) { Section = set.Section.Value, Choice = set.Choice, Appearance = set.Appearance })
        .Concat(from set in song.Sets.All
            where SongSets.InstrumentPartOf(set.Choice) is { } part && !song.Absent.Contains(part)
            from note in InstrumentNotes(song, staged, set)
            select new Overridden("note", note) { Section = set.Section.Value, Choice = set.Choice, Appearance = set.Appearance })
        .Concat(from set in song.Sets.All
            where SongSets.ArticulationModes.Values.Any(x => x.Name == set.Choice)
            from note in Reached(song, set).SelectMany(index => KeptApart(song, staged, set, index)).Distinct()
            select new Overridden("note", note) { Section = set.Section.Value, Choice = set.Choice, Appearance = set.Appearance })
        .Concat(HarmonyNotes(song))
        .Concat(from set in song.Sets.All
            where set.Choice == SongSets.Riff.Name && song.Absent.Contains(TrackRole.Riff)
            let changed = Reached(song, set).Where(index => song.SectionAt(index).DeviceOf(SongSets.Riff, set.Option).Drawn.Value != set.Value).ToArray()
            let note = set.Option == "chugs"
                ? set.Value == 1 && changed.Any(index => PartPlays(song, staged, index, Articulations.Chugs))
                    ? "the song has no riff: the guitars' and a picked bass's repeats are muted here, and the bass plays no octaves" : null
                : changed.Length > 0 && !changed.Any(index => PartPlays(song, staged, index, (role, _) => role == TrackRole.Riff))
                    ? "the song has no riff: a riff left out plays only where a section would otherwise be silent, as none here is" : null
            where note is not null
            select new Overridden("note", note) { Section = set.Section.Value, Choice = set.Choice, Option = set.Option, Appearance = set.Appearance })
        .Concat(DeviceReach(song))
        .Concat(DrumDeviceReach(song, staged))
        .Concat(DrumRoleReach(song))
        .Concat(SoundDeviceReach(song, staged))
        .Concat(from set in song.Sets.All
            where set.Choice == SongSets.OctaveBass.Name && set.Value == 1 && staged.BassOctaves is not null
            let unplayed = Reached(song, set).Select(index => staged.BassOctaves!.GetValueOrDefault(index, BassOctaves.Played)).Where(x => x != BassOctaves.Played).Distinct().ToArray()
            where unplayed is [var only] && OctavesNote(only) is not null
            select new Overridden("note", OctavesNote(unplayed[0])!) { Section = set.Section.Value, Choice = set.Choice, Option = set.Option, Appearance = set.Appearance })
        .Concat(from set in song.Sets.All
            where set.Choice == SongSets.Stops.Name && set.Value == 1 && !song.Stopping.Values.IsEmpty
            where Reached(song, set).Any(index => song.Stopping.Values[index] is { Used.Value: 1, Drawn.Value: not 1 } && !staged.Stopped.Any(x => Math.Abs(x.Start - song.Form.Map.Sections[index].Start) < 1e-9))
            select new Overridden("note", "the band plays on here: a call and its answer or a drop's build keeps the stop out, or no part carries its rests")
                { Section = set.Section.Value, Choice = set.Choice, Option = set.Option, Appearance = set.Appearance })
        .Concat(from set in song.Sets.All
            where set.Choice == SongSets.EnsembleHits.Name && set.Value == 1
            where Reached(song, set).Any(index => song.Hitting.Values.GetValueOrDefault(song.VariantAt(index)) is { Plays: true, Value.Drawn.Value: not 1 } hits && !hits.Held.ContainsKey(index)
                                                  && song.Form.Map.Sections[index] is var span && span.Bar(span.BarCount - 1) is var bar
                                                  && !staged.Stopped.Any(x => Math.Abs(x.Start - bar.Start) < 1e-9))
            select new Overridden("note", "the band plays on here: its last bar's ground strikes no note to hit on, or too many to rest between, or a call, a build or a polymeter keeps them out")
                { Section = set.Section.Value, Choice = set.Choice, Option = set.Option, Appearance = set.Appearance })
        .Concat(from set in song.Sets.All
            where set.Choice == SongSets.Meter.Name
            from note in MeterNotes(song, staged, set)
            select new Overridden("note", note) { Section = set.Section.Value, Choice = set.Choice })
        .Concat(from set in song.Sets.All
            where set.Choice == SongSets.CallAndResponse.Name && set.Value == 1
            from note in CallNotes(song, staged, set)
            select new Overridden("note", note) { Section = set.Section.Value, Choice = set.Choice, Option = set.Option, Appearance = set.Appearance })
        .Concat(from set in song.Sets.All
            where set.Choice == SongSets.InnerHarmony.Name && set.Option == "innerLine" && set.Value == 1 && Reached(song, set).Any(index => LinesOut(song, staged, index))
            select new Overridden("note", "its line keeps the suspension the section drew out of its held chords")
                { Section = set.Section.Value, Choice = set.Choice, Option = set.Option, Appearance = set.Appearance });

    /// <summary>
    ///     Whether an inner line set on in an appearance keeps out the suspension it would play unset: the inner line playing
    ///     there otherwise than drawn, and the suspension, drawn, kept out by the lines, the section's or the appearance's own.
    /// </summary>
    private static bool LinesOut(SongDecisions song, SongDraft staged, int index)
    {
        var (line, suspension) = (staged.StageDevice(song, SongSets.InnerHarmony, "innerLine", index), staged.StageDevice(song, SongSets.InnerHarmony, "suspension", index));
        if (line.Value is not { Used.Value: 1, Drawn.Value: not 1 } || suspension.Value is null)
            return false;
        var variant = song.VariantAt(index);
        string? Cause(int? at) => staged.DeviceCauses.GetValueOrDefault((variant, SongSets.InnerHarmony.Name, "suspension", at));
        return suspension.Value is { Drawn.Value: 1, Used.Value: not 1 } && Cause(null) == InnerLines.LinedThrough
               || suspension.Value is { Used.Value: 1 } && suspension.Held?.GetValueOrDefault(index) == StageRule.Excludes && Cause(index) == InnerLines.LinedThrough;
    }

    /// <summary>
    ///     What call and response set on reaches beyond the melody and its answerer, where an appearance it reaches calls and would
    ///     not unset, each told once: the answers' halves it hands on, which the solo part's answers keep out of, where they play
    ///     there, and stop time, which plays none of its phrase there.
    /// </summary>
    private static IEnumerable<string> CallNotes(SongDecisions song, SongDraft staged, Set set) =>
        Reached(song, set).Where(index => staged.StageDevice(song, SongSets.CallAndResponse, "calls", index).Value is { Used.Value: 1, Drawn.Value: not 1 }
                                          && staged.Holds(song).Meets(Hold.Answer, song.Form.Map.Sections[index].Start, song.Form.Map.Sections[index].End))
            .SelectMany(index => new[]
            {
                staged.StageDevice(song, SongSets.SoloAnswers, "answers", index).Value is { Used.Value: 1 } ? "the solo part answers only outside its answers" : null,
                !song.Stopping.Values.IsEmpty && song.Stopping.Values[index] is { Used.Value: 1 }
                                              && !staged.Stopped.Any(x => Math.Abs(x.Start - song.Form.Map.Sections[index].Start) < 1e-9)
                    ? "its answers keep stop time out here" : null
            })
            .OfType<string>().Distinct();

    /// <summary>
    ///     What a meter set reaches beyond the bars it is set, each told once, where the section plays a meter other than it
    ///     drew (<see cref="MeterReach" />): the section looping the song's first now or no longer, as a loop plays in the first's
    ///     meter, and so breaking down now or no longer, as a loop never does, and its cadence deceiving, its last pass played
    ///     again, now or no longer; the sections whose drums the song draws otherwise, its own kit and those the song's drums are
    ///     spread over; the song's swing and its waltz, which every meter it plays shapes, and its hook intro, which quotes the
    ///     chorus in the first section's bar only, coming or going, what opens the song in its place named; the intro opening on
    ///     its riff alone, as it does where a section loops it, or no longer, its riff then coming in late where it was drawn to; each song-wide move told on every set taking a part in it, with the others where several do
    ///     (<see cref="MetersReach" />); and the fill or the kick-out into each appearance after one it reaches, of another
    ///     section, in the bar before it, which is in its meter (<see cref="Hold.Fill" />, <see cref="Hold.KickOut" />).
    /// </summary>
    private static IEnumerable<string> MeterNotes(SongDecisions song, SongDraft staged, Set set)
    {
        int[] reached = [..Reached(song, set)];
        if (reached.Length == 0 || song.MeterValues[song.Played[reached[0]]].Reach is not { } reach || song.MetersReach is not { } all)
            return [];
        string Name(int id) => SongDescriptions.RoleName(song.Structure.Roles[id]).ToLowerInvariant();
        var (own, first) = (song.Played[reached[0]], Name(song.Played[0]));
        // a song-wide move, with the other meter sets where several take a part in it
        string With(Func<int, MeterReach, bool> part, string note) =>
            song.MeterValues.Count(x => x.Value.Reach is { } other && part(x.Key, other)) > 1 ? $"with your other meter sets, {note}" : note;
        // whether a section set its meter loops otherwise than it would with its meter as drawn
        bool LoopFlips(int id, MeterReach of) => song.SectionOf(SectionVariant.Of(id)).LinesFrom is not null != of.DrawnLooped;
        var notes = new List<string>();
        var made = song.SectionAt(reached[0]);
        var looped = made.LinesFrom is not null;
        if (LoopFlips(own, reach))
            notes.Add(looped
                ? $"it loops the {first} now, in the {first}'s meter: its chords, bass and riff the {first}'s"
                : $"it no longer loops the {first}, in a different meter: its chords, bass and riff are written separately");
        if (made.Breakdown != reach.DrawnBreaksDown)
            notes.Add(made.Breakdown ? "it breaks down now, as it no longer loops" : "it no longer breaks down, as a loop never does");
        foreach (var index in reached)
        {
            var section = song.Sections[index];
            var deceives = section.Deceptive is not null;
            // its passes, the deceptive cadence's last again aside, which a cadence drawn so would deceive at two or more
            if (deceives != (reach.DrawnDeceives && (deceives ? section.Plays - 1 : section.Plays) >= 2))
                notes.Add(deceives ? "a deceptive cadence plays it once more, as its chords cadence home" : "the deceptive cadence no longer plays it once more");
        }
        foreach (var id in reach.KitsMoved)
            notes.Add(id == own ? "its kit is drawn otherwise with it" : $"the {Name(id)}'s kit takes other drums, as the song's drums are spread over its sections");
        var swing = song.Swing;
        if (reach.Swing && !swing.PairsAs(all.DrawnSwing))
            notes.Add(With((_, x) => x.Swing, "the song's swing moves with it, song-wide, as every meter it plays shapes it"));
        if (reach.Waltz && Math.Abs(swing.Waltz - all.DrawnSwing.Waltz) > 1e-9)
            notes.Add(With((_, x) => x.Waltz, swing.Waltz > 0 == all.DrawnSwing.Waltz > 0 ? "the song's waltz moves with it, song-wide"
                : swing.Waltz > 0 ? "the song waltzes now where its bars are in three" : "the song no longer waltzes, as none of its bars is in three"));
        var hook = song.Form.Map.Intro.Kind == IntroKind.Hook;
        if (reach.HookIntro && hook != all.DrawnHookIntro)
            notes.Add(With((_, x) => x.HookIntro, hook
                ? "the song opens on its hook intro now, as the chorus plays in the first section's bar"
                : $"the song opens {song.Form.Map.Intro.Kind switch { IntroKind.CountIn => "on a count-in", IntroKind.Entries => "on its parts coming in one by one", _ => "on its first section" }} "
                  + "in place of its hook intro, as the chorus plays in another bar than the first section's"));
        if (LoopFlips(own, reach) && all.RiffIntro != all.DrawnRiffIntro)
            notes.Add(With(LoopFlips,
                all.RiffIntro ? "the intro opens on its riff alone now, as a section loops it"
                : all.RiffLate ? "the intro no longer opens on its riff alone, its riff coming in late, as drawn"
                : "the intro no longer opens on its riff alone, its riff playing from the start with the band"));
        foreach (var index in reached.Where(x => x + 1 < song.Played.Count && song.Played[x + 1] != own))
        {
            Hold[] kinds = [..staged.Held.Where(x => x.Kind is Hold.Fill or Hold.KickOut && Math.Abs(x.End - song.Form.Map.Sections[index + 1].Start) < 1e-6).Select(x => x.Kind)];
            if (kinds.Length > 0)
                notes.Add($"the {(kinds.Contains(Hold.Fill) ? "fill" : "kick dropping out")} into the {Name(song.Played[index + 1])} after it plays in its meter");
        }
        return notes.Distinct();
    }

    /// <summary>
    ///     What a part's instrument set plays with it or reaches beyond the part, each told once, in each appearance it reaches
    ///     that plays it and would play another with none set: the part resting there, which no one hears on it; its notes in another part's sound, which take that part's; another part's in its
    ///     sound, which take it, the riff's twin, which plays what the riff is set, among them; and a part keeping apart from it,
    ///     or from a part that does, set none of its own there, which plays another instrument than it would without this set
    ///     (<see cref="PartProgram.MovedBy" />), not one another set moves.
    /// </summary>
    private static IEnumerable<string> InstrumentNotes(SongDecisions song, SongDraft staged, Set set)
    {
        var part = SongSets.InstrumentPartOf(set.Choice)!.Value;
        var name = SongDescriptions.PartName(part);
        var trackOf = song.Playing.TrackOf();
        var notes = new List<string>();
        foreach (var index in Reached(song, set))
        {
            var program = staged.Programs[index][part];
            if (song.Sections[index].Form.Programs.ContainsKey(trackOf[part]) || set.Option == SongSets.NameOfProgram(part, program.Drawn))
                continue;
            var span = song.Form.Map.Sections[index];
            TimelineItem<RealizedNote>[] NotesOf(TrackRole role) => trackOf.TryGetValue(role, out var track) && staged.Notes!.TryGetValue(track, out var notes)
                ? [..notes.Where(x => song.Form.Map.PlayingAt(x.Position)?.Index == index)]
                : [];
            var own = NotesOf(part);
            if (own.Length == 0)
                notes.Add($"the {name} rests here, unheard on it");
            foreach (var other in own.Select(x => x.Value.State.GetStateValue(CompositionStateKinds.SoundsAs)).Where(x => x > 0).Distinct().Order())
                notes.Add($"its notes in the {SongDescriptions.PartName((TrackRole)(other - 1))}'s sound take the {SongDescriptions.PartName((TrackRole)(other - 1))}'s");
            if (part == TrackRole.Riff && NotesOf(TrackRole.RiffTwin).Length > 0)
                notes.Add("the riff's twin plays it too");
            foreach (var role in SongParts.All.Where(x => x != part && NotesOf(x).Any(n => n.Value.State.GetStateValue(CompositionStateKinds.SoundsAs) == (int)part + 1)))
                notes.Add($"the {SongDescriptions.PartName(role)}'s notes in its sound play it too");
            notes.AddRange(KeptApart(song, staged, set, index));
        }
        return notes.Distinct();
    }

    /// <summary>
    ///     The parts an instrument's or a variant's set moves in an appearance it reaches alone, as the plan without it tells
    ///     (<see cref="PartProgram.MovedBy" />), each set no instrument of its own there, which plays another instrument than it
    ///     would, keeping apart; not those another set moves.
    /// </summary>
    private static IEnumerable<string> KeptApart(SongDecisions song, SongDraft staged, Set set, int index) =>
        from moved in staged.Programs[index].OrderBy(x => x.Key)
        where moved.Value.MovedBy.Contains(set.Choice)
              && song.Sets.At(song.AppearancesAt[index]).Of(SongSets.Instruments[moved.Key], song.KeyOf(song.Played[index]), null) is null
        select $"the {SongDescriptions.PartName(moved.Key)} plays another instrument than it would, keeping apart";

    /// <summary>
    ///     What the values of a section's harmony set play with them or reach beyond the appearances set (<see cref="HarmonySets" />),
    ///     each told once on the set that does it: a deceptive cadence, whose last pass is played again, where an appearance's
    ///     chords cadence home as they did not with none set, or no longer, so that it is a pass longer or shorter, its own and,
    ///     set the song's first section for every appearance, a loop's and the closing section's whose loop starts or stops,
    ///     told on one of the sets where several reach it, as the harmony set there; a section's own chords' first on no home;
    ///     and, set the song's first section for every appearance, the section that ends the song, which loops it only where it
    ///     starts on the song's tonic, looping it now or no longer, its harmony, its lines and its drums with it
    ///     (<see cref="HarmonySets.DrawnLooped" />), once a song.
    /// </summary>
    private static IEnumerable<Overridden> HarmonyNotes(SongDecisions song)
    {
        Set[] sets = [..song.Sets.All.Where(x => HarmonySets.All.Any(entry => entry.Name == x.Choice))];
        if (sets.Length == 0 || song.Played.Count == 0)
            return [];
        var first = song.KeyOf(song.Played[0]);
        var firstName = SongDescriptions.RoleName(song.Structure.Roles[song.Played[0]]).ToLowerInvariant();
        string Name(int index) => SongDescriptions.RoleName(song.Structure.Roles[song.Played[index]]).ToLowerInvariant();
        var notes = new List<(Set Set, string Note)>();
        for (var index = 0; index < song.Played.Count; index++)
        {
            var (section, made) = (song.Sections[index], song.SectionAt(index));
            var harmony = made.HarmonySets;
            var looped = made.LinesFrom is not null;
            var flips = looped != harmony.DrawnLooped;
            var own = song.KeyOf(song.Played[index]) == first;
            // the sets its harmony takes: a loop's the first's, a section's its own, both where its loop starts or stops
            Set[] reaching =
            [
                ..looped && !flips ? [] : sets.Where(set => Reached(song, set).Contains(index)),
                ..own || !looped && !flips ? [] : sets.Where(x => x.Section == first && x.Appearance is null)
            ];
            // whom a note of another section's names, the closing section whose loop starts or stops or a loop
            var whom = reaching.Length > 0 && reaching[0].Section == song.KeyOf(song.Played[index]) ? "it" : $"the {Name(index)} that {(flips ? "ends the song" : "loops it")}";
            var deceives = section.Deceptive is not null;
            // its passes, the deceptive cadence's last again aside, which a cadence drawn with none set would deceive at two or more
            // told on a deceptive cadence set, where one reaches it and plays otherwise than drawn, as what it plays rather than
            // what it reaches; on the other sets as before where another changes it, the cadence set left out of them
            var device = made.DeviceOf(SongSets.DeceptiveCadence, SongSets.DeceptiveCadence.Options[0]);
            var cadence = device.Used != device.Drawn ? reaching.FirstOrDefault(x => x.Choice == SongSets.DeceptiveCadence.Name) : null;
            Set[] others = [..reaching.Where(x => x.Choice != SongSets.DeceptiveCadence.Name)];
            if (others.Length == 0)
                others = reaching;
            if (reaching.Length > 0 && deceives != (harmony.DrawnDeceives && (deceives ? section.Plays - 1 : section.Plays) >= 2))
                notes.Add(cadence is not null
                    ? (cadence, deceives ? $"the deceptive cadence plays {whom} once more, a pass longer than drawn" : $"with no deceptive cadence {whom} plays a pass less than drawn")
                    : (others[0], (others.Length > 1 ? "with the harmony set here, " : "")
                                  + (deceives ? $"a deceptive cadence plays {whom} once more, as its chords cadence home"
                                      : $"the deceptive cadence no longer plays {whom} once more, as its chords do not cadence home")));
            if (!looped && harmony.Of(SongSets.Chords).Misfit is { Kind: HarmonyMisfitKind.Home } homeless)
                notes.AddRange(sets.Where(set => set.Choice == SongSets.Chords.Name && Reached(song, set).Contains(index)).Select(set => (set, Words(homeless, 0))));
            if (flips && sets.FirstOrDefault(x => x.Section == first && x.Appearance is null && x.Choice == SongSets.Chords.Name) is { } chords)
                notes.Add((chords, looped
                    ? $"the {Name(index)} that ends the song loops it now: its chords, bass and riff the {firstName}'s, its breakdown and drums with them"
                    : $"the {Name(index)} that ends the song no longer loops it: its chords, bass and riff are written separately, its breakdown and drums with them"));
        }
        return notes.Distinct().Select(x => new Overridden("note", x.Note) { Section = x.Set.Section.Value, Choice = x.Set.Choice, Appearance = x.Set.Appearance });
    }

    /// <summary>
    ///     What a key set plays with it or reaches beyond the appearances it is set, each told once, where it plays: the song's
    ///     key lifting for good in an appearance it reaches, the last section's lift or, in a wilder song, any; the appearances
    ///     after one it reaches, set none of their own, that start an octave away from where they would, nearest its key; and the
    ///     hook intro, which quotes the first chorus only where the chorus starts in the intro's key (<see cref="HookNote" />).
    ///     A loop plays in the key of the section it loops, the song's first, whose first appearance's key is the song's, so
    ///     that a set moves no loop.
    /// </summary>
    private static IEnumerable<string> KeyNotes(SongDecisions song, SongDraft staged, Set set)
    {
        var keys = staged.Keys;
        var notes = new List<string>();
        string Name(int index) => SongDescriptions.RoleName(song.Structure.Roles[song.Played[index]]).ToLowerInvariant();
        foreach (var index in Reached(song, set).Where(x => keys[x].Rule is null))
        {
            if (SongStages.Nearest(keys[index].Lift) is not 0 and var lift)
                notes.Add(index == SongStages.LastFull(song) ? $"the last {Name(index)} still lifts {lift:+0;-0}" : $"the {Name(index)} still lifts {lift:+0;-0} within it");
            // the appearances after it set no key of their own, which start in the key nearest the one before, as long as they
            // start an octave from where they would with none set
            for (var later = index + 1; later < keys.Length && keys[later].Starts != keys[later].StartsUnset
                                        && song.Sets.At(song.AppearancesAt[later]).Of(SongSets.Key, song.KeyOf(song.Played[later]), null) is null; later++)
                notes.Add($"the {Name(later)} after it plays an octave {(keys[later].Starts < keys[later].StartsUnset ? "lower" : "higher")}, nearest the new key");
            if (HookNote(staged, index, staged.Hook is { } hook && hook.Still && keys[index].StartsUnset == 0 && hook.TempoAlike) is { } note)
                notes.Add(note);
        }
        return notes.Distinct();
    }

    /// <summary>
    ///     What a key or a tempo set of the first chorus does to the hook intro, which quotes the chorus only where it starts in
    ///     the intro's key and at its tempo: quoting it where it would not with none set, or no longer; none where it does as
    ///     it would.
    /// </summary>
    /// <param name="quotesUnset">Whether the hook intro would quote the chorus without the set.</param>
    private static string? HookNote(SongDraft staged, int index, bool quotesUnset) =>
        staged.Hook is not { } hook || hook.Chorus != index || hook.Quotes == quotesUnset ? null
        : hook.Quotes ? "the hook intro quotes it now, as it starts in the intro's key and at its tempo"
        : "the hook intro no longer quotes it, as it starts in a different key or at a different tempo";

    /// <summary>Whether a part plays a note as an appearance, by its place, an intro's window or the ending's as it plays them, by its role and the program it plays the note on.</summary>
    private static bool PartPlays(SongDecisions song, SongDraft staged, int index, Func<TrackRole, int, bool> who) =>
        song.Tracks.Definitions.Where(x => x.Value is PitchInstrumentTrack).Any(x => staged.Notes!.GetValueOrDefault(x.Key)?.Any(n =>
            song.Form.Map.PlayingAt(n.Position)?.Index == index && who(x.Value.Role, InstrumentsOverTime.ProgramOf(n.Value.State, ((PitchInstrumentTrack)x.Value).InstrumentCode))) == true);

    /// <summary>
    ///     The devices of its riff, bass or melody a section plays otherwise than it drew, set nothing of their own, told on the set
    ///     that moves them: a chugging riff, its twin leading or its drone set turning another device of its section on or off by
    ///     the rule between them (<see cref="DeviceMoves" />); and a value set of the song's first section, every appearance's,
    ///     that a section looping it plays too, its riff and bass the first's.
    /// </summary>
    private static IEnumerable<Overridden> DeviceReach(SongDecisions song)
    {
        string Name(int index) => SongDescriptions.RoleName(song.Structure.Roles[song.Played[index]]).ToLowerInvariant();
        // whether an appearance plays a device of its section otherwise than drawn, set nothing at it
        bool Moved(int index, Settable entry, string? option) =>
            song.SectionAt(index).DeviceOf(entry, option) is var device && device.Used != device.Drawn
            && song.Sets.At(song.AppearancesAt[index]).Of(entry, song.KeyOf(song.Played[index]), option) is null;
        var notes = new List<(Set Set, string Note)>();
        foreach (var set in song.Sets.All.Where(x => SongSets.LineDevices.Any(entry => entry.Name == x.Choice)))
        {
            var entry = SongSets.Settable[set.Choice];
            foreach (var index in Reached(song, set))
            {
                var own = song.SectionAt(index).DeviceOf(entry, set.Option);
                if (own.Used == own.Drawn)
                    continue;
                foreach (var (target, option, words) in DeviceMoves.Where(x => x.Source == entry && x.Option == set.Option).SelectMany(x => x.Targets))
                    if (Moved(index, target, option))
                        notes.Add((set, $"{words} {(song.SectionAt(index).DeviceOf(target, option).Used.Value == 1 ? "play" : "stop")}{(words.EndsWith('s') ? "" : "s")} here, as {DeviceWords(entry, set.Option!, own.Used.Value == 1)}"));
            }
            if (set.Appearance is not null)
                continue;
            for (var index = 0; index < song.Played.Count; index++)
                if (song.SectionAt(index).LinesFrom is { } source && song.KeyOf(source) == set.Section && Moved(index, entry, set.Option))
                    notes.Add((set, $"the {Name(index)} that loops it plays it too"));
        }
        return notes.Distinct().Select(x => new Overridden("note", x.Note)
            { Section = x.Set.Section.Value, Choice = x.Set.Choice, Option = SongSets.Settable[x.Set.Choice].ByOption ? x.Set.Option : null, Appearance = x.Set.Appearance });
    }

    /// <summary>
    ///     The devices of its drums or its band a section plays otherwise than it drew, set nothing of their own there, told on
    ///     the set that moves them: a polymeter set turning the push off or on, as its cycle runs across the changes; a stop or
    ///     ensemble hits set turning the polymeter off or on, as the band strikes the bar's first beat, and a stop set taking
    ///     the bar the section's ensemble hits would strike or giving it back; and a polymeter set of the song's first section,
    ///     every appearance's, that a section looping it plays too. None where the stages deciding them were left out.
    /// </summary>
    private static IEnumerable<Overridden> DrumDeviceReach(SongDecisions song, SongDraft staged)
    {
        string Name(int index) => SongDescriptions.RoleName(song.Structure.Roles[song.Played[index]]).ToLowerInvariant();
        // whether an appearance plays a device otherwise than drawn, set nothing at it
        bool Unset(int index, Settable entry, string option) => song.Sets.At(song.AppearancesAt[index]).Of(entry, song.KeyOf(song.Played[index]), option) is null;
        bool Moved(SectionValueTrace? value) => value is not null && value.Used.Value != value.Drawn.Value;
        var pushing = song.Pushing(staged.PolymeterValues);
        var notes = new List<(Set Set, string Note)>();
        foreach (var set in song.Sets.All.Where(x => x.Choice == SongSets.Polymeter.Name || x.Choice == SongSets.Stops.Name || x.Choice == SongSets.EnsembleHits.Name))
        {
            foreach (var index in Reached(song, set))
            {
                var variant = song.VariantAt(index);
                var cycle = staged.PolymeterValues.GetValueOrDefault(variant);
                if (set.Choice == SongSets.Polymeter.Name)
                {
                    if (Moved(cycle) && Moved(pushing[variant].Value) && Unset(index, SongSets.Push, "changes"))
                        notes.Add((set, pushing[variant].Plays ? "its changes are pushed now, as no cycle runs across them" : "its changes stay on the bar, as its cycle runs across them"));
                    continue;
                }
                var own = set.Choice == SongSets.Stops.Name
                    ? song.Stopping.Values.IsEmpty ? null : song.Stopping.Values[index]
                    : song.Hitting.Values.GetValueOrDefault(variant)?.Value;
                if (!Moved(own))
                    continue;
                if (Moved(cycle) && Unset(index, SongSets.Polymeter, "cycle"))
                    notes.Add((set, cycle!.Used.Value == 1 ? "its polymeter plays now, as the band no longer strikes the bar's first beat" : "its polymeter stops, as the band strikes the bar's first beat"));
                // the bar its ensemble hits strike, its last, taken by stop time or given back
                var span = song.Form.Map.Sections[index];
                var bar = span.Bar(span.BarCount - 1);
                bool Strikes(ImmutableArray<(double Start, double End, double BarDuration)> bars) => bars.Any(x => Math.Abs(x.Start - bar.Start) < 1e-9);
                if (set.Choice == SongSets.Stops.Name && Strikes(song.Hitting.Unset) != Strikes(song.Hitting.Bars) && Unset(index, SongSets.EnsembleHits, "hits"))
                    notes.Add((set, Strikes(song.Hitting.Bars) ? "its ensemble hits strike its last bar now, as stop time leaves it" : "its ensemble hits give way to stop time, which plays their bar"));
            }
            if (set.Choice != SongSets.Polymeter.Name || set.Appearance is not null)
                continue;
            for (var index = 0; index < song.Played.Count; index++)
                if (song.SectionAt(index).LinesFrom is { } source && song.KeyOf(source) == set.Section && Moved(staged.PolymeterValues.GetValueOrDefault(song.VariantAt(index)))
                    && Unset(index, SongSets.Polymeter, "cycle"))
                    notes.Add((set, $"the {Name(index)} that loops it plays it too"));
        }
        return notes.Distinct().Select(x => new Overridden("note", x.Note) { Section = x.Set.Section.Value, Choice = x.Set.Choice, Appearance = x.Set.Appearance });
    }

    /// <summary>
    ///     What a drum's role set otherwise than its section drew reaches beyond the drum, told on the set: a lead role it
    ///     leaves, which the kit gives another drum or none; a lead role it is set that another drum keeps leading, the drum
    ///     playing it beside; and other sections' kits changed, as the song joins a drum the section's kit takes in or leaves
    ///     out to one of them to keep every drum heard (<see cref="DrumCoverage.CoverAlike" />), told of the section's drums'
    ///     roles set together where more than one moves its kit, as the kit is chosen again by them all. Ghost notes and hat
    ///     rolls follow the roles the song gives its drums, not a section's.
    /// </summary>
    private static IEnumerable<Overridden> DrumRoleReach(SongDecisions song)
    {
        var notes = new List<(Set Set, string Note)>();
        // a section's drums' roles set that play otherwise than drawn
        bool Moves(Set set, int id) => song.DrumRoleAt(id, SongSets.Settable[set.Choice]) is { } value && value.Used != value.Drawn;
        foreach (var set in song.Sets.All.Where(x => SongSets.DrumOfEntry(x.Choice) is not null))
        {
            var drum = SongSets.DrumOfEntry(set.Choice)!;
            var name = drum.Name.ToLowerInvariant();
            foreach (var id in Reached(song, set).Select(index => song.Played[index]).Distinct())
            {
                if (!Moves(set, id))
                    continue;
                var (value, drums) = (song.DrumRoleAt(id, SongSets.Settable[set.Choice])!, song.Drums[id]);
                var (drawn, used) = (SongSets.DrumRoleOf(value.Drawn.Option!), SongSets.DrumRoleOf(value.Used.Option!));
                string Role(DrumRole role) => SongSets.NameOfRole(role);
                if (drums.DrawnKit.Leads.GetValueOrDefault(drawn) == drum)
                    notes.Add((set, drums.Kit.Leads.GetValueOrDefault(drawn) is { } other
                        ? $"the {other.Name.ToLowerInvariant()} takes the {Role(drawn)} the {name} leaves"
                        : $"no drum keeps the {Role(drawn)} the {name} leaves"));
                if (drums.Kit.Leads.GetValueOrDefault(used) is { } leader && leader != drum)
                    notes.Add((set, $"the {leader.Name.ToLowerInvariant()} still leads the {Role(used)}, the {name} playing it beside"));
                // the drums this section's kit takes in or leaves out against the unset song's, and the other sections a drum of
                // them moves into or out of
                var moved = drums.Kit.Drums.Except(song.DrumsUnset[id].Kit.Drums).Union(song.DrumsUnset[id].Kit.Drums.Except(drums.Kit.Drums)).ToHashSet();
                string[] others = [..song.Drums.Keys.Order().Where(x => song.KeyOf(x) != song.KeyOf(id))
                    .Where(x => song.Drums[x].Kit.Drums.Except(song.DrumsUnset[x].Kit.Drums).Union(song.DrumsUnset[x].Kit.Drums.Except(song.Drums[x].Kit.Drums)).Any(moved.Contains))
                    .Select(x => SongDescriptions.RoleName(song.Structure.Roles[x]).ToLowerInvariant()).Distinct()];
                if (others.Length == 0)
                    continue;
                var together = song.Sets.All.Count(x => x.Section == set.Section && SongSets.DrumOfEntry(x.Choice) is not null && Moves(x, id)) > 1;
                notes.Add((set, together
                    ? $"to keep every drum heard, the song changes the kit of its {string.Join(" and ", others)}, by the drums' roles set here together"
                    : $"to keep every drum heard, the song changes the kit of its {string.Join(" and ", others)}"));
            }
        }
        return notes.Distinct().Select(x => new Overridden("note", x.Note) { Section = x.Set.Section.Value, Choice = x.Set.Choice, Appearance = x.Set.Appearance });
    }

    /// <summary>
    ///     The devices of a part's sound an appearance plays otherwise than it drew, set nothing of their own there, told on the
    ///     set that moves them: a part's picking set, finer or coarser than drawn, turning its build off or on, as its steps can
    ///     climb or cannot from where it picks (<see cref="Articulations.Choose" />). None where the stage deciding them was left out.
    /// </summary>
    private static IEnumerable<Overridden> SoundDeviceReach(SongDecisions song, SongDraft staged) =>
        (from set in song.Sets.All
            where set.Option == "picked" && SongSets.Tremolos.Values.Any(x => x.Name == set.Choice)
            let entry = SongSets.Settable[set.Choice]
            from index in Reached(song, set)
            let built = staged.StageDevice(song, entry, "built", index).Value
            where built is not null && built.Used.Value != built.Drawn.Value
                  && song.Sets.At(song.AppearancesAt[index]).Of(entry, song.KeyOf(song.Played[index]), "built") is null
            select new Overridden("note", built.Used.Value == 1 ? "its coarser picking leaves the build room to climb" : "its finer picking leaves the build no room to climb")
            {
                Section = set.Section.Value, Choice = set.Choice, Option = set.Option, Appearance = set.Appearance
            }).Distinct();

    /// <summary>
    ///     The devices a device of a section turns on or off by its rules (<see cref="SectionGenerator" />), each with the words
    ///     that name it: a chugging riff its drone and its bass's octaves, its twin leading its chugs, its drone and its power
    ///     chords, and its drone its power chords; made when asked, as the entries are made of the genre choices, whose own
    ///     making reads this class's.
    /// </summary>
    private static (Settable Source, string Option, (Settable Target, string? Option, string Words)[] Targets)[] DeviceMoves =>
    [
        (SongSets.Riff, "chugs", [(SongSets.Riff, "drone", "the drone"), (SongSets.OctaveBass, "octaves", "the bass's octaves")]),
        (SongSets.TwinLead, "twin", [(SongSets.Riff, "chugs", "the riff's chugs"), (SongSets.Riff, "drone", "the drone"), (SongSets.Riff, "powerChords", "the riff's power chords")]),
        (SongSets.Riff, "drone", [(SongSets.Riff, "powerChords", "the riff's power chords")])
    ];

    /// <summary>What a riff's device or its twin's leading set does, playing or not, as a note tells why another device moves.</summary>
    private static string DeviceWords(Settable entry, string option, bool plays) => (option, plays) switch
    {
        ("chugs", true) => "the riff chugs",
        ("chugs", false) => "the riff no longer chugs",
        ("twin", true) => "the twin leads",
        ("twin", false) => "the twin no longer leads",
        ("drone", true) => "the riff drones",
        _ => "the riff no longer drones"
    };

    /// <summary>
    ///     Why a bass set to play octaves plays them on no note of the appearances it reaches, all alike: its having no weak note
    ///     after another of its chord on its own line, or every such note's doubling another part's line, walking or leading into
    ///     the next chord; none where more than one thing or its range holds them back.
    /// </summary>
    private static string? OctavesNote(BassOctaves octaves) => octaves switch
    {
        BassOctaves.NoCandidate => "octaves need a busier bass: set its speed",
        BassOctaves.Doubles => "the bass doubles another part's line here, which takes no octaves",
        BassOctaves.Walks => "the bass walks here, which takes no octaves",
        BassOctaves.Leads => "the bass's every repeat leads into the next chord here, which takes no octaves",
        _ => null
    };

    /// <summary>
    ///     What a tempo set reaches beyond the appearances it is set, each told once: every appearance that plays another tempo
    ///     than it would without the set, its section's later ones that keep the tempo it played at, and those after it that take
    ///     theirs by a metric ratio from the one before, as far as the chain goes; and the hook intro (<see cref="HookNote" />).
    /// </summary>
    private static IEnumerable<string> TempoNotes(SongDecisions song, SongDraft staged, Set set)
    {
        var reached = Reached(song, set).ToHashSet();
        var without = SectionTempo.Play(staged.TempoDraws, song.Played, SongStages.TemposSet(new SongSets(song.Sets.All.Where(x => x != set)), song));
        var notes = new List<string>();
        for (var index = 0; index < song.Played.Count; index++)
            if (!reached.Contains(index) && Math.Abs(staged.Tempos[index].Tempo - without[index].Tempo) > 1e-9)
                notes.Add(song.KeyOf(song.Played[index]) == set.Section && staged.TempoDraws[index].Keeps
                    ? "the section's later appearances keep it, where they keep their tempo"
                    : "the sections after it that take their tempo by a metric ratio from the one before follow it");
        foreach (var index in reached.Where(x => staged.Tempos[x].Rule is null))
            if (HookNote(staged, index, staged.Hook is { } hook && hook.Still && hook.KeyAlike && Math.Abs(without[index].Tempo - without[0].Tempo) < 1e-9) is { } note)
                notes.Add(note);
        return notes.Distinct();
    }

    /// <summary>
    ///     What a who-plays or a texture set reaches beyond the appearances it is set, each told once: a part set to rest where the
    ///     song brings it in, which comes in after it; the section's next appearance it does not reach, where what the set
    ///     changes of the parts resting is what that appearance's own draws rest, which it keeps as parts only join, the
    ///     section's later ones following it; and the hook intro, which quotes an appearance it changes.
    /// </summary>
    private static IEnumerable<string> Reach(SongDecisions song, Set set)
    {
        var reached = Reached(song, set).ToHashSet();
        var part = set.Choice == SongSets.Plays.Name ? SongSets.PartOf(set.Option!) : (TrackRole?)null;
        var name = part is { } named ? SongDescriptions.PartName(named) : null;
        var notes = new List<string>();
        foreach (var index in reached.Order())
        {
            var section = song.Sections[index];
            var unset = section.Unset!;
            if (part is { } entering && set.Value == 0 && section.Entering.Contains(entering) && section.Resting.Contains(entering))
                notes.Add($"the {name} {(entering == TrackRole.Drum ? "come" : "comes")} in after it instead, where {(entering == TrackRole.Drum ? "their" : "its")} draws play {(entering == TrackRole.Drum ? "them" : "it")}");
            var changed = section.Resting.SymmetricExcept(unset.Resting);
            if (Next(song, index) is { } next && !reached.Contains(next) && changed.Intersect(song.Sections[next].DrawnResting) is { IsEmpty: false } follows)
                notes.Add(part is { } own && follows.Contains(own)
                    ? set.Value == 1
                        ? $"the {name} {(own == TrackRole.Drum ? "play" : "plays")} in the section's later appearances too, as parts only join"
                        : $"the section's later appearances rest the {name} too, as parts only join"
                    : "the section's later appearances follow the parts it plays, as parts only join");
            if (song.Form.Map.Intro is { Kind: IntroKind.Hook } intro && intro.Source == index && song.Form.Map.Origin > 1e-9
                && (!changed.IsEmpty || section.TextureKind != unset.Texture || !section.PhraseSilent.SequenceEqual(unset.PhraseSilent, SetComparer) || !section.AloneParts.SetEquals(unset.Alone)))
                notes.Add("the hook intro quotes it as it plays here");
        }
        return notes.Distinct();
    }

    /// <summary>
    ///     Whether a who-solos set reaches beyond the appearances it is set: one it reaches playing its part otherwise than it
    ///     would unset, whose solo rests or plays parts otherwise for it, that its section's next appearance, which the set does
    ///     not reach, would rest by its own draws, keeping them as parts only join (<see cref="Reach" />).
    /// </summary>
    private static bool SoloReach(SongDecisions song, Set set)
    {
        var reached = Reached(song, set).ToHashSet();
        return reached.Any(index => song.Soloing.Values.TryGetValue((index, set.Choice, set.Option!), out var value) && value.Used != value.Drawn
                                    && song.Soloing.Moved.TryGetValue(index, out var moved)
                                    && Next(song, index) is { } next && !reached.Contains(next) && !moved.Intersect(song.Sections[next].DrawnResting).IsEmpty);
    }

    // parts' sets compared by their parts
    private static readonly IEqualityComparer<ImmutableHashSet<TrackRole>> SetComparer = EqualityComparer<ImmutableHashSet<TrackRole>>.Create((x, y) => x!.SetEquals(y!), x => x.Count);

    /// <summary>The section's next appearance after one, none where it plays no more.</summary>
    private static int? Next(SongDecisions song, int index) =>
        Enumerable.Range(index + 1, song.Played.Count - index - 1).Cast<int?>().FirstOrDefault(later => song.Played[later!.Value] == song.Played[index]);

    /// <summary>
    ///     A value of a section's harmony set that does not fit it, as a musician reads it (<see cref="HarmonyMisfit" />): a
    ///     pace its phrase does not divide into; a template whose roots its chords' count does not divide, the pace that would
    ///     where one does; or one a root of which its scale lacks above its home chord, named by its numeral and its chord in
    ///     the appearance's key; its own chords, whose count its chords' does not divide, with the counts that would; a template
    ///     its own chords play in place of; led by the section's other set that makes it not fit, where one does.
    /// </summary>
    /// <param name="tonic">The appearance's tonic as it starts, a pitch class.</param>
    internal static string Words(HarmonyMisfit misfit, int tonic)
    {
        static string Span(double bars) => bars switch { 0.5 => "half a bar", 1 => "a bar", 2 => "two bars", _ => throw new ArgumentOutOfRangeException(nameof(bars), bars, null) };
        static string Pace(double bars) => bars switch { 0.5 => "two a bar", 1 => "a bar each", 2 => "two bars each", _ => throw new ArgumentOutOfRangeException(nameof(bars), bars, null) };
        if (misfit.Kind == HarmonyMisfitKind.Phrase)
            return $"a phrase of {misfit.PhraseBars} bars does not divide into chords {Span(misfit.Bars)} long";
        if (misfit.Kind == HarmonyMisfitKind.OwnChords)
            return "the chords you typed play";
        if (misfit.Kind == HarmonyMisfitKind.Home)
        {
            string NumeralOn(int step) => ChordNames.Numeral(step, misfit.Scale!.Offsets, ChordNames.Of(ChordNames.Triad(step, misfit.Scale.Offsets)));
            return $"its chords centre on {NumeralOn(0)}: {NumeralOn(misfit.Step.Mod(Scales.StepCount))} is no home";
        }
        var cause = misfit.Cause is var (entry, option)
            ? entry == SongSets.Mode ? $"with its mode set to {SongSets.ScaleOf(option).Name}, " : $"with its chords' pace set to {Pace(HarmonicRhythm.BarsOf(option))}, "
            : "";
        if (misfit.Kind == HarmonyMisfitKind.Chords)
        {
            // the counts that divide its chords' and may be given, the most first
            var counts = Enumerable.Range(1, misfit.Chords).Where(x => misfit.Chords % x == 0 && x <= SongSets.Chords.MaxCount).Reverse().ToArray();
            return $"{cause}the chords change {misfit.Chords} times {(misfit.FirstFourBars ? "in its phrase's first four bars" : "here")}: give "
                   + $"{string.Join(", ", counts[..^1])} or {counts[^1]}";
        }
        var template = misfit.Template!;
        var split = template.Label.IndexOf(", ", StringComparison.Ordinal);
        var name = $"{template.Label[(split + 2)..]} ({template.Label[..split]})";
        if (misfit.Kind == HarmonyMisfitKind.Count)
            return $"{cause}{name} is {template.Steps.Length} chords, and the chords change {misfit.Chords} times{(misfit.FirstFourBars ? " in its phrase's first four bars" : "")}"
                   + (misfit.Remedy is { } remedy ? $": set the chords {Pace(remedy)}" : "");
        var (scale, home) = (misfit.Scale!, misfit.Home.Mod(Scales.StepCount));
        var triad = ChordNames.Of(ChordNames.Triad(home, scale.Offsets));
        var homeChord = $"{ChordNames.Numeral(home, scale.Offsets, triad)} ({ChordNames.KeyNames[(tonic + scale.Offsets[home]).Mod(12)]}{triad.Suffix})";
        var needs = ChordNames.DegreeNumeral(misfit.Step, misfit.Semitones);
        return cause + misfit.Kind switch
        {
            HarmonyMisfitKind.Interval => $"{name} needs a {needs} above the section's home chord, here {homeChord}, and {scale.Name} has none there",
            HarmonyMisfitKind.MajorFifth => $"{name} needs a major {needs} above the section's home chord, here {homeChord}, and {scale.Name} neither makes nor raises one there",
            _ => $"{name} needs a major or minor chord on {needs} above the section's home chord, here {homeChord}, and {scale.Name} makes neither there"
        };
    }

    /// <summary>
    ///     A misfit in a few words, as an option the editor cannot offer says it beside its name (<see cref="Words" /> in full):
    ///     "4 chords, 2 here", "no ♭VII above its home", "a phrase of 3 bars".
    /// </summary>
    internal static string ShortWords(HarmonyMisfit misfit)
    {
        string Needs() => ChordNames.DegreeNumeral(misfit.Step, misfit.Semitones);
        return misfit.Kind switch
        {
            HarmonyMisfitKind.Count => $"{misfit.Template!.Steps.Length} chords, {misfit.Chords} here",
            HarmonyMisfitKind.Interval => $"no {Needs()} above its home",
            HarmonyMisfitKind.MajorFifth => $"no major {Needs()} above its home",
            HarmonyMisfitKind.Quality => $"no chord on {Needs()} above its home",
            HarmonyMisfitKind.Phrase => $"a phrase of {misfit.PhraseBars} bars",
            _ => throw new ArgumentOutOfRangeException(nameof(misfit), misfit.Kind, null)
        };
    }

    /// <summary>
    ///     The rule an appearance plays a value set it otherwise by, or not to be heard, read from what it plays, none where it
    ///     plays it as set, by the entry's own wording of it (<see cref="SectionValueRules" />).
    /// </summary>
    private static string? SectionValueOverridden(SongDecisions song, SongDraft staged, Set set, int index) => SectionValueRules[set.Choice](song, staged, set, index);

    /// <summary>
    ///     Each value of a section's own the editor sets, by its entry's name, and the rule an appearance plays it otherwise by,
    ///     none where it plays it as set: a length its pattern of several phrases plays as near as it can; a time feel a
    ///     breakdown plays in half time, and one no drums keep, where the song or the appearance has none, the drums mark the
    ///     song's form or solo; who plays and a texture by their rules (<see cref="PlaysOverridden" />, <see cref="TextureOverridden" />);
    ///     a key and a tempo by the rule the stage that plays them recorded, the song's first appearance's, the song's, and a
    ///     loop's key, its source's (<see cref="SongDraft.Keys" />, <see cref="SongDraft.Tempos" />); a mode by the rule its
    ///     harmony recorded (<see cref="HarmonySets" />), the first section's the song's and a loop's its source's; a progression
    ///     and a chords' pace by theirs, a loop's, a vamp's, planing's or the fact of one that does not fit, named where it
    ///     applied, a template's own chords played in its place among them; a section's own chords by theirs alike; a part's
    ///     instrument by the plan's, its appearance's form holding it to one (<see cref="SongDraft.Programs" />); a meter by the
    ///     rule its section recorded, the first's the song's (<see cref="MeterValue" />); a device of the bass, the riff or the
    ///     melody, and of the harmony, by the rule its section recorded (<see cref="GeneratedSection.Devices" />); a part's rhythm, feel,
    ///     figure and arpeggio by the rule recorded where it was played otherwise (<see cref="PartValue" />); a line's stepwiseness and
    ///     dynamics by a loop's, as its section recorded them (<see cref="GeneratedSection.Devices" />), or by the doubling the part
    ///     plays another's line by throughout the appearance (<see cref="SongDraft.Doublings" />); and none for an energy.
    /// </summary>
    internal static ImmutableDictionary<string, Func<SongDecisions, SongDraft, Set, int, string?>> SectionValueRules => SectionValueRuleTable.Rules;

    // the table made when first asked, in a class of its own, as the entries are made of the genre choices, whose own making
    // reads this class's
    private static class SectionValueRuleTable
    {
        public static readonly ImmutableDictionary<string, Func<SongDecisions, SongDraft, Set, int, string?>> Rules =
            new Dictionary<string, Func<SongDecisions, SongDraft, Set, int, string?>>
            {
                [SongSets.Length.Name] = (song, _, set, index) =>
                {
                    var section = song.Sections[index];
                    // its passes, a deceiving cadence's last played again aside, which is a note of the cadence's, not an override
                    var passes = section.Deceptive is null ? section.Plays : section.Plays - 1;
                    return passes * section.Meter.Phrases == SectionLength.PlaysOf(set.Option!) ? null
                        : $"its pattern is {section.Meter.PatternBarCount} bars, played {passes} {(passes == 1 ? "time" : "times")}, {passes * section.Meter.PatternBarCount} bars";
                },
                [SongSets.TimeFeel.Name] = (song, _, set, index) =>
                {
                    var section = song.Sections[index];
                    if (song.Absent.Contains(TrackRole.Drum) || !section.HasDrums)
                        return "no drums play here to keep its time";
                    if (song.DrumJob == DrumJob.Marks)
                        return "the song's drums mark its form, keeping no time";
                    // the drummer soloing, as the song's descriptions tell it (SongDescriptions)
                    if (song.Solos.TryGetValue(index, out var solo) && solo.IsDrumSolo)
                        return "a drum solo plays here";
                    return section.TimeFeel == SongSets.TimeFeelOf(set.Option!) ? null
                        : section.Breakdown ? "a breakdown plays in half time"
                        : throw new InvalidOperationException($"Section {song.Played[index]}'s time feel is set {set.Option} and played {section.TimeFeel} with no rule to play it so.");
                },
                [SongSets.Plays.Name] = (song, _, set, index) => PlaysOverridden(song, set, index),
                [SongSets.Texture.Name] = (song, _, set, index) => TextureOverridden(song, SongSets.TextureOf(set.Option!), index),
                [SongSets.Key.Name] = (_, staged, set, index) => staged.Keys[index] is { Rule: { } rule } key && key.Used != (int)set.Value!.Value
                    ? rule == StageRule.First ? "plays first: set the song's key" : "follows the section it loops"
                    : null,
                [SongSets.Tempo.Name] = (_, staged, set, index) =>
                    staged.Tempos[index] is { Rule: StageRule.First } tempo && Math.Abs(tempo.Tempo - SongSets.TempoOf(set.Option!)) > 1e-9 ? "plays first: set the song's tempo" : null,
                [SongSets.Mode.Name] = (song, _, set, index) => song.SectionAt(index).HarmonySets.Of(SongSets.Mode) is { Rule: { } rule } mode && mode.Used.Option != set.Option
                    ? rule == StageRule.First ? "plays first: its mode is the song's: set the song's scale" : LoopRule(song, index)
                    : null,
                [SongSets.Progression.Name] = (song, staged, set, index) => HarmonyRule(song, staged, SongSets.Progression, set, index),
                [SongSets.HarmonicRhythm.Name] = (song, staged, set, index) => HarmonyRule(song, staged, SongSets.HarmonicRhythm, set, index),
                [SongSets.Chords.Name] = (song, staged, set, index) => HarmonyRule(song, staged, SongSets.Chords, set, index),
                [SongSets.Meter.Name] = (song, _, set, index) => song.MeterValues[song.Played[index]] is { Rule: StageRule.First } meter && Meter.NameOf(meter.Used) != set.Option
                    ? "plays first: its meter is the song's: set the song's meter"
                    : null,
                // its energy, which every appearance it reaches plays as set
                [SongSets.Energy.Name] = (_, _, _, _) => null
            }.Concat(SongSets.LineDevices.Select(x => KeyValuePair.Create(x.Name, (Func<SongDecisions, SongDraft, Set, int, string?>)((song, _, set, index) => DeviceRule(song, x, set, index)))))
            .Concat(SongSets.DrumDevices.Select(x => KeyValuePair.Create(x.Name, (Func<SongDecisions, SongDraft, Set, int, string?>)((song, staged, set, index) =>
                DrumDeviceRule(song, staged, x, set, index)))))
            .Concat(SongSets.HarmonyDevices.Select(x => KeyValuePair.Create(x.Name, (Func<SongDecisions, SongDraft, Set, int, string?>)((song, _, _, index) =>
                song.SectionAt(index).DeviceOf(x, x.Options[0]).Rule is { } rule ? HarmonyDeviceWords(song, x, rule, index) : null))))
            .Concat(SongSets.StageDevices.Select(x => KeyValuePair.Create(x.Name, (Func<SongDecisions, SongDraft, Set, int, string?>)((song, staged, set, index) =>
                StageDeviceRule(song, staged, x, set, index)))))
            .Concat(SongSets.Instruments.Select(x => KeyValuePair.Create(x.Value.Name, (Func<SongDecisions, SongDraft, Set, int, string?>)((song, staged, set, index) =>
                InstrumentRule(song, staged, x.Key, set, index)))))
            .Concat(SongSets.SoundDevices.Select(x => KeyValuePair.Create(x.Name, (Func<SongDecisions, SongDraft, Set, int, string?>)((song, staged, set, index) =>
                staged.StageDevice(song, x, set.Option, index).Value is { Rule: { } rule } ? SoundDeviceWords(song, staged, x, set.Option, rule, index) : null))))
            .Concat(SongSets.SoloDevices.Select(x => KeyValuePair.Create(x.Name, (Func<SongDecisions, SongDraft, Set, int, string?>)((song, _, set, index) =>
                song.Soloing.Values.GetValueOrDefault((index, x.Name, set.Option!)) is { Rule: not null } ? SoloCause(song, x, set.Option!, index) : null))))
            .Concat(SongSets.DrumRoleDevices.Select(x => KeyValuePair.Create(x.Name, (Func<SongDecisions, SongDraft, Set, int, string?>)((song, _, set, index) =>
                song.DrumRoleAt(song.Played[index], x) is { Rule: { } rule } value && value.Used.Option != set.Option ? DrumRoleWords(song, x, rule, index) : null))))
            .Concat(SongSets.PartEntries.Except(SongSets.LineValues).Select(x => KeyValuePair.Create(x.Name, (Func<SongDecisions, SongDraft, Set, int, string?>)((song, staged, set, index) =>
                PartRule(song, staged, x, set, index)))))
            // a line's values a loop's riff and bass play as the section it loops does, as their section recorded it, and none to be
            // heard where the part plays another's line throughout the appearance (DoublingRule)
            .Concat(SongSets.LineValues.Select(x => KeyValuePair.Create(x.Name, (Func<SongDecisions, SongDraft, Set, int, string?>)((song, staged, set, index) =>
                song.SectionAt(index).DeviceOf(x, null) is var value && value.Rule is StageRule.Loop ? LoopRule(song, index)
                // a value set at what the song drew, which the copy plays as it would unset
                : Math.Abs(value.Drawn.Value!.Value - set.Value!.Value) < 1e-9 ? null
                : DoublingRule(song, staged, x.Part!.Value, index))))).ToImmutableDictionary();

        // why a part's line's values are not heard in an appearance where it plays another part's line, a doubling's, an
        // imitation's or an echo's (SongDraft.Doublings), and plays no note of its own there: every note of it in the appearance
        // a copy, which plays its source's line and accents; none where it plays a note of its own, held on a pedal too, as a walk
        // there, a walk or a phrase its source rests in, which the values reach; a value set at what the song drew asked of none
        private static string? DoublingRule(SongDecisions song, SongDraft staged, TrackRole part, int index)
        {
            if (staged.Doublings.Where(x => x.Index == index && LineDoubling.Pairs[x.Pair].Target == part).Select(x => (DoubledLine?)x).FirstOrDefault() is not { } doubling
                || !song.Playing.TrackOf().TryGetValue(part, out var track))
                return null;
            var delay = doubling.Delay;
            var span = song.Form.Map.Sections[index];
            if (staged.Timeline.TrackTimelineMap[track].EventTimeline.Any(x => span.IsWithin(x.Position) && x.Value.GetStateValue(CompositionStateKinds.Doubled) == 0))
                return null;
            var (name, source) = (SongDescriptions.PartName(part), SongDescriptions.PartName(LineDoubling.Pairs[doubling.Pair].Source));
            return LineDoubling.Echoes(doubling.Pair, delay) ? $"the {name} echoes the {source}'s line here"
                : delay.IsLater ? $"the {name} answers the {source}'s line here, a bar later"
                : $"the {name} doubles the {source}'s line here";
        }

        // the rule an appearance plays a part's rhythm, feel, figure or arpeggio set otherwise by, as the place that played it so
        // recorded it, only where one did (PartValue): a figure's where the figures were laid, by the appearance's section as it
        // plays it (SongDraft.FigureValues); the others' where its section was made, or where the appearance itself was, a heavy
        // one's whole chords (GeneratedSection.PartValues); a loop's worded by the loop, every other's by the cause it recorded
        private static string? PartRule(SongDecisions song, SongDraft staged, Settable entry, Set set, int index)
        {
            var value = GenreChoices.Figures.Where(x => x.Value.Name == entry.Name).Select(x => (FigurePlayer?)x.Key).FirstOrDefault() is { } player
                ? staged.FigureValues.GetValueOrDefault((song.VariantAt(index), player))
                : song.Sections[index].PartValues.FirstOrDefault(x => x.Value.Choice == entry.Name && x.Value.Option == (entry.ByOption ? set.Option : null) && (x.Value.Appearance ?? index) == index);
            return value is null ? null : value.Value.Rule == StageRule.Loop ? LoopRule(song, index) : value.Cause;
        }

        // a rule of a drum's role in words, as a set's or an option's it would play otherwise (DeviceOffers): a section of
        // percussion only, which plays none of the kit's; a breakdown's ground, led by its kick locked to the riff
        // (SectionDrumGenerator.DrawDrums); a song that leaves its drums out or a drum the song does not have is not applied,
        // told already
        internal static string DrumRoleWords(SongDecisions song, Settable entry, StageRule rule, int index)
        {
            var drum = (SongSets.DrumOfEntry(entry.Name) ?? throw new InvalidOperationException($"{entry.Name} is no drum's role.")).Name.ToLowerInvariant();
            return rule switch
            {
                StageRule.Requires => $"the {SongDescriptions.RoleName(song.Structure.Roles[song.Played[index]]).ToLowerInvariant()} plays percussion only, without the {drum}",
                StageRule.Breakdown => $"a breakdown's {drum} leads the ground, locked to its riff",
                _ => throw new InvalidOperationException($"{entry.Name} is played otherwise by {rule}, which no drum's role records.")
            };
        }

        // why who solos or a way of its solo set on plays off in an appearance, as the solo's decision found it
        // (SoloValues.Causes): its first appearance, a breakdown, a calm section, the head played out or a stripped ending,
        // which play none; a part not in the song or not yet, a pitched solo with no melody to take the place of, the drums
        // marking the form or soloing alone; and each way's condition
        internal static string SoloCause(SongDecisions song, Settable entry, string option, int index) =>
            song.Soloing.Causes.TryGetValue((index, entry.Name, option), out var cause) ? cause
                : throw new InvalidOperationException($"{entry.Name} {option} is kept out of appearance {index} by a rule that names no cause.");

        // a rule of a device of a part's sound in words, as a set's or an option's it would play otherwise (DeviceOffers): a calm
        // or a plucked section's broken chords ringing and a calm one's guitars picking no tremolo and building none; a build's
        // condition, as the stage that decides it found it (SongDraft.DeviceCauses); a variant the part's instrument has none of,
        // or its appearance's form holding the part to a program of its own
        internal static string SoundDeviceWords(SongDecisions song, SongDraft staged, Settable entry, string? option, StageRule rule, int index)
        {
            var part = SongSets.PartOfEntry(entry.Name, option) ?? throw new InvalidOperationException($"{entry.Name} is no part's.");
            // the part's track, one of a pitched part's, not the drums'
            int Track() => song.Track(part).Key;
            string Instrument() => GeneralMidi.Programs[staged.Planned[Track()][index].Program].ToLowerInvariant();
            // the filter an effect's entry plays in the appearance, as its row is labelled
            string FilterPlaying() => Enum.GetValues<PartEffect>().Where(x => Expression.FilterOf(x) != StrongEffect.None).Select(SongSets.NameOfEffect)
                .Where(x => staged.StageDevice(song, entry, x, index).Value is { Used.Value: 1 }).Select(x => entry.Words[entry.Options.IndexOf(x)].Label).First();
            return (SongSets.FamilyOf(entry), option, rule) switch
            {
                (_, _, StageRule.Absent) => $"the {SongDescriptions.PartName(part)} {(part == TrackRole.Drum ? "rest" : "rests")} throughout here",
                ("section.articulation", _, StageRule.Calm) => $"the {song.Sections[index].Form.Kind.ToString().ToLowerInvariant()} section breaks its chords slowly: they ring",
                ("section.tremolo", "picked", StageRule.Calm) => "a calm section's guitars ring their broken chords, picking none",
                ("section.tremolo", "built", StageRule.Calm) => "a calm section builds into nothing",
                ("section.tremolo", "built", StageRule.Requires) => CauseOf(song, staged, entry, option, index),
                ("section.articulationMode", _, StageRule.Held) =>
                    $"the {song.Sections[index].Form.Kind.ToString().ToLowerInvariant()} {SongDescriptions.RoleName(song.Structure.Roles[song.Played[index]]).ToLowerInvariant()} "
                    + $"holds the {SongDescriptions.PartName(part)} on {GeneralMidi.Programs[song.Sections[index].Form.Programs[Track()]].ToLowerInvariant()}",
                ("section.articulationMode", _, StageRule.Requires) => InstrumentsOverTime.Variants.ContainsKey(staged.Planned[Track()][index].Program)
                    ? $"the genre leaves the {Instrument()}'s other articulations out, or another part plays them here"
                    : $"{(Instrument() is var name && "aeiou".Contains(name[0]) ? "an" : "a")} {Instrument()} has no other articulation",
                ("section.articulationMode", _, StageRule.Points) => "its instrument's points give it another throughout here, played plain",
                ("section.effect", _, StageRule.Excludes) => $"its {FilterPlaying().ToLowerInvariant()} plays here: one filter at a time, a set one before a drawn one",
                _ => throw new InvalidOperationException($"{entry.Name} {option} is played otherwise by {rule}, which no device of a part's sound records.")
            };
        }

        // the rule a part plays its instrument set otherwise by, as the plan recorded it: its appearance's form holding it to
        // one, a heavy section's strings in tremolo, or its choice points giving it one from the appearance's start, where it is
        // another than set
        private static string? InstrumentRule(SongDecisions song, SongDraft staged, TrackRole part, Set set, int index) =>
            !staged.Programs[index].TryGetValue(part, out var program) || program.Rule is null || SongSets.NameOfProgram(part, program.Used) == set.Option ? null
                : program.Rule is StageRule.Points ? $"its points play the {GeneralMidi.Programs[program.Used].ToLowerInvariant()} from its start"
                : $"the {song.Sections[index].Form.Kind.ToString().ToLowerInvariant()} {SongDescriptions.RoleName(song.Structure.Roles[song.Played[index]]).ToLowerInvariant()} "
                  + $"holds the {SongDescriptions.PartName(part)} on {GeneralMidi.Programs[program.Used].ToLowerInvariant()}";

        // the rule a section plays a device of its bass, its riff or its melody set otherwise by, as the section recorded it
        // (GeneratedSection.Devices): a loop's, playing its source's lines; a breakdown's, whose riff chugs and which no twin
        // leads; the twin's, leading the riff in single notes; another device's of the section that excludes it, as a chugging
        // riff does a drone and a bass's octaves, or a drone power chords; and a bass, a melody or a twin the song leaves out
        private static string? DeviceRule(SongDecisions song, Settable entry, Set set, int index) =>
            song.SectionAt(index).DeviceOf(entry, set.Option).Rule is { } rule ? DeviceWords(song, entry, set.Option, rule, index) : null;

        // a rule of a device of the bass, the riff or the melody in words, as a set's or an option's it would play otherwise
        // (DeviceRule, DeviceOffers)
        internal static string DeviceWords(SongDecisions song, Settable entry, string? option, StageRule rule, int index)
        {
            var section = song.SectionAt(index);
            bool Plays(string riff) => section.DeviceOf(SongSets.Riff, riff).Used.Value == 1;
            return rule switch
            {
                StageRule.Loop when entry == SongSets.TwinLead => "a loop plays the first section's riff, which no twin leads",
                StageRule.Loop => LoopRule(song, index),
                StageRule.Breakdown => entry == SongSets.TwinLead ? "a breakdown has no twin lead" : "a breakdown's riff chugs on its pedal",
                StageRule.Twin => "the riff's twin leads here, the riff in single notes",
                StageRule.Excludes when entry == SongSets.OctaveBass => "the section chugs: its bass plays no octaves",
                StageRule.Excludes when option == "drone" => Plays("chugs") ? "the riff chugs here, on no open string" : "the riff's twin leads here, the riff in single notes",
                StageRule.Excludes => "the riff drones here, in single notes",
                StageRule.Absent when entry == SongSets.TwinLead => "the song has no twin to lead its riff",
                StageRule.Absent => $"the song has no {SongDescriptions.PartName(entry == SongSets.OctaveBass || entry == SongSets.BassCycle ? TrackRole.Bass : TrackRole.Melody)}",
                _ => throw new InvalidOperationException($"{entry.Name} is played otherwise by {rule}, which no device records.")
            };
        }

        // a rule of a device of the harmony in words, as a set's or an option's it would play otherwise (HarmonySets.Devices): a
        // loop's, playing its source's harmony; a vamp's one chord, which holds a turnaround or a deceptive cadence and leaves
        // planing nothing to slide, and planing's shapes, which hold a turnaround or a deceptive cadence; and each device's condition: a turnaround's last bar not on the
        // fifth already, planing's chords enough to slide home by in the song's last section, and a deceptive cadence's chords
        // cadencing home over two passes or more
        internal static string HarmonyDeviceWords(SongDecisions song, Settable entry, StageRule rule, int index) => (entry.Name, rule) switch
        {
            (_, StageRule.Loop) => LoopRule(song, index),
            ("planing", StageRule.Vamp) => "the section vamps on its home: one chord, nothing to slide",
            (_, StageRule.Vamp) => "the section vamps on its home, holding one chord",
            (_, StageRule.Planing) => "the section planes: every chord takes the home chord's shape",
            ("turnaround", StageRule.Requires) => "its last bar turns on the fifth already",
            ("planing", StageRule.Requires) => "the song ends here on two chords, with no slide home between them",
            ("deceptiveCadence", StageRule.Requires) => song.SectionAt(index).Plays < 2
                ? "it plays its pattern once: a deceptive cadence needs a pass to play again"
                : "its chords do not cadence home, from the home chord to the fifth, with a sixth to turn to",
            _ => throw new InvalidOperationException($"{entry.Name} is played otherwise by {rule}, which no device of the harmony records.")
        };

        // the rule an appearance plays a device of its lines or its harmony set otherwise by, as the stage that decides it recorded
        // it, its section's for every appearance of it, or the appearance's own where others play it (HeldDevice), as a drum's
        // device's is; none where the stage that decides it was left out
        private static string? StageDeviceRule(SongDecisions song, SongDraft staged, Settable entry, Set set, int index)
        {
            var (value, held) = staged.StageDevice(song, entry, set.Option, index);
            if (value is null)
                return null;
            var rule = value.Rule ?? (value.Used != value.Drawn && held?.TryGetValue(index, out var own) == true ? own : null);
            return rule is { } by ? StageDeviceWords(song, staged, entry, set.Option, by, index) : null;
        }

        // a rule of a device of the lines or the harmony a stage decides in words, as a set's or an option's it would play
        // otherwise (StageDeviceRule, DeviceOffers)
        internal static string StageDeviceWords(SongDecisions song, SongDraft staged, Settable entry, string? option, StageRule rule, int index)
        {
            string Name(int id) => SongDescriptions.RoleName(song.Structure.Roles[id]).ToLowerInvariant();
            return (entry.Name, option, rule) switch
            {
                ("section.pedal", _, StageRule.Loop) => $"it loops the {Name(song.SectionAt(index).LinesFrom!.Value)}, whose pedal it holds: set the {Name(song.SectionAt(index).LinesFrom!.Value)}'s",
                ("section.pedal", _, StageRule.Absent) => "the song has no bass nor pad to hold it",
                ("section.pedal", _, StageRule.Vamp) => "the section vamps on its home: one chord, nothing to hold a pedal under",
                ("section.pedal", _, StageRule.Requires) => "one chord under the span",
                ("harmonyDevices", _, StageRule.Requires or StageRule.Excludes) => CauseOf(song, staged, entry, option, index),
                ("callAndResponse", _, StageRule.Requires) => "its phrases are of an odd number of bars, with no half to answer",
                ("callAndResponse", _, StageRule.Excludes) => "a solo plays here",
                ("callAndResponse", _, StageRule.Absent) => "no riff nor counter-melody plays its line here to answer the melody",
                ("soloAnswers", _, StageRule.Absent) => "the song has no solo part to answer",
                ("soloAnswers", _, StageRule.Excludes) => song.Solos.ContainsKey(index) ? "a solo plays here" : "the counter-melody plays here, answering the melody itself",
                ("soloAnswers", _, StageRule.Requires) => "the melody sings nothing here, or alone, with no band to answer over",
                ("lineChords", _, StageRule.Absent) => song.Absent.Contains(option == "riff" ? TrackRole.Riff : TrackRole.Melody)
                    ? $"the song has no {SongDescriptions.PartName(option == "riff" ? TrackRole.Riff : TrackRole.Melody)}"
                    : $"the {SongDescriptions.PartName(option == "riff" ? TrackRole.Riff : TrackRole.Melody)} plays no note here",
                ("lineChords", _, StageRule.Requires) => CauseOf(song, staged, entry, option, index),
                _ => throw new InvalidOperationException($"{entry.Name} {option} is played otherwise by {rule}, which no device of the stages records.")
            };
        }

        // why a rule keeps a device of a section's held chords out of an appearance, as the stage that decides it found it, its
        // own where others play it, its variant's otherwise (SongDraft.DeviceCauses)
        internal static string CauseOf(SongDecisions song, SongDraft staged, Settable entry, string? option, int index)
        {
            var variant = song.VariantAt(index);
            return staged.DeviceCauses.TryGetValue((variant, entry.Name, option, index), out var own) ? own
                : staged.DeviceCauses.TryGetValue((variant, entry.Name, option, null), out var cause) ? cause
                : throw new InvalidOperationException($"{entry.Name} {option} is kept out of appearance {index} by a rule that names no cause.");
        }

        // the rule an appearance plays a device of its drums or its band set otherwise by, as the stage that decides it recorded
        // it, its section's for every appearance of it, or the appearance's own where others play it (HeldDevice): a part the
        // song leaves out or the appearance rests, its snare keeping no backbeat or its hi-hat no time, its drums marking the
        // form, a solo's or a polymeter's push, a polymeter's breakdown, stop or loop, and stop time's or ensemble hits'
        // condition, worded by what holds it; none where the stage that decides it was left out
        private static string? DrumDeviceRule(SongDecisions song, SongDraft staged, Settable entry, Set set, int index)
        {
            var variant = song.VariantAt(index);
            var (value, held) = DrumDeviceValue(song, staged, entry, index);
            if (value is null)
                return null;
            var section = song.Sections[index];
            // an appearance's own rule told where the set plays it otherwise than drawn, as a set at the drawn changes nothing:
            // its own hold, or the parts a section's device plays on resting throughout it where others of its appearances
            // play them
            var rests = value.Used.Value == 1 && value.Drawn.Value != 1
                        && (entry == SongSets.Ghosts ? section.RestsThroughout(TrackRole.Drum, false)
                            : entry == SongSets.Polymeter && staged.PolymeterPlans.GetValueOrDefault(variant) is { } plan
                              && plan.Parts.Concat(plan.Kick ? [TrackRole.Drum] : []).All(role => section.RestsThroughout(role, false)));
            var rule = value.Rule ?? (rests ? StageRule.Absent : value.Used.Value == 1 && value.Drawn.Value != 1 && held?.TryGetValue(index, out var own) == true ? own : null);
            return rule is { } by ? DrumDeviceWords(song, staged, entry, by, index) : null;
        }

        // what an appearance drew and played of a device of its drums or its band, as the stage that decides it recorded it, and
        // the appearances' own rules where others play it (HeldDevice); none where the stage was left out
        internal static (SectionValueTrace? Value, ImmutableDictionary<int, StageRule>? Held) DrumDeviceValue(SongDecisions song, SongDraft staged, Settable entry, int index)
        {
            var variant = song.VariantAt(index);
            return entry == SongSets.Ghosts ? (song.Ghosts[variant].Value, null)
                : entry == SongSets.HatRolls ? (song.HatRolls.Values.SingleOrDefault(x => x.Appearance == index), null)
                : entry == SongSets.Push ? song.Pushing(staged.PolymeterValues)[variant] is var push ? (push.Value, push.Held) : default
                : entry == SongSets.Polymeter ? (staged.PolymeterValues.GetValueOrDefault(variant), null)
                : entry == SongSets.Stops ? (song.Stopping.Values.IsEmpty ? null : song.Stopping.Values[index], null)
                : entry == SongSets.EnsembleHits ? song.Hitting.Values.GetValueOrDefault(variant) is { } hits ? (hits.Value, hits.Held) : default
                : throw new InvalidOperationException($"{entry.Name} is no device of the drums'.");
        }

        // a rule of a device of the drums or the band in words, as a set's or an option's it would play otherwise
        // (DrumDeviceRule, DeviceOffers)
        internal static string DrumDeviceWords(SongDecisions song, SongDraft staged, Settable entry, StageRule rule, int index)
        {
            var variant = song.VariantAt(index);
            var drums = song.Absent.Contains(TrackRole.Drum);
            return (entry.Name, rule) switch
            {
                ("ghosts" or "hatRolls", StageRule.Absent) when drums => "the song has no drums",
                ("ghosts", StageRule.Absent) when !song.Tracks.DrumsOf(DrumRole.Backbeat).Any(x => DrumGroups.SnareHeads.Contains(x)) => "no snare of the song's keeps the backbeat to ghost around",
                ("hatRolls", StageRule.Absent) when !song.Tracks.DrumsOf(DrumRole.Time).Contains(DrumGroups.GetTrackNumber(DrumDefinitions.HiHat)) => "the song's hi-hat keeps no time to roll",
                ("ghosts" or "hatRolls", StageRule.Absent) => "the drums rest here",
                ("ghosts", StageRule.Marks) => "the song's drums mark its form, keeping no time to ghost around",
                ("hatRolls", StageRule.Marks) => "the song's drums mark its form, keeping no time to roll",
                ("push", StageRule.Excludes) => staged.Polymeters.Contains(variant)
                    ? "the section runs a polymeter, whose cycle runs across its changes"
                    : "a solo plays here, over changes on the bar",
                ("polymeter", StageRule.Breakdown) => "a breakdown's kick locks to its riff, in no cycle",
                ("polymeter", StageRule.Excludes) => "the section stops or strikes ensemble hits, the band on the bar's first beat",
                ("polymeter", StageRule.Loop) => PolymeterLoopRule(song, staged, index),
                ("polymeter", StageRule.Absent) when staged.PolymeterPlans.ContainsKey(variant) => "no part that plays its cycle plays here, resting or left out by its texture",
                ("polymeter", StageRule.Absent) => "no riff nor bass plays a cycle here: the song leaves them out or pins them to their figures",
                ("section.stops", StageRule.Requires) => song.Solos.ContainsKey(index) ? "a solo plays here, over the band as it was"
                    : index == 0 && song.Form.Map.Intro is { Kind: IntroKind.Entries, Window.IsBefore: false } ? "the intro brings the band in over it"
                    : "its texture brings its parts in over its first phrase",
                ("ensembleHits", StageRule.Requires) => HitsRule(song, index),
                _ => throw new InvalidOperationException($"{entry.Name} is played otherwise by {rule}, which no device of the drums records.")
            };
        }

        // a loop's cycle, its source's: as the source plays it, which a set of the source's reaches; or, where the source's own
        // rules keep its cycle out of it, the cycle the source drew, which the loop plays all the same and a set of the source's
        // at what it plays leaves
        private static string PolymeterLoopRule(SongDecisions song, SongDraft staged, int index)
        {
            var source = SectionVariant.Of(song.SectionAt(index).LinesFrom!.Value);
            var name = SongDescriptions.RoleName(song.Structure.Roles[source.Id]).ToLowerInvariant();
            return !staged.PolymeterPlans.ContainsKey(source)
                ? $"it loops the {name}, whose riff and bass play no cycle: the song leaves them out or pins them to their figures"
                : staged.PolymeterValues[source].Drawn.Value != 1 && staged.PolymeterDrew.Contains(source)
                ? $"it loops the {name}, whose cycle it plays as the {name} drew it, though a breakdown, a stop or resting parts in the {name} keep it out there"
                : $"it loops the {name}, whose cycle it plays: set the {name}'s";
        }

        // why an appearance strikes no ensemble hits into the next section: the song's end, a solo, the intro bringing the band
        // in, a drop, no louder section after it, or stop time in its last bar
        private static string HitsRule(SongDecisions song, int index) =>
            index + 1 >= song.Form.Map.Sections.Length ? "the song ends after it: hits lead into a louder section"
            : song.Solos.ContainsKey(index) ? "a solo plays here, over the band as it was"
            : index == 0 && song.Form.Map.Intro is { Kind: IntroKind.Entries, Window.IsBefore: false } ? "the intro brings the band in over it"
            : song.DropsInto(index) ? "the next section drops, the band falling silent or filtered into it"
            : !song.LiftsInto(index) ? "hits lead into a louder section, and the next is not"
            : "stop time plays its last bar";

        // a loop's harmony, its source's, which a set of the source's reaches; where it loops only as the song's first is set its
        // own chords, which start it on the tonic, that set named
        internal static string LoopRule(SongDecisions song, int index) => song.SectionAt(index).HarmonySets.DrawnLooped
            ? "follows the section it loops: set the first section's"
            : $"with your chords on the {SongDescriptions.RoleName(song.Structure.Roles[song.Played[0]]).ToLowerInvariant()} it loops the "
              + $"{SongDescriptions.RoleName(song.Structure.Roles[song.Played[0]]).ToLowerInvariant()}";

        // the rule a section plays a value of its harmony set otherwise by, as its harmony recorded it (HarmonySets): a loop's
        // and a value that does not fit, its facts worded, where it plays another value; and a vamp's and planing's, which take
        // the set and hold it, one chord, or every chord the home chord's shape, where it is set other than it drew
        private static string? HarmonyRule(SongDecisions song, SongDraft staged, Settable entry, Set set, int index)
        {
            var value = song.SectionAt(index).HarmonySets.Of(entry);
            // degrees as they play, laid over and over through the chords compared
            bool Plays(string? option) => entry.Kind == SetKind.Degrees ? SongSets.PlaysAs(set.Option!, option!) : option == set.Option;
            if (value.Rule is not { } rule || Plays(rule is StageRule.Vamp or StageRule.Planing ? value.Drawn.Option : value.Used.Option))
                return null;
            return rule switch
            {
                StageRule.Loop => LoopRule(song, index),
                StageRule.Vamp => "vamps on its home, holding one chord",
                StageRule.Planing => "planes: every chord takes the home chord's shape",
                // the appearance's tonic as it starts, the song's key and its own
                StageRule.Fit => Words(value.Misfit!, (song.CommonStateMap.GetStateValue(StateKinds.KeyOffset) + staged.Keys[index].Starts).Mod(12)),
                _ => throw new InvalidOperationException($"{entry.Name} is played otherwise by {rule}, which no harmony records.")
            };
        }
    }

    /// <summary>
    ///     The rule an appearance plays a part otherwise than set to play or rest by, the last that changed it there
    ///     (<see cref="GeneratedSection.PlaysRules" />), or a part set to play with no notes in the section, not to be heard;
    ///     none where it plays it as set.
    /// </summary>
    private static string? PlaysOverridden(SongDecisions song, Set set, int index)
    {
        var (section, part) = (song.Sections[index], SongSets.PartOf(set.Option!));
        var name = SongDescriptions.PartName(part);
        if (!song.SectionAt(index).HasNotes(part))
            return set.Value == 1 ? $"the {name} {(part == TrackRole.Drum ? "have" : "has")} no notes here" : null;
        if (section.Resting.Contains(part) != (set.Value == 1))
            return null;
        // a part set otherwise than it plays, which a rule changed from what it was set, the set landing as it is
        return (section.PlaysRules[part], set.Value == 1) switch
        {
            (PlaysRule.Breakdown, true) => "a breakdown leaves out its lines and its pad",
            (PlaysRule.Breakdown, false) => "a breakdown plays its riff, its bass and its drums",
            (PlaysRule.Entering, _) => $"the song brings the {name} in here",
            (PlaysRule.Calm, true) => "a calm section leaves out its guitars but the one breaking its chords",
            (PlaysRule.Calm, false) => "a calm section keeps the guitar breaking its chords",
            (PlaysRule.Harmony, _) => "some part must hold the harmony",
            (PlaysRule.Silent, _) => "the section would fall silent",
            (PlaysRule.Solo, _) => "a solo plays here",
            (PlaysRule.Texture, _) => "its texture plays one part alone throughout",
            var (rule, _) => throw new ArgumentOutOfRangeException(nameof(set), rule, null)
        };
    }

    /// <summary>
    ///     The rule an appearance plays a texture otherwise than set by, the last that changed it there
    ///     (<see cref="GeneratedSection.TextureRule" />); none where it plays it as set.
    /// </summary>
    private static string? TextureOverridden(SongDecisions song, TextureKind kind, int index) => song.Sections[index] is var section && section.TextureKind == kind
        ? null
        : section.TextureRule switch
        {
            TextureRule.PreChorus => "a pre-chorus builds into the chorus, never thinning nor playing one part alone",
            TextureRule.BreakdownChorus => "a breakdown chorus builds up from the voice",
            TextureRule.Phrases => "it plays one phrase, too few to bring its parts in one by one",
            TextureRule.Parts => "too few of its parts play to bring them in one by one",
            TextureRule.NoneAlone => "none of its parts can play it alone",
            TextureRule.KeepsTexture => "it plays every part through, as the song's opening or its stripped ending has it",
            TextureRule.Breakdown => "a breakdown plays every part through",
            TextureRule.Solo => "a solo plays here",
            var rule => throw new ArgumentOutOfRangeException(nameof(index), rule, $"Section {song.Played[index]}'s texture is set {kind} and played {section.TextureKind} with no rule to play it so.")
        };

    /// <summary>The random sequence a stage of the song of the given seed draws from.</summary>
    internal static IGenerationContext CreateStream(ulong seed, SongStream stream)
    {
        return new GenerationContext(Seeds.Derive(seed, (int)stream));
    }

    /// <summary>A stream's own sequence for a place in it, such as a facet of the song's unconventionality, a part or an appearance.</summary>
    internal static IGenerationContext CreateStream(ulong seed, SongStream stream, long place)
    {
        return new GenerationContext(Seeds.Derive(Seeds.Derive(seed, (int)stream), place));
    }

    /// <summary>A stream's own sequence for a section, by its key (<see cref="SongStructure.KeyOf" />), never its id.</summary>
    internal static IGenerationContext CreateStream(ulong seed, SongStream stream, SectionKey section) => CreateStream(seed, stream, section.Value);

    /// <summary>The tempos a song may play at, as multiples of <see cref="Meter.BaseTempo" />, slowest first: every one the draw can land on.</summary>
    public static ImmutableArray<double> TempoOptions { get; } =
    [
        ..Enumerable.Range(0, 5)
            .SelectMany(rank => DyadicRankDistribution.GetMultiplierDistributionSlice(rank, 0.75, 1.5))
            .Distinct()
            .Order()
    ];

    /// <summary>How far a range's lean of 1 skews a draw across it: its place to the power of e to the minus this.</summary>
    public const double RangeLeanSkew = 1;

    /// <summary>
    ///     A tempo in a range of amounts (<see cref="GenreChoices.TempoOf" />), leaning to its middle, as the mean of two
    ///     draws across it does, or to an end by its lean, at a whole number of beats a minute.
    /// </summary>
    internal static double TempoIn(IGenerationContext context, (double From, double To, double Lean) range)
    {
        var tempo = GenreChoices.TempoOf(Across(context, range));
        return Math.Round(tempo * Meter.BaseTempo) / Meter.BaseTempo;
    }

    /// <summary>
    ///     The bands of a genre's tempo range, its slow, middle and fast thirds, a song's drawn in one of them where the genre
    ///     weighs them, as a jazz record is a ballad, a medium or a burner and seldom between: a genre's alone.
    /// </summary>
    public static ImmutableArray<(TempoBand Band, ByConvention Weight)> TempoBands { get; } =
        [(TempoBand.Slow, new(0, 0, 0)), (TempoBand.Middle, new(0, 0, 0)), (TempoBand.Fast, new(0, 0, 0))];

    /// <summary>A range of amounts narrowed to one of its thirds, its lean kept.</summary>
    internal static (double From, double To, double Lean) InBand((double From, double To, double Lean) range, TempoBand band) =>
        (range.From + (range.To - range.From) * (int)band / 3, range.From + (range.To - range.From) * ((int)band + 1) / 3, range.Lean);

    /// <summary>A length in a range of amounts (<see cref="GenreChoices.LengthOf" />), in seconds, drawn as a tempo is in its range.</summary>
    internal static double LengthIn(IGenerationContext context, (double From, double To, double Lean) range) => GenreChoices.LengthOf(Across(context, range));

    /// <summary>A mood in a range of amounts (<see cref="Mood.OfAmount" />), drawn as a tempo is in its range.</summary>
    internal static double MoodIn(IGenerationContext context, (double From, double To, double Lean) range) => Mood.OfAmount(Across(context, range));

    /// <summary>An amount in a range, leaning to its middle, as the mean of two draws across it does, or to an end by its lean.</summary>
    private static double Across(IGenerationContext context, (double From, double To, double Lean) range) =>
        range.From + (range.To - range.From) * Math.Pow((context.GenerateDouble() + context.GenerateDouble()) / 2, Math.Exp(-RangeLeanSkew * range.Lean));
}

/// <summary>
///     The random sequences of a song's stages, each derived from the song's seed by its number, which must stay as it
///     is: a new stage takes a new number.
/// </summary>
internal enum SongStream
{
    Rhythm = 1,
    Drums = 2,
    Harmony = 3,
    SongState = 4,
    Melody = 5,
    Common = 6,
    Structure = 7,
    Sections = 8,
    Form = 9,
    Fills = 10,
    Dynamics = 11,
    Percussion = 12,
    DrumStrokes = 13,
    DrumRoles = 14,
    DrumSetup = 15,
    MelodyImprovisation = 16,
    Intro = 17,
    Groove = 18,
    Panning = 19,
    SongForm = 20,
    KeyChange = 22,
    BassFills = 24,
    Meter = 25,
    Unconventionality = 26,
    Feel = 27,
    Parts = 28,
    LineDoubling = 30,
    Solos = 31,
    SoloLines = 32,
    InstrumentsOverTime = 33,
    Expression = 34,
    PartSound = 35,
    SectionKey = 36,
    SectionTempo = 38,
    SectionMeter = 39,
    Polymeter = 40,
    Effects = 41,
    Soloist = 43,
    DrumSolo = 44,
    SoloChords = 45,
    LateEntries = 46,
    LineChords = 47,
    SoloAnswers = 48,
    MelodyFills = 49,
    KeyPreparation = 50,
    SoloMotifs = 51,
    TempoRamps = 52,
    DrumSoloStacks = 53,
    CounterFills = 54,
    MelodyChords = 55,
    LastRepeat = 56,
    InstrumentFamilies = 57,
    TwinTimbres = 58,
    SongEnds = 59,
    DrumCoverage = 60,
    UnheardLandings = 61,
    Kit = 62,
    PartFeel = 63,
    SoloistSolo = 64,
    DrumSoloFeet = 65,
    DrumSoloPlayers = 66,
    GenreLength = 67,
    SectionPhrases = 68,
    HookIntro = 69,
    Strum = 70,
    Drops = 71,
    StopTime = 72,
    Reharmonisation = 73,
    Pushes = 74,
    Legato = 75,
    Roll = 76,
    SectionPedal = 77,
    InnerLines = 78,
    Pins = 79,
    HatRolls = 80,
    Stabs = 81,
    DrumMarks = 82,
    Ornaments = 84,
    Room = 85,
    Insertion = 86,
    DrumJob = 87,
    Figures = 88,
    StrongEffects = 89,
    Tone = 90,
    Tape = 91,
    MixFilter = 92,
    Pinch = 93,
    Mutations = 94,
    DrumSoloOstinato = 95,
    DrumSoloStickings = 96,
    DropKind = 97,
    DrumSoloMotifs = 98,
    SoloTrades = 99,
    OpeningAlone = 100,
    Ghosts = 101,
    SoloTwins = 102,
    PartTracks = 104,
    BlockHarmony = 105,
    DrumOrnaments = 106,
    SectionPhraseBars = 107,
    ShortBars = 108,
    DrumGroup = 109,
    LetRing = 110,
    CallAndResponse = 111,
    SoloAnswerVoicings = 112,
    SoloAnswerMotifs = 113,
    EnsembleHits = 114,
    Darkness = 115,
    Intensity = 116,
    BreakdownChorus = 117,
    CounterRuns = 118,
    FrameArpeggio = 119,
    DeadNotes = 120,
    TempoBand = 121,
    LooseFigures = 122,
    SoloGhosts = 123,
    BuildRoll = 124,
    RiffTurnarounds = 125,
    TimeChanges = 126,
    Stops = 127,
    StopReturns = 128,
    DrumSoloFlams = 129,
    DrumSoloThemes = 130,
    DrumSoloSounds = 131,
    SoloHits = 132,
    SoloPickups = 133,
    DrumSoloPickups = 134,
    SoloSpace = 135,
    SoloRhythm = 136,
    SurfDrops = 137,
    SoloRolls = 138,
    Tremolo = 139,
    FillFeet = 140,
    Rubato = 141,
    ReharmonisationKinds = 142,
    MoodEnergy = 143,
    TremoloThrough = 144,
    TremoloBuild = 145,
    HeadOut = 146,
    SoloFigures = 147,
    SoloOwnFigures = 148,
    SoloRepeats = 149,
    SoloSettles = 150,
    BrokenPulse = 151,
    ArpeggioVocabulary = 152,
    ArpeggioRhythm = 153,
    ArpeggioColour = 154,
    MutatingSongs = 155,
    MutatingSections = 156,
    Waltz = 157,
    Suspensions = 158,
    FiguresUnderSolos = 159,
    FigureSounds = 160,
    DoublingDelay = 161,
    WalkUps = 162,
    SoloBackgrounds = 163,
    Strums = 164,
    CourseReaders = 165
}

/// <summary>A third of a genre's tempo range (<see cref="SongGenerator.TempoBands" />).</summary>
public enum TempoBand
{
    Slow,
    Middle,
    Fast
}

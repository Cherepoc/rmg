using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using static Rmg.Tests.Sets.DrumDeviceValueTest;
using static Rmg.Tests.Sets.LineDeviceValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     Who solos in an appearance and how, as the editor sets it (<see cref="SongSets.Soloing" />, <see cref="SongSets.SoloWays" />),
///     and the solo part's instrument (<see cref="SongSets.Instruments" />): the record of what each appearance drew and played and
///     the rule that played a set otherwise (<see cref="SectionValueTrace" />). Each song starts as no set has it
///     (<see cref="TestCorpus.Unset" />); each rule's case made by the song given, another set or the genre, never found among songs.
/// </summary>
public sealed class SoloValueTest
{
    /// <summary>Every option of who solos and of its ways, as its record names it.</summary>
    internal static readonly (Settable Entry, string Option)[] Options = [..SongSets.SoloDevices.SelectMany(e => e.Options.Select(o => (e, o)))];

    /// <summary>What an appearance drew and played of who solos or a way of it, by its place among the song's sections; none where the song leaves the part out.</summary>
    internal static SectionValueTrace? SoloAt(CorpusSong song, int index, Settable entry, string option) =>
        song.Trace.Where(x => x.Point == TracePoints.SectionValue).Select(x => (SectionValueTrace)x.Value!)
            .SingleOrDefault(x => x.Choice == entry.Name && x.Option == option && x.Appearance == index);

    /// <summary>An appearance's solo as the song recorded it, none where it plays none.</summary>
    internal static SoloPlan? SoloOf(CorpusSong song, int index) =>
        song.Trace.Where(x => x.Point == TracePoints.Solo).Select(x => ((int Index, SoloPlan Solo))x.Value!).Where(x => x.Index == index).Select(x => x.Solo).SingleOrDefault();

    /// <summary>Who solos or a way of it set one appearance on or off.</summary>
    internal static Set SoloSet(CorpusSong song, int index, Settable entry, string option, double value) =>
        new Set(FormOf(song).KeyOf(song.Map.Sections[index].SectionId), entry.Name, option, value) { Appearance = AppearanceOf(song, index) };

    /// <summary>Who solos set one appearance, a part on or off.</summary>
    internal static Set WhoSet(CorpusSong song, int index, TrackRole part, double value) => SoloSet(song, index, SongSets.Soloing, SongSets.NameOfPart(part), value);

    /// <summary>A genre whose later sections solo half the time and whose solos play every way half the time.</summary>
    internal static readonly Genre SoloHalves = GenreOf((GenreChoices.Solos, "sections", 0.5), (GenreChoices.Solos, "trades", 0.5), (GenreChoices.Solos, "twins", 0.5),
        (GenreChoices.Solos, "hits", 0.5), (GenreChoices.Solos, "own", 0.5), (GenreChoices.Solos, "rolls", 0.5), (GenreChoices.Solos, "backgrounds", 0.5));

    /// <summary>A band of every part a solo may be played by or backed by: the solo part, the melody, the chords, a riff, a counter-melody, a bass and the drums.</summary>
    internal static readonly ImmutableDictionary<TrackRole, bool> Band = PartsOf((TrackRole.Solo, true), (TrackRole.Melody, true), (TrackRole.Chords, true), (TrackRole.Riff, true),
        (TrackRole.CounterMelody, true), (TrackRole.Bass, true), (TrackRole.Drum, true));

    // the corpus's songs and songs soloing half the time
    internal static IEnumerable<CorpusSong> Mixed(int corpus, int halves) => TestCorpus.Stream(corpus).Select(TestCorpus.Unset).Concat(SongsOf(SoloHalves, Band, halves));

    // a part's notes in an appearance's own stretch, the drums' every group's
    private static TimelineItem<RealizedNote>[] NotesIn(CorpusSong song, TrackRole role, int index)
    {
        var span = song.Map.Sections[index];
        return
        [
            ..song.Song.TrackDefinitions.Where(x => x.Value.Role == role).SelectMany(x => song.Song.Notes!.TryGetValue(x.Key, out var notes) ? notes : Enumerable.Empty<TimelineItem<RealizedNote>>())
                .Where(x => x.IsWithin(span.Start, span.End))
        ];
    }

    // a solo as text, its soloists in order and its other values, none for none
    private static string Said(SoloPlan? solo) => solo is null ? "none" : $"{string.Join(", ", solo.Soloists)} {solo with { Soloists = [] }}";

    // whether a note is a solo's
    private static bool Soloed(TimelineItem<RealizedNote> note) => note.Value.State.GetStateValue(CompositionStateKinds.LineSolo) != 0;

    // what the song tells of a set of who solos or of a way, played otherwise or played and something more
    private static Overridden[] Said(CorpusSong song, Settable entry, string option, string what) =>
        [..song.Song.Edits!.Overridden.Where(x => x.What == what && x.Choice == entry.Name && x.Option == option)];

    // an appearance, neither the first nor one the song keeps every solo out of, where a part may be set to solo, no rule
    // refusing it, and that plays no solo: the middle one's where it is such; none where the song has none
    private static int? Free(CorpusSong song, TrackRole part, bool soloing = false)
    {
        int[] free =
        [
            ..Enumerable.Range(1, song.Map.Sections.Length - 1).Where(i => SoloAt(song, i, SongSets.Soloing, SongSets.NameOfPart(part)) is { Refused.IsEmpty: true }
                                                                           && (soloing || SoloOf(song, i) is null))
        ];
        return free.Length == 0 ? null : free.MinBy(i => Math.Abs(i - song.Map.Sections.Length / 2));
    }

    /// <summary>
    ///     Every appearance set who solos and every way of its solo at what it drew plays the song as it was, note for note, and
    ///     is never told played otherwise: in the corpus's songs and in songs that solo and play every way half the time.
    /// </summary>
    [Test]
    public async Task ASoloSetAtTheDrawn_PlaysTheSongAsItWas()
    {
        var (on, soloed) = (0, 0);
        foreach (var song in Mixed(32, 16))
        {
            Set[] sets =
            [
                ..Enumerable.Range(0, song.Map.Sections.Length).SelectMany(i => Options.Select(x => (x, Value: SoloAt(song, i, x.Entry, x.Option)))
                    .Where(x => x.Value is not null).Select(x => SoloSet(song, i, x.x.Entry, x.x.Option, x.Value!.Drawn.Value!.Value)))
            ];
            on += sets.Count(x => x.Value == 1);
            soloed += Enumerable.Range(0, song.Map.Sections.Length).Count(i => SoloOf(song, i) is not null);
            var set = With(song, sets);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => SongSets.SoloDevices.Any(e => e.Name == x.Choice)).Select(x => $"{x.Choice} {x.Option}: {x.Rule}")).IsEmpty()
                .Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{on} values set on as drawn, {soloed} solos");
        await Assert.That(soloed).IsGreaterThan(16);
    }

    /// <summary>
    ///     A part set to solo in a later appearance that plays none, where no rule refuses it, solos there, its record played as
    ///     set: a pitched part's line on its own track, marked a solo's, every time, the melody, whose place it takes, playing none
    ///     of its own there; and every appearance before it plays its solo as it did: in the corpus's songs and in songs that solo
    ///     half the time.
    /// </summary>
    [Test]
    public async Task APartSetToSolo_SolosThere_TheMelodyResting()
    {
        var songs = 0;
        foreach (var song in Mixed(48, 16))
        {
            // a pitched part but the melody, the solo part's where the song has it, which plays its line
            if (Solos.Soloists.Select(x => x.Part).Where(x => x is not (TrackRole.Melody or TrackRole.Drum)).Select(x => (Part: x, Index: Free(song, x))).FirstOrDefault(x => x.Index is not null) is not
                { Index: { } index } chosen)
                continue;
            songs++;
            var part = chosen.Part;
            var set = With(song, WhoSet(song, index, part, 1));
            var because = $"seed {song.Seed}, {part} at {index}";
            var value = SoloAt(set, index, SongSets.Soloing, SongSets.NameOfPart(part))!;
            await Assert.That((value.Drawn.Value, value.Used.Value, value.Rule)).IsEqualTo((0.0, 1.0, (StageRule?)null)).Because(because);
            await Assert.That(SoloOf(set, index)?.Soloists.Contains(part)).IsEqualTo(true).Because(because);
            await Assert.That(NotesIn(set, TrackRole.Melody, index).Where(x => !Soloed(x))).IsEmpty().Because(because);
            await Assert.That(NotesIn(set, part, index).Any(Soloed)).IsTrue().Because(because);
            foreach (var before in Enumerable.Range(0, index))
                await Assert.That(Said(SoloOf(set, before))).IsEqualTo(Said(SoloOf(song, before))).Because($"{because}, before at {before}");
        }
        Console.WriteLine($"{songs} songs set a part to solo, each heard soloing on its track");
        await Assert.That(songs).IsGreaterThan(32);
    }

    /// <summary>A genre whose later sections solo every time they can.</summary>
    private static readonly Genre SoloAlways = GenreOf((GenreChoices.Solos, "sections", 1));

    /// <summary>
    ///     A pitched solo's every soloist set not to solo leaves the appearance as no solo: none recorded, no note of it a solo's,
    ///     each soloist's record played as set: in songs whose later sections solo every time they can.
    /// </summary>
    [Test]
    public async Task ASoloSetOff_LeavesTheMelody()
    {
        var (songs, sung) = (0, 0);
        foreach (var song in SongsOf(SoloAlways, Band, 24))
        {
            if (Enumerable.Range(1, song.Map.Sections.Length - 1).Where(i => SoloOf(song, i) is { IsDrumSolo: false }).Cast<int?>().FirstOrDefault() is not { } index)
                continue;
            songs++;
            var soloists = Solos.Soloists.Select(x => x.Part).Where(x => SoloAt(song, index, SongSets.Soloing, SongSets.NameOfPart(x)) is { Drawn.Value: 1 }).ToArray();
            var set = With(song, [..soloists.Select(x => WhoSet(song, index, x, 0))]);
            var because = $"seed {song.Seed} at {index}";
            await Assert.That(SoloOf(set, index)).IsNull().Because(because);
            foreach (var part in soloists)
                await Assert.That(SoloAt(set, index, SongSets.Soloing, SongSets.NameOfPart(part))!.Used.Value).IsEqualTo(0).Because($"{because}, {part}");
            await Assert.That(SongParts.All.SelectMany(x => NotesIn(set, x, index)).Where(Soloed)).IsEmpty().Because(because);
            if (NotesIn(set, TrackRole.Melody, index).Length > 0)
                sung++;
        }
        Console.WriteLine($"{songs} songs set a solo off, the melody sung in {sung}");
        await Assert.That(songs).IsGreaterThan(16);
        await Assert.That(sung).IsGreaterThan(songs / 2);
    }

    /// <summary>
    ///     The song's first appearance never solos: every part and every way offered off by its rule before any is set, in
    ///     words and in short, and a part set to solo there playing none, the rule recorded and told: in the corpus's songs.
    /// </summary>
    [Test]
    public async Task TheFirstAppearance_NeverSolos()
    {
        const string words = "plays first: the song's first appearance never solos";
        foreach (var song in TestCorpus.Stream(16).Select(TestCorpus.Unset))
        {
            var offers = song.Song.Offers!.Appearances[0].Options;
            foreach (var (entry, option) in Options.Where(x => SoloAt(song, 0, x.Entry, x.Option) is not null))
            {
                var because = $"seed {song.Seed}, {entry.Name} {option}";
                await Assert.That(SoloAt(song, 0, entry, option)!.Refused).IsEquivalentTo([new RefusedValue(new SetValue(option, 1), StageRule.First)]).Because(because);
                await Assert.That(offers.Where(x => x.Choice == entry.Name && x.Option == option)).IsEquivalentTo([new SetOffer(entry.Name, option, null, words, "plays first") { Value = 1 }])
                    .Because(because);
            }
            var set = With(song, WhoSet(song, 0, TrackRole.Melody, 1));
            var melody = SoloAt(set, 0, SongSets.Soloing, "melody")!;
            await Assert.That((melody.Used.Value, melody.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.First)).Because($"seed {song.Seed}");
            await Assert.That(SoloOf(set, 0)).IsNull().Because($"seed {song.Seed}");
            await Assert.That(Said(set, SongSets.Soloing, "melody", "set").Select(x => x.Rule)).IsEquivalentTo([words]).Because($"seed {song.Seed}");
        }
    }

    /// <summary>
    ///     A breakdown plays no solo whatever is set, the part set to solo and a way set on there played off by the breakdown's
    ///     rule, recorded and told: in djent songs whose bridge, neither first nor a loop, breaks down.
    /// </summary>
    [Test]
    public async Task ABreakdown_PlaysNoSolo()
    {
        var genre = GenrePresets.With("djent", (GenreChoices.Breakdown, [("sections", 1)]), (GenreChoices.TimeChanges, [("songs", 1)]), (GenreChoices.Loop, [("sections", 0)]));
        var bridged = new GivenForm(new SongStructure([0, 1, 0, 1, 2, 1],
            ImmutableDictionary<int, SectionRole>.Empty.Add(0, SectionRole.Verse).Add(1, SectionRole.Chorus).Add(2, SectionRole.Bridge)));
        var songs = 0;
        foreach (var song in SongsOf(genre, Band, 16, form: bridged))
        {
            const int id = 2;
            await Assert.That(BreaksDown(song, id)).IsTrue().Because($"seed {song.Seed}");
            songs++;
            var index = AppearancesOf(song, id)[0];
            var set = With(song, WhoSet(song, index, TrackRole.Solo, 1), SoloSet(song, index, SongSets.SoloWays, "trades", 1));
            await Assert.That(SoloOf(set, index)).IsNull().Because($"seed {song.Seed}");
            foreach (var (entry, option) in new[] { (SongSets.Soloing, "solo"), (SongSets.SoloWays, "trades") })
            {
                var value = SoloAt(set, index, entry, option)!;
                await Assert.That((value.Used.Value, value.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Breakdown)).Because($"seed {song.Seed}, {option}");
                await Assert.That(Said(set, entry, option, "set").Select(x => x.Rule)).IsEquivalentTo(["a breakdown plays no solo, its band resting to its chugs"]).Because($"seed {song.Seed}, {option}");
            }
        }
        await Assert.That(songs).IsEqualTo(16);
    }

    /// <summary>A genre whose quieter sections turn calm, breaking their chords, a black metal band's.</summary>
    private static readonly Genre Calming = GenrePresets.With("blackMetal", (GenreChoices.LouderForms, new[] { ("quieter", 1.0) }));

    /// <summary>A calm section plays no solo whatever is set, the part set to solo there played off by its rule, recorded and told: in songs whose quieter sections turn calm.</summary>
    [Test]
    public async Task ACalmSection_PlaysNoSolo()
    {
        var calm = 0;
        foreach (var song in SongsOf(Calming, Band, 48))
        {
            var calms = song.Trace.Where(x => x.Point == TracePoints.SectionForm && (SectionFormKind)x.Value! == SectionFormKind.Calm).Select(x => x.Section).ToHashSet();
            var index = Enumerable.Range(1, song.Map.Sections.Length - 1).FirstOrDefault(i => calms.Contains(song.Map.Sections[i].SectionId), -1);
            if (index < 0)
                continue;
            calm++;
            var set = With(song, WhoSet(song, index, TrackRole.Melody, 1));
            var value = SoloAt(set, index, SongSets.Soloing, "melody")!;
            await Assert.That((value.Used.Value, value.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Calm)).Because($"seed {song.Seed}");
            await Assert.That(Said(set, SongSets.Soloing, "melody", "set").Select(x => x.Rule)).IsEquivalentTo(["a calm section plays no solo, its guitars resting to its broken chords"])
                .Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{calm} songs set a calm section to solo");
        await Assert.That(calm).IsGreaterThan(8);
    }

    /// <summary>A genre whose drums mark the form.</summary>
    private static readonly Genre Marking = GenreOf((GenreChoices.DrumJob, "marks", 1));

    /// <summary>
    ///     Where the song's drums mark its form, the drums set to solo and a pitched solo set to trade with them play neither,
    ///     the drums' rule recorded and told, the pitched solo playing alone: in songs whose genre's drums mark the form.
    /// </summary>
    [Test]
    public async Task DrumsMarkingTheForm_NeitherSoloNorTrade()
    {
        var songs = 0;
        foreach (var song in SongsOf(Marking, Band, 24))
        {
            if (Free(song, TrackRole.Melody) is not { } index)
                continue;
            songs++;
            var because = $"seed {song.Seed} at {index}";
            var drums = With(song, WhoSet(song, index, TrackRole.Drum, 1));
            var drum = SoloAt(drums, index, SongSets.Soloing, "drum")!;
            await Assert.That((drum.Used.Value, drum.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Marks)).Because(because);
            await Assert.That(Said(drums, SongSets.Soloing, "drum", "set").Select(x => x.Rule)).IsEquivalentTo(["the song's drums mark its form, keeping no groove to solo from"]).Because(because);
            var trading = With(song, WhoSet(song, index, TrackRole.Melody, 1), SoloSet(song, index, SongSets.SoloWays, "trades", 1));
            var trades = SoloAt(trading, index, SongSets.SoloWays, "trades")!;
            await Assert.That((trades.Used.Value, trades.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Marks)).Because(because);
            await Assert.That(SoloOf(trading, index)?.Soloists.ToArray()).IsEquivalentTo([TrackRole.Melody]).Because(because);
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>
    ///     A pitched part set to solo where no melody plays for it to take the place of plays none, its rule recorded and told;
    ///     and a part the song leaves out, which no appearance records, set to solo is not applied: in songs given no melody,
    ///     and songs given no bass.
    /// </summary>
    [Test]
    public async Task APartNotPlaying_NeverSolos()
    {
        var songs = 0;
        foreach (var song in SongsOf(SoloHalves, PartsOf((TrackRole.Melody, false), (TrackRole.Chords, true), (TrackRole.Bass, false)), 16))
        {
            var index = song.Map.Sections.Length / 2;
            if (index == 0)
                continue;
            songs++;
            await Assert.That(SoloAt(song, index, SongSets.Soloing, "bass")).IsNull().Because($"seed {song.Seed}");
            await Assert.That(SoloAt(song, index, SongSets.Soloing, "chords")!.Refused.Select(x => x.Rule)).IsEquivalentTo([StageRule.Absent]).Because($"seed {song.Seed}");
            var set = With(song, WhoSet(song, index, TrackRole.Chords, 1), WhoSet(song, index, TrackRole.Bass, 1));
            var chords = SoloAt(set, index, SongSets.Soloing, "chords")!;
            await Assert.That((chords.Used.Value, chords.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Absent)).Because($"seed {song.Seed}");
            await Assert.That(Said(set, SongSets.Soloing, "chords", "set").Select(x => x.Rule)).IsEquivalentTo(["no melody plays here for a solo to take the place of"]).Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.NotApplied.Where(x => x.Choice == SongSets.Soloing.Name).Select(x => (x.Part, x.Reason))).IsEquivalentTo([("bass", "the song has no bass")])
                .Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsGreaterThan(12);
    }

    /// <summary>
    ///     The drums solo alone or trading: set to solo with a pitched part not set to trade, they leave it to it, their rule
    ///     recorded and told; with the solo set to trade, they take their turns, soloing as set; set not to solo, the solo set to
    ///     trade takes none, its trades' rule recorded and told; set alone, a drum solo plays: in songs that solo half the time.
    /// </summary>
    [Test]
    public async Task TheDrums_SoloAlone()
    {
        var songs = 0;
        foreach (var song in SongsOf(SoloHalves, Band, 32))
        {
            if (Free(song, TrackRole.Drum) is not { } index || SoloAt(song, index, SongSets.Soloing, "melody") is not { Refused.IsEmpty: true })
                continue;
            songs++;
            var because = $"seed {song.Seed} at {index}";
            var trades = SoloSet(song, index, SongSets.SoloWays, "trades", 0);
            var both = With(song, WhoSet(song, index, TrackRole.Drum, 1), WhoSet(song, index, TrackRole.Melody, 1), trades);
            var drum = SoloAt(both, index, SongSets.Soloing, "drum")!;
            await Assert.That((drum.Used.Value, drum.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Requires)).Because(because);
            await Assert.That(SoloOf(both, index)!.Soloists.Contains(TrackRole.Melody)).IsTrue().Because(because);
            await Assert.That(Said(both, SongSets.Soloing, "drum", "set").Select(x => x.Rule)).IsEquivalentTo(["the drums solo alone: set the solo's trades for them to take turns with the others"])
                .Because(because);
            var trading = With(song, WhoSet(song, index, TrackRole.Drum, 1), WhoSet(song, index, TrackRole.Melody, 1), trades with { Value = 1 });
            await Assert.That(SoloAt(trading, index, SongSets.Soloing, "drum")!.Used.Value).IsEqualTo(1).Because(because);
            await Assert.That(SoloOf(trading, index)?.TradesWithDrums).IsEqualTo(true).Because(because);
            var barred = With(song, WhoSet(song, index, TrackRole.Drum, 0), WhoSet(song, index, TrackRole.Melody, 1), trades with { Value = 1 });
            var traded = SoloAt(barred, index, SongSets.SoloWays, "trades")!;
            await Assert.That((traded.Used.Value, traded.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Requires)).Because(because);
            await Assert.That(Said(barred, SongSets.SoloWays, "trades", "set").Select(x => x.Rule)).IsEquivalentTo(["the drums are set not to solo, taking no turns"]).Because(because);
            await Assert.That(SoloOf(barred, index)!.Soloists.Contains(TrackRole.Drum)).IsFalse().Because(because);
            var alone = With(song, WhoSet(song, index, TrackRole.Drum, 1));
            await Assert.That(SoloOf(alone, index)?.IsDrumSolo).IsEqualTo(true).Because(because);
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>A genre whose sections solo nothing but the solo part's own solo the song places.</summary>
    private static readonly Genre SoloistOnly = GenreOf((GenreChoices.Solos, "sections", 0));

    /// <summary>
    ///     The solo part set not to solo where the song placed its own solo plays none there, told as a note, and the song
    ///     places it nowhere else: in songs given the solo part and a melody, whose sections solo nothing else.
    /// </summary>
    [Test]
    public async Task TheSoloPartSetOff_WhereTheSongPlacedIt_IsNotPlacedElsewhere()
    {
        var songs = 0;
        foreach (var song in SongsOf(SoloistOnly, PartsOf((TrackRole.Solo, true), (TrackRole.Melody, true)), 24))
        {
            int[] soloed = [..Enumerable.Range(0, song.Map.Sections.Length).Where(i => SoloOf(song, i) is not null)];
            if (soloed is not [var index])
                continue;
            await Assert.That(SoloOf(song, index)!.Soloists.ToArray()).IsEquivalentTo([TrackRole.Solo]).Because($"seed {song.Seed}");
            songs++;
            var set = With(song, WhoSet(song, index, TrackRole.Solo, 0));
            await Assert.That(Enumerable.Range(0, set.Map.Sections.Length).Where(i => SoloOf(set, i) is not null)).IsEmpty().Because($"seed {song.Seed}");
            await Assert.That(Said(set, SongSets.Soloing, "solo", "note").Select(x => x.Rule)).Contains("the song placed its solo part here; it is not placed elsewhere")
                .Because($"seed {song.Seed}");
            await Assert.That(Said(set, SongSets.Soloing, "solo", "set")).IsEmpty().Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>A genre whose soloist is the solo part alone.</summary>
    private static readonly Genre SoloPartOnly = GenreOf((GenreChoices.Solos, "sections", 0.5), (GenreChoices.Soloists, "solo", 1));

    /// <summary>
    ///     A part outside the genre's soloists set to solo plays it all the same, the genre's offers leaving it out, as the page
    ///     marks it not one of the genre's: in songs whose genre's soloist is the solo part alone, given a bass.
    /// </summary>
    [Test]
    public async Task APartOutsideTheGenresSoloists_SolosAllTheSame()
    {
        var songs = 0;
        foreach (var song in SongsOf(SoloPartOnly, PartsOf((TrackRole.Solo, true), (TrackRole.Melody, true), (TrackRole.Bass, true)), 24))
        {
            await Assert.That(song.Song.Offers!.Genre[SongSets.Soloing.Name]).IsEquivalentTo(["solo"]).Because($"seed {song.Seed}");
            if (Free(song, TrackRole.Bass) is not { } index)
                continue;
            songs++;
            var set = With(song, WhoSet(song, index, TrackRole.Bass, 1));
            await Assert.That(SoloAt(set, index, SongSets.Soloing, "bass")!.Used.Value).IsEqualTo(1).Because($"seed {song.Seed}");
            await Assert.That(SoloOf(set, index)!.Soloists.ToArray()).IsEquivalentTo([TrackRole.Bass]).Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>A genre whose solo part answers the melody in every section.</summary>
    private static readonly Genre Answering = GenreOf((GenreChoices.SoloAnswers, "sections", 1), (GenreChoices.Solos, "sections", 0));

    /// <summary>
    ///     The solo part set an instrument in a later appearance it answers in plays it there, its record played as set, its
    ///     answers on it or its colours: in songs given the solo part, whose solo part answers the melody in every
    ///     section it can.
    /// </summary>
    [Test]
    public async Task TheSoloPart_PlaysTheInstrumentSet()
    {
        var (songs, answered) = (0, 0);
        var entry = SongSets.Instruments[TrackRole.Solo];
        foreach (var song in SongsOf(Answering, PartsOf((TrackRole.Solo, true), (TrackRole.Melody, true)), 32))
        {
            // a later appearance the solo part answers in
            if (Enumerable.Range(1, song.Map.Sections.Length - 1).Where(i => NotesIn(song, TrackRole.Solo, i).Any(x => !Soloed(x))).Cast<int?>().FirstOrDefault() is not { } index)
                continue;
            var drawn = SoundValueTest.SoundAt(song, index, entry, null)!.Drawn.Option!;
            var own = ((PitchInstrumentTrack)song.Song.TrackDefinitions[song.Song.Track(TrackRole.Solo)]).InstrumentCode;
            var option = SongSets.RoleOptionsOf(entry)!.Value.First(x => x != drawn && SongSets.ProgramOf(TrackRole.Solo, x) != own);
            var program = SongSets.ProgramOf(TrackRole.Solo, option);
            songs++;
            var set = With(song, SoundValueTest.SoundSet(song, index, entry, null, new SetValue(option, null)));
            var value = SoundValueTest.SoundAt(set, index, entry, null)!;
            await Assert.That((value.Drawn.Option, value.Used.Option)).IsEqualTo((drawn, option)).Because($"seed {song.Seed}");
            var answers = NotesIn(set, TrackRole.Solo, index).Where(x => !Soloed(x)).ToArray();
            if (answers.Length > 0)
                answered++;
            // on it, or on its colours, a variant or a driven guitar's pinched harmonics
            var played = InstrumentsOverTime.OwnSounds(program);
            await Assert.That(answers.All(x => played.Contains(InstrumentsOverTime.ProgramOf(x.Value.State, own)))).IsTrue().Because($"seed {song.Seed} at {index}");
        }
        Console.WriteLine($"{songs} songs set the solo part an instrument where it answers, {answered} answering on it");
        await Assert.That(songs).IsGreaterThan(8);
        await Assert.That(answered).IsEqualTo(songs);
    }

    /// <summary>
    ///     Each way of a solo set on where its solo cannot take it plays off, its condition recorded and told, the other ways set
    ///     off: trades, a line of its own, a twin, backgrounds and rolls under a drum solo set, which strikes hits set on; hits
    ///     under a pitched solo set, rolls under a solo of its own, a twin under two soloists not one to twin, backgrounds with no part to back
    ///     it, and every way where no solo plays: in songs that solo half the time.
    /// </summary>
    [Test]
    public async Task EachWay_WhereItsSoloCannotTakeIt_PlaysOff()
    {
        var songs = 0;
        // the ways set on with the soloists given, all others off, and what each plays and why where it plays off
        async Task Plays(CorpusSong song, int index, TrackRole[] soloists, (string Way, string? Cause)[] ways)
        {
            var parts = Solos.Soloists.Select(x => x.Part).Where(x => SoloAt(song, index, SongSets.Soloing, SongSets.NameOfPart(x)) is not null);
            var set = With(song, [..parts.Select(x => WhoSet(song, index, x, soloists.Contains(x) ? 1 : 0)),
                ..SongSets.SoloWays.Options.Select(x => SoloSet(song, index, SongSets.SoloWays, x, ways.Any(w => w.Way == x) ? 1 : 0))]);
            foreach (var (way, cause) in ways)
            {
                var because = $"seed {song.Seed} at {index}, {string.Join(" and ", soloists)} {way}";
                var value = SoloAt(set, index, SongSets.SoloWays, way)!;
                await Assert.That((value.Used.Value, value.Rule)).IsEqualTo(cause is null ? (1.0, (StageRule?)null) : (0.0, StageRule.Requires))
                    .Because(because);
                await Assert.That(Said(set, SongSets.SoloWays, way, "set").Select(x => x.Rule).ToArray()).IsEquivalentTo(cause is null ? Array.Empty<string>() : [cause]).Because(because);
            }
        }
        foreach (var song in SongsOf(SoloHalves, Band, 24))
        {
            if (Free(song, TrackRole.Drum, true) is not { } index || new[] { TrackRole.Melody, TrackRole.Bass }.Any(x => SoloAt(song, index, SongSets.Soloing, SongSets.NameOfPart(x)) is not { Refused.IsEmpty: true }))
                continue;
            songs++;
            const string drums = "the drums solo here, with no line to play so";
            await Plays(song, index, [TrackRole.Drum], [("trades", "the drums solo alone here, with no one to trade with"), ("own", drums), ("twins", drums), ("backgrounds", drums), ("rolls", drums), ("hits", null)]);
            await Plays(song, index, [TrackRole.Melody], [("hits", "the band strikes hits under a drum solo alone"), ("own", null), ("rolls", "the solo plays a line of its own over the chords, with no tune to roll round")]);
            await Plays(song, index, [TrackRole.Melody, TrackRole.Bass], [("twins", "its soloists share it already")]);
            await Plays(song, index, [], [..SongSets.SoloWays.Options.Select(x => (x, (string?)"no solo plays here: set a part to solo"))]);
        }
        foreach (var song in SongsOf(SoloHalves, PartsOf((TrackRole.Melody, true), (TrackRole.Riff, false), (TrackRole.CounterMelody, false)), 16))
        {
            if (Free(song, TrackRole.Melody, true) is not { } index)
                continue;
            songs++;
            await Plays(song, index, [TrackRole.Melody], [("backgrounds", "no riff nor counter-melody plays here free to back it")]);
        }
        await Assert.That(songs).IsGreaterThan(24);
    }

    // the melody set to solo in an appearance a rule keeps every solo out of plays none, the rule offered off before any set,
    // recorded and told: the songs it is tried in, not those where an earlier rule, a breakdown or a calm section, keeps it
    private static async Task<int> KeptOut(IEnumerable<CorpusSong> songs, Func<CorpusSong, int?> place, StageRule rule, string cause)
    {
        var songsKept = 0;
        string[] earlier = ["a breakdown plays no solo, its band resting to its chugs", "a calm section plays no solo, its guitars resting to its broken chords"];
        foreach (var song in songs)
        {
            if (place(song) is not { } index || index == 0 || SoloAt(song, index, SongSets.Soloing, "melody") is not { } value)
                continue;
            var set = With(song, WhoSet(song, index, TrackRole.Melody, 1));
            var told = Said(set, SongSets.Soloing, "melody", "set").Select(x => x.Rule).ToArray();
            if (told.Length == 1 && earlier.Contains(told[0]) && !earlier.Contains(cause))
                continue;
            songsKept++;
            var because = $"seed {song.Seed} at {index}";
            await Assert.That(value.Refused).IsEquivalentTo([new RefusedValue(new SetValue("melody", 1), rule)]).Because(because);
            var used = SoloAt(set, index, SongSets.Soloing, "melody")!;
            await Assert.That((used.Used.Value, used.Rule)).IsEqualTo((0.0, (StageRule?)rule)).Because(because);
            await Assert.That(told).IsEquivalentTo([cause]).Because(because);
            await Assert.That(SoloOf(set, index)).IsNull().Because(because);
        }
        return songsKept;
    }

    /// <summary>
    ///     The head played out plays no solo whatever is set, the melody set to solo there played off by its rule, recorded and
    ///     told: in plain jazz songs, which play their head out, its last appearance.
    /// </summary>
    [Test]
    public async Task TheHeadPlayedOut_PlaysNoSolo()
    {
        var songs = TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("jazz"), Base: 0.1))));
        int? Head(CorpusSong song)
        {
            if (song.Trace.Single(x => x.Point == TracePoints.HeadOut).Value is not true)
                return null;
            var form = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
            return Enumerable.Range(0, song.Order.Length).Where(i => form.Roles[song.Map.Sections[i].SectionId] is not (SectionRole.Intro or SectionRole.Outro)).Cast<int?>().LastOrDefault();
        }
        var kept = await KeptOut(songs, Head, StageRule.Requires, "the head played out plays the tune, with no solo");
        Console.WriteLine($"{kept} songs set a solo in the head played out");
        await Assert.That(kept).IsGreaterThan(8);
    }

    /// <summary>
    ///     A stripped ending plays no solo whatever is set, the melody set to solo in the last appearance it adds played off by
    ///     its rule, recorded and told: in songs whose genre strips every ending.
    /// </summary>
    [Test]
    public async Task AStrippedEnding_PlaysNoSolo()
    {
        var stripping = new Genre(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
            .Add(GenreChoices.Ending.Name, ImmutableDictionary<string, ByConvention>.Empty.Add(GenreChoices.Name(nameof(EndingKind.Strip)), new ByConvention(1, 1, 1))));
        var kept = await KeptOut(SongsOf(stripping, null, 24), song => song.Map.Sections.Length - 1, StageRule.Requires,
            "the song's ending leaves its parts one by one, with none left to solo over");
        Console.WriteLine($"{kept} songs set a solo in a stripped ending");
        await Assert.That(kept).IsGreaterThan(16);
    }

    /// <summary>
    ///     A breakdown chorus plays no solo whatever is set, the melody set to solo there played off by its rule, recorded and
    ///     told: in pop songs whose last chorus repeats, its first pass a breakdown, ending ringing out.
    /// </summary>
    [Test]
    public async Task ABreakdownChorus_PlaysNoSolo()
    {
        var pop = GenrePresets.Genre("pop");
        var genre = pop with
        {
            Choices = pop.Choices
                .SetItem(GenreChoices.LastRepeat.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("songs", new(1, 1, 1)).Add("breakdown", new(1, 1, 1)))
                .SetItem(GenreChoices.Ending.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("ringOut", new(1, 1, 1)))
        };
        var kept = await KeptOut(SongsOf(genre, null, 24), song => (bool)song.Trace.Single(x => x.Point == TracePoints.BreakdownChorus).Value! ? song.Map.Sections.Length - 2 : null,
            StageRule.Breakdown, "a breakdown chorus builds up from the voice, with no solo");
        Console.WriteLine($"{kept} songs set a solo in a breakdown chorus");
        await Assert.That(kept).IsGreaterThan(8);
    }

    /// <summary>A genre whose solos are twinned every time they can.</summary>
    private static readonly Genre Twinning = GenreOf((GenreChoices.Solos, "sections", 0.5), (GenreChoices.Solos, "twins", 1));

    /// <summary>
    ///     A part set not to solo never joins a solo as its twin, the next part free joining it; and with every part free set not
    ///     to, the twin set on plays off, its rule recorded and told: in songs that twin every solo, given a riff and chords,
    ///     where two parts are free to twin it.
    /// </summary>
    [Test]
    public async Task APartSetNotToSolo_NeverTwinsIt()
    {
        var songs = 0;
        foreach (var song in SongsOf(Twinning, Band, 24))
        {
            if (Free(song, TrackRole.Melody) is not { } index)
                continue;
            var because = $"seed {song.Seed} at {index}";
            Set[] solo = [WhoSet(song, index, TrackRole.Melody, 1), SoloSet(song, index, SongSets.SoloWays, "trades", 0), SoloSet(song, index, SongSets.SoloWays, "twins", 1)];
            // the parts free to twin it, each playing there, the first the riff's where it plays
            TrackRole[] free = [..Solos.TwinParts.Where(x => SoloAt(song, index, SongSets.Soloing, SongSets.NameOfPart(x)) is { Refused.IsEmpty: true })];
            if (free.Length < 2)
                continue;
            var (first, next) = (free[0], free[1]);
            var twinned = With(song, solo);
            await Assert.That(SoloOf(twinned, index)!.Soloists.ToArray()).IsEquivalentTo([TrackRole.Melody, first], CollectionOrdering.Matching).Because(because);
            await Assert.That(SoloAt(twinned, index, SongSets.Soloing, SongSets.NameOfPart(first))!.Used.Value).IsEqualTo(1).Because(because);
            var noFirst = With(song, [..solo, WhoSet(song, index, first, 0)]);
            await Assert.That(SoloOf(noFirst, index)!.Soloists.ToArray()).IsEquivalentTo([TrackRole.Melody, next], CollectionOrdering.Matching).Because(because);
            await Assert.That(SoloAt(noFirst, index, SongSets.Soloing, SongSets.NameOfPart(first))!.Used.Value).IsEqualTo(0).Because(because);
            var none = With(song, [..solo, ..Solos.TwinParts.Where(x => SoloAt(song, index, SongSets.Soloing, SongSets.NameOfPart(x)) is not null).Select(x => WhoSet(song, index, x, 0))]);
            await Assert.That(SoloOf(none, index)!.Soloists.ToArray()).IsEquivalentTo([TrackRole.Melody]).Because(because);
            var twins = SoloAt(none, index, SongSets.SoloWays, "twins")!;
            await Assert.That((twins.Used.Value, twins.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Requires)).Because(because);
            await Assert.That(Said(none, SongSets.SoloWays, "twins", "set").Select(x => x.Rule)).IsEquivalentTo(["the parts free to twin it are set not to solo"]).Because(because);
            songs++;
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>A genre whose drums mark the form and whose solos are drawn to trade with them.</summary>
    private static readonly Genre MarkingTrades = GenreOf((GenreChoices.DrumJob, "marks", 1), (GenreChoices.Solos, "trades", 1));

    /// <summary>
    ///     Where the drums mark the form, a solo drawn to trade with them plays alone, in turns; set not to trade, it plays as its
    ///     own share has it, its trades' record played as set: in songs whose drums mark the form and whose solos are drawn to trade.
    /// </summary>
    [Test]
    public async Task DrumsMarkingTheForm_ASoloSetNotToTrade_KeepsItsShare()
    {
        var (songs, shared) = (0, 0);
        foreach (var song in SongsOf(MarkingTrades, Band, 24))
        {
            if (Free(song, TrackRole.Melody) is not { } index)
                continue;
            songs++;
            var because = $"seed {song.Seed} at {index}";
            var drawn = SoloOf(With(song, WhoSet(song, index, TrackRole.Melody, 1)), index)!;
            await Assert.That((drawn.Mode, drawn.Soloists.Contains(TrackRole.Drum))).IsEqualTo((SoloMode.Trading, false)).Because(because);
            var set = With(song, WhoSet(song, index, TrackRole.Melody, 1), SoloSet(song, index, SongSets.SoloWays, "trades", 0));
            var trades = SoloAt(set, index, SongSets.SoloWays, "trades")!;
            await Assert.That((trades.Used.Value, trades.Rule)).IsEqualTo((0.0, (StageRule?)null)).Because(because);
            await Assert.That(Said(set, SongSets.SoloWays, "trades", "set")).IsEmpty().Because(because);
            if (SoloOf(set, index)!.Mode != SoloMode.Trading)
                shared++;
        }
        Console.WriteLine($"{songs} songs set a solo under marking drums not to trade, {shared} sharing it otherwise than in turns");
        await Assert.That(songs).IsGreaterThan(16);
        await Assert.That(shared).IsGreaterThan(0);
    }

    /// <summary>A genre whose solos are backed every time they can.</summary>
    private static readonly Genre Backing = GenreOf((GenreChoices.Solos, "sections", 0.5), (GenreChoices.Solos, "backgrounds", 1));

    /// <summary>
    ///     A solo set backed plays a background exactly where its record says it plays as set, the appearance arranged backing it,
    ///     and where it plays none its condition is recorded and told: in songs that back every solo, given a counter-melody and no riff.
    /// </summary>
    [Test]
    public async Task ABackgroundSet_IsRecordedAsTheAppearanceBacksIt()
    {
        var (backed, unbacked) = (0, new Dictionary<string, int>());
        foreach (var song in SongsOf(Backing, PartsOf((TrackRole.Melody, true), (TrackRole.CounterMelody, true), (TrackRole.Riff, false), (TrackRole.Chords, true),
                     (TrackRole.Bass, true), (TrackRole.Drum, true)), 48))
        {
            if (Free(song, TrackRole.Melody) is not { } index)
                continue;
            var because = $"seed {song.Seed} at {index}";
            var set = With(song, WhoSet(song, index, TrackRole.Melody, 1), SoloSet(song, index, SongSets.SoloWays, "backgrounds", 1));
            var value = SoloAt(set, index, SongSets.SoloWays, "backgrounds")!;
            var traced = set.Trace.Any(x => x.Point == TracePoints.SoloBackground && ((int Index, TrackRole Part, SoloBackground Kind))x.Value! is { Index: var at } && at == index);
            await Assert.That(value.Used.Value == 1).IsEqualTo(traced).Because(because);
            if (traced)
            {
                backed++;
                await Assert.That(value.Rule).IsNull().Because(because);
                continue;
            }
            await Assert.That(value.Rule).IsEqualTo(StageRule.Requires).Because(because);
            var told = Said(set, SongSets.SoloWays, "backgrounds", "set").Select(x => x.Rule).Single();
            unbacked[told] = unbacked.GetValueOrDefault(told) + 1;
        }
        Console.WriteLine($"{backed} backed; {string.Join("; ", unbacked.Select(x => $"{x.Value} {x.Key}"))}");
        await Assert.That(backed).IsGreaterThan(8);
        await Assert.That(unbacked.Values.Sum()).IsGreaterThan(0);
    }

    // the parts an appearance rests as arranged, by its place among the song's sections
    private static ImmutableHashSet<TrackRole> RestingAt(CorpusSong song, int index)
    {
        var id = song.Map.Sections[index].SectionId;
        var nth = Enumerable.Range(0, index).Count(i => song.Map.Sections[i].SectionId == id);
        return (ImmutableHashSet<TrackRole>)song.Trace.Where(x => x.Point == TracePoints.Arrangement && x.Section == id).ElementAt(nth).Value!;
    }

    /// <summary>
    ///     A part set to solo in one appearance of a section played again moves the parts its later appearances rest, as parts
    ///     only join, only where the set is told so: in the corpus's songs and in songs that solo half the time.
    /// </summary>
    [Test]
    public async Task ASoloSetMovingTheLaterAppearancesRests_IsTold()
    {
        var (songs, moved, told) = (0, 0, 0);
        foreach (var song in Mixed(48, 32))
        {
            int[] later(int index) => [..Enumerable.Range(index + 1, song.Map.Sections.Length - index - 1).Where(i => song.Map.Sections[i].SectionId == song.Map.Sections[index].SectionId)];
            if (Enumerable.Range(1, song.Map.Sections.Length - 1).Where(i => later(i).Length > 0 && SoloOf(song, i) is null
                    && SoloAt(song, i, SongSets.Soloing, "melody") is { Refused.IsEmpty: true }).Cast<int?>().FirstOrDefault() is not { } index)
                continue;
            songs++;
            var set = With(song, WhoSet(song, index, TrackRole.Melody, 1));
            var moves = later(index).Any(i => !RestingAt(set, i).SetEquals(RestingAt(song, i)));
            var note = Said(set, SongSets.Soloing, "melody", "note").Any(x => x.Rule == "the section's later appearances follow the parts it plays, as parts only join");
            moved += moves ? 1 : 0;
            told += note ? 1 : 0;
            if (moves)
                await Assert.That(note).IsTrue().Because($"seed {song.Seed} at {index}");
        }
        Console.WriteLine($"{songs} songs set a solo in a section played again, {moved} moving its later rests, {told} told");
        await Assert.That(moved).IsGreaterThan(4);
    }

    /// <summary>
    ///     A part set an instrument where it is set to solo plays its solo on it: its solo's notes there on the instrument set or
    ///     its colours: in songs that solo half the time, the solo part set to solo.
    /// </summary>
    [Test]
    public async Task ASoloistSetAnInstrument_PlaysItsSoloOnIt()
    {
        var songs = 0;
        var entry = SongSets.Instruments[TrackRole.Solo];
        foreach (var song in SongsOf(SoloHalves, Band, 24))
        {
            if (Free(song, TrackRole.Solo) is not { } index)
                continue;
            var own = ((PitchInstrumentTrack)song.Song.TrackDefinitions[song.Song.Track(TrackRole.Solo)]).InstrumentCode;
            var drawn = SoundValueTest.SoundAt(song, index, entry, null)!.Drawn.Option!;
            var option = SongSets.RoleOptionsOf(entry)!.Value.First(x => x != drawn && SongSets.ProgramOf(TrackRole.Solo, x) != own);
            var program = SongSets.ProgramOf(TrackRole.Solo, option);
            var set = With(song, WhoSet(song, index, TrackRole.Solo, 1), SoundValueTest.SoundSet(song, index, entry, null, new SetValue(option, null)));
            var solo = NotesIn(set, TrackRole.Solo, index).Where(Soloed).ToArray();
            var because = $"seed {song.Seed} at {index}";
            await Assert.That(solo).IsNotEmpty().Because(because);
            songs++;
            var played = InstrumentsOverTime.OwnSounds(program);
            await Assert.That(solo.All(x => played.Contains(InstrumentsOverTime.ProgramOf(x.Value.State, own)))).IsTrue().Because(because);
            await Assert.That(Said(set, entry, null!, "note").Select(x => x.Rule)).DoesNotContain(r => r!.Contains("planned for")).Because(because);
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>
    ///     A form edit draws who solos, a part on or off, and each way of a solo on or off, as it draws every other set, the solo
    ///     part's instrument among the parts'; and a set of a part or a way no entry names, or not on or off, is refused.
    /// </summary>
    [Test]
    public async Task DrawSet_DrawsWhoSolosAndHow_AndCheckRefusesAnotherValue()
    {
        var form = FormOf(TestCorpus.Get(0));
        var chords = form.SectionIds.Distinct().ToDictionary(x => x, _ => 4);
        Set[] drawn = [..Enumerable.Range(0, 20000).Select(seed => FormEdits.DrawSet(new GenerationContext((ulong)seed), form, chords, SongSets.DrumRoleDevices))];
        foreach (var set in drawn)
            SongSets.Check([set]);
        foreach (var (entry, option) in Options)
            await Assert.That(drawn.Where(x => x.Choice == entry.Name && x.Option == option).Select(x => x.Value).Distinct().Count()).IsEqualTo(2).Because($"{entry.Name} {option}");
        await Assert.That(drawn.Any(x => x.Choice == SongSets.Instruments[TrackRole.Solo].Name)).IsTrue();
        await Assert.That(() => SongSets.Check([new Set(form.KeyOf(0), SongSets.Soloing.Name, "riffTwin", 1)])).Throws<ArgumentException>();
        await Assert.That(() => SongSets.Check([new Set(form.KeyOf(0), SongSets.Soloing.Name, "melody", 0.5)])).Throws<ArgumentException>();
        await Assert.That(() => SongSets.Check([new Set(form.KeyOf(0), SongSets.SoloWays.Name, "sections", 1)])).Throws<ArgumentException>();
    }
}

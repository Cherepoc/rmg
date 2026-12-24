using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using static Rmg.Tests.Sets.LineDeviceValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     The role each drum plays in a section, as the editor sets it for every appearance (<see cref="SongSets.DrumRoleDevices" />):
///     the record of what each section drew and played and the rule that played a set otherwise (<see cref="SectionValueTrace" />),
///     and the kit the roles choose. Each song starts as no set has it (<see cref="TestCorpus.Unset" />); each rule's case made by
///     the song given or the genre, never found among songs.
/// </summary>
public sealed class DrumRoleValueTest
{
    /// <summary>The drums a song has.</summary>
    internal static ImmutableArray<PercussionInstrumentDefinition> DrumsOf(CorpusSong song) =>
        [..song.Song.TrackDefinitions.Keys.Where(x => x >= DrumGroups.FirstTrackNumber).Order().Select(DrumGroups.GetDrum)];

    /// <summary>What a section drew and played of a drum's role, as the song recorded it; none where the song has no such drum.</summary>
    internal static SectionValueTrace? RoleOf(CorpusSong song, int id, PercussionInstrumentDefinition drum) =>
        song.Trace.Where(x => x.Point == TracePoints.SectionValue && x.Section == id).Select(x => (SectionValueTrace)x.Value!)
            .SingleOrDefault(x => x.Choice == SongSets.DrumRoleEntry(drum).Name && x.Appearance is null);

    /// <summary>A section's kit, as it was made.</summary>
    internal static SectionKit KitOf(CorpusSong song, int id) => (SectionKit)song.Trace.First(x => x.Point == TracePoints.Kit && x.Section == id).Value!;

    /// <summary>Whether two kits are alike: their drums in order, their leads, their drums' roles and their doubles.</summary>
    internal static bool Alike(SectionKit one, SectionKit another)
    {
        static bool Same<TKey, TValue>(ImmutableDictionary<TKey, TValue> x, ImmutableDictionary<TKey, TValue> y) where TKey : notnull =>
            x.Count == y.Count && x.All(e => y.TryGetValue(e.Key, out var value) && Equals(value, e.Value));
        return one.Drums.SequenceEqual(another.Drums) && Same(one.Leads, another.Leads) && Same(one.Roles, another.Roles) && Same(one.Doubles, another.Doubles);
    }

    /// <summary>A drum's role set a section, every appearance.</summary>
    internal static Set RoleSet(CorpusSong song, int id, PercussionInstrumentDefinition drum, DrumRole role) =>
        new(FormOf(song).KeyOf(id), SongSets.DrumRoleEntry(drum).Name, SongSets.NameOfRole(role), null);

    /// <summary>The role a value names.</summary>
    internal static DrumRole RoleIn(SetValue value) => SongSets.DrumRoleOf(value.Option!);

    // what the song reports played otherwise of a drum's role set, or tells of it as a note
    private static string[] Told(CorpusSong song, Set set, string what) =>
        [..song.Song.Edits!.Overridden.Where(x => x.What == what && x.Choice == set.Choice && x.Section == set.Section.Value).Select(x => x.Rule)];

    // what the song does not apply of a drum's role set
    private static string[] NotApplied(CorpusSong song, Set set) =>
        [..song.Song.Edits!.NotApplied.Where(x => x.Edit == "set" && x.Choice == set.Choice && x.Section == set.Section.Value).Select(x => x.Reason)];

    /// <summary>A song's drums given: the kit, the clap and two hand drums, so that its sections now and then play percussion only.</summary>
    private static readonly ImmutableHashSet<string> KitAndHands = ["kick", "acousticSnare", "hiHat", "conga", "bongo", "tambourine"];

    // djent songs whose bridge, neither first nor a loop, breaks down, every song leaving its time, the kick leading its ground
    private static readonly Genre Breaking = GenrePresets.With("djent", (GenreChoices.Breakdown, [("sections", 1)]), (GenreChoices.TimeChanges, [("songs", 1)]), (GenreChoices.Loop, [("sections", 0)]));

    private static readonly GivenForm Bridged = new(new SongStructure([0, 1, 0, 1, 2, 1],
        ImmutableDictionary<int, SectionRole>.Empty.Add(0, SectionRole.Verse).Add(1, SectionRole.Chorus).Add(2, SectionRole.Bridge)));

    // songs given the kit and hand drums, as wild as can be, so that half their sections play percussion only
    private static IEnumerable<CorpusSong> Percussive(int count) =>
        TestCorpus.Streamed(Enumerable.Range(0, count), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Base: 1, DrumPieces: KitAndHands, Parts: PartsOf((TrackRole.Drum, true))))));

    /// <summary>
    ///     Every section set every drum's role its kit plays at what it drew plays the song as it was, note for note, and is never
    ///     told played otherwise nor noted; what each drew is the role the song plays it in unset, a section played as a kit
    ///     again where every section plays percussion only too: in the corpus's songs, in songs whose sections play percussion only
    ///     and in songs whose bridge breaks down. A drum its section's kit leaves out, set the role it drew there, plays in the
    ///     kit in that role, played as set.
    /// </summary>
    [Test]
    public async Task ARoleSetAtTheDrawn_PlaysTheSongAsItWas()
    {
        var (sets, joined) = (0, 0);
        foreach (var song in TestCorpus.Stream(24).Select(TestCorpus.Unset).Where(x => !x.Absent.Contains(TrackRole.Drum)).Concat(Percussive(6)).Concat(SongsOf(Breaking, null, 6, form: Bridged)))
        {
            foreach (var id in PlayedOf(song))
                foreach (var drum in DrumsOf(song))
                    await Assert.That(RoleIn(RoleOf(song, id, drum)!.Drawn)).IsEqualTo(KitOf(song, id).Roles[drum]).Because($"seed {song.Seed}, section {id}, {drum.Name}");
            Set[] given = [..PlayedOf(song).SelectMany(id => KitOf(song, id).Drums.Select(drum => RoleSet(song, id, drum, RoleIn(RoleOf(song, id, drum)!.Drawn))))];
            sets += given.Length;
            var set = With(song, given);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => SongSets.DrumOfEntry(x.Choice!) is not null).Select(x => $"{x.Choice}: {x.Rule}")).IsEmpty().Because($"seed {song.Seed}");
            foreach (var id in PlayedOf(song))
                await Assert.That(Alike(KitOf(set, id), KitOf(song, id))).IsTrue().Because($"seed {song.Seed}, section {id}");
            // a drum left out, set as drawn, of the first section of the kit whose kit leaves one out
            if (PlayedOf(song).Where(id => !(bool)song.Trace.First(x => x.Point == TracePoints.PercussionOnly && x.Section == id).Value!)
                    .SelectMany(id => DrumsOf(song).Where(drum => !KitOf(song, id).Drums.Contains(drum)).Select(drum => (id, drum))).FirstOrDefault() is ({ } at, { } left))
            {
                var drawn = RoleIn(RoleOf(song, at, left)!.Drawn);
                var with = With(song, RoleSet(song, at, left, drawn));
                var value = RoleOf(with, at, left)!;
                await Assert.That((RoleIn(value.Used), value.Rule, KitOf(with, at).Drums.Contains(left), KitOf(with, at).Roles[left]))
                    .IsEqualTo((drawn, (StageRule?)null, true, drawn)).Because($"seed {song.Seed}, section {at}, {left.Name}");
                joined++;
            }
        }
        Console.WriteLine($"{sets} roles set at the drawn; {joined} drums left out of a kit, set as drawn, joining it");
        await Assert.That(joined).IsGreaterThan(8);
    }

    /// <summary>
    ///     A chorus moving its hi-hat to colour and its ride to the time, as a drummer goes to the ride for the chorus, keeps its
    ///     time on the ride, its hi-hat in the kit colouring, each played as set with no rule, what each reaches told on it as a
    ///     note (<see cref="Overridden" />); the other sections' kits lead as they did, a
    ///     drum moving in or out of one only where the chorus takes it in or leaves it out, as the song keeps every drum heard: in
    ///     64 of the corpus's songs that have both and a chorus of the kit that does not break down, besides those whose chorus
    ///     drew them so, which play as they were.
    /// </summary>
    [Test]
    public async Task AChorusOnTheRide_KeepsItsTimeOnTheRide()
    {
        var (songs, joined, drawnSo, notes) = (0, 0, 0, 0);
        var (hat, ride) = (DrumDefinitions.HiHat, DrumDefinitions.Ride);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 400), seed => TestCorpus.Unset(TestCorpus.Get(seed))))
        {
            if (!song.PlaysDrums || !DrumsOf(song).Contains(hat) || !DrumsOf(song).Contains(ride))
                continue;
            var form = FormOf(song);
            int[] choruses = [..PlayedOf(song).Where(id => form.Roles[id] == SectionRole.Chorus && !BreaksDown(song, id)
                                                          && !(bool)song.Trace.First(x => x.Point == TracePoints.PercussionOnly && x.Section == id).Value!)];
            if (choruses.Length == 0)
                continue;
            var chorus = choruses[0];
            var set = With(song, RoleSet(song, chorus, hat, DrumRole.Colour), RoleSet(song, chorus, ride, DrumRole.Time));
            var (hatRole, rideRole) = (RoleOf(set, chorus, hat)!, RoleOf(set, chorus, ride)!);
            await Assert.That((RoleIn(hatRole.Used), hatRole.Rule, RoleIn(rideRole.Used), rideRole.Rule)).IsEqualTo((DrumRole.Colour, (StageRule?)null, DrumRole.Time, (StageRule?)null))
                .Because($"seed {song.Seed}");
            // a chorus that drew them so, both in its kit, plays as it was, its kit as it chose it, whichever drum it has keep the time
            if (hatRole.Drawn == hatRole.Used && rideRole.Drawn == rideRole.Used && KitOf(song, chorus).Drums.Contains(hat) && KitOf(song, chorus).Drums.Contains(ride))
            {
                await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
                drawnSo++;
                continue;
            }
            var kit = KitOf(set, chorus);
            await Assert.That((kit.Leads.GetValueOrDefault(DrumRole.Time) == ride, kit.Roles[hat], kit.Drums.Contains(ride), kit.Drums.Contains(hat)))
                .IsEqualTo((true, DrumRole.Colour, true, true)).Because($"seed {song.Seed}");
            // what the sets reach told on each: the lead it leaves taken by another or by none, the lead it is set kept by another,
            // and the other sections' kits a drum the chorus takes in or leaves out moves into or out of
            static ImmutableHashSet<PercussionInstrumentDefinition> Moved(SectionKit one, SectionKit another) => [..one.Drums.Except(another.Drums).Union(another.Drums.Except(one.Drums))];
            var unset = KitOf(song, chorus);
            var inChorus = Moved(kit, unset);
            string[] others = [..PlayedOf(song).Order().Where(x => form.KeyOf(x) != form.KeyOf(chorus) && Moved(KitOf(set, x), KitOf(song, x)).Overlaps(inChorus))
                .Select(x => SongDescriptions.RoleName(form.Roles[x]).ToLowerInvariant()).Distinct()];
            var sets = new[] { (Set: RoleSet(song, chorus, hat, DrumRole.Colour), Drum: hat, Value: hatRole), (Set: RoleSet(song, chorus, ride, DrumRole.Time), Drum: ride, Value: rideRole) };
            var moving = sets.Count(x => x.Value.Used != x.Value.Drawn);
            foreach (var (given, drum, value) in sets.Where(x => x.Value.Used != x.Value.Drawn))
            {
                var (drawn, used, name) = (RoleIn(value.Drawn), RoleIn(value.Used), drum.Name.ToLowerInvariant());
                var expected = new List<string>();
                if (unset.Leads.GetValueOrDefault(drawn) == drum)
                    expected.Add(kit.Leads.GetValueOrDefault(drawn) is { } other ? $"the {other.Name.ToLowerInvariant()} takes the {SongSets.NameOfRole(drawn)} the {name} leaves"
                        : $"no drum keeps the {SongSets.NameOfRole(drawn)} the {name} leaves");
                if (kit.Leads.GetValueOrDefault(used) is { } leader && leader != drum)
                    expected.Add($"the {leader.Name.ToLowerInvariant()} still leads the {SongSets.NameOfRole(used)}, the {name} playing it beside");
                if (others.Length > 0)
                    expected.Add($"to keep every drum heard, the song changes the kit of its {string.Join(" and ", others)}{(moving > 1 ? ", by the drums' roles set here together" : "")}");
                await Assert.That(Told(set, given, "note")).IsEquivalentTo(expected).Because($"seed {song.Seed}, {name}");
                notes += expected.Count;
            }
            // the ride keeping the time as the section's drums play it, in its state
            var roles = (ImmutableDictionary<int, DrumRole>)set.Trace.First(x => x.Point == TracePoints.DrumRoles && x.Section == chorus).Value!;
            var songRole = DrumRoles.Of(((PercussionInstrumentTrack)set.Song.TrackDefinitions[DrumGroups.GetTrackNumber(ride)]).StateMap);
            await Assert.That(roles.GetValueOrDefault(DrumGroups.GetTrackNumber(ride), songRole)).IsEqualTo(DrumRole.Time).Because($"seed {song.Seed}");
            foreach (var id in PlayedOf(song).Where(x => form.KeyOf(x) != form.KeyOf(chorus)))
            {
                var (before, after) = (KitOf(song, id), KitOf(set, id));
                await Assert.That(after.Leads.OrderBy(x => x.Key).SequenceEqual(before.Leads.OrderBy(x => x.Key))).IsTrue().Because($"seed {song.Seed}, section {id}");
                var moved = before.Drums.Except(after.Drums).Union(after.Drums.Except(before.Drums)).ToArray();
                await Assert.That(moved.All(x => KitOf(song, chorus).Drums.Contains(x) != kit.Drums.Contains(x))).IsTrue().Because($"seed {song.Seed}, section {id}");
                joined += moved.Length > 0 ? 1 : 0;
            }
            if (++songs == 64)
                break;
        }
        Console.WriteLine($"{songs} songs' choruses on the ride, {joined} other sections' kits a drum moved in or out of to keep every drum heard, {notes} notes told; {drawnSo} more drew them so");
        await Assert.That(songs).IsEqualTo(64);
    }

    /// <summary>
    ///     A drum of the kit set a role in a section of percussion only, which plays none of the kit's, plays what it drew there,
    ///     by its rule, told, and every other role is offered refused: in songs given the kit and hand drums, as wild as can be.
    /// </summary>
    [Test]
    public async Task AKitDrumInASectionOfPercussion_PlaysAsDrawn()
    {
        var sections = 0;
        foreach (var song in Percussive(16))
        {
            var only = PlayedOf(song).Where(id => (bool)song.Trace.First(x => x.Point == TracePoints.PercussionOnly && x.Section == id).Value!).ToArray();
            if (only.Length == 0)
                continue;
            var id = only[0];
            var drawn = RoleOf(song, id, DrumDefinitions.Kick)!;
            var other = RoleIn(drawn.Drawn) == DrumRole.Time ? DrumRole.Colour : DrumRole.Time;
            await Assert.That(drawn.Refused.Select(x => (x.Value.Option, x.Rule)).Order())
                .IsEquivalentTo(Enum.GetValues<DrumRole>().Where(x => x != RoleIn(drawn.Drawn)).Select(x => ((string?)SongSets.NameOfRole(x), StageRule.Requires)).Order())
                .Because($"seed {song.Seed}");
            var given = RoleSet(song, id, DrumDefinitions.Kick, other);
            var set = With(song, given);
            var value = RoleOf(set, id, DrumDefinitions.Kick)!;
            await Assert.That((value.Used, value.Rule)).IsEqualTo((drawn.Drawn, (StageRule?)StageRule.Requires)).Because($"seed {song.Seed}");
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Told(set, given, "set")).IsEquivalentTo([$"the {SongDescriptions.RoleName(FormOf(song).Roles[id]).ToLowerInvariant()} plays percussion only, without the kick"])
                .Because($"seed {song.Seed}");
            sections++;
        }
        Console.WriteLine($"{sections} sections of percussion only set their kick a role");
        await Assert.That(sections).IsGreaterThan(8);
    }

    /// <summary>
    ///     A breakdown's kick, which leads its ground locked to the riff, set another role, leads the ground all the same, by its
    ///     rule, told: in djent songs whose bridge breaks down.
    /// </summary>
    [Test]
    public async Task ABreakdownsKick_LeadsTheGroundWhateverItIsSet()
    {
        var songs = 0;
        foreach (var song in SongsOf(Breaking, null, 16, form: Bridged))
        {
            const int id = 2;
            await Assert.That(BreaksDown(song, id)).IsTrue().Because($"seed {song.Seed}");
            if (KitOf(song, id).Leads.GetValueOrDefault(DrumRole.Ground) != DrumDefinitions.Kick)
                continue;
            var given = RoleSet(song, id, DrumDefinitions.Kick, DrumRole.Time);
            var set = With(song, given);
            var value = RoleOf(set, id, DrumDefinitions.Kick)!;
            await Assert.That((RoleIn(value.Used), value.Rule)).IsEqualTo((DrumRole.Ground, (StageRule?)StageRule.Breakdown)).Because($"seed {song.Seed}");
            await Assert.That(KitOf(set, id).Leads[DrumRole.Ground] == DrumDefinitions.Kick).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Told(set, given, "set")).IsEquivalentTo(["a breakdown's kick leads the ground, locked to its riff"]).Because($"seed {song.Seed}");
            songs++;
        }
        Console.WriteLine($"{songs} breakdowns set their kick to the time");
        await Assert.That(songs).IsEqualTo(16);
    }

    /// <summary>
    ///     A drum's role set in a song that leaves its drums out is recorded nowhere and not applied, the song having no drums; one
    ///     of a drum the song does not have alike, the song having no such drum.
    /// </summary>
    [Test]
    public async Task ARoleOfADrumNotPlayed_IsNotApplied()
    {
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 8), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Parts: PartsOf((TrackRole.Drum, false)))))))
        {
            var id = PlayedOf(song).First();
            var drum = DrumsOf(song).First();
            await Assert.That(RoleOf(song, id, drum)).IsNull().Because($"seed {song.Seed}");
            var given = RoleSet(song, id, drum, DrumRole.Colour);
            var set = With(song, given);
            await Assert.That(RoleOf(set, id, drum)).IsNull().Because($"seed {song.Seed}");
            await Assert.That(NotApplied(set, given)).IsEquivalentTo(["the song has no drums"]).Because($"seed {song.Seed}");
            await Assert.That(Told(set, given, "set").Concat(Told(set, given, "note"))).IsEmpty().Because($"seed {song.Seed}");
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
        }
        foreach (var song in TestCorpus.Stream(16).Select(TestCorpus.Unset).Where(x => x.PlaysDrums && !DrumsOf(x).Contains(DrumDefinitions.Cowbell)).Take(4))
        {
            var id = PlayedOf(song).First();
            var given = RoleSet(song, id, DrumDefinitions.Cowbell, DrumRole.Time);
            var set = With(song, given);
            await Assert.That(RoleOf(set, id, DrumDefinitions.Cowbell)).IsNull().Because($"seed {song.Seed}");
            await Assert.That(NotApplied(set, given)).IsEquivalentTo(["the song has no cowbell"]).Because($"seed {song.Seed}");
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
        }
    }

    /// <summary>
    ///     A drum's role is set by its option alone, one of the four roles, for every appearance only, one at each drum's address,
    ///     of a drum a song may have; one of no drum, of no role, with a value, for one appearance or twice at an address is refused.
    /// </summary>
    [Test]
    public async Task ARoleSet_IsCheckedByItsDrumAndRole()
    {
        var section = new SectionKey(0);
        var hat = SongSets.DrumRoleEntry(DrumDefinitions.HiHat).Name;
        SongSets.Check([new Set(section, hat, "colour", null), new Set(section, SongSets.DrumRoleEntry(DrumDefinitions.Ride).Name, "time", null)]);
        await Assert.That(SongSets.DrumRoleDevices.Length).IsEqualTo(DrumGroups.AllDrums.Length);
        await Assert.That(SongSets.DrumRoleDevices.All(x => x.Options.SequenceEqual(["ground", "backbeat", "time", "colour"]) && x.EveryAppearanceOnly && x.Kind == SetKind.Pool)).IsTrue();
        await Assert.That(() => SongSets.Check([new Set(section, "section.drumRole.gong", "time", null)])).Throws<ArgumentException>();
        await Assert.That(() => SongSets.Check([new Set(section, hat, "lead", null)])).Throws<ArgumentException>();
        await Assert.That(() => SongSets.Check([new Set(section, hat, "time", 1)])).Throws<ArgumentException>();
        await Assert.That(() => SongSets.Check([new Set(section, hat, "time", null) { Appearance = new Appearance(0, 0) }])).Throws<ArgumentException>();
        await Assert.That(() => SongSets.Check([new Set(section, hat, "time", null), new Set(section, hat, "colour", null)])).Throws<ArgumentException>();
    }

    /// <summary>A value set drawn of a drum's role, among the others, over many draws: of every drum given, at every role, for every appearance, each a value the song checks.</summary>
    [Test]
    public async Task DrawSet_DrawsEveryDrumsRole()
    {
        var form = FormOf(TestCorpus.Get(0));
        var chords = form.SectionIds.Distinct().ToDictionary(x => x, _ => 4);
        Set[] drawn = [..Enumerable.Range(0, 20000).Select(seed => FormEdits.DrawSet(new GenerationContext((ulong)seed), form, chords, SongSets.DrumRoleDevices))];
        foreach (var set in drawn)
            SongSets.Check([set]);
        var roles = drawn.Where(x => SongSets.DrumOfEntry(x.Choice) is not null).ToArray();
        await Assert.That(roles.Select(x => x.Choice).Distinct().Count()).IsEqualTo(SongSets.DrumRoleDevices.Length);
        await Assert.That(roles.Select(x => x.Option).Distinct().Count()).IsEqualTo(4);
        await Assert.That(roles.All(x => x.Appearance is null && x.Value is null)).IsTrue();
        // and only the drums given
        Set[] some = [..Enumerable.Range(0, 4000).Select(seed => FormEdits.DrawSet(new GenerationContext((ulong)seed), form, chords, [SongSets.DrumRoleEntry(DrumDefinitions.HiHat)]))];
        await Assert.That(some.Where(x => SongSets.DrumOfEntry(x.Choice) is not null).Select(x => x.Choice).Distinct()).IsEquivalentTo([SongSets.DrumRoleEntry(DrumDefinitions.HiHat).Name]);
    }
}

using System.Collections.Immutable;
using Rmg.Core.Events;

namespace Rmg.Core.Composition;

internal static class DrumGroups
{
    public const int FirstTrackNumber = 100;

    /// <summary>The chance that a section may groove on the toms, which play mostly in fills.</summary>
    private const double TomsGrooveChance = 0.25;

    /// <summary>
    ///     How often a group grooves at least to lead a role a section draws one of its drums into, as the toms keep a tom
    ///     groove's time and a crash a loud chorus's; a group that all but never grooves, the calls, never leads.
    /// </summary>
    public const double LeadsFrom = AccentsGrooveChance;

    /// <summary>The chance that a section may groove on the cymbal, which marks mostly where a section lands.</summary>
    private const double AccentsGrooveChance = 0.12;

    /// <summary>The chance of a song having a clap beside its snare.</summary>
    private const double ClapChance = 0.3;

    /// <summary>The chance of a song having a ride beside its hi-hat, which a louder section keeps time on.</summary>
    private const double RideChance = 0.75;

    /// <summary>The chance of a song having the vibraslap, which it plays as a landing, with the cymbal.</summary>
    private const double VibraslapChance = 0.2;

    /// <summary>The chance of a song having each of the calls, which it plays bound to a lead or as a landing.</summary>
    private const double TriangleChance = 0.1;

    private const double CuicaChance = 0.05;

    private const double WhistleChance = 0.05;


    /// <summary>
    ///     A group's part in a fill's run: its chance of joining one, and how unconventional that is, which leans the chance
    ///     to its ends (<see cref="RhythmicUnconventionality.Ends" />).
    /// </summary>
    private static StateMapBuilder InRuns(this StateMapBuilder builder, double chance, double unconventionality = 1)
    {
        return builder
            .Add(CompositionStateKinds.Fill.RunChance, chance)
            .Add(CompositionStateKinds.Fill.Unconventionality, unconventionality);
    }

    public static DrumGroup Kick { get; } = new(
        nameof(Kick),
        [DrumDefinitions.Kick],
        1.0,
        1,
        true,
        builder => builder.InRuns(0.04),
        holdsARole: true
    );

    // a song has one snare, an acoustic or an electric one, whose strokes are its head and its cross-stick, and maybe a
    // clap, which mostly doubles its backbeat and now and then leads it
    public static DrumGroup Snare { get; } = new(
        nameof(Snare),
        [
            DrumDefinitions.AcousticSnare,
            DrumDefinitions.ElectricSnare,
            DrumDefinitions.Clap
        ],
        1.0,
        1,
        true,
        // in most runs, as a roll or with the toms
        builder => builder.InRuns(0.5, 0),
        new SongDrumRule(
            [SongDrumRule.OneOf(DrumDefinitions.AcousticSnare, DrumDefinitions.ElectricSnare), SongDrumRule.Optional(DrumDefinitions.Clap, ClapChance)]
        ),
        holdsARole: true
    );

    /// <summary>The snares with a head, which ghost and are ornamented, the snare group's but the clap (<see cref="Snare" />).</summary>
    public static ImmutableArray<int> SnareHeads => [GetTrackNumber(DrumDefinitions.AcousticSnare), GetTrackNumber(DrumDefinitions.ElectricSnare)];

    // the timekeepers, of which a section has one keep time (DrumKitGenerator.SelectKit): a song has its hi-hat,
    // mostly a ride, and a tambourine or a shaker or two, which a quieter section leans to, as a drummer brings a few, so
    // that the song plays what it has
    public static DrumGroup Timekeepers { get; } = new(
        nameof(Timekeepers),
        [
            DrumDefinitions.HiHat,
            DrumDefinitions.Ride,
            DrumDefinitions.Tambourine,
            DrumDefinitions.Cabasa,
            DrumDefinitions.Maracas
        ],
        3.0,
        1,
        configureStateMap: builder => builder.InRuns(0.05),
        songRule: new SongDrumRule(
            [
                SongDrumRule.Always(DrumDefinitions.HiHat),
                SongDrumRule.Optional(DrumDefinitions.Ride, RideChance),
                SongDrumRule.Extras(1, 2, DrumDefinitions.Tambourine, DrumDefinitions.Cabasa, DrumDefinitions.Maracas)
            ]
        ),
        holdsARole: true
    );

    // the toms play mostly in fills; now and then a section grooves on them, as on a floor tom or in a tribal beat
    public static DrumGroup Toms { get; } = new(
        nameof(Toms),
        [DrumDefinitions.Tom],
        0.5,
        1,
        configureStateMap: builder => builder.InRuns(0.65, 0),
        grooveChance: TomsGrooveChance
    );

    // a crash marks where a section lands, so it rarely plays in a groove, and then only on the downbeats, as a crash
    // ride in a loud section; some songs have a vibraslap, which lands now and then in the cymbal's place, as light as
    // it is, and all but never grooves
    public static DrumGroup Accents { get; } = new(
        nameof(Accents),
        [DrumDefinitions.Cymbal, DrumDefinitions.Vibraslap],
        0.4,
        1,
        configureStateMap: builder => builder.Add(CompositionStateKinds.Rhythm.MaxRank, -2).InRuns(0.04),
        songRule: new SongDrumRule([SongDrumRule.Always(DrumDefinitions.Cymbal), SongDrumRule.Optional(DrumDefinitions.Vibraslap, VibraslapChance)]),
        grooveChance: AccentsGrooveChance
    );

    // a song has its own few percussion instruments, or none; the calls are a group of their own
    private static readonly ImmutableArray<PercussionInstrumentDefinition> PercussionDrums =
    [
        DrumDefinitions.Bongo,
        DrumDefinitions.Conga,
        DrumDefinitions.Timbale,
        DrumDefinitions.Agogo,
        DrumDefinitions.Cowbell,
        DrumDefinitions.Claves,
        DrumDefinitions.WoodBlock,
        DrumDefinitions.Guiro
    ];

    public static DrumGroup Percussion { get; } = new(
        nameof(Percussion),
        PercussionDrums,
        0.4,
        2,
        // a song's percussion comes of its drum setup (DrumSetups)
        configureStateMap: builder => builder.InRuns(0.08)
    );

    // the calls, which grate in a groove of any length: some songs have one, which lands now and then with the others,
    // a whistle's call or a cuica's squeak, joins a fill's run now and then, or is bound to a lead (DrumBinding), as a
    // triangle on the timekeeper's beats; its group all but never grooves, and then on the downbeats alone, and leads no
    // role
    public static DrumGroup Calls { get; } = new(
        nameof(Calls),
        [DrumDefinitions.Triangle, DrumDefinitions.Cuica, DrumDefinitions.Whistle],
        0.2,
        1,
        configureStateMap: builder => builder.Add(CompositionStateKinds.Rhythm.MaxRank, -2).InRuns(0.15),
        songRule: new SongDrumRule(
            [
                SongDrumRule.Optional(DrumDefinitions.Triangle, TriangleChance),
                SongDrumRule.Optional(DrumDefinitions.Cuica, CuicaChance),
                SongDrumRule.Optional(DrumDefinitions.Whistle, WhistleChance)
            ]
        ),
        grooveChance: AccentsGrooveChance / 4
    );

    public static ImmutableArray<DrumGroup> All { get; } =
    [
        Kick,
        Snare,
        Timekeepers,
        Toms,
        Accents,
        Percussion,
        Calls
    ];

    public static ImmutableArray<PercussionInstrumentDefinition> AllDrums { get; } =
        [..All.SelectMany(x => x.Drums)];

    private static readonly ImmutableDictionary<PercussionInstrumentDefinition, int> TrackNumbers =
        AllDrums
            .Select((drum, index) => (drum, index))
            .ToImmutableDictionary(x => x.drum, x => FirstTrackNumber + x.index);

    private static readonly ImmutableDictionary<int, PercussionInstrumentDefinition> DrumsByTrack = TrackNumbers.ToImmutableDictionary(x => x.Value, x => x.Key);

    private static readonly ImmutableDictionary<PercussionInstrumentDefinition, DrumGroup> Groups =
        All.SelectMany(group => group.Drums.Select(drum => (drum, group))).ToImmutableDictionary(x => x.drum, x => x.group);

    /// <summary>The group a drum is in.</summary>
    public static DrumGroup GroupOf(PercussionInstrumentDefinition drum)
    {
        return Groups[drum];
    }

    public static int GetTrackNumber(PercussionInstrumentDefinition drum)
    {
        return TrackNumbers[drum];
    }

    /// <summary>The drum on the given track.</summary>
    public static PercussionInstrumentDefinition GetDrum(int trackNumber) => DrumsByTrack[trackNumber];
}

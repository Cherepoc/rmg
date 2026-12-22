using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A section of a song: its harmony (its unconventionality, chords, home and progression), its state over the
///     song's, the drums it plays, the state that changes by bar, and the patterns of its tracks, played as many times
///     as it plays its pattern (<see cref="SectionLength" />).
/// </summary>
internal sealed class SectionGenerator
{
    /// <summary>The track of a trace entry that records a decision for the whole section, such as its energy.</summary>
    public const int SectionTrace = -2;

    // the stream of the song's own shift of its lines' freedom to change register, apart from every section's
    private const int SongRegisterFreedomStream = -1;

    private readonly IGenerationContext _context;
    private readonly ulong _seed;

    private readonly SongTracks _tracks;

    // how far the song strays from convention, facet by facet, which a section moves a little
    private readonly Unconventionality _songFacets;
    private readonly MelodyBusyness _songMelodyBusyness;
    private readonly Scale _songScale;
    private readonly StateMap _songStateMap;
    private readonly ImmutableDictionary<int, StateMap> _sectionEnergies;
    private readonly Tilt _songPercussion;
    private readonly int _key;
    private readonly ImmutableHashSet<TrackRole> _absent;
    private readonly DrumJob _drumJob;
    private readonly Genre _genre;
    // the generators of a section's bar state and patterns, one for every meter a section is in
    private readonly Func<Meter, (BarStateGenerator Bars, PatternGenerator Patterns)> _generators;

    // the song's shift of its lines' freedom to change register, before a section's, in spreads (LineProfile.RegisterFreedomSpread)
    private readonly double _songRegisterFreedomShift;
    private readonly bool _departs;
    // which of a section's course's readers the song plays (SectionCourses)
    private readonly (bool Gate, bool Feel) _courseReaders;

    // each part that plays the chords the figures it breaks them in through the song, by its track
    private readonly ImmutableDictionary<int, ImmutableArray<ArpeggioFigure>> _arpeggios;

    // the drum half of making a section
    private readonly SectionDrumGenerator _drums;

    // each section's key, its streams' (SongStructure.KeyOf)
    private readonly SongTakes _takes;
    private readonly SongSets _sets;
    private readonly Func<int, SectionKey> _keyOf;

    // how far the song's sections stray from its energy on the average, which a section's drums move by
    private readonly double _meanDistance;

    // the song's sections' generator a variant is made by, whose first section a loop plays; none for that generator itself
    private readonly SectionGenerator? _root;


    /// <param name="seed">The seed of the sections' random sequences, from which every section derives its own by its key.</param>
    /// <param name="keyOf">Each section's key, by its id (<see cref="SongStructure.KeyOf" />).</param>
    /// <param name="meanDistance">How far the song's sections stray from its energy on the average over its form, which a section's drums move by (<see cref="SectionEnergy.MeanDistance" />).</param>
    /// <param name="songPercussion">How far the song leans to sections of percussion only (<see cref="PercussionSections" />).</param>
    /// <param name="departs">Whether the song leaves its time at all, its sections then drawing half or double time (<see cref="Groove.DepartChance" />).</param>
    /// <param name="courseReaders">Which of a section's course's readers the song plays, the loop's gate and the time feel (<see cref="SectionCourses" />).</param>
    /// <param name="arpeggios">Each part that plays the chords the figures it breaks them in through the song, by its track (<see cref="Arpeggios.DrawVocabulary" />).</param>
    public SectionGenerator(
        IGenerationContext context,
        ulong seed,
        Func<int, SectionKey> keyOf,
        SongTakes takes,
        SongSets sets,
        SongTracks tracks,
        Unconventionality songFacets,
        MelodyBusyness songMelodyBusyness,
        Scale songScale,
        StateMap songStateMap,
        ImmutableDictionary<int, StateMap> sectionEnergies,
        double meanDistance,
        Tilt songPercussion,
        int key,
        ImmutableHashSet<TrackRole> absent,
        DrumJob drumJob,
        bool departs,
        (bool Gate, bool Feel) courseReaders,
        ImmutableDictionary<int, ImmutableArray<ArpeggioFigure>> arpeggios,
        Genre genre
    )
    {
        _departs = departs;
        _courseReaders = courseReaders;
        _arpeggios = arpeggios;
        _absent = absent;
        _drumJob = drumJob;
        _genre = genre;
        _context = context;
        _seed = seed;
        _keyOf = keyOf;
        _takes = takes;
        _sets = sets;
        _tracks = tracks;
        _songFacets = songFacets;
        _songMelodyBusyness = songMelodyBusyness;
        _songScale = songScale;
        _songStateMap = songStateMap;
        _sectionEnergies = sectionEnergies;
        _songPercussion = songPercussion;
        _key = key;
        _songRegisterFreedomShift = Generators.SplineValue()(context.CreateContext(Seeds.Derive(seed, SongRegisterFreedomStream)));
        _generators = ((Func<Meter, (BarStateGenerator, PatternGenerator)>)(meter => (new BarStateGenerator(meter, genre), new PatternGenerator(context, tracks.Definitions, meter, genre))))
            .CacheGeneratedValues();
        _meanDistance = meanDistance;
        _drums = Drums();
    }

    /// <summary>A variant's generator: the song's sections' as an appearance with edits of its own plays them, its takes and sets those it reads (<see cref="For" />).</summary>
    private SectionGenerator(SectionGenerator root, SongTakes takes, SongSets sets)
    {
        _root = root;
        _departs = root._departs;
        _courseReaders = root._courseReaders;
        _arpeggios = root._arpeggios;
        _absent = root._absent;
        _drumJob = root._drumJob;
        _genre = root._genre;
        _context = root._context;
        _seed = root._seed;
        _keyOf = root._keyOf;
        _takes = takes;
        _sets = sets;
        _tracks = root._tracks;
        _songFacets = root._songFacets;
        _songMelodyBusyness = root._songMelodyBusyness;
        _songScale = root._songScale;
        _songStateMap = root._songStateMap;
        _sectionEnergies = root._sectionEnergies;
        _songPercussion = root._songPercussion;
        _key = root._key;
        _songRegisterFreedomShift = root._songRegisterFreedomShift;
        _generators = root._generators;
        _meanDistance = root._meanDistance;
        _drums = Drums();
    }

    /// <summary>
    ///     The generator of an appearance's variant of its section (<see cref="SongTakes.HasOwn" />): every draw as the
    ///     section's, its streams drawn by the takes and its parts by the sets as the appearance has them, and its harmony
    ///     drawn afresh by them; a loop playing the song's first section as the section was made, never as a variant.
    /// </summary>
    public SectionGenerator For(Appearance appearance) => new(_root ?? this, _takes.At(appearance), _sets.At(appearance));

    private SectionDrumGenerator Drums() => new(_tracks, _genre, id => SongStateMapOf(id).GetStateValue(CompositionStateKinds.Energy),
        EnergyAgainstSong, _meanDistance, _songPercussion, Stream, Stream, (id, role, tilt) => FirstRests(id, role, tilt).Resting, Facets,
        CreateSectionTrackLayer, meter => _generators(meter).Patterns, (id, role) => _sets.Of(_keyOf(id), DrumRoles.PartOf(role), _genre), LetterTakes,
        (id, entry, drawn, rule) => _sets.Decide(entry, id, _keyOf(id), null, drawn, rule), (id, entry) => _sets.Of(entry, _keyOf(id), null) is not null, _absent.Contains(TrackRole.Drum));

    /// <summary>The chance a section's guitars and picked bass chug, their repeats palm-muted, a genre's that the songs never play (<see cref="GenreChoices.Riff" />).</summary>
    public static Probabilities.ByConvention ChugChance { get; } = new(0, 0, 0);

    /// <summary>How far a section's energy leans its chugs, to the quieter sections (<see cref="SectionEnergy.Tilt" />).</summary>
    public const double ChugCoupling = 0.4;

    /// <summary>How far a section's energy leans its riff's power chords, to the louder sections, a verse's single notes coming back in power chords in the chorus.</summary>
    public const double PowerChordCoupling = 0.4;

    /// <summary>The chance a section's bass plays in octaves, its notes off the beat the note before an octave up, as a disco or funk bass does, by the groove facet: rare in the songs.</summary>
    public static Probabilities.ByConvention OctaveBassChance { get; } = new(0, 0.05, 0.05);

    /// <summary>
    ///     The chance a section's bass alternates the root and the fifth on its strong beats while a chord lasts, as a country
    ///     bass does, a genre's that the songs never play (<see cref="GenreChoices.AlternatingBass" />).
    /// </summary>
    public static Probabilities.ByConvention AlternatingBassChance { get; } = new(0, 0, 0);

    /// <summary>
    ///     The chance a section's bass walks a boogie, its strong beats climbing the chord's steps and back while a chord
    ///     lasts, as a blues, a rock and roll or a country bass does, a genre's that the songs never play
    ///     (<see cref="GenreChoices.AlternatingBass" />).
    /// </summary>
    public static Probabilities.ByConvention BoogieChance { get; } = new(0, 0, 0);

    /// <summary>The steps of the chord a bass alternating root and fifth plays on its strong beats, by turns.</summary>
    public static ImmutableArray<int> RootAndFifth { get; } = [0, 4];

    /// <summary>The steps of the chord a boogie's bass plays on its strong beats, by turns: root, third, fifth, sixth, seventh, and down again.</summary>
    public static ImmutableArray<int> Boogie { get; } = [0, 2, 4, 5, 6, 5, 4, 2];

    /// <summary>
    ///     The chance a section's riff drones, its weak notes on an open string, the key's own at the bottom of its range, and
    ///     its melody an octave or more above it, as a black metal, a folk metal or a djent riff leaps between the string and
    ///     the high frets; a genre's that the songs never play, and none where the riff chugs (<see cref="GenreChoices.Riff" />).
    /// </summary>
    public static Probabilities.ByConvention DroneChance { get; } = new(0, 0, 0);

    /// <summary>
    ///     The chance a section's riff is a figure, its repeated bars keeping its first bar's notes over the chords that follow
    ///     where they fit, rather than placed anew over each, by the melody facet: a convention, every time in a plain song and
    ///     never in the wildest (<see cref="GenreChoices.Riff" />).
    /// </summary>
    public static Probabilities.ByConvention RiffHookChance { get; } = new(1, 0.8, 0);

    /// <summary>The chance a section's riff plays in power chords, a genre's that the songs never play (<see cref="GenreChoices.Riff" />).</summary>
    public static Probabilities.ByConvention PowerChordChance { get; } = new(0, 0, 0);

    /// <summary>The chance a section plays the song's first section's harmony, a loop, a genre's that the songs never play.</summary>
    public static Probabilities.ByConvention Loop { get; } = new(0, 0, 0);

    /// <summary>
    ///     The chance a section vamps on its home chord, every chord of its pattern the home, the cadence's raise let go of,
    ///     as a funk band or a techno track sits on one chord; a genre's, which the songs never play (<see cref="GenreChoices.Vamp" />).
    /// </summary>
    public static Probabilities.ByConvention Vamp { get; } = new(0, 0, 0);

    // the song's first section, as a section of a loop plays it, once it is made
    private LoopSource? _loopSource;

    // the song's first section as a loop's harmony takes it, once its harmony is drawn, before it is made
    private LoopHead? _loopHead;

    // every section's harmony, drawn once, whether its length is reckoned before it is made or it is made
    private readonly Dictionary<int, (SectionHarmony Harmony, bool Looped, HarmonySets Sets)> _harmonies = [];

    /// <summary>
    ///     The song's first section as a loop's harmony takes it, before it is made: its role, whether its form leaves its riff
    ///     out, its harmony and its meter (<see cref="LoopSource" />).
    /// </summary>
    private sealed record LoopHead(SectionPlan Plan, bool LeavesRiff, SectionHarmony Harmony, HarmonySets Sets);

    /// <summary>The song's first section as a loop's harmony takes it; an error before its harmony is drawn.</summary>
    private LoopHead Head => (_root ?? this)._loopHead ?? throw new InvalidOperationException("A section loops before the song's first has its harmony.");

    /// <summary>
    ///     A section's devices of its riff and bass, as drawn and as played, which a section of a loop plays as the song's first
    ///     does, what it draws its first's as drawn.
    /// </summary>
    private sealed record LineDevices(Device PowerChords, Device Chugs, Device OctaveBass, Device AlternatingBass, Device Boogie, Device Drone, Device RiffHook);

    /// <summary>Whether a section plays a device as it drew it, the section's rules over it, and as it plays it, the sets with them.</summary>
    private readonly record struct Device(bool Drawn, bool Used)
    {
        /// <summary>Whether it plays it unset or as it plays.</summary>
        public bool At(bool unset) => unset ? Drawn : Used;
    }

    /// <summary>
    ///     The song's first section as a section that loops it takes it, one record of every decision its riff and bass were
    ///     made over, so that a loop plays the first's lines over what they were made over, its own draws made all the same;
    ///     its role, its riff left out, its harmony and its meter taken before it is made (<see cref="LoopHead" />).
    /// </summary>
    /// <param name="Devices">The devices its riff and bass play.</param>
    /// <param name="Lines">Its riff and bass, by track, their bars and their lines.</param>
    /// <param name="FeelChange">Its change of the song's feel, none for the song's, which its lines were made in.</param>
    /// <param name="Chords">Its chords' shapes, its pool and the pick the section's state makes of it (<see cref="ChordKinds" />).</param>
    /// <param name="ChordBars">Its bars' picks of the pool and their roles' chords, and the bass's ways into and onto them (<see cref="ChordBarKinds" />).</param>
    /// <param name="Feels">Its riff's and bass's feels as drawn, with nothing set, and as played, by track, which a loop playing their lines plays.</param>
    /// <param name="LineValues">What its parts drew and played of their lines' values (<see cref="SongSets.LineValues" />), which a loop playing its riff and bass plays.</param>
    private sealed record LoopSource(int Id, LineDevices Devices,
        ImmutableDictionary<int, (GeneratedBars Bars, SectionLine Line)> Lines, int? FeelChange, StateMap Chords, StateTimelineMap ChordBars, SectionCourse Course,
        ImmutableDictionary<int, (int Drawn, int Used)> Feels, ImmutableArray<SectionValueTrace> LineValues);

    /// <summary>The kinds of a section's state that pick its chords' shapes, which a loop takes from its source.</summary>
    private static readonly IStateKind[] ChordKinds = [CompositionStateKinds.ChordPool.Collection, CompositionStateKinds.ChordPool.Index];

    /// <summary>The kinds of a section's bar states that pick its chords' shapes and lead the bass into them, which a loop takes from its source.</summary>
    private static readonly IStateKind[] ChordBarKinds = [CompositionStateKinds.ChordPool.Index, CompositionStateKinds.RoleChord, StateKinds.ChordApproach, StateKinds.ChordArrival];

    /// <summary>A section's bar states with its source's chords' kinds in place of its own (<see cref="ChordBarKinds" />).</summary>
    private static StateTimelineMap WithChordBars(StateTimelineMap bars, StateTimelineMap source) =>
        StateTimelineMap.Merge([bars.Except(ChordBarKinds), StateTimelineMap.Create(source.Duration, source.StateTimelines.Where(x => ChordBarKinds.Contains(x.StateKind)))]);

    /// <summary>The song's first section, as a loop takes it; an error before it is made.</summary>
    private LoopSource Source => (_root ?? this)._loopSource ?? throw new InvalidOperationException("A section loops before the song's first is made.");

    /// <summary>The random sequence a decision of a section draws from, apart from its own and every other decision's.</summary>
    private IGenerationContext Stream(int sectionId, SectionStream stream)
    {
        return _context.CreateContext(StreamSeed(sectionId, stream));
    }

    /// <summary>
    ///     A sequence of a section's decision of its own by a place, a track or a facet, so that a change to one leaves the
    ///     others as they are; one by a track the track's part's, which a take of the part draws again (<see cref="SongTakes" />).
    /// </summary>
    private IGenerationContext Stream(int sectionId, SectionStream stream, int place) => _context.CreateContext(SongTakes.IsByTrack(stream)
        ? _takes.Apply(Seeds.Derive(OwnSeed(sectionId, stream), place), _keyOf(sectionId), _tracks.Definitions.TryGetValue(place, out var track) ? track.Role.Source() : null,
            SongTakes.ConcernOf(stream))
        : Seeds.Derive(StreamSeed(sectionId, stream), place));

    /// <summary>
    ///     The seed of <see cref="Stream" />, for a decision that derives its own sequences from it, as a take of its section,
    ///     its part or its concern has it.
    /// </summary>
    private ulong StreamSeed(int sectionId, SectionStream stream) =>
        SongTakes.IsForm(stream) ? OwnSeed(sectionId, stream) : _takes.Apply(OwnSeed(sectionId, stream), _keyOf(sectionId), SongTakes.PartOf(stream), SongTakes.ConcernOf(stream));

    /// <summary>
    ///     A section's tracks' bar patterns' seeds as takes of their letters have them, each by its track's part, a riff's
    ///     twin's its riff's, every drum's the drums', so that a take of the drums' letter is every drum's (<see cref="SongTakes.ApplyLetter" />).
    /// </summary>
    private Func<int, int, ulong, ulong> LetterTakes(int sectionId) =>
        (track, letter, seed) => _takes.ApplyLetter(seed, _keyOf(sectionId), _tracks.Definitions[track].Role.Source(), letter);

    /// <summary>
    ///     The sequence a stream's draws of the section's chords take, where the stream draws its other decisions too: its own
    ///     seed as the section's Chord changes take has it, over the section's take, so that the chords kept under a take of
    ///     the section draw as they were and a take of its chords draws them alone again (<see cref="TakeConcern.Chords" />);
    ///     the stream's own sequence's seed where neither is given, or the section's take alone, so that those draw as they did.
    /// </summary>
    private IGenerationContext ChordsStream(int sectionId, SectionStream stream) => _context.CreateContext(ChordsSeed(sectionId, stream));

    private ulong ChordsSeed(int sectionId, SectionStream stream) => _takes.Apply(OwnSeed(sectionId, stream), _keyOf(sectionId), null, TakeConcern.Chords);

    /// <summary>
    ///     A section's state drawn from a stream that draws its chords' kinds among others, those kinds drawn again from the
    ///     stream's chords' sequence where it differs from the stream's (<see cref="ChordsStream" />), every other kind as drawn.
    /// </summary>
    private StateMap ChordsTaken(int sectionId, SectionStream stream, StateMap drawn, Func<IGenerationContext, StateMap> draw, IStateKind[] kinds) =>
        ChordsSeed(sectionId, stream) == StreamSeed(sectionId, stream) ? drawn : drawn.Except(kinds).MergeWith(draw(ChordsStream(sectionId, stream)).Subset(kinds));

    /// <summary>A section's stream's own seed, by what the section is and the stream, before any take.</summary>
    private ulong OwnSeed(int sectionId, SectionStream stream) => Seeds.Derive(Seeds.Derive(_seed, _keyOf(sectionId).Value), (int)stream);

    /// <summary>
    ///     The parts a section leaves out the first time it plays, from a sequence of its own, the likelier the less energy it
    ///     has, which its drums are drawn by before it is made, and whether the voice's draw left it without its melody; a
    ///     later appearance draws them again (<see cref="GeneratedSection.Appear(long, bool, double)" />).
    /// </summary>
    private (ImmutableHashSet<TrackRole> Resting, bool Voiced) FirstRests(int sectionId, SectionRole role, Tilt tilt) =>
        Arrangement.DrawRests(Stream(sectionId, SectionStream.Arrangement), tilt, role, _absent, _genre, Facets(sectionId)[Facet.Form]);

    /// <summary>The section: its pattern played as many times as it plays it, with what the fills need to know of its rhythm.</summary>
    /// <param name="plan">The section's place in the song's form, which some of its draws keep to.</param>
    /// <param name="planned">Its drums, as the song drew them before its sections (<see cref="DrawDrums" />).</param>
    /// <param name="playsLean">How far the song's length leans how many times the section plays its pattern (<see cref="SectionLength.Draw" />).</param>
    public GeneratedSection Generate(SectionPlan plan, SectionDrums planned, double playsLean)
    {
        // every section draws from its own sequences, each decision from one of its own, so a change to one leaves the
        // others as they are
        var sectionId = plan.Id;
        var meter = plan.Meter;
        // how far the section strays from convention, facet by facet, each from a sequence of its own
        var facets = Facets(sectionId);
        StateTrace.RecordSection(TracePoints.SectionUnconventionality, SectionTrace, sectionId, string.Join(" ", facets.Facets.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value:F2}")), facets);
        var unconventionality = new HarmonicUnconventionality(facets[Facet.Chords], _genre);
        StateTrace.RecordSection(TracePoints.SectionHarmony, SectionTrace, sectionId, $"{unconventionality.Chords:F2}", unconventionality);
        // the section's rhythm strays as its groove does
        var rhythm = RhythmOf(facets);
        var chords = LayerStates.CreateChordPool(unconventionality)(Stream(sectionId, SectionStream.ChordPool));

        // its energy against the song's as drawn and as it plays it, a set's in place of its own layers, recorded here, where it
        // lands (SectionEnergyOf)
        DecideEnergy(sectionId);
        var (songStateMap, energy) = GetEnergy(sectionId, rhythm);
        var tilt = SectionEnergy.Tilt(energy, rhythm.Coupling);

        var (harmony, looped, harmonySets) = HarmonyOf(plan);
        RecordHarmony(sectionId, harmony, looped, harmonySets);
        var (scale, home, harmonicRhythm, progression, chordScales, shifts, _, _, planes, _, _, _, _, sixFour) = harmony;

        // the section's change of the song's feel, now and then, from a sequence of its own, by its feel facet
        var feelChange = Feels.DrawChange(Stream(sectionId, SectionStream.Feel), Feels.Of(songStateMap), Feels.SectionChange, facets[Facet.Feel], _genre, GenreChoices.Feel);
        // a loop's the first's, which its riff and bass were made in, its own drawn all the same
        if (looped)
            feelChange = Source.FeelChange;
        if (feelChange is { } feelOfSection)
            StateTrace.RecordSection(TracePoints.Feel, SectionTrace, sectionId, $"{feelOfSection}", feelOfSection);
        var sectionState = new StateMapBuilder(Layers.Section, perTrack: false)
            .AddRhythmLayer(rhythm.Lean(RhythmLayers.Section))
            .AddNoteWalkLayer()
            .Add(CompositionStateKinds.ChordPool.Index, LayerStates.ChordPoolIndex)
            .Add(StateKinds.Velocity, VelocityLayers.CreateGenerator(VelocityLayers.Section * VelocityLayers.SpreadOf(_genre), tilt))
            .Add(CompositionStateKinds.NoteDynamics, rhythm.Tilt.Weigh(1, VelocityLayers.DynamicsLean))
            .AddNoteDurationLayer();
        var sectionStateMap = CreateSectionStateMap(
            songStateMap,
            // its pick of the chord pool drawn as its chords are (ChordsTaken)
            ChordsTaken(sectionId, SectionStream.SectionState, sectionState.ToStateMap(Stream(sectionId, SectionStream.SectionState)), sectionState.ToStateMap,
                    [CompositionStateKinds.ChordPool.Index])
                .MergeWith(feelChange is { } changed ? Feels.At(StateDepths.Section, changed) : StateMap.Default),
            new StateMapBuilder(Layers.Section, perTrack: false)
                .Add(CompositionStateKinds.ChordPool.Collection, chords)
                .Add(StateKinds.ChordRoot, home)
                // the melody higher the more energy the section has than the song, a chorus over its verse
                .Add(CompositionStateKinds.LineLift, MelodyLayers.EnergyRegister * EnergyAgainstSong(sectionId))
                .ToStateMap(Stream(sectionId, SectionStream.SectionPool))
        );
        // a loop's chords shaped as the first's, which its riff and bass were made over, its own drawn all the same
        if (looped)
            sectionStateMap = sectionStateMap.Except(ChordKinds).MergeWith(Source.Chords);
        var (sectionRoles, kit, isPercussionOnly, doubles, feelLeads) = _drums.DrawDrumParts(sectionId, planned, rhythm);
        var activeDrumTrackNumbers = kit.Drums.Select(DrumGroups.GetTrackNumber).ToImmutableHashSet();

        // the section state reaches the notes through the track state maps, so the bar state holds only the state
        // that changes by bar
        var bassLeading = Math.Clamp(
            _tracks.BassLeading + Generators.Spread(BassLeadingLayers.Section)(Stream(sectionId, SectionStream.BassLeading)),
            0,
            1
        );
        var barStateTimelineMap = _generators(meter).Bars.Generate(Stream(sectionId, SectionStream.BarStates), ChordsStream(sectionId, SectionStream.BarStates), scale, progression, harmonicRhythm, chordScales, shifts, planes, sixFour, unconventionality, bassLeading, facets);
        if (looped)
            barStateTimelineMap = WithChordBars(barStateTimelineMap, Source.ChordBars);
        // a bar's aim each bar, as the phrase ends are read, where two bars aim alike as where they do not
        var contour = Enumerable.Range(0, meter.PatternBarCount).Select(bar => barStateTimelineMap.GetEffectiveStateMapAt(bar * meter.BarDuration).GetStateValue(CompositionStateKinds.LineRegister)).ToImmutableArray();
        StateTrace.RecordSection(TracePoints.MelodyContour, SectionTrace, sectionId, string.Join(", ", contour), contour);
        ImmutableArray<int> phraseEnds = [..Enumerable.Range(0, meter.PatternBarCount).Select(bar => barStateTimelineMap.GetEffectiveStateMapAt(bar * meter.BarDuration).GetStateValue(CompositionStateKinds.MelodyPhraseEnd))];
        StateTrace.RecordSection(TracePoints.MelodyPhraseEnds, SectionTrace, sectionId, string.Join(", ", phraseEnds), phraseEnds);

        // every track follows the section's phrase scheme, so they repeat their bars in the same places
        var scheme = PhraseSchemes.Pick(Stream(sectionId, SectionStream.PhraseScheme), facets[Facet.Form], _genre).Fitted(meter.PhraseBars);
        StateTrace.RecordSection(TracePoints.PhraseScheme, SectionTrace, sectionId, scheme.ToString(), scheme);
        var sectionRhythm = new SectionRhythm(rhythm, scheme, _sets.Busyness(_keyOf(sectionId), _genre, _songMelodyBusyness.GenerateSection(Stream(sectionId, SectionStream.MelodyBusyness), tilt)), tilt, facets);

        var (sectionStrokes, barDrums) = _drums.DrawDrumBars(sectionId, activeDrumTrackNumbers, kit, scheme, rhythm, tilt);
        var drumLetters = scheme.Across(meter.Phrases).Letters;
        StateTrace.RecordSection(TracePoints.BarLetters, FillGenerator.DrumsTrace, sectionId, string.Join(" ", drumLetters), drumLetters);

        // a heavy band's breakdown now and then, and its form, calm or heavy
        var (breakdown, form) = DrawForm(plan, facets, looped);
        StateTrace.RecordSection(TracePoints.Breakdown, SectionTrace, sectionId, $"{breakdown}", breakdown);
        StateTrace.RecordSection(TracePoints.SectionForm, SectionTrace, sectionId, $"{form.Kind}", form.Kind);
        // its course, a step of its energy each phrase, a genre's, from a sequence of its own, by its form facet: a loop's its
        // source's, its own drawn all the same, and flat in a breakdown and a section breaking its chords slowly to ring, a calm
        // or a plucked one (SectionCourses)
        var course = SectionCourses.Draw(Stream(sectionId, SectionStream.Course), facets[Facet.Form], _genre);
        if (looped)
            course = Source.Course;
        if (breakdown || form.Breaker is not null)
            course = SectionCourse.Flat;
        StateTrace.RecordSection(TracePoints.Course, SectionTrace, sectionId, $"{course}", course);
        // the drums in half time now and then, in the quieter sections, or double time, in the louder, from a sequence of its
        // own, drawn in a breakdown too, which plays in half time
        var timeFeel = Groove.DrawTimeFeel(Stream(sectionId, SectionStream.TimeFeel), tilt, sectionRhythm.Facets[Facet.Groove], _genre, _departs, plan.Role);
        // a breakdown's and, in a song that leaves its time, a calm section's in half time
        if (breakdown || form.Kind == SectionFormKind.Calm && _departs)
            timeFeel = 1;
        // or the time feel the editor sets it (SongSets.TimeFeel), in a song that keeps its time too, a set below the song's
        // leaving it, which draws nothing of its own; a breakdown's in half time whatever is set, recorded as it plays
        var drawnFeel = timeFeel;
        timeFeel = SongSets.TimeFeelOf(_sets.Decide(SongSets.TimeFeel, sectionId, _keyOf(sectionId), null, new SetValue(SongSets.NameOfTimeFeel(timeFeel), null),
            (used, _) => breakdown ? (new SetValue(SongSets.NameOfTimeFeel(1), null), StageRule.Breakdown) : (used, null)).Used.Option!);
        StateTrace.RecordSection(TracePoints.TimeFeel, SectionTrace, sectionId, $"{timeFeel}", timeFeel);
        // the drums from a sequence of their own, so that the pitched tracks are the same whichever drums the song plays
        var feels = new Dictionary<int, (int Drawn, int Used)>();
        var drums = _drums.GenerateDrums(Stream(sectionId, SectionStream.Drums), sectionId, sectionStateMap, activeDrumTrackNumbers, doubles, feelLeads, sectionRoles, sectionStrokes, barDrums, barStateTimelineMap, sectionRhythm, timeFeel, meter, feels).ToArray();
        // a loop's riff and bass playing the first section's, its devices the first's, its own drawn all the same; each device
        // the editor sets in place of the drawn, the section's rules playing over either (SongSets.LineDevices), what it drew
        // played as the rules play it over the other devices as drawn, and what it played over them as played, recorded
        var key = _keyOf(sectionId);
        var devices = ImmutableArray.CreateBuilder<SectionValueTrace>();
        Device Switch(Settable entry, string option, bool drawn, Func<bool, bool, (bool Plays, StageRule? Rule)> rule)
        {
            var value = _sets.Switch(entry, option, sectionId, key, null, drawn, rule);
            devices.Add(value);
            return new Device(value.Drawn.Value == 1, value.Used.Value == 1);
        }
        (bool, StageRule?) Loops(Func<LineDevices, Device> first, bool unset) => (first(Source.Devices).At(unset), StageRule.Loop);
        // a bass or a melody the song leaves out plays none of its devices; a riff's play on, as a riff the song leaves out
        // still plays where a section would otherwise be silent
        var (absentBass, absentMelody) = (_absent.Contains(TrackRole.Bass), _absent.Contains(TrackRole.Melody));
        var (drawnPowerChords, drawnChugs, drawnOctaveBass, drawnHooks, hookMoves) = DrawDevices(sectionId, plan.Role, facets);
        // a section its riff's twin leads in, in a song with a twin, from a sequence of its own: the riff in single notes, never
        // in power chords nor chugs, but a breakdown's, nor a loop's, which plays the first's riff
        var twinLead = Switch(SongSets.TwinLead, "twin", Stream(sectionId, SectionStream.TwinLead).TestProbability(LineDoubling.TwinLeadChance.At(facets[Facet.Melody], _genre.Chance(GenreChoices.Doubling, "twin"))),
            (x, _) => _absent.Contains(TrackRole.RiffTwin) ? (false, StageRule.Absent) : breakdown ? (false, StageRule.Breakdown) : looped ? (false, StageRule.Loop) : (x, null));
        StateTrace.RecordSection(TracePoints.TwinLead, SectionTrace, sectionId, $"{twinLead.Used}", twinLead.Used);
        // a breakdown's riff chugging on its pedal
        var chugs = Switch(SongSets.Riff, "chugs", drawnChugs,
            (x, unset) => breakdown ? (true, StageRule.Breakdown) : looped ? Loops(d => d.Chugs, unset) : twinLead.At(unset) ? (false, StageRule.Twin) : (x, null));
        StateTrace.RecordSection(TracePoints.Chugs, SectionTrace, sectionId, $"{chugs.Used}", chugs.Used);
        // its riff droning now and then, its weak notes on an open string and its melody above it, a genre's, from a sequence
        // of its own, where it neither chugs nor its twin leads
        var drone = Switch(SongSets.Riff, "drone", Stream(sectionId, SectionStream.Drone).TestProbability(DroneChance.At(facets[Facet.Sound], _genre.Chance(GenreChoices.Riff, "drone"))),
            (x, unset) => looped ? Loops(d => d.Drone, unset) : chugs.At(unset) || twinLead.At(unset) ? (false, StageRule.Excludes) : (x, null));
        StateTrace.RecordSection(TracePoints.Drone, SectionTrace, sectionId, $"{drone.Used}", drone.Used);
        // its power chords, which a drone's single notes leave out
        var powerChords = Switch(SongSets.Riff, "powerChords", drawnPowerChords,
            (x, unset) => looped ? Loops(d => d.PowerChords, unset) : twinLead.At(unset) ? (false, StageRule.Twin) : drone.At(unset) ? (false, StageRule.Excludes) : (x, null));
        StateTrace.RecordSection(TracePoints.RiffPowerChords, SectionTrace, sectionId, $"{powerChords.Used}", powerChords.Used);
        var riffHook = Switch(SongSets.Riff, "hook", Stream(sectionId, SectionStream.RiffHook).TestProbability(RiffHookChance.At(facets[Facet.Melody], _genre.Chance(GenreChoices.Riff, "hook"))),
            (x, unset) => looped ? Loops(d => d.RiffHook, unset) : (x, null));
        StateTrace.RecordSection(TracePoints.RiffHook, SectionTrace, sectionId, $"{riffHook.Used}", riffHook.Used);
        // its bass in octaves, but where the section chugs, which mutes its repeats instead
        var octaveBass = Switch(SongSets.OctaveBass, "octaves", drawnOctaveBass,
            (x, unset) => absentBass ? (false, StageRule.Absent) : looped ? Loops(d => d.OctaveBass, unset) : chugs.At(unset) ? (false, StageRule.Excludes) : (x, null));
        StateTrace.RecordSection(TracePoints.OctaveBass, SectionTrace, sectionId, $"{octaveBass.Used}", octaveBass.Used);
        // its bass alternating the root and the fifth, a genre's, from a sequence of its own, or walking a boogie, a genre's, from
        // a sequence of its own, over the alternation
        var alternates = Stream(sectionId, SectionStream.AlternatingBass)
            .TestProbability(AlternatingBassChance.At(facets[Facet.Groove], _genre.Chance(GenreChoices.AlternatingBass, "sections")));
        var walksBoogie = Stream(sectionId, SectionStream.Boogie)
            .TestProbability(BoogieChance.At(facets[Facet.Groove], _genre.Chance(GenreChoices.AlternatingBass, "boogie")));
        // a boogie's alternation under it, a loop's its source's as drawn and as played
        var alternation = looped ? Source.Devices.AlternatingBass : new Device(alternates, alternates);
        var cycle = _sets.Decide(SongSets.BassCycle, sectionId, key, null, new SetValue(SongSets.NameOfCycle(alternates, walksBoogie), null),
            (x, unset) => absentBass ? (new SetValue(SongSets.NameOfCycle(false, false), null), StageRule.Absent)
                : looped ? (new SetValue(SongSets.NameOfCycle(Source.Devices.AlternatingBass.At(unset), Source.Devices.Boogie.At(unset)), null), StageRule.Loop)
                : (x, null));
        devices.Add(cycle);
        Device Cycles(Func<SetValue, bool> plays) => new(plays(cycle.Drawn), plays(cycle.Used));
        var boogie = Cycles(x => x.Option == SongSets.NameOfCycle(false, true));
        var alternatingBass = new Device(boogie.Drawn ? alternation.Drawn : cycle.Drawn.Option == SongSets.NameOfCycle(true, false),
            boogie.Used ? alternation.Used : cycle.Used.Option == SongSets.NameOfCycle(true, false));
        StateTrace.RecordSection(TracePoints.AlternatingBass, SectionTrace, sectionId, $"{alternatingBass.Used}", alternatingBass.Used);
        StateTrace.RecordSection(TracePoints.Boogie, SectionTrace, sectionId, $"{boogie.Used}", boogie.Used);
        // its melody on a hook, and sung in 8ths now and then, no note of it shorter, from a sequence of its own
        var hooks = Switch(SongSets.Hook, "hook", drawnHooks, (x, _) => absentMelody ? (false, StageRule.Absent) : (x, null)).Used;
        StateTrace.RecordSection(TracePoints.MelodyHook, SectionTrace, sectionId, $"{hooks}", hooks);
        StateTrace.RecordSection(TracePoints.MelodyHookMoves, SectionTrace, sectionId, $"{hooks && hookMoves}", hooks && hookMoves);
        var sung = Switch(SongSets.Sung, "eighths", Stream(sectionId, SectionStream.SungEighths)
            .TestProbability(MelodyLayers.SungEighths.At(sectionRhythm.Facets[Facet.Melody], _genre.Chance(GenreChoices.Sung, "eighths"))), (x, _) => absentMelody ? (false, StageRule.Absent) : (x, null)).Used;
        StateTrace.RecordSection(TracePoints.SungEighths, SectionTrace, sectionId, $"{sung}", sung);
        if (looped)
            StateTrace.RecordSection(TracePoints.LinesFrom, SectionTrace, sectionId, $"{Source.Id}", Source.Id);
        var lineValues = new List<SectionValueTrace>();
        var pitched = GeneratePitchedTracks(sectionId, sectionStateMap, barStateTimelineMap, harmonicRhythm, sectionRhythm, meter, hooks, hookMoves, sung, powerChords.Used, chugs.Used, drone.Used, riffHook.Used, twinLead.Used, form, looped, feels,
            lineValues).ToArray();
        devices.AddRange(lineValues);
        // what it plays otherwise of a part's rhythm or feel set it, and why, recorded where a rule does
        var partValues = PartValues(sectionId, looped, sectionRoles, doubles, feelLeads, feels);
        foreach (var value in partValues)
            SongSets.Record(sectionId, value.Value);
        // the section's pattern played once, twice or four times, its melody as a question and its answer, from a sequence
        // of its own, the less conventional the section the likelier it plays other than twice
        var plays = DrawPlays(sectionId, plan.Role, playsLean, meter.Phrases);
        StateTrace.RecordSection(TracePoints.SectionLength, SectionTrace, sectionId, $"{plays}", plays);
        // a deceiving cadence where it plays its pattern twice or more, so that a pass's V leads into another: its last pass
        // starting on the sixth rather than home, and then played again, from home, to close as it did
        var deceptive = harmony.Deceptive is { } run && plays >= 2
            ? new DeceptiveCadence(plays - 1, harmonicRhythm.Changes[run])
            : null;
        // the deceptive cadence the editor sets as its harmony played it, and its passes as they play and as drawn, recorded
        // here, the section's other harmony's devices beside it
        var deceives = DeceptivePlays(harmonySets.Device(SongSets.DeceptiveCadence), _sets.Of(SongSets.DeceptiveCadence, key, SongSets.DeceptiveCadence.Options[0]),
            plays >= 2, PlannedPlays(sectionId, plan.Role, playsLean, meter.Phrases) >= 2);
        SongSets.Record(sectionId, deceives);
        harmonySets = harmonySets with { Devices = [..harmonySets.Devices.Select(x => x.Choice == deceives.Choice ? deceives : x)] };
        devices.AddRange(harmonySets.Devices);
        if (deceptive is not null)
            plays++;
        StateTrace.RecordSection(TracePoints.DeceptiveCadence, SectionTrace, sectionId, deceptive is { } deceiving ? $"pass {deceiving.Pass} to {deceiving.End}" : "none", deceptive);
        var timeline = KeepRenderState([..drums.Select(x => x.Timeline), ..pitched.Select(x => x.Bars.Timeline)], barStateTimelineMap, meter).Repeat(plays);
        if (deceptive is not null)
            timeline = timeline.MergeStateTimelineMap(deceptive.Roots(meter, timeline.Duration));
        // the parts the section leaves out the first time it plays
        var arrangementSeed = StreamSeed(sectionId, SectionStream.Arrangement);
        var (resting, voiced) = FirstRests(sectionId, plan.Role, tilt);
        ImmutableArray<SectionLine> lines = [..pitched.Select(x => x.Line).OfType<SectionLine>()];
        var section = new GeneratedSection(
            timeline,
            rhythm,
            facets,
            GetGrooves(drums.SelectMany(x => x.Feels), meter),
            energy,
            isPercussionOnly,
            sectionRoles.Keys.ToImmutableDictionary(x => x, x => _drums.SectionRole(sectionRoles, x)),
            lines,
            plays,
            doubles.ToImmutableDictionary(x => x.Key, x => x.Value.Lead),
            resting,
            _absent,
            plan.Role,
            arrangementSeed,
            _tracks.Definitions.ToImmutableDictionary(x => x.Key, x => x.Value.Role),
            meter,
            // the power chords its riff plays, a drone's single notes none
            powerChords.Used,
            chugs.Used,
            twinLead.Used,
            octaveBass.Used,
            boogie.Used ? Boogie : alternatingBass.Used ? RootAndFifth : [],
            breakdown,
            form,
            timeFeel,
            feelChange ?? Feels.Of(songStateMap),
            _drumJob,
            looped ? Source.Id : null,
            _genre,
            deceptive
        ) { Voiced = voiced, SixFour = sixFour, Course = course, Devices = devices.ToImmutable(), PartValues = partValues, Gated = course != SectionCourse.Flat && _courseReaders.Gate, HarmonySets = harmonySets,
            // turned by its course but where the editor sets it a time feel other than the song's, which it then keeps
            Turns = course != SectionCourse.Flat && _courseReaders.Feel && timeFeel != 0 && timeFeel == drawnFeel,
            // each part's bar patterns, the drums' the section's scheme's, the riff's its own's
            Patterns = pitched.Where(x => x.Patterns > 0).Select(x => (Part: _tracks.Definitions[x.Track].Role.Source(), x.Patterns))
                .Append((Part: TrackRole.Drum, Patterns: scheme.PatternCount)).DistinctBy(x => x.Part).ToImmutableDictionary(x => x.Part, x => x.Patterns) };
        // the song's first section, as a loop takes it, the section's and never a variant's
        if (plan.IsFirst && _root is null)
            _loopSource = new LoopSource(sectionId, new LineDevices(powerChords, chugs, octaveBass, alternatingBass, boogie, drone, riffHook),
                pitched.Where(x => x.Line is not null && _tracks.Definitions[x.Track].Role is TrackRole.Bass or TrackRole.Riff).ToImmutableDictionary(x => x.Track, x => (x.Bars, x.Line!)),
                feelChange, sectionStateMap.Subset(ChordKinds), barStateTimelineMap, course,
                pitched.Where(x => x.Line is not null && _tracks.Definitions[x.Track].Role is TrackRole.Bass or TrackRole.Riff).ToImmutableDictionary(x => x.Track, x => feels[x.Track]),
                [..lineValues]);
        // every part, which each appearance leaves out of it what it rests
        return section;
    }

    /// <summary>
    ///     What a section plays otherwise of a part's rhythm or feel set it, the rule it plays it by and its cause, where a rule
    ///     does (<see cref="PartValue" />), read from what the section made, which draws nothing: a loop's riff and bass playing
    ///     its source's lines, made in their rhythm and feel (Loop), what plays the source's as set or drawn; a part the song
    ///     pins playing its genre's rhythm in every bar, its feel as set (Held); and a drum role's set that none of its drums
    ///     plays, each doubling a drum of another role, in its rhythm and feel, or on another's feel (Excludes), what it plays
    ///     the other's, or no drum of it in the section's groove (Absent), nothing played but a fill, which plays by its drum's
    ///     own rhythm. A rhythm's setting as it is set, from 0 to 1, none played where it plays another's or nothing; a feel by
    ///     its name; each drawn as it would play unset after the rule. None of a part the song leaves out, whose set is not
    ///     applied (<see cref="SongSets.PartOfEntry" />).
    /// </summary>
    /// <param name="feels">Each track's feel in the section's groove, as drawn and as played, by its track: the drums in the groove alone among the drums.</param>
    private ImmutableArray<PartValue> PartValues(int sectionId, bool looped, ImmutableDictionary<int, StateMap> sectionRoles,
        ImmutableDictionary<int, Doubling> doubles, ImmutableDictionary<int, int> feelLeads, Dictionary<int, (int Drawn, int Used)> feels)
    {
        var key = _keyOf(sectionId);
        var values = ImmutableArray.CreateBuilder<PartValue>();
        foreach (var part in Enum.GetValues<RhythmPart>())
        {
            var (rhythm, feel) = (SongSets.RhythmOf(part), SongSets.FeelOf(part));
            double Inherited(string setting) => GenreRhythm.ValueOf(_genre, part, setting);
            var settings = rhythm.Options.Select(x => (Setting: x, Set: _sets.Of(rhythm, key, x))).Where(x => x.Set is not null).ToArray();
            var feelSet = _sets.Of(feel, key, null);
            // each set played otherwise than set recorded, a setting's with what plays it, none where another's or nothing plays,
            // and what would play it unset
            void Rhythm(Func<string, double?> drawn, Func<string, double?> used, StageRule rule, string? cause, bool held = false)
            {
                foreach (var (setting, set) in settings.Where(x => !held || GenreRhythm.Settings.Any(s => s.Name == x.Setting)))
                    if (used(setting) is not { } value || Math.Abs(value - set!.Value!.Value) > 1e-9)
                        values.Add(new PartValue(new SectionValueTrace(rhythm.Name, setting, new SetValue(setting, drawn(setting)), new SetValue(setting, used(setting)), null) { Rule = rule }, cause));
            }
            void Feel(int? drawn, int? used, StageRule rule, string? cause)
            {
                if (feelSet is not null && (used is not { } value || Feels.NameOf(value) != feelSet.Option))
                    values.Add(new PartValue(new SectionValueTrace(feel.Name, null, new SetValue(drawn is { } d ? Feels.NameOf(d) : null, null),
                        new SetValue(used is { } u ? Feels.NameOf(u) : null, null), null) { Rule = rule }, cause));
            }

            if (settings.Length == 0 && feelSet is null || rhythm.Part is { } of && _absent.Contains(of))
                continue;
            if (rhythm.Part == TrackRole.Drum)
            {
                // the role as the page names it
                var label = GenreRhythm.LabelOf(part).ToLowerInvariant();
                // the drums of its role in the section's groove, and a drum of another's role it plays on
                int[] tracks = [.._tracks.SongDrums.Select(DrumGroups.GetTrackNumber).Order().Where(x => feels.ContainsKey(x) && DrumRoles.PartOf(_drums.SectionRole(sectionRoles, x)) == part)];
                string Drum(int track) => DrumGroups.GetDrum(track).Name.ToLowerInvariant();
                int? Another(int? lead) => lead is { } other && DrumRoles.PartOf(_drums.SectionRole(sectionRoles, other)) != part ? other : null;
                if (tracks.Length == 0)
                {
                    var cause = $"no drum of the {label} plays in the groove here";
                    Rhythm(_ => null, _ => null, StageRule.Absent, cause);
                    Feel(null, null, StageRule.Absent, cause);
                    continue;
                }
                // its rhythm another's where every drum of it is pinned or doubles another's, the first's rule told
                var rhythmRules = tracks.Select(x => Pinned(x) ? (Rule: StageRule.Held, Cause: $"the song pins the {label} to its genre's rhythm in every section")
                    : Another(doubles.GetValueOrDefault(x)?.Lead) is { } lead ? (StageRule.Excludes, $"the {Drum(x)} doubles the {Drum(lead)}, playing its rhythm") : ((StageRule Rule, string Cause)?)null).ToArray();
                if (rhythmRules.All(x => x is not null) && rhythmRules[0] is { } byRhythm)
                {
                    double? Held(string setting) => byRhythm.Rule == StageRule.Held ? Inherited(setting) : null;
                    Rhythm(x => Inherited(x), Held, byRhythm.Rule, byRhythm.Cause, byRhythm.Rule == StageRule.Held);
                }
                // and its feel another's where every drum of it doubles another's or plays on its feel, drawn as the other plays it
                var feelRules = tracks.Select(x => Another(doubles.GetValueOrDefault(x)?.Lead) is { } lead ? (Track: x, Lead: lead, Cause: $"the {Drum(x)} doubles the {Drum(lead)}, playing its feel")
                    : Another(feelLeads.TryGetValue(x, out var on) ? on : null) is { } led ? (x, led, $"the {Drum(x)} plays on the {Drum(led)}'s feel") : ((int Track, int Lead, string Cause)?)null).ToArray();
                if (feelRules.All(x => x is not null) && feelRules[0] is { } byFeel)
                    Feel(feels[byFeel.Lead].Used, feels[byFeel.Track].Used, StageRule.Excludes, byFeel.Cause);
                continue;
            }

            // a pitched part's own track
            if (_tracks.Definitions.Where(x => x.Value is PitchInstrumentTrack && x.Value.Role.HasNotesOfItsOwn() && GenreRhythm.PartOf(x.Value.Role) == part)
                    .Select(x => (int?)x.Key)
                    .FirstOrDefault() is not { } pitched)
                continue;
            if (looped && Source.Feels.TryGetValue(pitched, out var source))
            {
                // the source's as it plays, set or drawn, unset alike
                var (sources, sourceKey) = ((_root ?? this)._sets, _keyOf(Source.Id));
                double? Played(string setting) => sources.Of(rhythm, sourceKey, setting)?.Value ?? Inherited(setting);
                Rhythm(Played, Played, StageRule.Loop, null);
                Feel(source.Used, source.Used, StageRule.Loop, null);
            }
            else if (Pinned(pitched))
                Rhythm(x => Inherited(x), x => Inherited(x), StageRule.Held, $"the song pins the {SongDescriptions.PartName(_tracks.Definitions[pitched].Role)} to its genre's rhythm in every section", true);
        }

        return values.ToImmutable();

        // whether the song pins a track's part to its figure, its rhythm played as given (PatternGenerator)
        bool Pinned(int track) => _tracks.Definitions[track].StateMap.GetStateValue(CompositionStateKinds.Pinned) > 0;
    }

    /// <summary>
    ///     The section's harmony: its scale, its home, how often its chords change and its progression, turned around now and
    ///     then, the cadence raised, every chord's scale, passing chords and planing now and then, or the song's first
    ///     section's where it loops, and whether it does; each decision from a sequence of its own but the home's and the
    ///     progression's, the section's own; and what it drew and played of each value of its harmony the editor sets it
    ///     (<see cref="HarmonySets" />).
    /// </summary>
    /// <param name="unset">Whether it is drawn as with no value of its harmony set, nor of the song's first section's, which a loop plays.</param>
    private (SectionHarmony Harmony, bool Looped, HarmonySets Sets) DrawHarmony(SectionPlan plan, Unconventionality facets, double energy, Tilt tilt, bool unset)
    {
        var sectionId = plan.Id;
        var meter = plan.Meter;
        // the mode the editor sets it (SongSets.Mode) in place of its own, its draw made all the same; but the song's first
        // section's, which is the song's
        var ownScale = plan.IsFirst ? _songScale : PickScale(sectionId, facets[Facet.Scale], energy, plan.Role);
        var modeSet = unset ? null : _sets.Of(SongSets.Mode, _keyOf(sectionId), null);
        var scale = modeSet is { } mode && !plan.IsFirst ? SongSets.ScaleOf(mode.Option!) : ownScale;
        // the section's chords move around its home, which every track's root starts from; the song's last section
        // leads home to its tonic, where the song ends
        var home = Progressions.GenerateHome(Stream(sectionId, SectionStream.Home), scale, plan.Role, _genre, facets[Facet.Progression]);
        if (plan.HasTonicHome)
            home = 0;
        // how often its chords change, from a sequence of its own, faster the more energy it has; the span the editor sets it
        // (SongSets.HarmonicRhythm) in its place where it fits the phrase, its draw made all the same
        var ownRhythm = HarmonicRhythm.Draw(Stream(sectionId, SectionStream.HarmonicRhythm), tilt, meter, facets[Facet.Progression], _genre);
        var paceSet = unset ? null : _sets.Of(SongSets.HarmonicRhythm, _keyOf(sectionId), null);
        var paceMisfit = paceSet is { } pace && !HarmonicRhythm.Fits(HarmonicRhythm.BarsOf(pace.Option!), meter)
            ? new HarmonyMisfit(HarmonyMisfitKind.Phrase) { Bars = HarmonicRhythm.BarsOf(pace.Option!), PhraseBars = meter.PhraseBars }
            : null;
        var harmonicRhythm = paceSet is { } fitting && paceMisfit is null ? new HarmonicRhythm(HarmonicRhythm.BarsOf(fitting.Option!), meter) : ownRhythm;
        // a phrase of four and two its first four bars' chords and its last two's again
        var extended = meter.PhraseBars > Meter.DefaultPhraseBars;
        var drawnCount = harmonicRhythm.DrawnCount;
        var progression = Progressions.Generate(Stream(sectionId, SectionStream.Progression), scale, home, Progressions.StrictnessOf(facets[Facet.Progression], _genre.Shift(GenreChoices.Strictness, "rules")), drawnCount, meter.Phrases,
            motion => _genre.Shift(GenreChoices.RootMotions, Progressions.Motions[motion].Name), step => _genre.Shift(GenreChoices.RootDegrees, Progressions.Degrees[step].Name),
            step => _genre.Shift(GenreChoices.CadenceDegrees, Progressions.Degrees[step].Name), _genre.Mood);
        // or a progression a genre names, where the section's scale plays it, from a sequence of its own, drawn all the same,
        // so that a song in none draws as it did; or the one the editor sets it (SongSets.Progression), its own drawn for one
        // set "drawn", its draw made all the same
        var name = Stream(sectionId, SectionStream.NamedProgression).Pick(ByConvention.Weigh(Progressions.TemplateOptions.Select(x => (x.Name, x.Weight)),
            facets[Facet.Progression], _genre.Pool<string>(GenreChoices.Progression, x => x)));
        var progressionSet = unset ? null : _sets.Of(SongSets.Progression, _keyOf(sectionId), null);
        name = progressionSet?.Option ?? name;
        var named = Progressions.Named(name, scale, home, drawnCount);
        if (named is { } template)
            progression = template;
        // or the chords the editor sets it (SongSets.Chords), degrees of its scale above its key's tonic, played over and over
        // through its pattern's chords where their count divides them, its own else; where they are other than its own, its
        // home their first's, but in a section that ends the song on its tonic, or where the first's chord is no home a key is
        // built on, a diminished one, which centre on the tonic, each root its steps from there, and a template played no more;
        // the home's draw, the progression's and the template's made all the same
        var chordsSet = unset ? null : _sets.Of(SongSets.Chords, _keyOf(sectionId), null);
        var ownDegrees = Progressions.DegreesOf(home, progression);
        var given = chordsSet is { } chords ? SongSets.DegreesOf(chords.Option!)!.Value : (ImmutableArray<int>?)null;
        var chordsMisfit = given is { } degrees && drawnCount % degrees.Length != 0
            ? new HarmonyMisfit(HarmonyMisfitKind.Chords)
            {
                Chords = drawnCount, FirstFourBars = extended,
                // its pace set, where the section's own pace's chords the degrees divide
                Cause = paceSet is { } setPace && ownRhythm.DrawnCount % degrees.Length == 0 ? (SongSets.HarmonicRhythm, setPace.Option!) : null
            }
            : null;
        ImmutableArray<int> numerals = given is { } laid && chordsMisfit is null ? [..Enumerable.Range(0, drawnCount).Select(i => laid[i % laid.Length])] : ownDegrees;
        var ownChords = !numerals.SequenceEqual(ownDegrees);
        // the home a template plays from, before the section's own chords move it
        var templateHome = home;
        HarmonyMisfit? homeless = null;
        if (ownChords)
        {
            var first = Progressions.Normalize(numerals[0] - 1);
            if (!plan.HasTonicHome && !Progressions.CanBeHome(scale, first))
                homeless = new HarmonyMisfit(HarmonyMisfitKind.Home) { Scale = scale, Step = first };
            home = plan.HasTonicHome || homeless is not null ? 0 : first;
            progression = [..numerals.Select(x => Progressions.Normalize(x - 1 - home))];
            named = null;
        }
        if (extended)
            progression = PhraseLengths.Extend(progression, harmonicRhythm.Changes, meter);
        // a turnaround now and then, the pattern's last bar leading back to its start, by the progression facet and a genre's,
        // from a sequence of its own; or as the editor sets it (SongSets.Turnaround), its draw made all the same, and each device
        // of the harmony alike, read as set where the harmony is drawn so and as drawn in the pass with none set
        bool Device(Settable entry, bool drawn) => (unset ? null : _sets.Of(entry, _keyOf(sectionId), entry.Options[0])) is { } device ? device.Value == 1 : drawn;
        var drawnTurnaround = Stream(sectionId, SectionStream.Turnaround).TestProbability(Progressions.Turnaround.At(facets[Facet.Progression], _genre.Chance(GenreChoices.Turnaround, "sections")));
        var turnaround = Device(SongSets.Turnaround, drawnTurnaround);
        var untouched = progression;
        var turned = Progressions.TurnAround(progression, harmonicRhythm.Changes.Count(x => x >= meter.PatternDuration - meter.BarDuration - 1e-9));
        // whether it would change a chord, as a last bar on V already plays no turnaround
        var turnable = !turned.SequenceEqual(untouched);
        if (turnaround)
            progression = turned;
        // whether it turns, and whether that changes a chord
        var turns = (Turns: turnaround, Changes: turnaround && turnable);
        // the cadence raising the seventh for a major chord on the fifth, where the scale allows it, by the progression
        // facet, from a sequence of its own
        // a named progression's major fifth raised wherever it plays, every time, though a turnaround moves its last chord
        // (ProgressionTemplate.MajorFifth)
        var majorFifths = named is not null && Progressions.Templates.Single(x => x.Name == name).MajorFifth;
        var raisable = Progressions.GetCadenceRaisedStep(scale.Offsets, home, majorFifths ? 4 : progression[^1]);
        var raisedStep = raisable is not null && (majorFifths || Stream(sectionId, SectionStream.CadenceRaise).TestProbability(Progressions.CadenceRaise.At(facets[Facet.Progression], _genre.Chance(GenreChoices.CadenceRaise, "sections"))))
            ? raisable
            : null;
        // every chord's scale: the cadence's raise, and the others' applied or borrowed now and then, from a sequence of
        // their own
        // a section of dominants, a genre's, from a sequence of its own, so that a song in none draws as it did
        var dominants = Stream(sectionId, SectionStream.DominantChords)
            .TestProbability(ChordScales.Dominant.At(facets[Facet.Progression], _genre.Chance(GenreChoices.ChordScales, "dominant")));
        var chordScales = ChordScales.Draw(Stream(sectionId, SectionStream.ChordScales), Stream(sectionId, SectionStream.ChordOwnScales), Stream(sectionId, SectionStream.Mediants),
            Stream(sectionId, SectionStream.MinorMediants), scale, home, progression, raisedStep, majorFifths, named is not null,
            dominants, facets[Facet.Progression], _genre);
        // the home held over the first two bars now and then, the first two chords where each lasts a bar or less, a slower
        // start, the rest changing as they were, from a sequence of its own; drawn all the same where chords last longer,
        // whose second would hold the home over the question phrase's end
        // but a named progression, whose second chord is its own
        if (Stream(sectionId, SectionStream.HeldHome).TestProbability(Progressions.HeldHome.At(facets[Facet.Progression])) && progression.Length >= 4 && harmonicRhythm.Bars <= 1 && named is null)
            (progression, chordScales) = (progression.SetItem(1, progression[0]), chordScales.SetItem(1, chordScales[0]));
        // passing chords now and then, the next chord's dominant, by the progression facet, the energy and a genre's, from a
        // sequence of their own
        var passingChance = tilt.Chance(PassingChords.Chance.At(facets[Facet.Progression], _genre.Chance(GenreChoices.PassingChords, "chords")), PassingChords.EnergyLean);
        var (passingRhythm, passingProgression, passingScales, shifts) = PassingChords.Draw(Stream(sectionId, SectionStream.PassingChords), passingChance, facets[Facet.Progression],
            harmonicRhythm, progression, chordScales, scale, home, _genre);
        var drawnRhythm = harmonicRhythm;
        (harmonicRhythm, progression, chordScales) = (passingRhythm, passingProgression, passingScales);
        // a wild section planing now and then, every chord the home's shape moved, by the progression facet and a genre's,
        // from a sequence of its own, the song's last too, which ends in the language the song spoke, sliding home at its end
        // a section vamping on its home, a genre's, from a sequence of its own, as planing does without its moves, the
        // cadence's raise with it, the progression's other draws made all the same
        var drawnVamp = Stream(sectionId, SectionStream.Vamp).TestProbability(Vamp.At(facets[Facet.Progression], _genre.Chance(GenreChoices.Vamp, "sections")));
        var vamps = Device(SongSets.Vamp, drawnVamp);
        if (vamps)
            // the changes as drawn, without the passing chords', which a vamp on one chord has none of
            (harmonicRhythm, progression, chordScales, shifts, raisable, raisedStep) = (drawnRhythm, [..Enumerable.Repeat(0, drawnRhythm.Count)],
                [..Enumerable.Repeat(ChordScale.Section, drawnRhythm.Count)], [..Enumerable.Repeat(0, drawnRhythm.Count)], null, null);
        var planingContext = Stream(sectionId, SectionStream.Planing);
        // the song's last section planing back home, its last move a slide onto the tonic's shape on the tonic, but one of
        // two chords, which has no move to slide by
        // but a vamp, which holds its one chord, drawn all the same
        var drawnPlaning = planingContext.TestProbability(Planing.Chance.At(facets[Facet.Progression], _genre.Chance(GenreChoices.Planing, "sections")));
        var planeable = !plan.HasTonicHome || progression.Length >= 3;
        var planes = Device(SongSets.Planing, drawnPlaning) && planeable && !vamps;
        var planed = Planing.Draw(planingContext, progression.Length, plan.HasTonicHome);
        // its chords each in a mode of their own now and then, rather than the home's structure, by the progression facet and
        // a genre's, from a sequence of its own
        var modesContext = Stream(sectionId, SectionStream.PlaningModes);
        var inModes = modesContext.TestProbability(Planing.ModesChance.At(facets[Facet.Progression], _genre.Chance(GenreChoices.Planing, "modes")));
        var modes = ChordScales.Planed(modesContext, scale, home, progression.Length, plan.HasTonicHome, facets[Facet.Progression], _genre);
        // its chords' scales replaced, the cadence's raise with them
        if (planes)
            (progression, chordScales, shifts, raisable, raisedStep) = ([..progression.Select(_ => 0)], inModes ? modes : [..chordScales.Select(_ => ChordScale.Section)], planed, null, null);
        // a section of a loop plays the first section's harmony where its meter is the first's, its own drawn all the same
        // so that its other draws stay (CanLoop)
        var loops = CanLoop(plan, facets);
        // the named progression it plays, none where it draws its own, vamps or planes, whose chords then slide from home
        // the cadence deceiving, a pass's V moving to vi rather than home, by the progression facet and a genre's, from a
        // sequence of its own, drawn whatever the section's chords, so that a song in none draws as it did; where they
        // cadence home and the scale makes the sixth's chord, but a vamp and planing, whose chords do not cadence
        var drawnDeceptive = Stream(sectionId, SectionStream.DeceptiveCadence)
            .TestProbability(Progressions.Deceptive.At(facets[Facet.Progression], _genre.Chance(GenreChoices.DeceptiveCadence, "sections")));
        var deceptiveRun = Progressions.DeceptiveRun(scale, home, progression, chordScales, shifts);
        var deceptive = Device(SongSets.DeceptiveCadence, drawnDeceptive) && !vamps && !planes ? deceptiveRun : null;
        // the cadence opening on the six-four, the home chord over the fifth held in the bass, by the progression facet and a genre's,
        // from a sequence of its own, drawn whatever the section's chords; where its pattern ends on a major V a bar long or
        // longer, but a vamp and planing, whose chords do not cadence, and in a song with no bass, whose ii–V would only
        // turn ii–I–V
        var sixFour = Stream(sectionId, SectionStream.CadentialSixFour).TestProbability(Progressions.CadentialSixFour.At(facets[Facet.Progression], _genre.Chance(GenreChoices.CadentialSixFour, "sections")))
                      && !vamps && !planes && !_absent.Contains(TrackRole.Bass)
            ? Progressions.SixFour(scale, home, harmonicRhythm, progression, chordScales, shifts)
            : null;
        if (sixFour is not null)
            (harmonicRhythm, progression, chordScales, shifts) = Progressions.WithSixFour(sixFour, harmonicRhythm, progression, chordScales, shifts);
        var harmony = new SectionHarmony(scale, home, harmonicRhythm, progression, chordScales, shifts, raisable, raisedStep, planes, named is not null && !vamps && !planes ? name : null, turns, vamps, deceptive,
            sixFour);
        // but the song's last, which must land the ending home, where the first's home is not the tonic, as its chords'
        // scales were worked out on its own home; the first's as drawn with none of its harmony set where this is
        var head = !loops ? default : unset ? (_root ?? this).UnsetOf(Head.Plan) : (Head.Harmony, false, Head.Sets);
        var looped = loops && Head.Plan.Meter.Equals(meter) && (!plan.HasTonicHome || head.Harmony.Home == 0);
        var played = looped ? head.Harmony : harmony;
        // each value of its harmony the editor sets: what it takes, as it is drawn or set, a loop the first's, and what it
        // drew, as it plays with nothing set, its rules and a loop's first's among them; and a set's rule where one plays it
        // otherwise or holds it: the first's mode the song's, a loop's harmony the first's, a template a vamp or planing holds,
        // or one its scale or its chords' count cannot play, and a span its phrase does not share alike
        var reaches = !unset && SetReaches(plan, facets);
        HarmonyValue Value(Settable entry, SetValue taken, StageRule? rule, HarmonyMisfit? misfit)
        {
            var used = looped ? head.Sets.Of(entry).Used : taken;
            return new HarmonyValue(entry, reaches ? UnsetDrawOf(plan).Sets.Of(entry).Used : used, used, rule, misfit);
        }
        // a template its own chords set play in place of
        var progressionMisfit = progressionSet is null || looped || vamps || planes || named is not null || name == Progressions.Drawn ? null
            : ownChords ? new HarmonyMisfit(HarmonyMisfitKind.OwnChords)
            : ProgressionMisfit(plan, name, scale, home, drawnCount, meter, modeSet, ownScale, paceSet, ownRhythm, facets);
        // each device of the harmony: what it plays, set or drawn, after the section's rules, a loop's its first's, its rule
        // where it plays a set otherwise, and what it drew, as it plays with nothing set; decided here, drawn under a pause, and
        // recorded where the section is made (RecordHarmony)
        SectionValueTrace Switch(Settable entry, bool drawn, Func<bool, (bool Plays, StageRule? Rule)> rule)
        {
            var option = entry.Options[0];
            (bool, StageRule?) Ruled(bool on, bool _) => looped ? (head.Sets.Device(entry).Used.Value == 1, StageRule.Loop) : rule(on);
            var unsetPlays = new SetValue(option, Ruled(drawn, true).Item1 ? 1 : 0);
            var value = unset ? new SectionValueTrace(entry.Name, option, unsetPlays, unsetPlays, null) : _sets.Switch(entry, option, sectionId, _keyOf(sectionId), null, drawn, Ruled);
            return reaches ? value with { Drawn = UnsetDrawOf(plan).Sets.Device(entry).Used } : value;
        }
        var sets = new HarmonySets([
            Value(SongSets.Mode, new SetValue(SongSets.NameOfScale(scale), null), modeSet is null ? null : plan.IsFirst ? StageRule.First : looped ? StageRule.Loop : null, null),
            // a template where one plays, which a vamp or planing then holds, its own drawn else
            Value(SongSets.Progression, new SetValue(named is not null ? name : Progressions.Drawn, null),
                progressionSet is null ? null : looped ? StageRule.Loop : vamps ? StageRule.Vamp : planes ? StageRule.Planing : progressionMisfit is not null ? StageRule.Fit : null,
                progressionMisfit),
            // a span a vamp plays all the same, its one chord struck again at every change
            Value(SongSets.HarmonicRhythm, new SetValue(HarmonicRhythm.NameOf(harmonicRhythm.Bars), null),
                paceSet is null ? null : looped ? StageRule.Loop : paceMisfit is not null ? StageRule.Fit : null, looped ? null : paceMisfit),
            // its chords before the devices colour them, which a vamp or planing then holds on their home, degrees whose count
            // its chords' does not divide, and a first on no home, which they play centred on the tonic
            Value(SongSets.Chords, new SetValue(SongSets.NameOfDegrees(numerals), null),
                chordsSet is null ? null : looped ? StageRule.Loop : chordsMisfit is not null ? StageRule.Fit : vamps ? StageRule.Vamp : planes ? StageRule.Planing : null,
                looped ? null : chordsMisfit ?? homeless)
        ], [
            // a turnaround a vamp or planing holds on its home, or with no chord to turn, its last bar on the fifth already
            Switch(SongSets.Turnaround, drawnTurnaround, on => !on ? (false, null) : vamps ? (false, StageRule.Vamp) : planes ? (false, StageRule.Planing)
                : !turnable ? (false, StageRule.Requires) : (true, null)),
            Switch(SongSets.Vamp, drawnVamp, on => (on, null)),
            // planing, which a vamp's one chord holds, and which the song's last section ends on, sliding home, but on two chords
            Switch(SongSets.Planing, drawnPlaning, on => !on ? (false, null) : vamps ? (false, StageRule.Vamp) : !planeable ? (false, StageRule.Requires) : (true, null)),
            // a deceptive cadence, which a vamp or planing holds, and which its chords must cadence home for, from home to the
            // fifth; where it plays its pattern once, too, which the section decides as it is made (DeceptivePlays)
            Switch(SongSets.DeceptiveCadence, drawnDeceptive, on => !on ? (false, null) : vamps ? (false, StageRule.Vamp) : planes ? (false, StageRule.Planing)
                : deceptiveRun is null ? (false, StageRule.Requires) : (true, null))
        ])
        {
            // whether it loops and its cadence deceives as with none of its harmony set
            DrawnLooped = reaches ? UnsetDrawOf(plan).Looped : looped, DrawnDeceives = (reaches ? UnsetDrawOf(plan).Harmony : played).Deceptive is not null,
            Offers = unset ? [] : OffersOf(plan, scale, templateHome, drawnCount, meter, modeSet, ownScale, paceSet, ownRhythm, facets),
            Held = played.Vamps ? StageRule.Vamp : played.Planes ? StageRule.Planing : null
        };
        return (played, looped, sets);
    }

    /// <summary>
    ///     Why a template set a section does not play there (<see cref="Progressions.MisfitOf" />), its chords counted in its
    ///     phrase's first four bars where the phrase is longer; the pace whose count the template's roots divide, where its
    ///     chords' count does not; and the section's other set that makes it not fit, where with the section's own it would:
    ///     its mode, which moves its home, or its pace.
    /// </summary>
    private HarmonyMisfit ProgressionMisfit(SectionPlan plan, string name, Scale scale, int home, int count, Meter meter, SetValue? modeSet, Scale ownScale, SetValue? paceSet,
        HarmonicRhythm ownRhythm, Unconventionality facets)
    {
        var misfit = Progressions.MisfitOf(name, scale, home, count)! with { FirstFourBars = meter.PhraseBars > Meter.DefaultPhraseBars };
        if (misfit.Kind == HarmonyMisfitKind.Count)
        {
            var roots = misfit.Template!.Steps.Length;
            // the nearest a bar each that the phrase holds and whose chords the roots divide
            var remedy = HarmonicRhythm.Spans.Select(x => x.Span.Value).OrderBy(x => Math.Abs(Math.Log2(x))).Where(x => HarmonicRhythm.Fits(x, meter))
                .Cast<double?>().FirstOrDefault(x => new HarmonicRhythm(x!.Value, meter).DrawnCount % roots == 0);
            var cause = paceSet is { } pace && Progressions.MisfitOf(name, scale, home, ownRhythm.DrawnCount) is null ? (SongSets.HarmonicRhythm, pace.Option!) : ((Settable, string)?)null;
            return misfit with { Remedy = remedy, Cause = cause };
        }
        // its mode where the scale the section drew, on the home it draws on it, plays the template
        if (modeSet is not { } mode || plan.IsFirst)
            return misfit;
        var ownHome = plan.HasTonicHome ? 0 : Progressions.GenerateHome(Stream(plan.Id, SectionStream.Home), ownScale, plan.Role, _genre, facets[Facet.Progression]);
        return Progressions.MisfitOf(name, ownScale, ownHome, count) is null ? misfit with { Cause = (SongSets.Mode, mode.Option!) } : misfit;
    }

    /// <summary>
    ///     What each template and each chords' pace would do set the section, as it is made with the sets it has: a template's
    ///     chords from its home where it fits, its misfit as a set of it would be told it else (<see cref="ProgressionMisfit" />),
    ///     and a pace's misfit where its phrase does not share it alike; drawing nothing, so that the song is as it was.
    /// </summary>
    private ImmutableArray<HarmonyOffer> OffersOf(SectionPlan plan, Scale scale, int home, int count, Meter meter, SetValue? modeSet, Scale ownScale, SetValue? paceSet,
        HarmonicRhythm ownRhythm, Unconventionality facets) =>
    [
        ..Progressions.Templates.Select(template => Progressions.MisfitOf(template.Name, scale, home, count) is null
            ? new HarmonyOffer(SongSets.Progression, template.Name, null, [..template.Steps.Select(step => Progressions.ChordOf(template, scale, home, step))])
            : new HarmonyOffer(SongSets.Progression, template.Name, ProgressionMisfit(plan, template.Name, scale, home, count, meter, modeSet, ownScale, paceSet, ownRhythm, facets), [])),
        ..HarmonicRhythm.Spans.Select(x => x.Span.Value).Select(bars => new HarmonyOffer(SongSets.HarmonicRhythm, HarmonicRhythm.NameOf(bars),
            HarmonicRhythm.Fits(bars, meter) ? null : new HarmonyMisfit(HarmonyMisfitKind.Phrase) { Bars = bars, PhraseBars = meter.PhraseBars }, []))
    ];

    /// <summary>
    ///     Whether a section draws to loop the song's first section's harmony, its meter and its home aside: a genre's, from a
    ///     sequence of its own (<see cref="GenreChoices.Loop" />), or a verse over the intro's riff where the song opens on one
    ///     whose form plays it, the intro then playing its riff (<see cref="SongDecisions" />), a genre's, from a sequence of
    ///     its own, none in a song without a riff; never the first itself.
    /// </summary>
    private bool CanLoop(SectionPlan plan, Unconventionality facets)
    {
        var sectionId = plan.Id;
        var loops = Stream(sectionId, SectionStream.Loop).TestProbability(Loop.At(facets[Facet.Form], _genre.Chance(GenreChoices.Loop, "sections")));
        loops |= Stream(sectionId, SectionStream.VerseOverRiff).TestProbability(SongForms.VerseOverRiffChance.At(facets[Facet.Form], _genre.Chance(GenreChoices.RiffSection, "verses")))
                 && plan.Role == SectionRole.Verse && (_root ?? this)._loopHead is { Plan.Role: SectionRole.Intro, LeavesRiff: false } && !_absent.Contains(TrackRole.Riff);
        return loops && !plan.IsFirst;
    }

    // whether a value of the harmony set reaches a section: its own, or the song's first's where it may loop it
    private bool SetReaches(SectionPlan plan, Unconventionality facets) => HasHarmonySet(plan) || CanLoop(plan, facets) && HasHarmonySet(Head.Plan);

    /// <summary>
    ///     A section's harmony (<see cref="DrawHarmony" />), drawn once and kept, so that the song's length may reckon a
    ///     section's before it is made, by its own draws, nothing traced; the song's first's kept as a loop takes it.
    /// </summary>
    private (SectionHarmony Harmony, bool Looped, HarmonySets Sets) HarmonyOf(SectionPlan plan)
    {
        if (_harmonies.TryGetValue(plan.Id, out var drawn))
            return drawn;
        using var pause = StateTrace.Pause();
        drawn = DrawHarmony(plan, unset: false);
        if (plan.IsFirst && _root is null)
            _loopHead = new LoopHead(plan, DrawForm(plan, Facets(plan.Id), drawn.Looped).Form.Leaves.Contains(TrackRole.Riff), drawn.Harmony, drawn.Sets);
        _harmonies[plan.Id] = drawn;
        return drawn;
    }

    // a section's harmony drawn before it is made, nothing traced, as set or as with none of its harmony set (DrawHarmony)
    private (SectionHarmony Harmony, bool Looped, HarmonySets Sets) DrawHarmony(SectionPlan plan, bool unset)
    {
        using var pause = StateTrace.Pause();
        var facets = Facets(plan.Id);
        var rhythm = RhythmOf(facets);
        var energy = HarmonyEnergyOf(plan.Id);
        return DrawHarmony(plan, facets, energy, SectionEnergy.Tilt(energy, rhythm.Coupling), unset);
    }

    /// <summary>
    ///     Whether a section would loop the song's first and its cadence deceive in another meter than it plays, the one its
    ///     plan gives, as a meter set reaches it: its harmony drawn again in that meter, nothing traced nor kept, as it is set,
    ///     the first's as it plays; once its own is drawn (<see cref="HarmonyOf" />), whose record with none of its harmony set
    ///     it reads as kept.
    /// </summary>
    public (bool Looped, bool Deceives) InMeter(SectionPlan plan)
    {
        if (!_harmonies.ContainsKey(plan.Id))
            throw new InvalidOperationException($"Section {plan.Id} is drawn in another meter before its own harmony.");
        var (harmony, looped, _) = DrawHarmony(plan, unset: false);
        return (looped, harmony.Deceptive is not null);
    }

    // every section's harmony as drawn with none of its harmony set, nor the song's first's, kept apart from the harmonies the
    // song plays, for a section a set reaches (UnsetDrawOf)
    private readonly Dictionary<int, (SectionHarmony Harmony, bool Looped, HarmonySets Sets)> _unsetHarmonies = [];

    /// <summary>
    ///     A section's harmony as it is drawn with none of its harmony set (<see cref="HarmonySets" />), nor of the song's
    ///     first section's, which a loop plays: the harmony it plays where no set reaches it, and otherwise drawn apart
    ///     (<see cref="UnsetDrawOf" />).
    /// </summary>
    private SectionHarmony UnsetHarmonyOf(SectionPlan plan) => UnsetOf(plan).Harmony;

    // a section's harmony as drawn with none of its harmony set, nor the first's, and what it plays of each value (UnsetHarmonyOf)
    private (SectionHarmony Harmony, bool Looped, HarmonySets Sets) UnsetOf(SectionPlan plan)
    {
        var played = HarmonyOf(plan);
        return SetReaches(plan, Facets(plan.Id)) ? UnsetDrawOf(plan) : played;
    }

    // a section's harmony drawn with none of its harmony set, nor the first's, kept where neither a loop nor the song takes it
    private (SectionHarmony Harmony, bool Looped, HarmonySets Sets) UnsetDrawOf(SectionPlan plan)
    {
        if (!_unsetHarmonies.TryGetValue(plan.Id, out var unset))
            _unsetHarmonies[plan.Id] = unset = DrawHarmony(plan, unset: true);
        return unset;
    }

    // whether the editor sets a section any value of its harmony
    private bool HasHarmonySet(SectionPlan plan) => HarmonySets.All.Any(x => (x.ByOption ? x.Options : [null]).Any(option => _sets.Of(x, _keyOf(plan.Id), option) is not null));

    /// <summary>
    ///     Whether a section's cadence deceives where it plays its pattern twice or more, which plays its last pass again, before
    ///     it is made (<see cref="DeceptiveCadence" />), as drawn with none of its harmony set (<see cref="UnsetHarmonyOf" />), so
    ///     that the song's length leans every section as it would with none set.
    /// </summary>
    public bool Deceives(SectionPlan plan) => UnsetHarmonyOf(plan).Deceptive is not null;

    /// <summary>A section's rhythm, straying as its groove does.</summary>
    private RhythmicUnconventionality RhythmOf(Unconventionality facets) => new(facets[Facet.Groove]) { GrooveHold = RhythmicUnconventionality.HoldOf(_genre) };

    /// <summary>
    ///     A heavy band's breakdown now and then, a genre's, from a sequence of its own, in a song that leaves its time, whose
    ///     departure a breakdown in half time is, but a section looping another's lines, which plays its source's riff as it
    ///     is; and its form, calm or heavy, from a sequence of its own, by its energy against the song's.
    /// </summary>
    private (bool Breakdown, SectionForm Form) DrawForm(SectionPlan plan, Unconventionality facets, bool looped)
    {
        var sectionId = plan.Id;
        var breakdown = Breakdowns.MayBreakDown(plan.Role, plan.IsFirst) && BreaksDown(plan.Id, facets, looped);
        var form = SectionForm.Draw(Stream(sectionId, SectionStream.Form), EnergyAgainstSong(sectionId), facets[Facet.Sound], _genre,
            _tracks.Definitions.Where(x => x.Value is PitchInstrumentTrack && !_absent.Contains(x.Value.Role)).ToDictionary(x => x.Key, x => (x.Value.Role, ((PitchInstrumentTrack)x.Value).InstrumentCode)),
            breakdown);
        return (breakdown, form);
    }

    /// <summary>
    ///     Whether a section is a heavy band's breakdown (<see cref="DrawForm" />), before it is made, as its kit is drawn by
    ///     it; its harmony drawn first, as a loop's reads the song's first's, a loop's never one.
    /// </summary>
    public bool BreaksDown(SectionPlan plan) => BreaksDown(plan, HarmonyOf(plan).Looped);

    /// <summary>Whether a section is a heavy band's breakdown (<see cref="DrawForm" />), looping the song's first or not, as a meter set may have it loop.</summary>
    public bool BreaksDown(SectionPlan plan, bool looped) => Breakdowns.MayBreakDown(plan.Role, plan.IsFirst) && BreaksDown(plan.Id, Facets(plan.Id), looped);

    /// <summary>A breakdown's draw, a genre's, from a sequence of its own, in a song that leaves its time, but a section looping another's lines.</summary>
    private bool BreaksDown(int sectionId, Unconventionality facets, bool looped) =>
        Stream(sectionId, SectionStream.Breakdown).TestProbability(Breakdowns.Chance.At(facets[Facet.Form], _genre.Chance(GenreChoices.Breakdown, "sections"))) && _departs && !looped;

    /// <summary>
    ///     A section's harmony traced as it plays, a loop's its source's, and each value of it the editor may set decided as it
    ///     drew and played it (<see cref="SongSets.Decide(Settable, int, SectionKey, int?, SetValue, Func{SetValue, SetValue})" />).
    /// </summary>
    private void RecordHarmony(int sectionId, SectionHarmony harmony, bool looped, HarmonySets sets)
    {
        foreach (var (entry, drawn, used, _, _) in sets.Values)
            _sets.Decide(entry, sectionId, _keyOf(sectionId), null, drawn, _ => used);
        // its devices, but the deceptive cadence, which its passes decide too (DeceptivePlays)
        foreach (var device in sets.Devices.Where(x => x.Choice != SongSets.DeceptiveCadence.Name))
            SongSets.Record(sectionId, device);
        var (scale, home, harmonicRhythm, progression, chordScales, shifts, raisable, raisedStep, planes, _, turns, vamps, _, sixFour) = harmony;
        StateTrace.RecordSection(TracePoints.Loop, SectionTrace, sectionId, $"{looped}", looped);
        StateTrace.RecordSection(TracePoints.SectionHome, SectionTrace, sectionId, $"{home}", home);
        StateTrace.RecordSection(TracePoints.Turnaround, SectionTrace, sectionId, $"{turns.Turns}", turns);
        StateTrace.RecordSection(TracePoints.Vamp, SectionTrace, sectionId, $"{vamps}", vamps);
        StateTrace.RecordSection(TracePoints.Planing, SectionTrace, sectionId, planes ? string.Join(" ", shifts) : "none", planes ? shifts : null);
        StateTrace.RecordSection(TracePoints.SectionScale, SectionTrace, sectionId, scale.Name, scale);
        StateTrace.RecordSection(TracePoints.HarmonicRhythm, SectionTrace, sectionId, $"{harmonicRhythm.Span}", harmonicRhythm);
        StateTrace.RecordSection(TracePoints.Progression, SectionTrace, sectionId, string.Join(" ", progression), progression);
        StateTrace.RecordSection(TracePoints.NamedProgression, SectionTrace, sectionId, harmony.Named ?? Progressions.Drawn, harmony.Named);
        StateTrace.RecordSection(TracePoints.CadenceRaise, SectionTrace, sectionId, $"{raisable} {raisedStep is not null}", (raisable, raisedStep is not null));
        StateTrace.RecordSection(TracePoints.CadentialSixFour, SectionTrace, sectionId, sixFour is { } six ? $"{six.Start} to {six.Resolution}" : "none", sixFour);
        StateTrace.RecordSection(TracePoints.ChordScales, SectionTrace, sectionId, string.Join(" ", chordScales.Select(x => x.Kind)), chordScales);
    }

    /// <summary>
    ///     A deceptive cadence as a section plays it (<see cref="HarmonySets.Devices" />): where its harmony plays one and it plays
    ///     its pattern twice or more, as it plays and as drawn; the rule where it plays otherwise than set, its harmony's, or its
    ///     single pass keeping a set on out by its condition (<see cref="StageRule.Requires" />), none where it plays as set; and
    ///     a set on refused so where the harmony would play it.
    /// </summary>
    /// <param name="set">What the editor sets it the section, none where it sets nothing.</param>
    /// <param name="twice">Whether the section plays its pattern twice or more, before the cadence's pass again.</param>
    /// <param name="drawnTwice">Whether it would with nothing set, its length as drawn (<see cref="PlannedPlays" />).</param>
    internal static SectionValueTrace DeceptivePlays(SectionValueTrace value, SetValue? set, bool twice, bool drawnTwice)
    {
        var on = value.Used with { Value = 1 };
        var used = twice ? value.Used : value.Used with { Value = 0 };
        return value with
        {
            Drawn = drawnTwice ? value.Drawn : value.Drawn with { Value = 0 }, Used = used,
            Rule = set is { } given && used != given ? value.Rule ?? StageRule.Requires : null,
            Refused = twice ? value.Refused : [new RefusedValue(on, value.Refused.FirstOrDefault(x => x.Value == on)?.Rule ?? StageRule.Requires)]
        };
    }

    /// <summary>
    ///     The section's devices, each a genre's the more and from a sequence of its own: its riff in power chords, its guitars'
    ///     repeats palm-muted, its bass in octaves and its melody on a hook.
    /// </summary>
    private (bool PowerChords, bool Chugs, bool OctaveBass, bool Hooks, bool HookMoves) DrawDevices(int sectionId, SectionRole role, Unconventionality facets)
    {
        // its riff in power chords, a genre's, which the songs never play, from a sequence of its own, the louder the section the
        // likelier, as a band plays its verse's riff in single notes and its chorus's in power chords
        var energy = EnergyAgainstSong(sectionId);
        var powerChords = Stream(sectionId, SectionStream.PowerChords)
            .TestProbability(SectionEnergy.Tilt(energy, PowerChordCoupling).Chance(PowerChordChance.At(facets[Facet.Sound], _genre.Chance(GenreChoices.Riff, "powerChords")), 1));
        // its guitars' and its picked bass's repeats palm-muted, a genre's, which the songs never play, from a sequence of its own,
        // the quieter the section the likelier, as a band mutes its verses and opens its choruses
        var chugs = Stream(sectionId, SectionStream.Chugs).TestProbability(SectionEnergy.Tilt(-energy, ChugCoupling).Chance(ChugChance.At(facets[Facet.Sound], _genre.Chance(GenreChoices.Riff, "chugs")), 1));
        // the bass in octaves now and then, a genre's the more, from a sequence of its own
        var octaveBass = Stream(sectionId, SectionStream.OctaveBass).TestProbability(OctaveBassChance.At(facets[Facet.Groove], _genre.Chance(GenreChoices.OctaveBass, "sections")));
        // its melody on a hook now and then, a chorus by its role or any section by a genre's, from a sequence of its own
        var hooks = Stream(sectionId, SectionStream.Hook).TestProbability(MelodyLayers.HookChanceOf(role)
            .At(facets[Facet.Melody], _genre.Chance(GenreChoices.Hook, role is Composition.SectionRole.Chorus or Composition.SectionRole.PostChorus ? "choruses" : "sections")));
        // and its hook's repeats over another chord moved along the scale, as a sequence moves, its shape kept, rather than
        // held where they fit and bent where they clash, a wild song's, a genre's, from a sequence of its own
        var hookMoves = Stream(sectionId, SectionStream.HookMoves).TestProbability(MelodyLayers.HookMovesChance.At(facets[Facet.Melody], _genre.Chance(GenreChoices.Hook, "moves")));
        return (powerChords, chugs, octaveBass, hooks, hookMoves);
    }

    /// <summary>
    ///     A section's drums, drawn before the sections are made, so that the song sees them all (<see cref="DrumCoverage" />):
    ///     whether it plays percussion only and its kit (<see cref="SectionDrumGenerator.DrawDrums" />), a breakdown's
    ///     ground led by its kick, which plays with the riff.
    /// </summary>
    public SectionDrums DrawDrums(SectionPlan plan, bool? isPercussionOnly = null) => _drums.DrawDrums(plan.Id, plan.Role, BreaksDown(plan), isPercussionOnly);

    /// <summary>A section's drums (<see cref="DrawDrums(SectionPlan, bool?)" />), looping the song's first or not, as a meter set may have it loop.</summary>
    public SectionDrums DrawDrums(SectionPlan plan, bool looped, bool? isPercussionOnly) => _drums.DrawDrums(plan.Id, plan.Role, BreaksDown(plan, looped), isPercussionOnly);

    /// <summary>
    ///     How many times a section plays its pattern, from a sequence of its own, by the form facet of the section's
    ///     unconventionality, the same before the section is made as when it is (<see cref="SectionLength" />), or the length
    ///     the editor sets it (<see cref="SongSets.Length" />), drawn all the same; recorded where the section is made.
    /// </summary>
    /// <param name="lean">How far the song's length leans the plays (<see cref="SectionLength.Draw" />).</param>
    /// <param name="phrases">
    ///     How many phrases the section's pattern has: its plays drawn in phrases, a four-bar pattern's, and played as
    ///     near in its longer pattern, once at least, so that a longer pattern plays as long a section.
    /// </param>
    public int DrawPlays(int sectionId, SectionRole role, double lean, int phrases) =>
        InPattern(SectionLength.PlaysOf(_sets.Decide(SongSets.Length, sectionId, _keyOf(sectionId), null, new SetValue(SectionLength.NameOf(DrawnLength(sectionId, role, lean)), null)).Option!), phrases);

    /// <summary>
    ///     How many times a section plays its pattern as the song draws it, never as set, which the song's length is planned
    ///     by, so that a length set leaves every other section's as it was (<see cref="DrawPlays" />).
    /// </summary>
    public int PlannedPlays(int sectionId, SectionRole role, double lean, int phrases) => InPattern(DrawnLength(sectionId, role, lean), phrases);

    // a section's length as drawn, in four-bar phrases
    private int DrawnLength(int sectionId, SectionRole role, double lean) => SectionLength.Draw(Stream(sectionId, SectionStream.Length), Facets(sectionId)[Facet.Form], role, lean, _genre);

    // a length in four-bar phrases as a pattern of phrases plays it, as near, once at least
    private static int InPattern(int length, int phrases) => phrases == 1 ? length : Math.Max(1, (int)Math.Round(length / (double)phrases));

    /// <summary>How far a section strays from convention, facet by facet, each from a sequence of its own, the same however often asked, which the section's meter is drawn by before it is made.</summary>
    public Unconventionality Facets(int sectionId)
    {
        return _songFacets.GenerateSection(facet => Stream(sectionId, SectionStream.Unconventionality, (int)facet));
    }

    /// <summary>The song's state with a section's layers of the energy, which its draws lean by.</summary>
    private StateMap SongStateMapOf(int sectionId) => _songStateMap.MergeWith(SectionEnergyOf(sectionId));

    /// <summary>
    ///     A section's layers of the energy against the song's: those it drew, its recurrence, its arc and its own step, or,
    ///     where the editor sets it an energy (<see cref="SongSets.Energy" />), one layer of the set's in their place, so that
    ///     every draw leaning by its energy leans by the set, its own made all the same; a set at the drawn the drawn layers.
    /// </summary>
    private StateMap SectionEnergyOf(int sectionId)
    {
        // as decided where the section is made, or, read before, such as by its drums planned before the sections, decided
        // unrecorded, the record the section's own
        if (!_energiesUsed.TryGetValue(sectionId, out var used))
        {
            using var pause = StateTrace.Pause();
            used = DecideEnergy(sectionId);
        }
        var drawn = _sectionEnergies[sectionId];
        return Math.Abs(used - drawn.GetStateValue(CompositionStateKinds.Energy)) < 1e-9 ? drawn
            : new StateMapBuilder(Layers.Section, perTrack: false).Add(CompositionStateKinds.Energy, used).ToStateMap();
    }

    // each section's energy against the song's as it plays it, once decided (DecideEnergy)
    private readonly Dictionary<int, double> _energiesUsed = [];

    /// <summary>A section's energy against the song's as the sets decide it (<see cref="SongSets.Decide" />), the drawn where none is set, kept for every read after.</summary>
    private double DecideEnergy(int sectionId) => _energiesUsed[sectionId] =
        _sets.Decide(SongSets.Energy, sectionId, _keyOf(sectionId), null, new SetValue(null, _sectionEnergies[sectionId].GetStateValue(CompositionStateKinds.Energy))).Value!.Value;

    /// <summary>
    ///     How loud and busy a section's harmony takes it to be, its scale, how often its chords change and its passing chords:
    ///     the song's energy and the section's layers of it as drawn, never a set's, so that an energy the editor sets moves
    ///     its loudness, drums, form and devices but keeps its chords as the song drew them.
    /// </summary>
    private double HarmonyEnergyOf(int sectionId) => _songStateMap.MergeWith(_sectionEnergies[sectionId]).GetStateValue(CompositionStateKinds.Energy);

    /// <summary>A section's energy against the song's, as it plays it, drawn or set (<see cref="SectionEnergyOf" />), below 0 the quieter.</summary>
    public double EnergyAgainstSong(int sectionId) => SectionEnergyOf(sectionId).GetStateValue(CompositionStateKinds.Energy);

    /// <summary>
    ///     How loud and busy the section is meant to be: the song's state with the section's layers of the energy, and
    ///     their sum, which leans the section's draws as far as its rhythm follows it.
    /// </summary>
    private (StateMap SongStateMap, double Energy) GetEnergy(int sectionId, RhythmicUnconventionality rhythm)
    {
        var songStateMap = SongStateMapOf(sectionId);
        var energy = songStateMap.GetStateValue(CompositionStateKinds.Energy);
        StateTrace.Record(
            TracePoints.SectionEnergy,
            SectionTrace,
            sectionId,
            0,
            songStateMap.Subset([CompositionStateKinds.Energy]),
            0,
            $"energy {energy:F2}, pull {energy * rhythm.Coupling:F2}",
            new SectionEnergyTrace(energy, energy * rhythm.Coupling)
        );
        return (songStateMap, energy);
    }

    /// <summary>
    ///     The section's scale: the song's, or now and then another on its tonic, leaning brighter the more energy the
    ///     section has, as far as its harmony follows it, and a chorus or a bridge changing the likelier; drawn from a
    ///     sequence of its own, so that the section's other draws stay as they are.
    /// </summary>
    private Scale PickScale(int sectionId, double unconventionality, double energy, SectionRole role)
    {
        return Scales.PickSection(
            Stream(sectionId, SectionStream.Scale),
            _songScale,
            unconventionality,
            SectionEnergy.Tilt(energy, new RhythmicUnconventionality(unconventionality).Coupling),
            SectionContrast.Of(role),
            _genre
        );
    }

    /// <summary>
    ///     The section's tracks as the song keeps them: what Render reads of their notes, now that the melody is placed,
    ///     and of the bar state, whose state for the generation, such as the chord pool's pick, stays here.
    /// </summary>
    private static TrackEventStateTimelineMap<StateMap> KeepRenderState(
        IEnumerable<TrackEventStateTimelineMap<StateMap>> tracks,
        StateTimelineMap barStateTimelineMap,
        Meter meter
    )
    {
        var timeline = TrackEventStateTimelineMap.Merge(
            [..tracks, barStateTimelineMap.OfScope(StateScope.Render).ToTrackEventStateTimelineMap<StateMap>(meter.PatternDuration)]
        );
        return timeline.MapTrackEvents(
            timeline.TrackTimelineMap.Keys.ToDictionary(
                x => x,
                _ => (Func<EventTimeline<StateMap>, EventTimeline<StateMap>>)(notes => notes.MapValues(x => x.OfScope(StateScope.Render)))
            )
        );
    }

    /// <summary>
    ///     The rhythm the fills play from, in the pattern's last bar, before both of the section's lines: every drum's
    ///     state, which sets the notes of a run the drum plays, and the snare's, which the run's rhythm is, or where the
    ///     section plays no snare, that of the drum with the most notes there.
    /// </summary>
    internal static FillGrooves GetGrooves(IEnumerable<BarFeel> feels, Meter meter)
    {
        var snares = DrumGroups.Snare.Tracks.ToHashSet();
        var lastBar = feels.Where(x => x.Bar == meter.PatternBarCount - 1).ToArray();
        var source = lastBar
            .Where(x => x.NoteCount > 0)
            .OrderByDescending(x => snares.Contains(x.Track))
            .ThenByDescending(x => x.NoteCount)
            .ThenBy(x => x.Track)
            .Select(x => x.Rhythm)
            .FirstOrDefault() ?? ResolvedRhythm.DefaultState;
        return new FillGrooves(source, lastBar.ToImmutableDictionary(x => x.Track, x => x.Rhythm));
    }

    /// <summary>The pitched tracks, each making its patterns on its own, over the section's state, and how many bar patterns each has, none for a track with none of its own.</summary>
    /// <param name="feels">Each track's feel as drawn and as played, by its number, to which each track with notes of its own adds its own.</param>
    /// <param name="lineValues">What each part drew and played of its line's values (<see cref="SongSets.LineValues" />), to which each track with notes of its own adds its own.</param>
    private IEnumerable<(int Track, GeneratedBars Bars, SectionLine? Line, int Patterns)> GeneratePitchedTracks(
        int sectionId,
        StateMap sectionStateMap,
        StateTimelineMap barStateTimelineMap,
        HarmonicRhythm harmonicRhythm,
        SectionRhythm sectionRhythm,
        Meter meter,
        bool hooks,
        bool hookMoves,
        bool sung,
        bool powerChords,
        bool pedal,
        bool drone,
        bool riffHook,
        bool twinLead,
        SectionForm form,
        bool looped,
        Dictionary<int, (int Drawn, int Used)> feels,
        List<SectionValueTrace> lineValues
    )
    {
        foreach (var trackNumber in _tracks.Definitions.Where(x => x.Value is PitchInstrumentTrack).Select(x => x.Key))
        {
            // a riff's twin has no notes of its own, but the riff's, moved, once the song is put together (LineDoubling), and
            // the solo part none but a solo's (Solos), and they draw nothing
            if (!_tracks.Definitions[trackNumber].Role.HasNotesOfItsOwn())
            {
                var empty = TrackEventStateTimelineMap.Create(
                    meter.PatternDuration,
                    [new KeyValuePair<int, EventStateTimelineMap<StateMap>>(trackNumber, EventTimeline.Create<StateMap>(meter.PatternDuration).ToEventStateTimelineMap(StateMap.Default))],
                    StateTimelineMap.Create(meter.PatternDuration)
                );
                yield return (trackNumber, new GeneratedBars(empty, []), null, 0);
                continue;
            }

            // each track from a sequence of its own
            var context = Stream(sectionId, SectionStream.PitchedTracks, trackNumber);
            var trackStateMap = TrackStateMap(context, trackNumber, sectionId, sectionStateMap, sectionRhythm, sung, powerChords, pedal, drone, twinLead, form, looped, feels, lineValues);
            // a hooked melody's repeats moved along the scale over another chord (LinePattern.Hook)
            if (hooks && hookMoves && _tracks.Definitions[trackNumber].Role == TrackRole.Melody)
                trackStateMap = trackStateMap.With(CompositionStateKinds.LineHookMoves, 1);
            // and a bar of its pattern sung in triplets now and then, a rapper's flow, a phrase's second or fourth the likelier,
            // from a sequence of its own, in a bar that holds them (MelodyLayers.HoldsTriplets), and in a straight feel, as a
            // melody in triplets or another tuplet already sings across the beat, a bar of triplets nothing heard apart
            if (_tracks.Definitions[trackNumber].Role == TrackRole.Melody)
            {
                var flow = Stream(sectionId, SectionStream.TripletFlow);
                var triplets = flow.TestProbability(MelodyLayers.Triplets.At(sectionRhythm.Facets[Facet.Melody], _genre.Chance(GenreChoices.Sung, "triplets"))) && MelodyLayers.HoldsTriplets(meter)
                               && Feels.Of(trackStateMap) == Feels.Straight;
                var bar = flow.Pick([..Enumerable.Range(0, meter.PatternBarCount).Select(x => new Weighted<int>(x % meter.PhraseBars % 2 == 1 ? MelodyLayers.TripletBarOdds : 1, x))]);
                StateTrace.RecordSection(TracePoints.TripletFlow, SectionTrace, sectionId, triplets ? $"bar {bar + 1}" : "none", triplets ? bar : null);
                if (triplets)
                    trackStateMap = trackStateMap.With(CompositionStateKinds.LineTripletBar, bar + 1);
            }
            if (_tracks.Definitions[trackNumber].Role == TrackRole.Pad)
            {
                yield return (trackNumber, GeneratePad(trackNumber, trackStateMap, barStateTimelineMap, harmonicRhythm, meter), null, 0);
                continue;
            }


            var trackStateMaps = new Dictionary<int, StateMap> { [trackNumber] = trackStateMap };
            // the melody answers its question: the answer's later bars draw their rhythm afresh now and then, and its notes
            // there are mutated, by the section's amount, each decision from the answer's own sequence; but a hook, whose
            // answer is its question again
            var isMelody = _tracks.Definitions[trackNumber].Role == TrackRole.Melody;
            var amount = isMelody && hooks ? 0 : MelodyLayers.AnswerAmounts.At(sectionRhythm.Facets[Facet.Melody]);
            var answerContext = Stream(sectionId, SectionStream.MelodyAnswer);
            var answerSeed = answerContext.GenerateSeed();
            var questionEnd = barStateTimelineMap.GetEffectiveStateMapAt(meter.PatternDuration - meter.BarDuration).GetStateValue(CompositionStateKinds.MelodyPhraseEnd);
            var answer = isMelody ? LinePattern.DrawAnswer(answerContext, amount, questionEnd, meter.PhraseBars) : null;
            // a riff's bars follow a riff's scheme, from a sequence of its own, rather than the section's phrase
            var isRiff = _tracks.Definitions[trackNumber].Role == TrackRole.Riff;
            // and a hook's repeats are its first bar's, none varied
            // and a melody's later letter, off a hook, playing its first's rhythm with notes of its own now and then, a
            // sequence's, from a sequence of its own
            var sequences = Stream(sectionId, SectionStream.MelodyRhythms);
            var trackRhythm = isRiff ? sectionRhythm with { Scheme = Stream(sectionId, SectionStream.Riff).Pick(RiffLayers.Schemes).Fitted(meter.PhraseBars) }
                : isMelody && hooks ? sectionRhythm with { Scheme = sectionRhythm.Scheme.Unvaried() }
                : isMelody ? sectionRhythm with
                {
                    Scheme = sectionRhythm.Scheme with
                    {
                        Borrowed = Enumerable.Range(1, sectionRhythm.Scheme.PatternCount - 1)
                            .Where(_ => sequences.TestProbability(MelodyLayers.SequenceChances.At(sectionRhythm.Facets[Facet.Melody], _genre.Chance(GenreChoices.Sequence, "bars")))).ToImmutableDictionary(x => x, _ => 0)
                    }
                }
                : sectionRhythm;
            var seeds = PatternGenerator.DrawSeeds(context, trackStateMaps.Keys, trackRhythm.Scheme, LetterTakes(sectionId));
            var letters = trackRhythm.Scheme.Across(meter.Phrases).Letters;
            StateTrace.RecordSection(TracePoints.BarLetters, trackNumber, sectionId, string.Join(" ", letters), letters);
            GeneratedBars BuildBars(ImmutableArray<long> rhythmKeys) => _generators(meter).Patterns.BuildBars(
                seeds,
                sectionId,
                trackStateMaps.ToImmutableDictionary(),
                BarDrums.None,
                ImmutableDictionary<int, Doubling>.Empty,
                ImmutableDictionary<int, int>.Empty,
                barStateTimelineMap,
                trackRhythm,
                answer,
                rhythmKeys
            );
            var bars = BuildBars([]);
            TrackEventStateTimelineMap<StateMap> Rebuilt(ImmutableArray<long> rhythmKeys)
            {
                using var pause = StateTrace.Pause();
                return BuildBars(rhythmKeys).Timeline.Repeat(2);
            }

            // a line, placed with the song's, its pattern played twice as the section does, its figures played again as its
            // scheme has them: the bass leading and landing as its chords have it, the riff and the counter-melody leading
            // into the chord changes by step now and then, each from a sequence of its own; the riff's repeated bars on a
            // hook as the section draws it, its first bar's notes kept over the chords that follow where they fit
            var role = _tracks.Definitions[trackNumber].Role;
            if (role is TrackRole.Bass or TrackRole.Riff or TrackRole.CounterMelody)
            {
                // the bass's leading its chords', the others' drawn by their parts' leading
                var (profile, leadsBy, improvisation) = role switch
                {
                    TrackRole.Bass => (BassLeadingLayers.Line, ((double, SectionStream)?)null, SectionStream.BassImprovisation),
                    TrackRole.Riff => (RiffLayers.Line, (RiffLayers.Leading, SectionStream.RiffLeading), SectionStream.RiffImprovisation),
                    _ => (CounterLayers.Line, (CounterLayers.Leading, SectionStream.CounterLeading), SectionStream.CounterImprovisation)
                };
                ImmutableArray<ChordApproach> approaches = leadsBy is var (chance, leads)
                    ? LinePattern.DrawApproaches(Stream(sectionId, leads), chance, harmonicRhythm.Count)
                    : [..harmonicRhythm.Changes.Select(x => (ChordApproach)barStateTimelineMap.GetEffectiveStateMapAt(x).GetStateValue(StateKinds.ChordApproach))];
                ImmutableArray<ChordArrival> landings = role == TrackRole.Bass
                    ? [..harmonicRhythm.Changes.Select(x => (ChordArrival)barStateTimelineMap.GetEffectiveStateMapAt(x).GetStateValue(StateKinds.ChordArrival))]
                    : [..Enumerable.Repeat(ChordArrival.Free, harmonicRhythm.Count)];
                var line = new SectionLine(trackNumber, profile, bars.Timeline.Repeat(2), Rebuilt, trackRhythm.Scheme.Across(meter.Phrases).Letters, harmonicRhythm, approaches, landings,
                    profile.RegisterFreedom, StreamSeed(sectionId, improvisation), role == TrackRole.Riff && riffHook);
                // and a loop's riff and bass the first section's line, its bars as made and its leading, over the same chords,
                // so that a looping song is one groove, its sections told apart by the rest, played on the instrument its own
                // section's form plays it on
                if (role is TrackRole.Bass or TrackRole.Riff && looped)
                {
                    var (first, own) = (Source.Lines[trackNumber], line.Bars);
                    (bars, line) = (first.Bars, first.Line with
                    {
                        Bars = PlayedOn(first.Line.Bars, own, trackNumber),
                        BuildBars = rhythmKeys => PlayedOn(first.Line.BuildBars(rhythmKeys), own, trackNumber)
                    });
                }
                yield return (trackNumber, bars with { Timeline = line.Appear(SectionLine.KeyOf(0, 0), false, 0).Trim(meter.PatternDuration) }, line, trackRhythm.Scheme.PatternCount);
                continue;
            }

            if (!isMelody)
            {
                yield return (trackNumber, bars, null, trackRhythm.Scheme.PatternCount);
                continue;
            }

            // the melody's notes are placed once its bars are made, in their order, over the question and its answer,
            // leading into the chord changes within a phrase as often as the section has it
            var leadingContext = Stream(sectionId, SectionStream.MelodyLeading);
            var leading = Math.Clamp(MelodyLayers.Leading + Generators.SplineValue()(leadingContext) * MelodyLayers.LeadingSpread, 0, 1);
            // how freely the melody changes register where a phrase starts: the line's, as the song and the section move it
            var freedomContext = Stream(sectionId, SectionStream.RegisterFreedom);
            var freedom = Math.Clamp(
                MelodyLayers.Line.RegisterFreedom + (_songRegisterFreedomShift + Generators.SplineValue()(freedomContext)) * MelodyLayers.Line.RegisterFreedomSpread,
                0,
                1
            );
            // a later appearance builds its bars afresh where its rhythm is improvised, as recorded the first time
            var melody = new SectionLine(
                trackNumber,
                MelodyLayers.Line,
                LinePattern.Answer(bars.Timeline, trackNumber, MelodyLayers.Line, answerSeed, amount, meter),
                rhythmKeys =>
                {
                    using var pause = StateTrace.Pause();
                    return LinePattern.Answer(BuildBars(rhythmKeys).Timeline, trackNumber, MelodyLayers.Line, answerSeed, amount, meter);
                },
                sectionRhythm.Scheme.Across(meter.Phrases).Letters,
                harmonicRhythm,
                LinePattern.DrawApproaches(leadingContext, leading, harmonicRhythm.Count),
                [..Enumerable.Repeat(ChordArrival.Free, harmonicRhythm.Count)],
                freedom,
                StreamSeed(sectionId, SectionStream.MelodyImprovisation),
                hooks
            );
            StateTrace.RecordSection(TracePoints.MelodyAnswer, SectionTrace, sectionId, $"{amount:F2}", amount);
            yield return (trackNumber, bars with { Timeline = melody.Appear(SectionLine.KeyOf(0, 0), false, 0).Trim(meter.PatternDuration) }, melody, trackRhythm.Scheme.PatternCount);
        }
    }

    /// <summary>A line's bars played on the program another section's bars of the track play it on, the line's state otherwise kept.</summary>
    private static TrackEventStateTimelineMap<StateMap> PlayedOn(TrackEventStateTimelineMap<StateMap> line, TrackEventStateTimelineMap<StateMap> own, int trackNumber)
    {
        var played = line.TrackTimelineMap[trackNumber];
        var program = own.TrackTimelineMap.GetValueOrDefault(trackNumber)?.StateTimelineMap.GetStateTimeline(CompositionStateKinds.Program)
                      ?? CompositionStateKinds.Program.CreateDefaultTimeline(played.Duration);
        var state = StateTimelineMap.Create(played.Duration, [..played.StateTimelineMap.Except([CompositionStateKinds.Program]).StateTimelines, program]);
        return TrackEventStateTimelineMap<StateMap>.Create(line.Duration, line.TrackTimelineMap.SetItem(trackNumber, EventStateTimelineMap<StateMap>.Create(played.Duration, played.EventTimeline, state)),
            line.CommonStateTimelineMap);
    }

    /// <summary>
    ///     A pitched track's state in the section: its own section layer, its voice leading, the melody's stepwiseness and
    ///     busyness, the melody's and the riff's line scales, the riff in power chords, the chords broken now and then, and
    ///     its fullness by the section's energy, over the section's state; and its line's values as the editor sets them.
    /// </summary>
    /// <param name="looped">Whether the section loops the song's first, whose riff and bass it plays.</param>
    /// <param name="feels">Each track's feel as drawn, with no set, and as played, by its number, to which the track's is added.</param>
    /// <param name="lineValues">What each part drew and played of its line's values, to which the track's are added.</param>
    private StateMap TrackStateMap(IGenerationContext context, int trackNumber, int sectionId, StateMap sectionStateMap, SectionRhythm sectionRhythm, bool sung, bool powerChords, bool pedal, bool drone, bool twinLead,
        SectionForm form, bool looped, Dictionary<int, (int Drawn, int Used)> feels, List<SectionValueTrace> lineValues)
    {
        // a section's chords move more smoothly or more in blocks than the song's, and its melody more or less by step,
        // and is as busy as the section has it
        var sectionTrackLayer = new StateMapBuilder(Layers.SectionTrack, perTrack: true)
            .Add(StateKinds.VoiceLeading, Generators.Spread(VoiceLeadingLayers.Section));
        if (_tracks.Definitions[trackNumber].Role == TrackRole.Melody)
        {
            sectionRhythm.MelodyBusyness.AddTo(
                sectionTrackLayer.Add(CompositionStateKinds.LineStepwiseness, Generators.Spread(MelodyLayers.Section)),
                sectionRhythm.Energy
            );
            // sung in 8ths, as the section has it, no note of it shorter
            if (sung)
                sectionTrackLayer.Add(CompositionStateKinds.ShortestNote, MelodyLayers.SungShortest);
        }
        // the melody's and the riff's line scales, each from a sequence of its own, by the section's scale facet
        if (_tracks.Definitions[trackNumber].Role is TrackRole.Melody or TrackRole.Riff)
        {
            var stream = _tracks.Definitions[trackNumber].Role == TrackRole.Melody ? SectionStream.LineScale : SectionStream.RiffLineScale;
            var lineScale = LineScales.Draw(Stream(sectionId, stream), sectionRhythm.Facets[Facet.Scale], _genre, _tracks.Definitions[trackNumber].Role == TrackRole.Riff);
            StateTrace.RecordSection(TracePoints.LineScale, trackNumber, sectionId, $"{lineScale}", lineScale);
            sectionTrackLayer.Add(CompositionStateKinds.LineScale, (int)lineScale);
            // a riff that chugs or drones on a pedal, a chugging one's power chords by its notes (Chugs); one that does not in
            // power chords throughout
            if (pedal && _tracks.Definitions[trackNumber].Role == TrackRole.Riff)
                sectionTrackLayer.Add(CompositionStateKinds.LinePedal, 1);
            // a riff that drones, on its open string and its melody an octave or more over it, in single notes
            else if (drone && _tracks.Definitions[trackNumber].Role == TrackRole.Riff)
                sectionTrackLayer.Add(CompositionStateKinds.LineDrone, 1);
            else if (powerChords && _tracks.Definitions[trackNumber].Role == TrackRole.Riff)
                sectionTrackLayer.Add(CompositionStateKinds.PowerChord, 1);
            // a riff its twin leads with, busier, played as a soloist plays
            if (twinLead && _tracks.Definitions[trackNumber].Role == TrackRole.Riff)
                sectionTrackLayer.Add(CompositionStateKinds.TwinLead, 1).Add(CompositionStateKinds.Rhythm.Fullness, LineDoubling.TwinLeadFullness);
        }
        // a line's device's chance, as the part and the genre have it, by the section's melody facet
        void AddLine(StateKind<double> kind, ImmutableArray<(TrackRole Role, ByConvention Chance)> chances, GenreChoice? choice)
        {
            var role = _tracks.Definitions[trackNumber].Role;
            if (chances.Where(x => x.Role == role).Select(x => (ByConvention?)x.Chance).FirstOrDefault() is { } chance
                && chance.At(sectionRhythm.Facets[Facet.Melody], choice is null ? null : _genre.Chance(choice, GenreChoices.Name(role.ToString()))) is var value and > 0)
                sectionTrackLayer.Add(kind, value);
        }

        // a line's strong beats on a tension now and then
        AddLine(CompositionStateKinds.LineTension, LinePattern.Tensions, GenreChoices.Tension);
        // and on one that resolves
        AddLine(CompositionStateKinds.LineAppoggiatura, LinePattern.Appoggiaturas, GenreChoices.Appoggiatura);
        // its phrases ending on a goal, the genres' as the songs'
        AddLine(CompositionStateKinds.LineGoal, LinePattern.Goals, null);
        // a guitar a calm section turns and the strings a plucked one plucks, played on the form's program, and a heavy one's
        // parts turned by its louder appearances
        int? calm = form.Kind is SectionFormKind.Calm or SectionFormKind.Plucked && form.Programs.TryGetValue(trackNumber, out var turned) ? turned : null;
        if (calm is { } calmProgram)
            sectionTrackLayer.Add(CompositionStateKinds.Program, InstrumentsOverTime.Stated(calmProgram));
        // the chords broken now and then, in the song's patterns of the part's, each part that plays them from a sequence of its
        // own, by the section's chords facet
        if (_tracks.Definitions[trackNumber].Role.PlaysChords())
        {
            var stream = _tracks.Definitions[trackNumber].Role == TrackRole.Chords ? SectionStream.Arpeggio : SectionStream.RhythmArpeggio;
            var figure = Arpeggios.Draw(Stream(sectionId, stream), sectionRhythm.Facets[Facet.Chords], _genre, _tracks.Definitions[trackNumber].Role.Source(), _arpeggios[trackNumber]);
            // a calm section's guitar or a plucked one's strings breaking them, 8ths or slower, in a figure of the song's where the
            // section's drew none, as its genre allows
            if (form.Breaker == trackNumber)
            {
                if (figure.Pattern == ArpeggioPattern.None)
                    figure = Arpeggios.DrawBroken(Stream(sectionId, SectionStream.CalmArpeggio, trackNumber), sectionRhythm.Facets[Facet.Chords], _genre, _tracks.Definitions[trackNumber].Role.Source(), _arpeggios[trackNumber]);
                sectionTrackLayer.Add(CompositionStateKinds.ShortestNote, SectionForm.CalmShortest);
            }
            // or as the editor sets it, every draw made all the same
            figure = _sets.Arpeggio(_keyOf(sectionId), _tracks.Definitions[trackNumber].Role, _arpeggios[trackNumber]) ?? figure;
            var arpeggio = figure.Pattern;
            StateTrace.RecordSection(TracePoints.Arpeggio, trackNumber, sectionId, $"{arpeggio}", arpeggio);
            sectionTrackLayer.Add(CompositionStateKinds.Arpeggio, new LayerValue<int>(StateDepths.Section, (int)arpeggio));
            // and how its notes fall under each chord, a run's or a split's where its figure's is
            if (figure.Rhythm != ArpeggioRhythm.Steady)
            {
                StateTrace.RecordSection(TracePoints.ArpeggioRhythm, trackNumber, sectionId, $"{figure.Rhythm}", figure.Rhythm);
                sectionTrackLayer.Add(CompositionStateKinds.ArpeggioRhythm, new LayerValue<int>(StateDepths.Section, (int)figure.Rhythm));
            }
            // and, broken in no pattern's order, the seed of its order, from a sequence of its own
            if (arpeggio == ArpeggioPattern.Random)
                sectionTrackLayer.Add(CompositionStateKinds.ArpeggioOrder, new LayerValue<ulong>(StateDepths.Section, Stream(sectionId, SectionStream.ArpeggioOrder, trackNumber).GenerateSeed()));
            // and the colour its figure lays on its broken chord, held tones only on the instrument it plays here where that rings
            var colour = figure.Colour is ChordColour.Held or ChordColour.HeldDark && calm is { } program && !InstrumentTraits.Rings(program) ? ChordColour.None : figure.Colour;
            if (arpeggio != ArpeggioPattern.None && colour != ChordColour.None)
                sectionTrackLayer.Add(CompositionStateKinds.Colour, new LayerValue<int>(StateDepths.Section, (int)colour));
        }
        // fuller and busier the more energy the section has, as its drums are
        // and the part in the section as the editor sets it
        var part = GenreRhythm.PartOf(_tracks.Definitions[trackNumber].Role);
        var unset = CreateSectionTrackLayer(context, trackNumber, sectionRhythm, sectionRhythm.Energy, null)
            .MergeWith(sectionStateMap)
            .MergeWith(sectionTrackLayer.ToStateMap(context));
        var trackStateMap = unset.MergeWith(part is { } setPart ? _sets.Of(_keyOf(sectionId), setPart, _genre) : StateMap.Default);
        // its feel as drawn and as played, which a loop playing its line plays
        feels[trackNumber] = (Feels.Of(unset), Feels.Of(trackStateMap));
        if (part is { } played)
            RecordPartFeel(sectionId, trackNumber, played, trackStateMap);
        return trackStateMap.MergeWith(LineLayer(trackNumber, sectionId, trackStateMap, looped, lineValues));
    }

    /// <summary>
    ///     A part's line's values in a section as the editor sets them, a layer of its own over the part's state, which draws
    ///     nothing (<see cref="SongSets.LineValues" />): its stepwiseness as given, the layers above it given back, so that every
    ///     bar of it draws its line by the value set; its dynamics' factor; none where nothing is set it, or it is set what the
    ///     song drew. What it drew and played of each recorded, the stepwiseness as its line draws by it, from 0 to 1, the
    ///     dynamics ×1 as drawn; a loop's riff and bass its source's, whose lines it plays (Loop); none of a part the song
    ///     leaves out, whose set is not applied.
    /// </summary>
    /// <param name="above">The part's state in the section, its layers above the one set.</param>
    private StateMap LineLayer(int trackNumber, int sectionId, StateMap above, bool looped, List<SectionValueTrace> lineValues)
    {
        var role = _tracks.Definitions[trackNumber].Role;
        if (_absent.Contains(role))
            return StateMap.Default;
        var key = _keyOf(sectionId);
        // a loop's riff and bass its source's, as drawn and as played
        (SetValue, StageRule?) Rule(Settable entry, SetValue value, bool unset) =>
            looped && role is TrackRole.Bass or TrackRole.Riff && Source.LineValues.Single(x => x.Choice == entry.Name) is var source
                ? (unset ? source.Drawn : source.Used, StageRule.Loop)
                : (value, null);
        // what the song drew and played of an entry, recorded among the section's devices, whether set or not
        void Record(Settable entry, double drawn) =>
            lineValues.Add(_sets.Decide(entry, sectionId, key, null, new SetValue(null, drawn), (x, unset) => Rule(entry, x, unset)));
        var states = new List<IState>();
        // the stepwiseness as its line draws by it, from 0 to 1, a set one written as the layers above it give it back
        var merged = above.GetStateValue(CompositionStateKinds.LineStepwiseness);
        if (SongSets.Stepwiseness.TryGetValue(role, out var stepwise))
        {
            Record(stepwise, Math.Clamp(merged, 0, 1));
            if (_sets.Of(stepwise, key, null) is { Value: { } stepwiseness } && Math.Abs(stepwiseness - Math.Clamp(merged, 0, 1)) > 1e-9)
                states.Add(CompositionStateKinds.LineStepwiseness.CreateState(stepwiseness - merged));
        }

        // the dynamics' factor, ×1 as drawn
        if (SongSets.Dynamics.TryGetValue(role, out var dynamic))
        {
            Record(dynamic, 1);
            if (_sets.Of(dynamic, key, null) is { Value: { } dynamics })
                states.Add(CompositionStateKinds.NoteDynamics.CreateState(dynamics));
        }

        return StateMap.FromStates([..states.Where(x => !x.IsDefault)]);
    }

    /// <summary>
    ///     A pad's pattern: a chord at every change of chord, held until the next, over the state of the section and the
    ///     chord its pool picks there, as the chords' notes take theirs.
    /// </summary>
    private static GeneratedBars GeneratePad(int trackNumber, StateMap trackStateMap, StateTimelineMap barStateTimelineMap, HarmonicRhythm harmonicRhythm, Meter meter)
    {
        var notes = harmonicRhythm.Changes.Select((change, index) => trackStateMap
            .MergeWith(PatternGenerator.PickChord(trackStateMap, barStateTimelineMap.GetEffectiveStateMapAt(change)))
            .With(CompositionStateKinds.BeatRank, 0)
            .With(StateKinds.HeldDuration, harmonicRhythm.LengthOf(index))
            .ToTimelineItem(change)
        );
        var timeline = TrackEventStateTimelineMap.Create(
            meter.PatternDuration,
            [
                new KeyValuePair<int, EventStateTimelineMap<StateMap>>(
                    trackNumber,
                    EventTimeline.Create(meter.PatternDuration, notes).ToEventStateTimelineMap(StateMap.Default)
                )
            ],
            StateTimelineMap.Create(meter.PatternDuration)
        );
        return new GeneratedBars(timeline, []);
    }

    /// <summary>
    ///     A track's own layer in the section, over the state its definition brings, its fullness and density leaning by
    ///     the tilt given, such as a drum's by the section's energy.
    /// </summary>
    /// <param name="role">A drum's role in the section, which holds its groove as it does; none for a pitched track.</param>
    /// <summary>The feel a part plays in a section, as the editor shows it (<see cref="TracePoints.PartFeel" />).</summary>
    internal static void RecordPartFeel(int sectionId, int trackNumber, RhythmPart part, StateMap stateMap)
    {
        var feel = (GenreChoices.PartFeels[part].Name, Feels.NameOf(Feels.Of(stateMap)));
        StateTrace.RecordSection(TracePoints.PartFeel, trackNumber, sectionId, $"{feel.Name} {feel.Item2}", feel);
    }

    private StateMap CreateSectionTrackLayer(IGenerationContext context, int trackNumber, SectionRhythm sectionRhythm, Tilt tilt, DrumRole? role)
    {
        var layer = sectionRhythm.Unconventionality.Lean(RhythmLayers.SectionTrack).Tilted(tilt);
        return LayerStates.CreateTrackLayer(
            context,
            Layers.SectionTrack,
            SongTracks.GetGenerationStateMap(_tracks.Definitions[trackNumber]),
            VelocityLayers.CreateGenerator(VelocityLayers.SectionTrack * VelocityLayers.SpreadOf(_genre)),
            role is { } drumRole ? DrumRoles.Hold(layer, drumRole) : layer
        );
    }

    /// <summary>
    ///     A section's state: the song's, then the section's own draws, then what the section adds to the song's
    ///     pools. A pool lists its entries in the order its layers are merged, and an index around 0 picks the first
    ///     ones most often, so the song's entries, such as its chord shapes, come first and are the likeliest, and the
    ///     section's add variety.
    /// </summary>
    internal static StateMap CreateSectionStateMap(StateMap songStateMap, StateMap sectionDraws, StateMap sectionPoolEntries)
    {
        return songStateMap
            .MergeWith(sectionDraws)
            .MergeWith(sectionPoolEntries);
    }
}

/// <summary>
///     A section's harmony (<see cref="SectionGenerator" />): its scale, its home, how often its chords change, its progression,
///     every chord's scale and its move by semitones, the step its cadence may raise and raises, whether it planes,
///     every chord the home's shape, the progression a genre names that it plays, none for its own drawn, how many of its
///     first chords its cadence deceives into where the section plays its pattern twice or more, none where it does not
///     deceive (<see cref="Progressions.DeceptiveRun" />), and its cadential six-four, none where its cadence plays none
///     (<see cref="Progressions.SixFour" />).
/// </summary>
internal sealed record SectionHarmony(
    Scale Scale,
    int Home,
    HarmonicRhythm Rhythm,
    ImmutableArray<int> Progression,
    ImmutableArray<ChordScale> ChordScales,
    ImmutableArray<int> Shifts,
    int? Raisable,
    int? Raised,
    bool Planes,
    string? Named,
    (bool Turns, bool Changes) Turnaround,
    bool Vamps,
    int? Deceptive,
    CadentialSixFour? SixFour
);

/// <summary>
///     What a section drew and played of each value of its harmony the editor may set (<see cref="SongSets.Settable" />), its
///     mode, its progression, its chords' pace and its own chords, beside its harmony (<see cref="SectionHarmony" />), and
///     whether it would loop the first's and its cadence deceive with none set.
/// </summary>
/// <param name="Devices">
///     What it drew and played of each device of its harmony (<see cref="SongSets.HarmonyDevices" />), each a switch of one option,
///     and the rule that played a set otherwise, a deceptive cadence's as its harmony has it, before the section's passes are known
///     (<see cref="SectionGenerator.DeceptivePlays" />).
/// </param>
internal sealed record HarmonySets(ImmutableArray<HarmonyValue> Values, ImmutableArray<SectionValueTrace> Devices)
{
    /// <summary>The values of a section's harmony the editor may set.</summary>
    public static ImmutableArray<Settable> Entries { get; } = [SongSets.Mode, SongSets.Progression, SongSets.HarmonicRhythm, SongSets.Chords];

    /// <summary>The values and the devices of a section's harmony the editor may set, as a set of any reaches its harmony.</summary>
    public static ImmutableArray<Settable> All { get; } = [..Entries, ..SongSets.HarmonyDevices];

    /// <summary>What the section drew and played of a device of its harmony and the rule that played a set of it otherwise.</summary>
    public SectionValueTrace Device(Settable entry) => Devices.Single(x => x.Choice == entry.Name);

    /// <summary>
    ///     Whether it would loop the first's with none of its harmony set, nor the first's: a section that ends the song on its
    ///     tonic loops only a first whose home is the tonic, which the first's own chords set move.
    /// </summary>
    public required bool DrawnLooped { get; init; }

    /// <summary>Whether its cadence would deceive with none of its harmony set, nor the first's, where it plays its pattern twice or more (<see cref="SectionHarmony.Deceptive" />).</summary>
    public required bool DrawnDeceives { get; init; }

    /// <summary>What the section drew and played of an entry, the rule that plays a set of it otherwise and why it does not fit.</summary>
    public HarmonyValue Of(Settable entry) => Values.Single(x => x.Entry == entry);

    /// <summary>What each template and each chords' pace would do set the section, as the editor offers them (<see cref="HarmonyOffer" />); none for a section drawn unset.</summary>
    public ImmutableArray<HarmonyOffer> Offers { get; init; } = [];

    /// <summary>Whether its chords are held on its home as it plays them, a vamp's one chord (<see cref="StageRule.Vamp" />) or planing's shape (<see cref="StageRule.Planing" />); none where they move.</summary>
    public StageRule? Held { get; init; }
}

/// <summary>
///     What a value of a section's harmony would do set it, as it is made with the sets it has: a template's or a chords'
///     pace's, by its option, the facts of the section it does not fit, none where it plays; and a template's chords where it
///     plays, each its root in semitones above the section's tonic and its name's suffix, one pass of its roots.
/// </summary>
internal sealed record HarmonyOffer(Settable Entry, string Option, HarmonyMisfit? Misfit, ImmutableArray<(int Semitones, string Suffix)> Chords);

/// <summary>What a section drew and played of a value of its harmony the editor may set (<see cref="HarmonySets" />).</summary>
/// <param name="Drawn">What it plays with nothing set, its rules and a loop's first's among them.</param>
/// <param name="Used">What it takes, a set's where it plays one, a loop's its first's: a template a vamp or planing then holds among them.</param>
/// <param name="Rule">The rule that plays a set otherwise or holds it, none where nothing is set or it plays the set as it is.</param>
/// <param name="Misfit">
///     The facts of the section a set that does not fit it meets (<see cref="StageRule.Fit" />), or that it plays otherwise in
///     part, its own chords' first on no home, which plays them centred on the tonic (<see cref="HarmonyMisfitKind.Home" />);
///     none for any other.
/// </param>
internal sealed record HarmonyValue(Settable Entry, SetValue Drawn, SetValue Used, StageRule? Rule, HarmonyMisfit? Misfit);

/// <summary>What of a section a value of its harmony set does not fit (<see cref="HarmonyMisfit" />).</summary>
internal enum HarmonyMisfitKind
{
    /// <summary>A template's roots, which the section's chords change no whole number of times.</summary>
    Count,

    /// <summary>A template's root its scale does not make above its home, at the interval the template has it.</summary>
    Interval,

    /// <summary>A template's major fifth its scale neither makes nor raises above its home.</summary>
    MajorFifth,

    /// <summary>A template's root its scale makes neither major nor minor above its home.</summary>
    Quality,

    /// <summary>A chords' pace its phrase does not share alike, two chords at least (<see cref="HarmonicRhythm.Fits" />).</summary>
    Phrase,

    /// <summary>A section's own chords, whose count its chords' does not divide (<see cref="SongSets.Chords" />).</summary>
    Chords,

    /// <summary>A template, which the section's own chords set play in place of (<see cref="SongSets.Chords" />).</summary>
    OwnChords,

    /// <summary>A section's own chords' first, whose chord no home is built on, a diminished one, which play centred on the tonic, as set (<see cref="Progressions.CanBeHome" />).</summary>
    Home
}

/// <summary>
///     Why a value of a section's harmony set does not fit it, as the facts of the section, which the editor's told words
///     (<see cref="SongGenerator.SectionValueRules" />): a template's against the section's scale, its home and its chords'
///     count (<see cref="Progressions.MisfitOf" />), or a pace's against its phrase.
/// </summary>
internal sealed record HarmonyMisfit(HarmonyMisfitKind Kind)
{
    /// <summary>The template set, a progression's.</summary>
    public ProgressionTemplate? Template { get; init; }

    /// <summary>The section's scale, a progression's.</summary>
    public Scale? Scale { get; init; }

    /// <summary>The section's home, in steps of its scale above its tonic, a progression's.</summary>
    public int Home { get; init; }

    /// <summary>The template's root the section lacks, in steps above its home, and the semitones the template has it above; or its own chords' first, no home, in steps above its tonic.</summary>
    public int Step { get; init; }

    /// <inheritdoc cref="Step" />
    public int Semitones { get; init; }

    /// <summary>How many chords the section's pattern changes, which the template or the chords given are laid over, a longer phrase's first four bars'.</summary>
    public int Chords { get; init; }

    /// <summary>Whether its chords are counted in its phrase's first four bars, a phrase longer than four bars playing them again.</summary>
    public bool FirstFourBars { get; init; }

    /// <summary>A pace's span, in bars, and the section's phrase, in bars.</summary>
    public double Bars { get; init; }

    /// <inheritdoc cref="Bars" />
    public int PhraseBars { get; init; }

    /// <summary>A chords' pace whose count the template's roots divide, the nearest a bar each, a count's, none where none does.</summary>
    public double? Remedy { get; init; }

    /// <summary>Another value set the section that makes it not fit, where with its own it would: its mode or its pace, a template's, or its pace, its own chords', and its option.</summary>
    public (Settable Entry, string Option)? Cause { get; init; }
}

/// <summary>
///     A section's deceptive cadence (<see cref="Progressions.DeceptiveRun" />): the pass of its pattern that starts on the
///     sixth rather than home, after a pass that ended on the fifth, and the pass after it, its last, the same played again
///     from home to its cadence.
/// </summary>
/// <param name="Pass">The pass that starts on the sixth, by its place in the section from 0.</param>
/// <param name="End">Where in its pattern the sixth ends, the first chord off home, in beats.</param>
internal sealed record DeceptiveCadence(int Pass, double End)
{
    /// <summary>Where its two passes start as a section plays, the sixth's and the one played again after it.</summary>
    public ImmutableArray<double> Passes(SectionSpan span) => [span.Start + Pass * span.Meter.PatternDuration, span.Start + (Pass + 1) * span.Meter.PatternDuration];

    /// <summary>Where the sixth starts and ends in its section, in beats.</summary>
    public (double Start, double End) Span(Meter meter) => (Pass * meter.PatternDuration, Pass * meter.PatternDuration + End);

    /// <summary>The sixth as the section's state: its pass's first chords' roots moved down a third from home.</summary>
    public StateTimelineMap Roots(Meter meter, double duration)
    {
        var (start, end) = Span(meter);
        return StateTimelineMap.Create(duration, [StateTimeline.Create(duration, StateKinds.ChordRoot, [0.ToTimelineItem(0.0), Progressions.DeceptiveStep.ToTimelineItem(start), 0.ToTimelineItem(end)]).WithLayer(Layers.Progression)]);
    }
}

/// <summary>
///     A section's cadential six-four (<see cref="Progressions.SixFour" />): its pattern's last chord, on the fifth, played
///     as the home chord to its middle and as the fifth after it, every pass of the pattern, the bass holding the fifth's
///     root under both (<see cref="SectionPedals" />).
/// </summary>
/// <param name="Start">Where in its pattern the six-four starts, the V's own start, in beats.</param>
/// <param name="Resolution">Where in its pattern the V it resolves to starts, in beats.</param>
internal sealed record CadentialSixFour(double Start, double Resolution)
{
    /// <summary>
    ///     Where it plays as a section plays, at every pass of its pattern that reaches it, a cut last pass's among them: the
    ///     six-four's start, the V's, none after the pass's end, and the pass's end.
    /// </summary>
    public IEnumerable<(double Start, double Resolution, double End)> In(SectionSpan span) =>
        span.Patterns.Where(x => x.Start + Start < x.End - 1e-6).Select(x => (x.Start + Start, Math.Min(x.Start + Resolution, x.End), x.End));
}

/// <summary>A section's place in the song's form, which some of its draws keep to.</summary>
/// <param name="HasTonicHome">Whether its home is the song's tonic, as the song's last section's is, where the song ends.</param>
/// <param name="IsFirst">
///     Whether it is the song's first section, which plays in the song's scale, setting the key, and is the section a loop
///     takes its harmony and lines from.
/// </param>
/// <param name="Role">What it does in the song's form, which leans its length and its home.</param>
/// <param name="Meter">The meter its bars are in.</param>
internal sealed record SectionPlan(int Id, bool HasTonicHome, bool IsFirst, SectionRole Role, Meter Meter);

/// <summary>A section's drums: whether it plays its percussion without the drum kit, and the kit it plays.</summary>
/// <param name="PlaysDrums">Whether its drums play where it first plays, rather than rest for a breakdown.</param>
internal sealed record SectionDrums(bool IsPercussionOnly, SectionKit Kit, bool PlaysDrums)
{
    /// <summary>The kit it plays with none of its drums' roles set, before the song joins a drum to it (<see cref="SongSets.DrumRoleDevices" />).</summary>
    public required SectionKit DrawnKit { get; init; }

    /// <summary>What each of the song's drums drew and plays of its role in the section, by the drum's order, recorded once the song's drums are all heard (<see cref="SongSets.DrumRoleDevices" />); none where the song leaves its drums out.</summary>
    public required ImmutableArray<SectionValueTrace> RoleValues { get; init; }

    /// <summary>The drums whose roles the editor sets that play as set, each in the role set (<see cref="SongSets.DrumRoleDevices" />); none where none is set.</summary>
    public required ImmutableDictionary<PercussionInstrumentDefinition, DrumRole> RolesSet { get; init; }

    /// <summary>The section's drums with none of their roles set: its kit drawn, before the song joins a drum to it.</summary>
    public SectionDrums Unset() => this with { Kit = DrawnKit };

    /// <summary>Whether another section's drums play as these: percussion alone or not, the same kit, its leads, its drums' roles and doubles, and playing where it first plays or not.</summary>
    public bool PlaysAs(SectionDrums other)
    {
        static bool Alike<TKey, TValue>(ImmutableDictionary<TKey, TValue> one, ImmutableDictionary<TKey, TValue> another) where TKey : notnull =>
            one.Count == another.Count && one.All(x => another.TryGetValue(x.Key, out var value) && Equals(value, x.Value));
        return IsPercussionOnly == other.IsPercussionOnly && PlaysDrums == other.PlaysDrums && Kit.Drums.SequenceEqual(other.Kit.Drums)
               && Alike(Kit.Leads, other.Kit.Leads) && Alike(Kit.Roles, other.Kit.Roles) && Alike(Kit.Doubles, other.Kit.Doubles);
    }
}

/// <summary>Why an appearance rests or plays a part otherwise than its draws, the song's holding back or who plays as the editor sets it have it (<see cref="GeneratedSection.PlaysRules" />).</summary>
public enum PlaysRule
{
    /// <summary>A breakdown, which leaves out its lines and its pad and plays its riff, its bass and its drums.</summary>
    Breakdown,

    /// <summary>The song bringing the part in at the appearance, which plays it whatever it draws.</summary>
    Entering,

    /// <summary>A calm section, which leaves out its guitars but the one breaking its chords, and plays that one.</summary>
    Calm,

    /// <summary>The chords holding the section's harmony, where the bass rests or nothing else would play.</summary>
    Harmony,

    /// <summary>A section that would fall silent.</summary>
    Silent,

    /// <summary>A solo, which its soloists play and the parts around it make room for.</summary>
    Solo,

    /// <summary>Its texture, playing one part alone throughout.</summary>
    Texture
}

/// <summary>What an appearance would play with no value set it that lands in it (<see cref="GeneratedSection.Unset" />).</summary>
/// <param name="Resting">The parts it would rest.</param>
/// <param name="Texture">How it would bring its parts in.</param>
/// <param name="PhraseSilent">The parts each of its phrases would leave out.</param>
/// <param name="Alone">The parts it would play alone.</param>
/// <param name="Rules">Why it would rest or play each part otherwise than its draws and the song's holding back have it.</param>
internal sealed record UnsetArrangement(
    ImmutableHashSet<TrackRole> Resting,
    TextureKind Texture,
    ImmutableArray<ImmutableHashSet<TrackRole>> PhraseSilent,
    ImmutableHashSet<TrackRole> Alone,
    ImmutableDictionary<TrackRole, PlaysRule> Rules
);

/// <summary>A section's tracks, and what the fills need to know of its rhythm and energy.</summary>
/// <param name="Rhythm">How far the section's rhythm strays from convention.</param>
/// <param name="Groove">The states of the rhythm the fills play from.</param>
/// <param name="Energy">How loud and busy the section is meant to be (<see cref="SectionEnergy" />).</param>
/// <param name="IsPercussionOnly">Whether the section plays its percussion without the drum kit.</param>
/// <param name="DrumRoles">The role every one of the song's drums plays in the section.</param>
/// <param name="Lines">The section's lines, such as its melody, before they are placed, placed afresh every time it plays.</param>
/// <param name="Plays">How many times the section plays its pattern: once, twice, four or eight times a pattern of one phrase, and as near in phrases a longer one, three times a pattern of three phrases among them (<see cref="DrawPlays" />), and once more where its cadence deceives, its last pass played again (<see cref="Deceptive" />).</param>
/// <param name="Bindings">The drums bound to a lead, by their tracks, and their leads' tracks (<see cref="Doubling" />).</param>
/// <param name="Resting">The parts the section leaves out as it plays (<see cref="Arrangement" />).</param>
/// <param name="Absent">The parts the song leaves out, which every section rests (<see cref="SongParts" />).</param>
/// <param name="Role">What the section does in the song's form.</param>
/// <param name="ArrangementSeed">The seed of the sequences a later appearance draws its parts from.</param>
/// <param name="Roles">What every track plays, by its number.</param>
/// <param name="Meter">The meter the section's bars are in.</param>
/// <param name="BassCycle">The steps of the chord its bass plays on its strong beats by turns while a chord lasts, root and fifth or a boogie's; none for its own line (<see cref="Articulations" />).</param>
/// <param name="Breakdown">Whether the section is a heavy band's breakdown (<see cref="Breakdowns" />), which leaves its lines and pad out.</param>
/// <param name="Form">What its guitars play as, calm or heavy, and the parts it leaves out wherever it plays (<see cref="SectionForm" />).</param>
/// <param name="TimeFeel">How its drums keep time, 1 in half time, -1 in double time and 0 in the song's (<see cref="Groove.DrawTimeFeel" />).</param>
/// <param name="Feel">The feel its rhythm plays in, its own change of the song's or the song's (<see cref="Feels" />), a track's bar changing it now and then.</param>
/// <param name="DrumJob">What the song's drums do, which a part left alone must carry.</param>
/// <param name="LinesFrom">The section whose riff and bass it plays, the song's first, where it loops; none for its own.</param>
/// <param name="Genre">The genre it is made in.</param>
/// <param name="Deceptive">Its deceptive cadence, its last pass the one before played again; none where its cadence does not deceive.</param>
internal sealed record GeneratedSection(
    TrackEventStateTimelineMap<StateMap> Timeline,
    RhythmicUnconventionality Rhythm,
    Unconventionality Facets,
    FillGrooves Groove,
    double Energy,
    bool IsPercussionOnly,
    ImmutableDictionary<int, DrumRole> DrumRoles,
    ImmutableArray<SectionLine> Lines,
    int Plays,
    ImmutableDictionary<int, int> Bindings,
    ImmutableHashSet<TrackRole> Resting,
    ImmutableHashSet<TrackRole> Absent,
    SectionRole Role,
    ulong ArrangementSeed,
    ImmutableDictionary<int, TrackRole> Roles,
    Meter Meter,
    bool RiffPowerChords,
    bool Chugs,
    bool TwinLead,
    bool OctaveBass,
    ImmutableArray<int> BassCycle,
    bool Breakdown,
    SectionForm Form,
    int TimeFeel,
    int Feel,
    DrumJob DrumJob,
    int? LinesFrom,
    Genre Genre,
    DeceptiveCadence? Deceptive
)
{
    /// <summary>Whether the drums play in the section, rather than rest for a breakdown.</summary>
    public bool HasDrums => !Resting.Contains(TrackRole.Drum);

    /// <summary>How the section's energy leans its energy-led chances, as far as its rhythm follows it (<see cref="SectionEnergy.Tilt" />).</summary>
    public Tilt EnergyTilt => SectionEnergy.Tilt(Energy, Rhythm.Coupling);

    /// <summary>Whether a part has notes in the section, as the riff's twin, the solo part or a line whose patterns came out empty have none.</summary>
    public bool HasNotes(TrackRole role) => Roles.Any(x => x.Value == role && Timeline.TrackTimelineMap.TryGetValue(x.Key, out var track) && track.EventTimeline.Count > 0);

    /// <summary>
    ///     Whether the appearance leaves a part out throughout, resting it or its texture silencing it in every phrase, as it
    ///     plays, or as it would with no value set it that lands in it (<see cref="Unset" />).
    /// </summary>
    public bool RestsThroughout(TrackRole role, bool unset) => unset && Unset is { } drawn
        ? drawn.Resting.Contains(role) || drawn.PhraseSilent is [_, ..] && drawn.PhraseSilent.All(x => x.Contains(role))
        : Resting.Contains(role) || PhraseSilent is [_, ..] && PhraseSilent.All(x => x.Contains(role));

    /// <summary>The phrase the drums come in at, a build bringing them in late; 0 where they play from the start.</summary>
    public int DrumsFrom => PhraseSilent.Select((parts, phrase) => parts.Contains(TrackRole.Drum) ? phrase + 1 : 0).DefaultIfEmpty(0).Max();

    /// <summary>Its phrases from its start, the last cut at its end, as the map walks a placed section's; it is not placed yet, so it has no place of its own.</summary>
    private IEnumerable<Span> Phrases => new SectionSpan(-1, 0, Timeline.Duration, Meter, 0).Phrases;

    /// <summary>The parts each phrase of the appearance leaves out, over those it rests throughout (<see cref="Composition.Texture" />).</summary>
    public ImmutableArray<ImmutableHashSet<TrackRole>> PhraseSilent { get; init; } = [];

    /// <summary>How the appearance brings its parts in over its phrases.</summary>
    public TextureKind TextureKind { get; init; } = TextureKind.Steady;

    /// <summary>The parts its texture plays alone, a phrase or the appearance, none where it plays none alone.</summary>
    public ImmutableHashSet<TrackRole> AloneParts { get; init; } = [];

    /// <summary>
    ///     The parts the appearance's own draws rest, before it keeps those that played the time before, as parts only join, a
    ///     later appearance's; the first's as the section was made.
    /// </summary>
    public ImmutableHashSet<TrackRole> DrawnResting { get; init; } = [];

    /// <summary>
    ///     Why each part the appearance rests or plays otherwise than its draws, the song's holding back or who plays as the
    ///     editor sets it have it, by the last rule that changed it; none for a part none changed (<see cref="SongSets.Plays" />).
    /// </summary>
    public ImmutableDictionary<TrackRole, PlaysRule> PlaysRules { get; init; } = ImmutableDictionary<TrackRole, PlaysRule>.Empty;

    /// <summary>The parts the song brings in at the appearance, which play whatever it draws but where the editor sets them to rest.</summary>
    public ImmutableHashSet<TrackRole> Entering { get; init; } = [];

    /// <summary>Why the appearance plays another texture than the one drawn or set, the last rule that changed it (<see cref="SongSets.Texture" />).</summary>
    public TextureRule TextureRule { get; init; }

    /// <summary>
    ///     What the appearance would play with no value set it that lands in it, who plays and its texture, which it records
    ///     as drawn, and which a set's reach into the section's next appearance is told by; none before it appears.
    /// </summary>
    public UnsetArrangement? Unset { get; init; }

    /// <summary>The appearance's solo, none where it plays as it is.</summary>
    public SoloPlan? Solo { get; init; }

    /// <summary>The part backing its solo's later passes and how, none where none does (<see cref="Solos.Backgrounds" />).</summary>
    public (TrackRole Part, SoloBackground Kind)? Background { get; init; }

    /// <summary>The parts the appearance rests as arranged before its solo, whichever it plays (<see cref="RestingWith" />).</summary>
    public ImmutableHashSet<TrackRole> SoloFree { get; init; } = [];

    /// <summary>The parts its texture leaves out throughout, where it plays no solo.</summary>
    public ImmutableHashSet<TrackRole> TextureResting { get; init; } = [];

    /// <summary>Each part that may back a solo that the appearance keeps from backing one, with why in words (<see cref="BackingOf" />).</summary>
    public ImmutableDictionary<TrackRole, string> BackingKept { get; init; } = ImmutableDictionary<TrackRole, string>.Empty;

    /// <summary>
    ///     The parts the appearance rests with a solo, as arranged before it (<see cref="SoloFree" />): a drum solo every part but
    ///     the drums, one over the band's hits its lines, a pitched solo the counter-melody and the pad, and the riff's twin where
    ///     the riff solos, but its soloists, the melody, whose line it is, and the part backing it; and with none, the parts its
    ///     texture leaves out throughout.
    /// </summary>
    public ImmutableHashSet<TrackRole> RestingWith(SoloPlan? solo) => solo switch
    {
        null => SoloFree.Union(TextureResting),
        { IsDrumSolo: true, HitEvery: 0 } => [..Roles.Values.Distinct().Where(x => x != TrackRole.Drum)],
        { IsDrumSolo: true } => SoloFree.Union([TrackRole.Melody, TrackRole.CounterMelody, TrackRole.Pad, TrackRole.Solo]),
        _ => SoloFree.Union([TrackRole.CounterMelody, TrackRole.Pad]).Union(solo.Soloists.Contains(TrackRole.Riff) ? [TrackRole.RiffTwin] : []).Except(solo.Soloists)
            .Remove(TrackRole.Melody).Except(BackingOf(solo) is { } backing ? [backing.Part] : [])
    };

    // the part that would back a pitched solo's later passes, the first of the riff and the counter-melody the section has with
    // notes that does not solo
    private TrackRole? Backer(SoloPlan solo) =>
        Solos.BackgroundParts.Where(x => !Absent.Contains(x) && HasNotes(x) && !solo.Soloists.Contains(x)).Select(x => (TrackRole?)x).FirstOrDefault();

    /// <summary>
    ///     The part backing a pitched solo backed in the appearance and how (<see cref="Solos.Backgrounds" />), where it plays
    ///     two passes or more: the first of the riff and the counter-melody the section has that does not solo, where it rests
    ///     through the solo, by the appearance's draws or to make room for it, not where the song holds it back yet, the section's
    ///     form or a breakdown leaves it out (<see cref="BackingKept" />); none otherwise.
    /// </summary>
    public (TrackRole Part, SoloBackground Kind)? BackingOf(SoloPlan? solo) =>
        solo is { IsDrumSolo: false, Background: { } kind } && Plays >= 2 && Backer(solo) is { } part && !BackingKept.ContainsKey(part) ? (part, kind) : null;

    /// <summary>Why a pitched solo backed plays with no background in the appearance, in words; none where one backs it (<see cref="BackingOf" />).</summary>
    public string? BackingCause(SoloPlan solo) =>
        BackingOf(solo) is not null ? null
        : Backer(solo) is not { } part ? "no riff nor counter-melody plays here free to back it"
        : Plays < 2 ? "the solo plays a single pass here, with no later one to back"
        : BackingKept[part];

    /// <summary>
    ///     Whether the voice's draw left the appearance, a verse, without its melody (<see cref="GenreChoices.Voice" />), its
    ///     melody resting as it plays, not one a solo takes or plays through.
    /// </summary>
    public bool Voiced { get; init; }

    /// <summary>Its cadential six-four, every pass of its pattern's, none where its cadence plays none (<see cref="Progressions.SixFour" />).</summary>
    public CadentialSixFour? SixFour { get; init; }

    /// <summary>How its energy moves over its phrases (<see cref="SectionCourses" />), which its appearances keep.</summary>
    public SectionCourse Course { get; init; }

    /// <summary>
    ///     What it drew and played of its bass's, its riff's, its melody's and its harmony's devices the editor sets, and of its
    ///     parts' lines' values, and the rules that played a set otherwise (<see cref="SongSets.LineDevices" />, <see cref="SongSets.HarmonyDevices" />,
    ///     <see cref="SongSets.LineValues" />).
    /// </summary>
    public required ImmutableArray<SectionValueTrace> Devices { get; init; }

    /// <summary>What it drew and played of a device the editor sets, a switch's at its option (<see cref="Devices" />).</summary>
    public SectionValueTrace DeviceOf(Settable entry, string? option) => Devices.Single(x => x.Choice == entry.Name && x.Option == (entry.ByOption ? option : null));

    /// <summary>
    ///     What it played otherwise of a part's rhythm, feel or arpeggio set it and the rule it played it by, only where a rule
    ///     did (<see cref="PartValue" />): the section's, a loop's bass and riff, a pinned part's rhythm, a drum's on another's
    ///     and a drum role no drum plays, and an appearance's own, a heavy one's whole chords (<see cref="Appear" />).
    /// </summary>
    public required ImmutableArray<PartValue> PartValues { get; init; }

    /// <summary>Whether its course plays the loop's gate, a course that is not flat in a song whose courses play it (<see cref="SectionCourses.Gate" />).</summary>
    public bool Gated { get; init; }

    /// <summary>
    ///     How many bar patterns each part has in the section, its scheme's letters, by the part, the drums' the section's
    ///     scheme's and the riff's its own's (<see cref="PatternGenerator.DrawSeeds" />), which a take of a pattern addresses
    ///     by its letter (<see cref="Take.Letter" />); none for a part with no patterns of its own, a pad's or a soloist's.
    /// </summary>
    public required ImmutableDictionary<TrackRole, int> Patterns { get; init; }

    /// <summary>Whether its course turns its drums' time feel, a section departing from the song's time on a course that is not flat, in a song whose courses play the feel (<see cref="SectionCourses.Turn" />).</summary>
    public bool Turns { get; init; }

    /// <summary>What it drew and played of each value of its harmony the editor may set, and the rule that plays a set otherwise (<see cref="Composition.HarmonySets" />).</summary>
    public required HarmonySets HarmonySets { get; init; }

    // the sequence an appearance's texture is drawn from, apart from its parts'
    private const int TextureStream = 1000;

    /// <summary>
    ///     The section as it plays the given time, its parts as <see cref="Appear(long, bool, double)" /> plays them, the first
    ///     time as drawn and a later time drawn again by the appearance's own energy, the section's and its step, from a
    ///     sequence of the appearance's own, a part that played the time before playing on, so that parts only join as a
    ///     section comes back.
    /// </summary>
    /// <param name="energyStep">How far the appearance's energy is from the section's, such as more for a later one.</param>
    /// <param name="louder">Whether the appearance's energy is over the song's, where a heavy section plays heavy (<see cref="SectionFormKind.Heavy" />).</param>
    /// <param name="before">The parts that rested the time before, of which it may leave out no more.</param>
    /// <param name="keepsTexture">Whether it plays steady, whatever its texture draws, as the song's first section after an intro that brings its parts in, or the appearances a stripped ending leaves one by one.</param>
    /// <param name="solo">The appearance's solo, whose soloists, and for a pitched solo the melody, play it throughout.</param>
    /// <param name="held">The parts the song holds back yet, which rest whatever the appearance draws, unless it would fall silent.</param>
    /// <param name="entering">The parts the song brings in at the appearance, which play whatever it draws, so that they are heard coming in.</param>
    /// <param name="identity">What the appearance is, which its draws are keyed by (<see cref="SongDecisions.IdentityOf" />), wherever it plays.</param>
    /// <param name="isFirst">Whether the song plays the section for the first time in it, where it plays its rests and voice as made.</param>
    /// <param name="sets">
    ///     The values the editor sets the appearance that land in it, who plays and its texture, read as it arranges its parts and
    ///     recorded with what it would play with none set (<see cref="AppearanceSets" />).
    /// </param>
    public GeneratedSection Appear(
        long identity,
        bool isFirst,
        double improvisation,
        double energyStep,
        bool louder,
        ImmutableHashSet<TrackRole> before,
        bool keepsTexture,
        SoloPlan? solo,
        ImmutableHashSet<TrackRole> held,
        ImmutableHashSet<TrackRole> entering,
        bool breakdownChorus,
        AppearanceSets sets
    )
    {
        // a heavy section played as its own where the appearance is no louder than the song, so that it comes back heavy
        if (Form.Kind == SectionFormKind.Heavy && !louder)
            return (this with { Form = SectionForm.Own }).Appear(identity, isFirst, improvisation, energyStep, louder, before, keepsTexture, solo, held, entering, breakdownChorus, sets);
        // the appearance's energy, the section's and its step, leaning its rests and its texture
        var tilt = SectionEnergy.Tilt(Energy + energyStep, Rhythm.Coupling);
        var (drawn, voiced) = isFirst
            ? (Resting, Voiced)
            : Arrangement.DrawRests(new GenerationContext(Seeds.Derive(ArrangementSeed, identity)), tilt, Role, Absent, Genre, Facets[Facet.Form]);
        var drawnResting = drawn;
        if (!isFirst)
            drawn = drawn.Intersect(before);
        // who plays and how the parts come in as the editor sets them (SongSets.Plays, SongSets.Texture), arranged as the song
        // would with none set first, which is recorded as drawn and told a set's reach by, and again with those set otherwise
        // than it would play them, a set at what it plays changing nothing, and then with every set it still plays otherwise,
        // so that a set that does not play is one a rule played otherwise; the arranging draws nothing but its texture, from
        // a sequence of its own each time
        var unset = Arrange([], [], null);
        (TrackRole Part, double? Value)[] parts = [..SongSets.Plays.Options.Select(SongSets.PartOf).Where(x => !Absent.Contains(x)).Select(x => (x, sets.Of(SongSets.Plays, SongSets.NameOfPart(x))?.Value))];
        var setTexture = sets.Of(SongSets.Texture, null)?.Option is { } name ? SongSets.TextureOf(name) : (TextureKind?)null;
        var (plays, rests, given, arranged) = (ImmutableHashSet<TrackRole>.Empty, ImmutableHashSet<TrackRole>.Empty, (TextureKind?)null, unset);
        while (true)
        {
            // the sets the arrangement plays otherwise and does not take yet
            var missed = parts.Where(x => x.Value is { } value && arranged.Section.Resting.Contains(x.Part) == (value == 1) && !plays.Contains(x.Part) && !rests.Contains(x.Part)).ToArray();
            var textureMissed = setTexture is { } kind && kind != arranged.Section.TextureKind && given is null;
            if (missed.Length == 0 && !textureMissed)
                break;
            plays = plays.Union(missed.Where(x => x.Value == 1).Select(x => x.Part));
            rests = rests.Union(missed.Where(x => x.Value == 0).Select(x => x.Part));
            given = textureMissed ? setTexture : given;
            arranged = Arrange(plays, rests, given);
        }
        foreach (var part in parts)
        {
            var option = SongSets.NameOfPart(part.Part);
            sets.Record(SongSets.Plays, new SetValue(option, unset.Section.Resting.Contains(part.Part) ? 0 : 1), new SetValue(option, arranged.Section.Resting.Contains(part.Part) ? 0 : 1));
        }
        sets.Record(SongSets.Texture, new SetValue(SongSets.NameOfTexture(unset.Section.TextureKind), null), new SetValue(SongSets.NameOfTexture(arranged.Section.TextureKind), null));
        // a part's arpeggio set unheard where a heavy appearance strikes its chords whole, recorded as the appearance's own (Held)
        var none = GenreChoices.Name(nameof(ArpeggioPattern.None));
        ImmutableArray<PartValue> heavy = Form.Kind != SectionFormKind.Heavy ? [] :
        [
            ..Form.Programs.Keys.Order().Select(x => (Track: x, Entry: SongSets.ArpeggioOf(Roles[x])))
                .Where(x => x.Entry is not null && sets.Of(x.Entry, null) is { } set && set.Option != none)
                .Select(x => new PartValue(new SectionValueTrace(x.Entry!.Name, null, new SetValue(none, null), new SetValue(none, null), sets.Index) { Rule = StageRule.Held },
                    $"the heavy {SongDescriptions.RoleName(Role).ToLowerInvariant()} strikes every chord whole, the {SongDescriptions.PartName(Roles[x.Track])} on {GeneralMidi.Programs[Form.Programs[x.Track]].ToLowerInvariant()}"))
        ];
        foreach (var value in heavy)
            sets.Record(value.Value);
        return (arranged.Section with
        {
            DrawnResting = drawnResting,
            Entering = entering,
            Unset = new UnsetArrangement(unset.Section.Resting, unset.Section.TextureKind, unset.Section.PhraseSilent, unset.Section.AloneParts, unset.Section.PlaysRules),
            PartValues = [..PartValues, ..heavy]
        }).Appear(identity, isFirst, arranged.Improvisation);

        // the parts it rests and how it brings them in, with the parts set to play and to rest and the texture set, each rule
        // that changes a part's resting or the texture told as the reason it plays otherwise
        (GeneratedSection Section, double Improvisation) Arrange(ImmutableHashSet<TrackRole> plays, ImmutableHashSet<TrackRole> rests, TextureKind? given)
        {
            // a part set to play neither resting by its draws nor held back, and one set to rest resting by them and not brought
            // in where the song brings it in, coming in after it as its draws have it
            var holding = held.Except(plays);
            var coming = entering.Except(rests);
            var resting = drawn.Except(plays).Union(rests).Union(holding);
            var rules = ImmutableDictionary.CreateBuilder<TrackRole, PlaysRule>();
            void Step(ImmutableHashSet<TrackRole> next, PlaysRule rule)
            {
                foreach (var part in next.SymmetricExcept(resting))
                    rules[part] = rule;
                resting = next;
            }

            // a breakdown's lines and pad out every time; and a calm section's guitars but the one breaking its chords, the first
            // section's too, which an intro of entries builds up, a part coming in late coming in at the next appearance, and the
            // guitar it keeps playing whatever it draws
            // a held part resting through a calm section before its entry too, and a part entering here resting through a
            // breakdown, which leaves its lines out, to come in at the next appearance, its riff, bass and drums carrying it
            var (breakdownRests, breakdownPlays) = Breakdown ? (Breakdowns.Resting, Breakdowns.Playing) : ([], []);
            Step(resting.Union(breakdownRests), PlaysRule.Breakdown);
            Step(resting.Except(coming.Except(breakdownRests)), PlaysRule.Entering);
            Step(resting.Except(breakdownPlays.Except(holding)), PlaysRule.Breakdown);
            Step(resting.Union(Form.Leaves), PlaysRule.Calm);
            Step(resting.Except(Form.Plays.Except(holding)), PlaysRule.Calm);
            // a section keeps its harmony, as its rests alone do
            Step(Arrangement.KeepingHarmony(resting, Absent), PlaysRule.Harmony);
            // never silent: the parts held back playing where nothing else would, and every part the song has where its rests
            // alone leave none, but those its form leaves out, a calm section's guitars, where another part plays, so that a calm
            // section whose breaking guitar has no note plays none of the riff it rests
            bool Silent() => !Roles.Values.Distinct().Any(x => !resting.Contains(x) && HasNotes(x));
            if (Silent())
                Step(resting.Except(holding), PlaysRule.Silent);
            if (Silent())
                Step(resting.Intersect(Absent.Union(Form.Leaves)), PlaysRule.Silent);
            if (Silent())
                Step(resting.Intersect(Absent), PlaysRule.Silent);
            // how the parts come in over its phrases, from a sequence of its own, by the form facet
            // of the parts that have notes in the section, so that a part alone is never one that has none
            var playing = Roles.Values.Distinct().Where(x => !resting.Contains(x) && HasNotes(x)).ToArray();
            var phrases = Plays * Meter.Phrases;
            var texture = Composition.Texture.Draw(new GenerationContext(Seeds.Derive(Seeds.Derive(ArrangementSeed, identity), TextureStream)), Facets[Facet.Form], phrases, playing,
                [..playing, ..Lines.Select(x => Roles[x.Track])], Genre, tilt, DrumJob == DrumJob.Marks, Role, given, breakdownChorus);
            ImmutableArray<ImmutableHashSet<TrackRole>> steady = [..Enumerable.Repeat(ImmutableHashSet<TrackRole>.Empty, phrases)];
            // a breakdown played steady, its riff through, told so where it was drawn or set otherwise, too short for it or not
            if ((keepsTexture || Breakdown) && (texture.Kind != TextureKind.Steady || texture.Rule != TextureRule.None))
                texture = (TextureKind.Steady, ImmutableHashSet<TrackRole>.Empty, steady, ImmutableHashSet<TrackRole>.Empty, keepsTexture ? TextureRule.KeepsTexture : TextureRule.Breakdown);
            var textureRule = texture.Rule;
            // the parts that may back a solo kept from it: held back yet, left out by the section's form or a breakdown, or the
            // riff playing through, which the solo leaves playing
            var kept = Solos.BackgroundParts.Select(x => (Part: x, Cause: holding.Contains(x) ? $"the song holds the {SongDescriptions.PartName(x)} back yet"
                    : Form.Leaves.Contains(x) ? $"the section's form leaves the {SongDescriptions.PartName(x)} out"
                    : breakdownRests.Contains(x) ? $"the breakdown leaves the {SongDescriptions.PartName(x)} out"
                    : x == TrackRole.Riff && !resting.Contains(x) ? "the riff plays on through the solo here, backing none of its passes"
                    : null))
                .Where(x => x.Cause is not null).ToImmutableDictionary(x => x.Part, x => x.Cause!);
            var free = this with { SoloFree = resting, TextureResting = texture.Resting, BackingKept = kept };
            GeneratedSection Arranged(GeneratedSection section) => section with { PlaysRules = rules.ToImmutable(), TextureRule = textureRule };
            // a solo plays through: a drum solo the drums alone, a pitched one its soloists and the melody, whose line it is,
            // improvised through
            if (solo is not null && texture.Kind != (solo is { IsDrumSolo: true, HitEvery: 0 } ? TextureKind.Alone : TextureKind.Steady))
                textureRule = TextureRule.Solo;
            // a drum solo the drums alone; the drums over the band's hits, the band playing its chords and its bass, which stop
            // time strikes as hits, and its lines resting; a pitched solo, the counter-melody and the pad making room for it,
            // unless they solo, and the riff's twin where the riff solos, whose line it would harmonise as it was, its later
            // passes backed where they are (RestingWith)
            if (solo is not null)
                Step(free.RestingWith(solo with { Background = null }), PlaysRule.Solo);
            if (free.BackingOf(solo) is { } backs)
                Step(resting.Remove(backs.Part), PlaysRule.Solo);
            if (solo is { IsDrumSolo: true, HitEvery: 0 })
                return (Arranged(free with { Voiced = false, Resting = resting, PhraseSilent = steady, TextureKind = TextureKind.Alone, AloneParts = [TrackRole.Drum], Solo = solo }), improvisation);
            if (solo is { IsDrumSolo: true })
                return (Arranged(free with { Voiced = false, Resting = resting, PhraseSilent = steady, TextureKind = TextureKind.Steady, Solo = solo }), improvisation);
            if (solo is not null)
                return (Arranged(free with { Voiced = false, Resting = resting, PhraseSilent = steady, TextureKind = TextureKind.Steady, Solo = solo, Background = free.BackingOf(solo) }), 1);
            // and the parts its texture leaves out throughout, where it plays one part alone in its one phrase
            var voicedHere = voiced && resting.Contains(TrackRole.Melody);
            Step(free.RestingWith(null), PlaysRule.Texture);
            return (Arranged(free with { Voiced = voicedHere, Resting = resting, PhraseSilent = texture.PhraseSilent, TextureKind = texture.Kind, AloneParts = texture.Alone }), improvisation);
        }
    }

    /// <summary>
    ///     The section as it plays the given time, from 0: its lines placed for that time, mutated from the first by
    ///     the song's improvisation (<see cref="SectionLine.Place" />), and every other track as it was made. A section
    ///     played once plays its lines' question alone; one played four times plays the question and the answer twice,
    ///     the second time as a further appearance, improvised as far as the song improvises.
    /// </summary>
    /// <param name="identity">What the appearance is, which its lines' draws are keyed by, wherever it plays.</param>
    /// <param name="isFirst">Whether the song plays the section for the first time in it, where its lines' question plays as made.</param>
    public GeneratedSection Appear(long identity, bool isFirst, double improvisation)
    {
        // the resting parts' tracks play nothing, and their lines are not placed
        var silent = Timeline.TrackTimelineMap.Keys.Where(x => Resting.Contains(Roles[x])).ToHashSet();
        var timeline = Timeline.MapTrackEvents(silent.ToDictionary(
            x => x,
            _ => (Func<EventTimeline<StateMap>, EventTimeline<StateMap>>)(notes => EventTimeline.Create<StateMap>(notes.Duration))
        ));
        foreach (var line in Lines.Where(x => !silent.Contains(x.Track)))
        {
            // a question and its answer every two plays, each pair a further appearance of the line, an odd play the
            // question of one more; a deceiving section's last pass the one before it played again
            var drawn = Deceptive is null ? Plays : Plays - 1;
            var pairs = (drawn + 1) / 2;
            // a solo's background its own line as the section first played it, unimprovised, as a band's riff behind a solo is
            var improvised = Background is { } backing && Roles[line.Track] == backing.Part ? 0 : improvisation;
            var bars = drawn == 1
                ? line.Appear(SectionLine.KeyOf(identity, 0), !isFirst, improvised).Trim(Meter.PatternDuration)
                : Enumerable.Range(0, pairs).Select(pair => line.Appear(SectionLine.KeyOf(identity, pair), !isFirst || pair > 0, improvised)).Unroll().Trim(drawn * Meter.PatternDuration);
            var events = bars.TrackTimelineMap[line.Track].EventTimeline;
            if (Deceptive is not null)
            {
                // the pass before the last, its pair's question or answer, moved on a pass
                var (pair, half) = ((drawn - 1) / 2, (drawn - 1) % 2);
                var again = line.Appear(SectionLine.KeyOf(identity, pair), !isFirst || pair > 0, improvised).TrackTimelineMap[line.Track].EventTimeline
                    .Where(x => x.IsWithin(half * Meter.PatternDuration, (half + 1) * Meter.PatternDuration)).Select(x => x.Shift((drawn - half) * Meter.PatternDuration));
                events = EventTimeline.Create(Plays * Meter.PatternDuration, [..events, ..again]);
            }

            var placed = events.MapValues(x => x.OfScope(StateScope.Render));
            timeline = timeline.MapTrackEvents(new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>> { [line.Track] = _ => placed });
        }

        // and a phrase's silent parts play nothing in it
        foreach (var ((_, from, to), parts) in Phrases.Zip(PhraseSilent).Where(x => !x.Second.IsEmpty))
        {
            timeline = timeline.MapTrackEvents(Timeline.TrackTimelineMap.Keys.Where(x => parts.Contains(Roles[x])).ToDictionary(
                x => x,
                _ => (Func<EventTimeline<StateMap>, EventTimeline<StateMap>>)(notes => notes.RemoveSpan(from, to))
            ));
        }

        // and a pitched part left alone in a phrase, every other part playing no note there, resting, silent or with none
        // of its own, the drums too, played at a leading part's level, as a mix rides up the one part left, a pad's bed
        // heard as the melody would be
        foreach (var (_, from, to) in Phrases)
        {
            TrackRole[] sounding = [..timeline.TrackTimelineMap.Where(x => x.Value.EventTimeline.Any(n => n.IsWithin(from, to))).Select(x => Roles[x.Key]).Distinct()];
            if (sounding is not [var alone] || alone == TrackRole.Drum || VelocityLayers.LoneLift(alone, Genre) <= 0)
                continue;
            var lift = StateTimelineMap.Create(Timeline.Duration, [StateTimeline.Create(Timeline.Duration, StateKinds.Velocity,
                [VelocityLayers.LoneLift(alone, Genre).ToTimelineItem(from), 0.0.ToTimelineItem(to)])]);
            timeline = TrackEventStateTimelineMap.Create(timeline.Duration, timeline.TrackTimelineMap.Select(x => Roles[x.Key] == alone
                ? new KeyValuePair<int, EventStateTimelineMap<StateMap>>(x.Key, x.Value.MergeStateTimelineMap(lift))
                : x), timeline.CommonStateTimelineMap);
        }

        // and a solo's background, its part resting through the first pass so that it is heard coming in, and quieter after it
        if (Background is { } background)
            timeline = TrackEventStateTimelineMap.Create(timeline.Duration, timeline.TrackTimelineMap.Select(x => Roles[x.Key] == background.Part
                ? new KeyValuePair<int, EventStateTimelineMap<StateMap>>(x.Key, Backing(x.Value, background.Kind, timeline.CommonStateTimelineMap))
                : x), timeline.CommonStateTimelineMap);

        // and a heavy appearance's parts turned, its guitars driven and its strings bowed in tremolo, their chords struck, over
        // the section's own layer of them
        if (Form.Kind == SectionFormKind.Heavy)
            timeline = TrackEventStateTimelineMap.Create(timeline.Duration, timeline.TrackTimelineMap.Select(x => Form.Programs.TryGetValue(x.Key, out var program)
                ? new KeyValuePair<int, EventStateTimelineMap<StateMap>>(x.Key, EventStateTimelineMap<StateMap>.Create(x.Value.Duration, x.Value.EventTimeline,
                    x.Value.StateTimelineMap.Except([CompositionStateKinds.Arpeggio]).MergeStateMap(StateMap.FromStates([
                        CompositionStateKinds.Program.CreateState(InstrumentsOverTime.Stated(program)),
                        CompositionStateKinds.Arpeggio.CreateState(new LayerValue<int>(StateDepths.Section, (int)ArpeggioPattern.None))
                    ]))))
                : x), timeline.CommonStateTimelineMap);

        return this with { Timeline = timeline, Lines = [..Lines.Where(x => !silent.Contains(x.Track))] };
    }

    /// <summary>
    ///     A part's notes backing a solo's later passes, none in its first: its own line, or its chords' guide tones held in
    ///     single notes, one at every change and every two bars of a chord that lasts longer, each held to the next, which the
    ///     line places nearest the note before (<see cref="ChordArrival.Guide" />), so that they move by step as the chords
    ///     change; quieter either way.
    /// </summary>
    private EventStateTimelineMap<StateMap> Backing(EventStateTimelineMap<StateMap> track, SoloBackground kind, StateTimelineMap common)
    {
        var (pass, end, bar) = (Meter.PatternDuration, track.Duration, Meter.BarDuration);
        TimelineItem<StateMap>[] line = [..track.EventTimeline.Where(x => x.Position >= pass - 1e-9)];
        TimelineItem<StateMap>[] notes = kind == SoloBackground.Riffed || line.Length == 0 ? line : [..Held()];
        var state = kind == SoloBackground.Held
            ? track.StateTimelineMap.Except([CompositionStateKinds.PowerChord, CompositionStateKinds.LinePedal, CompositionStateKinds.LineDrone])
            : track.StateTimelineMap;
        return EventStateTimelineMap<StateMap>.Create(track.Duration, EventTimeline.Create(track.EventTimeline.Duration, notes),
            state.MergeStateMap(StateMap.FromStates([StateKinds.Velocity.CreateState(-Solos.BackgroundDrop)])));

        // each held note in its line's rhythm at its place, its accent the place's, and the line's note before it as it is
        // otherwise, but on the shape of the chord it is held over, as the section's first note struck under it has it, the
        // line's own or else another part's, as the line's note before may be another chord's
        IEnumerable<TimelineItem<StateMap>> Held()
        {
            double[] changes = [pass, ..common.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).Where(x => x > pass + 1e-9 && x < end - 1e-9), end];
            for (var i = 0; i + 1 < changes.Length; i++)
                for (var at = changes[i]; at < changes[i + 1] - 1e-9; at += Solos.BackgroundHold * bar)
                {
                    var held = Math.Min(Solos.BackgroundHold * bar, changes[i + 1] - at);
                    var note = line.LastOrDefault(x => x.Position <= at + 1e-9, line[0]).Value;
                    if (ShapeIn(at, at + held) is { } shape && !note.GetStateValue(StateKinds.ChordNotePitchOffsets).IsDefaultOrEmpty)
                        note = note.OnShapeOf(shape);
                    yield return BeatAccent.RestrikeAt(note, Meter, at - Math.Floor(at / bar + 1e-9) * bar)
                        .With(StateKinds.HeldDuration, held)
                        .With(StateKinds.Alteration, 0)
                        .With(CompositionStateKinds.LineLanding, (int)ChordArrival.Guide)
                        .With(CompositionStateKinds.LinePhraseStart, (int)PhraseStart.None)
                        .With(CompositionStateKinds.LinePickup, 0)
                        .With(CompositionStateKinds.NoteKey, 0L)
                        .ToTimelineItem(at);
                }
        }

        // the first note with a chord's shape struck from one place to another, the line's own or else another part's
        StateMap? ShapeIn(double from, double to) => line.Concat(Timeline.TrackTimelineMap.OrderBy(x => x.Key).SelectMany(x => x.Value.EventTimeline))
            .Where(x => x.Position >= from - 1e-9 && x.Position < to - 1e-9 && !x.Value.GetStateValue(StateKinds.ChordNotePitchOffsets).IsDefaultOrEmpty)
            .Select(x => x.Value).FirstOrDefault();
    }
}

/// <summary>
///     A section's rhythm: how far it strays from convention, the scheme its pattern's bars follow, how busy its
///     melody is, and how its energy leans its draws; and how far the section strays in every facet.
/// </summary>
internal sealed record SectionRhythm(
    RhythmicUnconventionality Unconventionality,
    PhraseScheme Scheme,
    MelodyBusyness MelodyBusyness,
    Tilt Energy,
    Unconventionality Facets
);

/// <summary>
///     The random sequences of a section's decisions apart from its own, each derived from the section's seed by its
///     number, which must stay as it is: a new decision takes a new number.
/// </summary>
internal enum SectionStream
{
    Scale = 1,
    DrumPresence = 2,
    Percussion = 3,
    DrumStrokes = 4,
    DrumRoles = 5,
    Kit = 6,
    MelodyAnswer = 7,
    MelodyLeading = 8,
    MelodyImprovisation = 9,
    RegisterFreedom = 10,
    BassImprovisation = 11,
    DrumBindings = 12,
    DrumFeels = 13,
    HarmonicRhythm = 14,
    Length = 15,
    Arrangement = 16,
    CounterLeading = 17,
    CounterImprovisation = 18,
    LineScale = 19,
    TimeFeel = 20,
    Unconventionality = 21,
    Feel = 22,
    CadenceRaise = 23,
    Riff = 24,
    RiffLeading = 25,
    RiffImprovisation = 26,
    Arpeggio = 27,
    RiffLineScale = 28,
    RhythmArpeggio = 29,
    Drums = 30,
    ChordScales = 31,
    DominantChords = 32,
    Loop = 33,
    Hook = 34,
    PowerChords = 35,
    Chugs = 36,
    Turnaround = 37,
    PassingChords = 38,
    Planing = 39,
    OctaveBass = 40,
    ChordOwnScales = 41,
    Vamp = 42,
    HeldHome = 44,
    Breakdown = 45,
    AlternatingBass = 46,
    Drone = 47,
    ChordPool = 48,
    Home = 49,
    Progression = 50,
    SectionState = 51,
    BassLeading = 52,
    BarStates = 53,
    PhraseScheme = 54,
    MelodyBusyness = 55,
    PitchedTracks = 56,
    DrumTracks = 57,
    PlaningModes = 58,
    Mediants = 59,
    SectionPool = 60,
    ArpeggioOrder = 61,
    Form = 62,
    CalmArpeggio = 63,
    Boogie = 64,
    RiffHook = 65,
    TwinLead = 66,
    SungEighths = 67,
    MinorMediants = 68,
    MelodyRhythms = 70,
    VerseOverRiff = 71,
    NamedProgression = 72,
    HookMoves = 73,
    KitCompanion = 74,
    DeceptiveCadence = 75,
    CadentialSixFour = 76,
    TripletFlow = 77,
    Course = 78
}

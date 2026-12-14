using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     The notes of the tracks of a section, bar by bar. A section's pattern gives every track its bars, each
///     picked from the seeded bar patterns of its scheme's letters, so bars come back; a bar pattern has its own rhythm and its notes' state,
///     and takes the chord of the bar it plays in.
/// </summary>
internal sealed class PatternGenerator
{

    // the key an answer's bar derives its fresh rhythm's seed from its bar pattern's by, apart from the appearances' numbers,
    // which a later appearance redraws its bars by
    private const int AnswerRhythmKey = -1;

    private static readonly Func<IGenerationContext, double> ArticulationOffset = Generators.SplineValue();

    private readonly IGenerationContext _context;
    private readonly ImmutableSortedDictionary<int, IInstrumentTrack> _trackDefinitions;

    // the rhythm of a bar pattern, by its resolved settings, which many bar patterns share
    private readonly Func<StateMap, DyadicRankThresholdPattern> _rhythmPatternGenerator;

    private readonly Meter _meter;
    private readonly Genre _genre;

    /// <param name="meter">The meter the bars it makes are in, its section's.</param>
    /// <param name="genre">The genre whose pool of the feels a bar's change keeps to.</param>
    public PatternGenerator(IGenerationContext context, ImmutableSortedDictionary<int, IInstrumentTrack> trackDefinitions, Meter meter, Genre genre)
    {
        _meter = meter;
        _genre = genre;
        _context = context;
        _trackDefinitions = trackDefinitions;
        _rhythmPatternGenerator = ((Func<StateMap, DyadicRankThresholdPattern>)GenerateRhythmPattern)
            .CacheGeneratedValues()
            .MapInput((StateMap stateMap) => ResolveRhythm(stateMap));
    }

    /// <summary>
    ///     The bars of the tracks' pattern in a section, as the section's phrase scheme has them: a set of seeds is
    ///     drawn for every letter of the scheme, one seed per track, and every bar takes its letter's, so the tracks
    ///     change their patterns together and bars come back where the scheme repeats them.
    /// </summary>
    /// <param name="trackStateMaps">Every track's state in the section.</param>
    /// <param name="barDrums">How the drums play the bars of a letter: the bars a track sits out, keeping its state there with no notes, and the strokes it changes to.</param>
    /// <param name="barStateTimelineMap">The state that changes by bar, such as the chord, along the pattern.</param>
    /// <param name="context">The section's random sequence.</param>
    /// <param name="take">A track's bar pattern's seed as a take of its letter has it (<see cref="DrawSeeds" />).</param>
    public GeneratedBars GenerateBars(
        IGenerationContext context,
        int sectionId,
        ImmutableDictionary<int, StateMap> trackStateMaps,
        BarDrums barDrums,
        ImmutableDictionary<int, Doubling> doubles,
        ImmutableDictionary<int, int> feelLeads,
        StateTimelineMap barStateTimelineMap,
        SectionRhythm sectionRhythm,
        Func<int, int, ulong, ulong> take
    )
    {
        var seeds = DrawSeeds(context, trackStateMaps.Keys, sectionRhythm.Scheme, take);
        return BuildBars(seeds, sectionId, trackStateMaps, barDrums, doubles, feelLeads, barStateTimelineMap, sectionRhythm, null, []);
    }

    /// <summary>
    ///     The seeds of the tracks' bar patterns, a set for every letter of the scheme, one seed per track, each derived
    ///     by its track and letter from a single draw, so that a track's are the same whichever others play; each as a take
    ///     of its letter has it, drawn again from a seed of the take's own (<see cref="SongTakes.ApplyLetter" />).
    /// </summary>
    /// <param name="take">A track's bar pattern's seed, by the track, the letter and the seed derived, as a take of the letter has it.</param>
    public static ImmutableArray<ImmutableDictionary<int, ulong>> DrawSeeds(IGenerationContext context, IEnumerable<int> trackNumbers, PhraseScheme scheme,
        Func<int, int, ulong, ulong> take)
    {
        var (seed, tracks) = (context.GenerateSeed(), trackNumbers.ToArray());
        return [..Enumerable.Range(0, scheme.PatternCount).Select(letter => tracks.ToImmutableDictionary(x => x, x => take(x, letter, Seeds.Derive(Seeds.Derive(seed, x), letter))))];
    }

    /// <summary>
    ///     The bars of <see cref="GenerateBars" />, of the seeds given (<see cref="DrawSeeds" />), a bar with a rhythm
    ///     key drawing its rhythm afresh by it, as an answer's does by its own.
    /// </summary>
    /// <param name="rhythmKeys">Every bar's key to draw its rhythm afresh by, 0 for none; none for no bar.</param>
    /// <param name="feelLeads">The tracks that play on another's feel, its tuplet, and the tracks whose feel they play on.</param>
    public GeneratedBars BuildBars(
        ImmutableArray<ImmutableDictionary<int, ulong>> trackSeedMaps,
        int sectionId,
        ImmutableDictionary<int, StateMap> trackStateMaps,
        BarDrums barDrums,
        ImmutableDictionary<int, Doubling> doubles,
        ImmutableDictionary<int, int> feelLeads,
        StateTimelineMap barStateTimelineMap,
        SectionRhythm sectionRhythm,
        MelodyAnswer? answer,
        ImmutableArray<long> rhythmKeys
    )
    {
        // a bar pattern's own layer, drawn for every track and bar; no chord root offset here: every track plays the
        // progression's chord, and a track leaves it only by moving its root from note to note
        // a drum's held as its role holds its groove
        Func<IGenerationContext, StateMap> BarPatternLayer(RhythmLayer layer) => new StateMapBuilder(Layers.BarPattern, perTrack: true)
            .AddRhythmLayer(layer)
            .AddNoteWalkLayer()
            .Add(StateKinds.Velocity, VelocityLayers.CreateGenerator(VelocityLayers.BarPattern * VelocityLayers.SpreadOf(_genre)))
            .AddNoteDurationLayer()
            .ToStateMapGenerator();
        var barPatternLayer = sectionRhythm.Unconventionality.Lean(RhythmLayers.BarPattern);
        var barPatternLayerGenerators = trackStateMaps.ToDictionary(
            x => x.Key,
            x => _trackDefinitions[x.Key].Role == TrackRole.Drum ? BarPatternLayer(DrumRoles.Hold(barPatternLayer, DrumRoles.Of(x.Value))) : BarPatternLayer(barPatternLayer)
        );

        // the phrase's scheme over every phrase of the pattern
        var scheme = sectionRhythm.Scheme.Across(_meter.Phrases);
        var feels = new List<BarFeel>();
        // the question's letters, and the answer's, the same again
        var letters = answer is null ? scheme.Letters : [..scheme.Letters, ..scheme.Letters];
        var timeline = letters
            .Select((letter, barIndex) =>
                {
                    var patternBar = barIndex % scheme.Letters.Length;
                    var inAnswer = answer is not null && LinePattern.Answers(barIndex, _meter);
                    var redrawsRhythm = inAnswer && answer!.RedrawsRhythm[barIndex % _meter.PhraseBars];
                    var rhythmKey = rhythmKeys.IsDefaultOrEmpty ? 0 : rhythmKeys[barIndex];
                    var phraseEnd = inAnswer ? answer!.PhraseEnd : null;
                    // a drum that doubles or accents a lead plays its lead's bar patterns, and one that plays a figure of its
                    // own on the lead's feel its own; a track that plays on another's feel makes its bar after that one's
                    // and a letter that borrows another's rhythm plays that one's rhythm with its own notes
                    var (seeds, rhythmSeeds) = (trackSeedMaps[letter], trackSeedMaps[scheme.RhythmOf(letter)]);
                    var barFeels = new List<BarFeel>();
                    var bars = new Dictionary<int, EventStateTimelineMap<StateMap>>();
                    // the leads first, then the drums on their feel, then those doubling them, which keep to their beats
                    foreach (var x in seeds.OrderBy(x => doubles.TryGetValue(x.Key, out var bound) && bound.Binding != DrumBinding.Figure ? 2 : feelLeads.ContainsKey(x.Key) ? 1 : 0))
                    {
                        // and its lead's bar pattern layer, held as the lead's role holds it
                        var patternOf = doubles.TryGetValue(x.Key, out var doubling) && doubling.Binding != DrumBinding.Figure ? doubling.Lead : x.Key;
                        bars[x.Key] = GenerateBar(
                                x.Key,
                                rhythmSeeds[patternOf],
                                seeds[patternOf],
                                trackStateMaps[x.Key],
                                barStateTimelineMap,
                                sectionId,
                                barIndex,
                                barPatternLayerGenerators[patternOf],
                                scheme.IsVaried[patternBar],
                                redrawsRhythm,
                                rhythmKey,
                                phraseEnd,
                                barDrums.Resting.Contains((x.Key, letter)),
                                barDrums.Strokes.TryGetValue((x.Key, letter), out var stroke) ? stroke : null,
                                sectionRhythm.Scheme,
                                sectionRhythm.Energy,
                                doubles.GetValueOrDefault(x.Key),
                                patternOf != x.Key ? bars[patternOf].EventTimeline.Select(n => Math.Round(n.Position, 6)).ToHashSet() : null,
                                feelLeads.TryGetValue(x.Key, out var feelLead) ? barFeels.Single(feel => feel.Track == feelLead).Rhythm : null,
                                barFeels,
                                sectionRhythm.Facets[Facet.Feel]
                            );
                    }

                    feels.AddRange(seeds.Select(x => barFeels.Single(feel => feel.Track == x.Key)));
                    var trackNotePatterns = seeds.Select(x => new KeyValuePair<int, EventStateTimelineMap<StateMap>>(x.Key, bars[x.Key]));
                    return TrackEventStateTimelineMap.Create(_meter.BarDuration, trackNotePatterns, StateTimelineMap.Create(_meter.BarDuration));
                }
            )
            .Unroll();
        return new GeneratedBars(timeline, [..feels]);
    }

    /// <summary>Whether a drum that accents its lead plays the lead's beat at the place given, as the bar pattern's seed has it.</summary>
    private static bool IsAccented(ulong seed, int trackNumber, double position, double share) =>
        new GenerationContext(Seeds.Derive(Seeds.Derive(seed, trackNumber), (long)Math.Round(position * SongMap.PlacesPerBeat))).TestProbability(share);

    // the state that makes a track's feel, the tuplet its cycles play in, which its grouping follows
    private static readonly IStateKind FeelKind = CompositionStateKinds.Rhythm.Feel;

    // the stream of a bar's change of feel, derived from its bar pattern's seed apart from the pattern's own (0 to 3)
    private const int FeelStream = 100;

    /// <summary>The seed of a bar's rhythm: its bar pattern's, drawn afresh for an answer, and again by its own key.</summary>
    private static ulong GetRhythmSeed(ulong seed, bool redrawsRhythm, long rhythmKey)
    {
        var answered = redrawsRhythm ? Seeds.Derive(seed, AnswerRhythmKey) : seed;
        return rhythmKey == 0 ? answered : Seeds.Derive(answered, rhythmKey);
    }

    /// <summary>A track's bar: its bar pattern's state over the track's, and the notes of its rhythm.</summary>
    /// <param name="seed">The seed of the bar pattern's rhythm and settings.</param>
    /// <param name="valueSeed">The seed of its notes, its own where its letter borrows another's rhythm.</param>
    private EventStateTimelineMap<StateMap> GenerateBar(
        int trackNumber,
        ulong seed,
        ulong valueSeed,
        StateMap trackStateMap,
        StateTimelineMap barStateTimelineMap,
        int sectionId,
        int barIndex,
        Func<IGenerationContext, StateMap> barPatternLayerGenerator,
        bool isVaried,
        bool redrawsRhythm,
        long rhythmKey,
        int? phraseEnd,
        bool isResting,
        int? stroke,
        PhraseScheme scheme,
        Tilt energy,
        Doubling? doubling,
        IReadOnlySet<double>? leadOnsets,
        StateMap? leadFeel,
        List<BarFeel> feels,
        double feelUnconventionality
    )
    {
        var patternSeeds = CreatePatternSeeds(seed);
        var trackGenerationContext = _context.CreateContext(patternSeeds.TrackState);
        // an answer's bar that draws its rhythm afresh plays its bar pattern's settings on another rhythm
        var builder = new StateMapBuilder(Layers.BarPattern, perTrack: true)
            .Add(barPatternLayerGenerator)
            .Add(CompositionStateKinds.Rhythm.Seed, GetRhythmSeed(patternSeeds.Rhythm, redrawsRhythm, rhythmKey))
            .Add(CompositionStateKinds.ValueSeed, valueSeed);
        // a varied repeat plays its bar pattern with its cycles drawn afresh more often: it starts as the first did
        if (isVaried)
            builder.Add(CompositionStateKinds.Rhythm.Variation, PhraseSchemes.VariedRepeatVariation);
        // a drum's stroke, where the bar changes it from its section's
        if (stroke is { } barStroke)
            builder.Add(DrumStrokes.At(StateDepths.BarPattern, barStroke));
        var stateMap = builder
            .ToStateMap(trackGenerationContext)
            .MergeWith(trackStateMap);
        // the bar's change of the feel it comes to, now and then, a passage in another feel, from a sequence of its own
        // by the bar pattern's seed, so that a drum playing its lead's bar patterns changes as its lead does; among the
        // part's own feels where the genre names them, the song's otherwise; none for a pinned part, which plays its figure
        // every bar alike, the song's and its section's feel but no bar's of its own
        var pinned = trackStateMap.GetStateValue(CompositionStateKinds.Pinned) > 0;
        var part = _trackDefinitions[trackNumber].Role == TrackRole.Drum ? DrumRoles.PartOf(DrumRoles.Of(stateMap)) : GenreRhythm.PartOf(_trackDefinitions[trackNumber].Role);
        var feelPool = part is { } own && _genre.Names(GenreChoices.PartFeels[own]) ? GenreChoices.PartFeels[own] : GenreChoices.Feel;
        if (!pinned && Feels.DrawChange(new GenerationContext(Seeds.Derive(seed, FeelStream)), Feels.Of(stateMap), Feels.BarChange, feelUnconventionality, _genre, feelPool) is { } barFeel)
            stateMap = stateMap.MergeWith(Feels.At(StateDepths.BarPattern, barFeel));
        // a melody's bar sung in triplets, a rapper's flow, its notes three to a beat in place of the cycle and the feel it came to
        if (_trackDefinitions[trackNumber].Role == TrackRole.Melody && stateMap.GetStateValue(CompositionStateKinds.LineTripletBar) == barIndex % _meter.PatternBarCount + 1)
            stateMap = stateMap.Except(MelodyLayers.TripletKinds).MergeWith(MelodyLayers.TripletRhythm);
        // a pinned part, a drum or a pitched one, plays its rhythm as its song gives it, every layer's moves of it let go of
        if (pinned)
            stateMap = stateMap.Except(DrumRoles.PinnedKinds).MergeWith(_trackDefinitions[trackNumber].StateMap.Subset(DrumRoles.PinnedKinds));
        // a track on another's feel plays its tuplet, all its layers' steps of it in place of its own
        if (leadFeel is not null)
            stateMap = stateMap.Except([FeelKind]).MergeWith(leadFeel.Subset([FeelKind]));
        // an answer's bar is recorded at its place in the pattern, as its question's is
        StateTrace.Record(TracePoints.BarPattern, trackNumber, sectionId, barIndex % _meter.PatternBarCount, stateMap, phrase: scheme.ToString(), value: scheme);

        // the bar's place in the pattern, whose state an answer's bar plays over as its question's does
        var patternBar = barIndex % _meter.PatternBarCount;
        var notes = isResting
            ? EventTimeline.Create<StateMap>(_meter.BarDuration)
            : GenerateNotes(stateMap, barStateTimelineMap, patternBar * _meter.BarDuration, trackNumber, sectionId, patternBar, energy).GeneratedTimeline;
        // a drum bound to a lead plays its strong beats, those the lead plays in the bar where it plays the lead's rhythm,
        // and one that accents it a share of them, the same ones wherever its bar pattern plays, by a draw keyed by the drum
        // and the beat's place, and the last of them where the draw picks none, as a tambourine on the snare's 4, so that a
        // bar a plain section plays over and over is not silent
        if (doubling is not null)
        {
            var strong = notes.Where(x => x.Value.GetStateValue(CompositionStateKinds.BeatRank) <= doubling.MaxRank && (leadOnsets?.Contains(Math.Round(x.Position, 6)) ?? true)).ToArray();
            var played = doubling.Binding != DrumBinding.Accent ? strong : strong.Where(x => IsAccented(seed, trackNumber, x.Position, DrumKitGenerator.AccentShare)).ToArray();
            notes = EventTimeline.Create(notes.Duration, played.Length > 0 || strong.Length == 0 ? played : [strong[^1]]);
        }
        // a bass bar that leads into the next chord plays a note in its last beat, for its approach to play on
        if (_trackDefinitions[trackNumber].Role == TrackRole.Bass)
            notes = LeadIn(notes, stateMap, barStateTimelineMap, barIndex, _rhythmPatternGenerator(stateMap).MaxRank, _meter);
        // a melody's phrase ends where its bar has it, or where its answer does
        var barEnd = barStateTimelineMap.GetEffectiveStateMapAt(patternBar * _meter.BarDuration).GetStateValue(CompositionStateKinds.MelodyPhraseEnd);
        if (_trackDefinitions[trackNumber].Role == TrackRole.Melody)
            notes = LinePattern.EndPhrase(notes, patternBar == _meter.PatternBarCount - 1 && phraseEnd is { } answerEnd ? answerEnd : barEnd, _meter.BarDuration);
        feels.Add(new BarFeel(trackNumber, barIndex, stateMap, notes.Count));
        return notes.ToEventStateTimelineMap(stateMap.OfScope(StateScope.Render));
    }

    /// <summary>
    ///     The notes of a bar pattern: one on every beat its rhythm plays, each with its offsets walked on from the note
    ///     before, its velocity accented by how strong its beat is, and the chord of the bar at its position.
    /// </summary>
    /// <param name="barStateTimelineMap">The state along the pattern, in which this bar starts at patternStart.</param>
    private DyadicRankItemPattern<StateMap> GenerateNotes(
        StateMap stateMap,
        StateTimelineMap barStateTimelineMap,
        double patternStart,
        int trackNumber,
        int sectionId,
        int barIndex,
        Tilt energy
    )
    {
        var rhythmPattern = _rhythmPatternGenerator(stateMap);

        var patternSeeds = CreatePatternSeeds(stateMap.GetStateValue(CompositionStateKinds.ValueSeed));
        var changingContext = _context.CreateContext(patternSeeds.StateChanges);
        // a beat's settings for every beat of the bar, a bar of seven or of three as long as it is
        var changingStateTimelineMap = Generators.SequentialTimeline(CreateBeatLayerGenerator(stateMap), 1, (int)Math.Ceiling(_meter.BarDuration - 1e-9))(changingContext)
            .ToStateTimelineMap();

        var articulationOffsetGenerator = changingStateTimelineMap.ToIncrementalGenerator(
            CompositionStateKinds.IncrementalArticulationOffset,
            ArticulationOffset
        );

        // a line's notes draw where they mean to go, by its profile
        var line = _trackDefinitions[trackNumber].Role switch
        {
            TrackRole.Melody => new LinePattern(stateMap, MelodyLayers.Line),
            TrackRole.Bass => new LinePattern(stateMap, BassLeadingLayers.Line),
            TrackRole.CounterMelody => new LinePattern(stateMap, CounterLayers.Line),
            TrackRole.Riff => new LinePattern(stateMap, RiffLayers.Line),
            _ => null
        };
        // a drum that strikes may accent a note with another of its sounds
        var soundOdds = DrumSounds.OddsOf(_genre, GenreChoices.DrumSounds);
        var accentSounds = _trackDefinitions[trackNumber] is PercussionInstrumentTrack drum && drum.Sounds.Any(x => x.Accent > 0) ? drum.Sounds : [];
        var dynamics = stateMap.GetStateValue(CompositionStateKinds.NoteDynamics);
        var resolved = ResolvedRhythm.Of(stateMap);
        var accent = BeatAccent.StateOf(VelocityLayers.Note * dynamics, rhythmPattern.MaxRank, resolved.Period, resolved.Phase);
        // a note's values, which a note of a repeated cycle takes from the note it repeats
        var noteValuesGenerator = (IGenerationContext innerContext, double position, KeptBeat beat) =>
        {
            var rank = beat.Rank;
            var builder = new StateMapBuilder("Note", perTrack: true)
                .Add(StateKinds.ArticulationOffset, articulationOffsetGenerator(innerContext, position))
                .Add(StateKinds.Velocity, BeatAccent.CreateVariationGenerator(dynamics, VelocityLayers.SpreadOf(_genre)).Then(x => x * VelocityLayers.Note))
                .AddNoteDurationLayer()
                .Add(CompositionStateKinds.BeatRank, rank)
                .Add(accent);
            line?.AddNoteState(builder, beat);
            if (!accentSounds.IsEmpty)
                builder.Add(context => DrumAccents.Draw(context, accentSounds, rank, energy, soundOdds));
            return builder.ToStateMap(innerContext);
        };

        // and the chord at its own position
        return DyadicRankItemPattern<StateMap>.Create(
            _context,
            rhythmPattern,
            innerContext => (position, beat) => noteValuesGenerator(innerContext, position, beat),
            patternSeeds.NoteValues,
            (position, _, values) => values.MergeWith(GetChord(stateMap, barStateTimelineMap, patternStart, position, trackNumber, sectionId, barIndex))
        );
    }

    /// <summary>
    ///     A bass bar's notes with one in the meter's pulse before every change of chord in it or at its end, where the chord
    ///     before leads into the next (<see cref="StateKinds.ChordApproach" />) and none starts there: the note sounding
    ///     there played again, over the chord at its place and on the rhythm's weakest beat, as lightly as a note there,
    ///     so that the approach has a note to play on; marked as a pickup, which stays only where the chord does change,
    ///     as the song put together knows, the next section's chord too (<see cref="LinePattern.Place" />).
    /// </summary>
    /// <param name="maxRank">The weakest rank of the bar's rhythm.</param>
    /// <param name="meter">The meter the bar is in.</param>
    internal static EventTimeline<StateMap> LeadIn(
        EventTimeline<StateMap> notes,
        StateMap stateMap,
        StateTimelineMap barStateTimelineMap,
        int barIndex,
        int maxRank,
        Meter meter
    )
    {
        var patternBar = barIndex % meter.PatternBarCount;
        var start = patternBar * meter.BarDuration;
        var end = start + meter.BarDuration;
        // the changes of chord in the bar, and at its end where the next bar starts a chord or the pattern starts again
        var patternChanges = barStateTimelineMap.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).ToArray();
        var changes = patternChanges
            .Where(x => x > start + 1e-9 && x < end - 1e-9)
            .Append(end)
            .Where(x => x >= meter.PatternDuration - 1e-9 || patternChanges.Any(c => Math.Abs(c - x) < 1e-9))
            .Select(x => x - start);

        var led = notes.ToList();
        foreach (var change in changes)
        {
            // on the meter's pulse before the change
            var pickup = meter.Pulses.Last(x => x < change - 1e-9);
            var before = led.Where(x => x.Position < pickup - 1e-9).ToArray();
            if (barStateTimelineMap.GetEffectiveStateMapAt(start + pickup).GetStateValue(StateKinds.ChordApproach) == 0
                || before.Length == 0
                || led.Any(x => x.IsWithin(pickup, change)))
                continue;

            var chord = PickChord(stateMap, barStateTimelineMap.GetEffectiveStateMapAt(start + pickup));
            var note = BeatAccent.Restrike(before[^1].Value.OnShapeOf(chord), maxRank, maxRank)
                .With(CompositionStateKinds.LinePickup, 1);
            led.Add(note.ToTimelineItem(pickup));
            led.Sort((x, y) => x.Position.CompareTo(y.Position));
        }

        return led.Count == notes.Count ? notes : EventTimeline.Create(notes.Duration, led);
    }

    /// <summary>
    ///     The chord at a note, as the state Render reads: the bar's own chord if it has a role in the phrase, and the
    ///     chord pool's pick otherwise. The chord can change within the pattern, so each note takes it at its position.
    /// </summary>
    private static StateMap GetChord(
        StateMap stateMap,
        StateTimelineMap barStateTimelineMap,
        double patternStart,
        double position,
        int trackNumber,
        int sectionId,
        int barIndex
    )
    {
        var barStateMap = barStateTimelineMap.GetEffectiveStateMapAt(patternStart + position);
        // the chord at the note: its shape from the pool and index, and its root from the section's home and the
        // progression
        if (StateTrace.IsRunning)
            StateTrace.Record(
                TracePoints.Chord,
                trackNumber,
                sectionId,
                barIndex,
                stateMap
                    .Subset([CompositionStateKinds.ChordPool.Collection, CompositionStateKinds.ChordPool.Index, StateKinds.ChordRoot])
                    .MergeWith(
                        barStateMap.Subset([CompositionStateKinds.ChordPool.Index, StateKinds.ChordRoot, CompositionStateKinds.RoleChord])
                    ),
                position
            );

        return PickChord(stateMap, barStateMap);
    }

    /// <summary>The chord at a position, from the bar's state there, as <see cref="GetChord" /> has it, unrecorded.</summary>
    internal static StateMap PickChord(StateMap stateMap, StateMap barStateMap)
    {
        var chord = ChordOf(stateMap.MergeWith(barStateMap.Subset([CompositionStateKinds.ChordPool.Index, CompositionStateKinds.RoleChord])));
        return StateMap.FromStates(
            [
                StateKinds.ChordNotePitchOffsets.CreateState(chord.Heights),
                StateKinds.ChordVoicingFixed.CreateState(chord.IsVoicingFixed ? 1 : 0),
                StateKinds.ChordRootless.CreateState(chord.IsRootless ? 1 : 0)
            ]
        );
    }

    /// <summary>The chord a state plays: its part's own where its role has one, else the one its pool picks.</summary>
    internal static Chord ChordOf(StateMap stateMap) =>
        stateMap.GetStateValue(CompositionStateKinds.RoleChord) is { IsEmpty: false } role ? role[0] : CompositionStateKinds.ChordPool.Pick(stateMap);

    /// <summary>The state of the walk that changes by beat along a bar pattern, over the pattern's own.</summary>
    private static Func<IGenerationContext, StateMap> CreateBeatLayerGenerator(StateMap stateMap)
    {
        return new StateMapBuilder("Beat", perTrack: true)
            .AddNoteWalkLayer()
            .Add(
                stateMap.Subset(
                    [..CompositionStateKinds.IncrementalArticulationOffset.GetAll()]
                )
            )
            .ToStateMapGenerator();
    }

    /// <summary>The rhythm of a bar pattern, by its resolved settings: its period, phase, ranks and seed.</summary>
    private DyadicRankThresholdPattern GenerateRhythmPattern(StateMap stateMap)
    {
        var period = stateMap.GetStateValue(CompositionStateKinds.Rhythm.Period.Value) * Meter.ReferenceBar;
        var phase = stateMap.GetStateValue(CompositionStateKinds.Rhythm.Phase.Value) * Meter.ReferenceBar;
        var maxRank = stateMap.GetStateValue(CompositionStateKinds.Rhythm.MaxRank);
        var seed = stateMap.GetStateValue(CompositionStateKinds.Rhythm.Seed);
        var rankOffset = stateMap.GetStateValue(CompositionStateKinds.Rhythm.RankOffset);
        var fullness = stateMap.GetStateValue(CompositionStateKinds.Rhythm.Fullness);
        var variation = stateMap.GetStateValue(CompositionStateKinds.Rhythm.Variation);

        return DyadicRankThresholdPattern.Create(
            _context,
            seed,
            WeightUtil.CreateGeometricRankWeightFunc(rankOffset, fullness),
            new DyadicTimelineDescriptor(_meter.BarDuration, _meter.GetCycles(period, phase), maxRank),
            variation
        );
    }

    /// <summary>
    ///     The rhythm settings of a bar pattern, which its layers added up, folded into their ranges and turned into a
    ///     period and a phase: values alone, which draw nothing, the song's sequence being every section's and track's.
    /// </summary>
    private static StateMap ResolveRhythm(StateMap stateMap)
    {
        var rhythm = ResolvedRhythm.Of(stateMap);
        return new StateMapBuilder("Resolved rhythm", perTrack: true)
            .Add(CompositionStateKinds.Rhythm.Fullness, rhythm.Fullness)
            .Add(CompositionStateKinds.Rhythm.Variation, rhythm.Variation)
            .Add(CompositionStateKinds.Rhythm.Period.Value, rhythm.PeriodValue)
            .Add(CompositionStateKinds.Rhythm.Phase.Value, rhythm.PhaseValue)
            .Add(CompositionStateKinds.Rhythm.MaxRank, rhythm.MaxRank)
            .Add(CompositionStateKinds.Rhythm.RankOffset, rhythm.RankOffset)
            .Add(stateMap.GetState(CompositionStateKinds.Rhythm.Seed))
            .ToStateMap();
    }

    /// <summary>The seeds of the random sequences that make up one pattern of a track.</summary>
    internal static PatternSeeds CreatePatternSeeds(ulong seed)
    {
        return new PatternSeeds(
            Seeds.Derive(seed, 0),
            Seeds.Derive(seed, 1),
            Seeds.Derive(seed, 2),
            Seeds.Derive(seed, 3)
        );
    }
}

/// <summary>The bars of the tracks' patterns in a section, and the feel every track's bar plays in.</summary>
internal sealed record GeneratedBars(TrackEventStateTimelineMap<StateMap> Timeline, ImmutableArray<BarFeel> Feels);

/// <summary>The feel of a track's bar: the state its rhythm is resolved from, and how many notes it has.</summary>
/// <param name="Bar">The bar of the section's pattern.</param>
internal readonly record struct BarFeel(int Track, int Bar, StateMap Rhythm, int NoteCount);

/// <summary>
///     A bar pattern's rhythm settings, which its layers added up, folded into their ranges; its period and phase in
///     bars.
/// </summary>
internal readonly record struct ResolvedRhythm(
    double PeriodValue,
    double PhaseValue,
    int MaxRank,
    int Feel,
    double Fullness,
    double Variation,
    int RankOffset = 0
)
{
    /// <summary>The finest rank a bar pattern plays down to.</summary>
    public const int MaxRankLimit = 2;

    /// <summary>The grid a bar pattern's notes fall on, in beats: 16ths, or a tuplet's where the period divides the beat by one.</summary>
    public const double Grid = 0.25;

    /// <summary>
    ///     Whether a cycle groups the grid's steps by a number that is no power of two, such as the dotted 8th's three
    ///     16ths: its notes fall on the grid, but its halves would not, and it fits the bar only by being cut off.
    /// </summary>
    /// <param name="period">The cycle, in beats.</param>
    public static bool IsGrouped(double period)
    {
        var steps = period / Grid;
        var whole = Math.Round(steps);
        return Math.Abs(steps - whole) < 1e-9 && whole > 0 && Math.Abs(Math.Log2(whole) - Math.Round(Math.Log2(whole))) > 1e-9;
    }

    /// <summary>
    ///     How many parts a cycle splits into first, before every part halves (<see cref="RhythmCycle.Split" />):
    ///     a grouped one by the odd number it groups the grid's steps by, a dotted 8th into its three 16ths and a dotted
    ///     quarter into its three 8ths, its first strong and the others weak, as a group of three is felt; any other in two.
    /// </summary>
    /// <param name="period">The cycle, in beats.</param>
    public static int SplitOf(double period)
    {
        if (!IsGrouped(period))
            return 2;

        var steps = (int)Math.Round(period / Grid);
        while (steps % 2 == 0)
            steps /= 2;
        return steps;
    }

    /// <summary>
    ///     The finest rank a cycle plays on the grid: a grouped one its split into parts (<see cref="SplitOf" />), and then
    ///     as far as the parts halve into whole steps of it, as a dotted 8th's 16ths do not and a dotted quarter's 8ths do
    ///     once; any other down to <see cref="MaxRankLimit" />.
    /// </summary>
    /// <param name="period">The cycle, in beats.</param>
    public static int GridRankLimit(double period)
    {
        if (!IsGrouped(period))
            return MaxRankLimit;

        var part = (int)Math.Round(period / Grid) / SplitOf(period);
        var rank = 1;
        while (rank < MaxRankLimit && part % 2 == 0)
        {
            part /= 2;
            rank++;
        }

        return rank;
    }

    /// <summary>
    ///     The finest rank of a cycle whose notes are no shorter than a note: its first split's parts (<see cref="SplitOf" />)
    ///     halving as far as they stay as long, the cycle alone where even they are shorter.
    /// </summary>
    /// <param name="period">The cycle, in beats.</param>
    /// <param name="note">The shortest note, in beats.</param>
    public static int NoteRankLimit(double period, double note) =>
        period / SplitOf(period) < note - 1e-9 ? 0 : (int)Math.Floor(Math.Log2(period / SplitOf(period) / note) + 1e-9) + 1;

    /// <summary>A straight rhythm of a beat, down to 16ths, for a section whose drums play nothing.</summary>
    public static StateMap DefaultState { get; } = StateMap.FromStates(
        [
            CompositionStateKinds.Rhythm.Period.Power.CreateState(-2),
            CompositionStateKinds.Rhythm.MaxRank.CreateState(MaxRankLimit),
            CompositionStateKinds.Rhythm.Fullness.CreateState(RhythmSettings.Fullness),
            CompositionStateKinds.Rhythm.Variation.CreateState(RhythmSettings.Variation)
        ]
    );

    /// <summary>The period in beats.</summary>
    public double Period => PeriodValue * Meter.ReferenceBar;

    /// <summary>The phase in beats.</summary>
    public double Phase => PhaseValue * Meter.ReferenceBar;

    /// <param name="minNote">
    ///     The shortest note, in beats, which sets the finest rank the rhythm folds into, as a fill's does; none for a
    ///     bar pattern's, which folds into <see cref="MaxRankLimit" />.
    /// </param>
    public static ResolvedRhythm Of(StateMap stateMap, double? minNote = null)
    {
        // a cycle kept under the longest by its limit, a step shorter while its feel stretches it past it
        var longest = 1 - Math.Max(0, stateMap.GetStateValue(CompositionStateKinds.Rhythm.Period.Limit));
        var periodPower = (stateMap.GetStateValue(CompositionStateKinds.Rhythm.Period.Power) + stateMap.GetStateValue(CompositionStateKinds.TimeStep))
            .BounceInBounds(-2, longest);
        var feel = Feels.Of(stateMap);
        var periodValue = Math.Pow(2, periodPower) * feel.ToRhythmPeriodValue();
        while (periodValue > Math.Pow(2, longest) + 1e-9 && periodPower > -2)
            periodValue = Math.Pow(2, --periodPower) * feel.ToRhythmPeriodValue();

        // a bar pattern's to its limit, and a fill's as fine as its shortest note; a grouped cycle's no finer than the grid
        var maxRankLimit = minNote is { } note
            ? NoteRankLimit(periodValue * Meter.ReferenceBar, note)
            : MaxRankLimit;
        if (IsGrouped(periodValue * Meter.ReferenceBar))
            maxRankLimit = Math.Min(maxRankLimit, GridRankLimit(periodValue * Meter.ReferenceBar));
        // and no finer than the part's shortest note, where it keeps to one
        if (stateMap.GetStateValue(CompositionStateKinds.ShortestNote) is > 0 and var shortest)
            maxRankLimit = Math.Min(maxRankLimit, NoteRankLimit(periodValue * Meter.ReferenceBar, shortest));
        var maxRank = stateMap.GetStateValue(CompositionStateKinds.Rhythm.MaxRank)
            .BounceInBounds(0, maxRankLimit);

        var phaseRank = stateMap.GetStateValue(CompositionStateKinds.Rhythm.Phase.Rank)
            .BounceInBounds(0, 2);
        var phaseRankedOffset = stateMap.GetStateValue(CompositionStateKinds.Rhythm.Phase.RankedOffset)
            .BounceInBounds(-1, 1);
        var phaseValue = DyadicRankDistribution.GetHalfOffset(phaseRank, phaseRankedOffset) * periodValue;

        // fullness and variation keep to their ranges; the song sets where they start
        var fullness = Math.Clamp(stateMap.GetStateValue(CompositionStateKinds.Rhythm.Fullness), RhythmSettings.MinFullness, 1);
        var variation = Math.Clamp(stateMap.GetStateValue(CompositionStateKinds.Rhythm.Variation), 0, 1);
        var rankOffset = stateMap.GetStateValue(CompositionStateKinds.Rhythm.RankOffset).BounceInBounds(0, maxRank);
        return new ResolvedRhythm(periodValue, phaseValue, maxRank, feel, fullness, variation, rankOffset);
    }
}

/// <param name="TrackState">The state a track draws for the pattern, such as its rhythm and offsets.</param>
/// <param name="Rhythm">Which beats of the rhythm play.</param>
/// <param name="StateChanges">How the note offsets change along the pattern.</param>
/// <param name="NoteValues">The values of the notes that play.</param>
internal readonly record struct PatternSeeds(ulong TrackState, ulong Rhythm, ulong StateChanges, ulong NoteValues);

internal static class IncrementalGenerators
{
    /// <summary>
    ///     A walk of an offset from note to note along a pattern: every note moves it on by the consecutive offset
    ///     and strays from it at random by the random offset, both scaled by the multiplier at its position; a zero
    ///     multiplier turns the offset off, which leaves the note's sound to the layers above. It remembers where
    ///     it is, so a walk is made for one pattern and its notes in order.
    /// </summary>
    public static Func<IGenerationContext, double, ImmutableArray<double>> ToIncrementalGenerator(
        this StateTimelineMap stateTimelineMap,
        CompositionStateKinds.IncrementalStateKinds stateKindGroup,
        Func<IGenerationContext, double> randomValueGenerator
    )
    {
        var currentValue = 0.0;
        return (innerContext, position) =>
        {
            var stateMap = stateTimelineMap.GetEffectiveStateMapAt(position);
            var multiplier = stateMap.GetStateValue(stateKindGroup.Multiplier);
            if (multiplier.IsEqualToByEpsilon(0))
                return [];

            var consecutiveOffset = stateMap.GetStateValue(stateKindGroup.ConsecutiveOffset) * multiplier;
            var randomOffset = stateMap.GetStateValue(stateKindGroup.RandomOffset) * multiplier;
            var randomValue = randomValueGenerator(innerContext);
            var value = currentValue + randomValue * randomOffset;
            currentValue += consecutiveOffset;
            return [value];
        };
    }
}

/// <summary>
///     A drum that doubles a lead: the lead's track, the weakest rank of its beats it plays, and how it is bound to the
///     lead; a drum that accents it plays <see cref="DrumKitGenerator.AccentShare" /> of those beats.
/// </summary>
public sealed record Doubling(int Lead, int MaxRank, DrumBinding Binding);

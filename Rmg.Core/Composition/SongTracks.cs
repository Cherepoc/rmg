using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     The tracks of a song: every part it has (<see cref="SongParts" />), the chords, the melody, the bass, the pad,
///     the counter-melody, the riff and its twin, the rhythm part and the solo part, each with an instrument of its role,
///     and the drums of the song, which share their rhythm as a group. Every track draws its own state for the whole song.
/// </summary>
internal sealed class SongTracks
{
    public const int ChordsTrack = 4;
    public const int MelodyTrack = 5;
    public const int BassTrack = 6;
    public const int PadTrack = 7;
    public const int CounterMelodyTrack = 8;
    public const int RiffTrack = 9;
    public const int RhythmTrack = 10;
    public const int RiffTwinTrack = 11;
    public const int SoloTrack = 12;

    /// <summary>How much fuller the rhythm part's rhythm is than a track's, as a comping part strums more often than the chords.</summary>
    public const double RhythmPartFullness = 0.2;

    private SongTracks(
        ImmutableSortedDictionary<int, IInstrumentTrack> definitions,
        ImmutableArray<PercussionInstrumentDefinition> songDrums,
        StateMap drumStateMap,
        double bassLeading,
        DrumSetup drumSetup
    )
    {
        Definitions = definitions;
        SongDrums = songDrums;
        DrumSetup = drumSetup;
        DrumStateMap = drumStateMap;
        BassLeading = bassLeading;
    }

    public ImmutableSortedDictionary<int, IInstrumentTrack> Definitions { get; }

    /// <summary>The song's drums of a role, by their tracks, as the song draws their roles, not a section's.</summary>
    public IEnumerable<int> DrumsOf(DrumRole role) =>
        Definitions.Where(x => x.Value is PercussionInstrumentTrack definition && DrumRoles.Of(definition.StateMap) == role).Select(x => x.Key);

    /// <summary>What the song's drums are: the drum kit, the kit with some percussion, or percussion alone.</summary>
    public DrumSetup DrumSetup { get; }

    /// <summary>The drums the song has; a section plays some of them.</summary>
    public ImmutableArray<PercussionInstrumentDefinition> SongDrums { get; }

    /// <summary>The state the song's drums share, their rhythm's and their level's.</summary>
    public StateMap DrumStateMap { get; }

    /// <summary>How much the bass leads into the chords in the song, before a section moves it.</summary>
    public double BassLeading { get; }

    /// <param name="rhythmicUnconventionality">How far the song's rhythm strays, which its tracks' layers are scaled by.</param>
    /// <param name="drumStreams">The sequence a drum's state in the song is drawn from, by its track, each drum's its own.</param>
    /// <param name="strokeStreams">The sequence a drum's stroke in the song is drawn from, by its track (<see cref="DrumStrokes" />).</param>
    /// <param name="roleStreams">The sequence a drum's role in the song is drawn from, by its track (<see cref="DrumRoles" />).</param>
    /// <param name="groupContext">The sequence the state the drums share is drawn from.</param>
    /// <param name="drumSetup">What the song's drums are (<see cref="DrumSetups" />).</param>
    /// <param name="panningContext">The sequence the pitched tracks' places from left to right are drawn from (<see cref="Panning" />).</param>
    /// <param name="partStreams">The sequence a pitched part's instrument, register and state are drawn from, each part's its own.</param>
    /// <param name="absent">The parts the song leaves out, which take no side of the band's, and its riff's twin among them or not, which the two play apart, on either side.</param>
    /// <param name="givenDrums">The drums given in place of those the song draws, which it still draws, so that the rest is as it was.</param>
    /// <param name="genre">The genre whose pools the instruments and the drums keep to, and whose rhythms and feels the parts play.</param>
    /// <param name="feelStreams">The sequence a part's own feel is drawn from, where the genre names one.</param>
    /// <param name="feel">The feel facet of the song's unconventionality, which a part's own feel is drawn by.</param>
    /// <param name="sound">The sound facet of the song's unconventionality, which a genre's pools of the instruments lean by.</param>
    public static SongTracks Create(
        IGenerationContext context,
        IGenerationContext panningContext,
        Func<TrackRole, IGenerationContext> partStreams,
        ImmutableHashSet<TrackRole> absent,
        RhythmicUnconventionality rhythmicUnconventionality,
        Func<int, IGenerationContext> drumStreams,
        Func<int, IGenerationContext> strokeStreams,
        Func<int, IGenerationContext> roleStreams,
        IGenerationContext groupContext,
        DrumSetup drumSetup,
        ImmutableArray<PercussionInstrumentDefinition>? givenDrums,
        Genre genre,
        Func<RhythmPart, IGenerationContext> feelStreams,
        double feel,
        double sound,
        ImmutableHashSet<RhythmPart> pinned
    )
    {
        // a part's level, louder or quieter by the genre's (GenreChoices.Levels), but the solo part's, which is lifted to be
        // heard over the band whatever its level (Solos)
        double Level(TrackRole role) => VelocityLayers.Level(role, genre);
        // a part's own feel over the song's, drawn once from its own sequence where the genre names it
        var partFeels = new Dictionary<RhythmPart, StateMap>();
        StateMap FeelOf(RhythmPart part) => genre.Names(GenreChoices.PartFeels[part])
            ? partFeels.TryGetValue(part, out var drawn) ? drawn
            : partFeels[part] = Feels.At(StateDepths.Track, Feels.Draw(feelStreams(part), feel, genre.Pool<int>(GenreChoices.PartFeels[part], Feels.NameOf)))
            : StateMap.Default;

        var trackRhythmLayer = rhythmicUnconventionality.Lean(RhythmLayers.Track);
        // a pinned part's own layer moving none of its rhythm (PatternGenerator)
        RhythmLayer RhythmLayerOf(TrackRole role) => GenreRhythm.PartOf(role) is { } part && pinned.Contains(part) ? RhythmLayers.Still : trackRhythmLayer;
        // an instrument's weight in the genre's pool of its role, at the sound facet
        Func<RoleInstrument, double>? Pool(TrackRole role) => InstrumentsOverTime.PoolOf(role, sound, genre);

        // every pitched part's instrument, register and state from a sequence of its own, so that a change to one leaves the
        // others as they were
        var (chordsContext, melodyContext, bassContext) = (partStreams(TrackRole.Chords), partStreams(TrackRole.Melody), partStreams(TrackRole.Bass));
        var (padContext, counterContext, riffContext) = (partStreams(TrackRole.Pad), partStreams(TrackRole.CounterMelody), partStreams(TrackRole.Riff));
        var (rhythmContext, soloContext) = (partStreams(TrackRole.Rhythm), partStreams(TrackRole.Solo));

        // every part's instrument apart from those it keeps apart from (InstrumentRoles.Apart), picked before it, but its pool's
        // favourite (InstrumentRole.Apart) and a part the song leaves out, whose instrument no one hears, drawn all the same
        var programs = new Dictionary<TrackRole, int>();
        RoleInstrument PickOf(InstrumentRole instruments, IGenerationContext context, TrackRole role)
        {
            var pool = Pool(role);
            var picked = instruments.Pick(context, sound, pool, instruments.Apart(pool, genre.Gives(GenreChoices.Instruments[role]), InstrumentRoles.Apart.GetValueOrDefault(role, []).Where(x => !absent.Contains(x)).Select(x => programs[x])));
            programs[role] = picked.Program;
            return picked;
        }

        // the melody first, as it carries the song, its pool's weights as they are, and the chords something other than it, so
        // that the two can be told apart
        var melodyInstrument = PickOf(InstrumentRoles.Melody, melodyContext, TrackRole.Melody);
        var chordsInstrument = PickOf(InstrumentRoles.Chords, chordsContext, TrackRole.Chords);
        var bassInstrument = PickOf(InstrumentRoles.Bass, bassContext, TrackRole.Bass);

        // how much the bass leads into the chords: its instrument sets where the song starts, a section moves it
        var bassLeading = bassInstrument.Leading + Generators.Spread(BassLeadingLayers.Song)(bassContext);

        var pans = Panning.Draw(
            panningContext,
            new Dictionary<int, TrackRole>
            {
                [ChordsTrack] = TrackRole.Chords, [MelodyTrack] = TrackRole.Melody, [BassTrack] = TrackRole.Bass, [PadTrack] = TrackRole.Pad,
                [CounterMelodyTrack] = TrackRole.CounterMelody, [RiffTrack] = TrackRole.Riff,
                [RhythmTrack] = TrackRole.Rhythm
            },
            absent,
            genre
        );
        var hasTwin = !absent.Contains(TrackRole.RiffTwin);
        // a riff and its twin all the way to either side, the riff on the side it drew; the twin draws no pan, so that a
        // song without it pans as it would
        var riffSide = Math.Sign(pans[RiffTrack]) is 0 ? 1 : Math.Sign(pans[RiffTrack]);
        pans = hasTwin ? pans.SetItem(RiffTrack, riffSide).Add(RiffTwinTrack, -riffSide) : pans.Add(RiffTwinTrack, -pans[RiffTrack]);

        // the pad holds chords in a sound of its own, apart from the chords', which it plays under
        var padInstrument = PickOf(InstrumentRoles.Pad, padContext, TrackRole.Pad);
        // and the counter-melody a line in a sound of its own, apart from the melody's and the chords'
        var counterInstrument = PickOf(InstrumentRoles.CounterMelody, counterContext, TrackRole.CounterMelody);
        // and the riff one of its own, apart from the melody's and the chords'
        var riffInstrument = PickOf(InstrumentRoles.Riff, riffContext, TrackRole.Riff);
        // and the rhythm part comps in a sound of its own, apart from the melody's, the chords' and the riff's, in a register of
        // its own
        var rhythmInstrument = PickOf(InstrumentRoles.Rhythm, rhythmContext, TrackRole.Rhythm);

        // and the solo part a lead of its own, apart from the melody's, which it takes over from
        var soloInstrument = PickOf(InstrumentRoles.Solo, soloContext, TrackRole.Solo);

        // a driven guitar played twice all the way to the side it drew, which the render decides by the instrument it sounds
        // (DoubleTracking)
        StateTrace.RecordSong(TracePoints.Panning, string.Join(", ", pans.Select(x => $"{x.Key} {x.Value:F2}")), pans);

        // a part's own state, how loud it plays and in what rhythm, with whatever more it has
        StateMap PartLayer(IGenerationContext partContext, TrackRole role, Func<StateMapBuilder, StateMapBuilder>? more = null) => LayerStates.CreateTrackLayer(
            partContext,
            Layers.Track,
            (more ?? (x => x))(new StateMapBuilder("Track role", perTrack: true).Add(CompositionStateKinds.NoteDynamics, VelocityLayers.GetDynamics(role))).ToStateMap(partContext),
            _ => Level(role),
            RhythmLayerOf(role)
        );

        // a part in its instrument and its own state, in the octaves about its instrument's it plays in, at its place
        PitchInstrumentTrack Part(IGenerationContext partContext, TrackRole role, int program, (int Low, int High) octaves, double pan,
            Func<StateMapBuilder, StateMapBuilder>? more = null) => new(PartLayer(partContext, role, more), program, octaves.Low, octaves.High, role, pan);

        // a part's lowest and highest octaves drawn, each from its range
        (int, int) Octaves(IGenerationContext partContext, (int From, int To) low, (int From, int To) high) =>
            (Generators.Int(low.From, low.To)(partContext), Generators.Int(high.From, high.To)(partContext));

        // the riff's state, which its twin shares, so that the two play its notes alike
        var riffLayer = PartLayer(riffContext, TrackRole.Riff, x => x
            .Add(CompositionStateKinds.LineStepwiseness, RiffLayers.Stepwiseness)
            .Add(CompositionStateKinds.Rhythm.Fullness, RiffLayers.Fullness));
        var definitions = new Dictionary<int, IInstrumentTrack>
        {
            // the solo part, near the middle as the melody is, on its other side, drawing no pan of its own, so that a song
            // pans as it would; its notes are a solo's alone (Solos)
            [SoloTrack] = Part(soloContext, TrackRole.Solo, soloInstrument.Program, (-1, 1), -pans[MelodyTrack]),
            // the riff and its twin, which plays the riff's instrument in the riff's state, its notes the riff's, moved (LineDoubling)
            [RiffTrack] = new PitchInstrumentTrack(riffLayer, riffInstrument.Program, -1, 0, TrackRole.Riff, pans[RiffTrack]),
            [RiffTwinTrack] = new PitchInstrumentTrack(riffLayer, riffInstrument.Program, -1, 0, TrackRole.RiffTwin, pans[RiffTwinTrack]),
            // as the chords', its instrument sets how smoothly its chords move, and the song moves it a little
            [RhythmTrack] = Part(rhythmContext, TrackRole.Rhythm, rhythmInstrument.Program, Octaves(rhythmContext, (-1, 1), (1, 3)), pans[RhythmTrack], x => x
                .Add(StateKinds.VoiceLeading, Generators.Spread(VoiceLeadingLayers.Song).Then(v => rhythmInstrument.Leading + v))
                .Add(CompositionStateKinds.Rhythm.Fullness, RhythmPartFullness)),
            [CounterMelodyTrack] = Part(counterContext, TrackRole.CounterMelody, counterInstrument.Program, (-1, 0), pans[CounterMelodyTrack], x => x
                .Add(CompositionStateKinds.LineStepwiseness, CounterLayers.Stepwiseness)
                .Add(CompositionStateKinds.Rhythm.Period.Power, CounterLayers.SlowerBy)
                .Add(CompositionStateKinds.Rhythm.Fullness, CounterLayers.Fullness)),
            [PadTrack] = Part(padContext, TrackRole.Pad, padInstrument.Program, (-1, 1), pans[PadTrack], x => x.Add(StateKinds.VoiceLeading, padInstrument.Leading)),
            // the chord instrument sets how smoothly the chords move, and the song moves it a little
            [ChordsTrack] = Part(chordsContext, TrackRole.Chords, chordsInstrument.Program, Octaves(chordsContext, (-2, 1), (0, 3)), pans[ChordsTrack],
                x => x.Add(StateKinds.VoiceLeading, Generators.Spread(VoiceLeadingLayers.Song).Then(v => chordsInstrument.Leading + v))),
            [MelodyTrack] = Part(melodyContext, TrackRole.Melody, melodyInstrument.Program, Octaves(melodyContext, (-2, 1), (0, 3)), pans[MelodyTrack], x => x
                // the melody instrument sets how stepwise the melody is, and the song moves it a little
                .Add(CompositionStateKinds.LineStepwiseness, Generators.Spread(MelodyLayers.Song).Then(v => melodyInstrument.Leading + v))
                // a melody repeats its cycles more than the other tracks, as riffs
                .Add(CompositionStateKinds.Rhythm.Variation, MelodyLayers.RhythmVariation)),
            [BassTrack] = Part(bassContext, TrackRole.Bass, bassInstrument.Program, (-3, -2), pans[BassTrack],
                x => x.Add(CompositionStateKinds.LineStepwiseness, BassLeadingLayers.Stepwiseness))
        };

        // the song has its own drums, and the drums picked by the section kit play in a section
        // a genre's pieces weighed against its heaviest, which a drum the songs have now and then always is (SongDrumRule.Optional)
        var drawnDrums = DrumSetups.SelectSongDrums(context, drumSetup, genre.Pool<PercussionInstrumentDefinition>(GenreChoices.DrumPieces, DrumPieces.NameOf) is { } pieces
            && ByConvention.Within(DrumGroups.AllDrums, rhythmicUnconventionality.Value, pieces) is var within
            && DrumGroups.AllDrums.Max(within) is var heaviest
                ? drum => within(drum) / heaviest
                : null);
        var songDrums = givenDrums ?? drawnDrums;
        foreach (var drumGroup in DrumGroups.All)
        {
            foreach (var drum in drumGroup.Drums.Where(songDrums.Contains))
            {
                // each drum from sequences of its own, so that it is the same whichever other drums the song has
                var track = DrumGroups.GetTrackNumber(drum);
                var drumContext = drumStreams(track);
                // a drum that strikes plays its stroke, the song's here, and does not walk its sounds
                var builder = drum.ConfigureStateMap(drumGroup.ConfigureStateMap(new StateMapBuilder("Drum", perTrack: true)));
                if (!drum.Walks)
                    builder.Add(CompositionStateKinds.IncrementalArticulationOffset.Multiplier, 0.0);
                // a percussion song's figures repeat more, as an ensemble's do
                if (drumSetup == DrumSetup.Percussion)
                    builder.Add(CompositionStateKinds.Rhythm.Variation, DrumSetups.PercussionVariation);
                var drumStateMap = builder.ToStateMap(drumContext)
                    .MergeWith(DrumStrokes.GenerateSong(strokeStreams(track), drum, DrumSounds.OddsOf(genre, GenreChoices.DrumStrokes), rhythmicUnconventionality.Value))
                    .MergeWith(DrumRoles.GenerateSong(roleStreams(track), drum, rhythmicUnconventionality.Value, genre));
                drumStateMap = drumStateMap.MergeWith(FeelOf(DrumRoles.PartOf(DrumRoles.Of(drumStateMap))));
                // a drum of a pinned role plays its figure as given, its own layer moving none of it (PatternGenerator)
                var pins = pinned.Contains(DrumRoles.PartOf(DrumRoles.Of(drumStateMap)));
                if (pins)
                    drumStateMap = drumStateMap.MergeWith(StateMap.FromStates([CompositionStateKinds.Pinned.CreateState(1)]));
                definitions[track] = new PercussionInstrumentTrack(
                    LayerStates.CreateTrackLayer(drumContext, Layers.Track, drumStateMap, _ => 0,
                        pins ? RhythmLayers.Still : DrumRoles.Hold(trackRhythmLayer, DrumRoles.Of(drumStateMap))),
                    drum.Sounds
                );
            }
        }

        // every pitched part's rhythm and feel as the genre gives them, a riff's twin's as the riff's
        foreach (var (track, pitched) in definitions.Where(x => x.Value is PitchInstrumentTrack).Select(x => (x.Key, (PitchInstrumentTrack)x.Value)).ToArray())
        {
            var part = GenreRhythm.PartOf(pitched.Role);
            // a pinned part plays its song's rhythm settings in every bar
            var pin = part is { } held && pinned.Contains(held) ? StateMap.FromStates([CompositionStateKinds.Pinned.CreateState(1)]) : StateMap.Default;
            if (part is { } moved && (genre.Names(GenreChoices.Rhythms[moved]) || genre.Names(GenreChoices.PartFeels[moved]) || pin != StateMap.Default))
                definitions[track] = new PitchInstrumentTrack(
                    pitched.StateMap.MergeWith(GenreRhythm.Of(genre, GenreChoices.Rhythms[moved])).MergeWith(FeelOf(moved)).MergeWith(pin),
                    pitched.InstrumentCode,
                    pitched.MinOctaveOffset,
                    pitched.MaxOctaveOffset,
                    pitched.Role,
                    pitched.Pan
                );
        }

        // every pitched part within its instrument's range, and the melody over the chords (Registers)
        foreach (var (track, pitched) in definitions.Where(x => x.Value is PitchInstrumentTrack).Select(x => (x.Key, (PitchInstrumentTrack)x.Value)).ToArray())
            definitions[track] = Registers.WithinInstrument(Registers.Tuned(pitched, genre), genre);
        (definitions[MelodyTrack], definitions[ChordsTrack]) = Registers.Apart((PitchInstrumentTrack)definitions[MelodyTrack], (PitchInstrumentTrack)definitions[ChordsTrack], genre);

        // the drums share the rhythm-related state
        var drumsShared = LayerStates.CreateTrackLayer(groupContext, Layers.DrumGroup, StateMap.Default, _ => Level(TrackRole.Drum), rhythmicUnconventionality.Lean(RhythmLayers.DrumGroup));

        return new SongTracks(definitions.ToImmutableSortedDictionary(), songDrums, drumsShared, bassLeading, drumSetup);
    }

    /// <summary>
    ///     The state a track definition brings into the generation of its notes. Render applies the definition's
    ///     rendered state to every note of the track, so only the composition state is taken here.
    /// </summary>
    internal static StateMap GetGenerationStateMap(IInstrumentTrack trackDefinition)
    {
        return trackDefinition.StateMap.OfScope(StateScope.Composition);
    }
}

using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     What the song decided before it was put together, which every stage after reads and none changes: its seed and
///     streams, its genre, parts, facets and form, its sections as they appear, their energies, solos and soloists, and
///     the song assembled.
/// </summary>
/// <param name="Sections">Every appearance, in the song's order.</param>
/// <param name="Solos">The appearances played as solos, by their places.</param>
/// <param name="Pinned">The parts the song pins to their figures, a genre's (<see cref="DrumRoles.DrawPinned" />).</param>
/// <param name="Repeats">Whether the last section plays once more, as a last chorus.</param>
/// <param name="Departs">Whether the song leaves its time at all, its sections in half or double time, a tempo or a meter of their own (<see cref="Groove.DepartChance" />).</param>
/// <param name="Scale">The scale the song starts in.</param>
/// <param name="Sound">The effects the song plays at all, and the part playing its strong one (<see cref="Expression.DrawSound" />).</param>
/// <param name="DrumJob">What the song's drums do, keep time or mark its form, a genre's (<see cref="DrumMarks" />).</param>
internal sealed record SongDecisions(
    ulong Seed,
    Genre Genre,
    SongTracks Tracks,
    ImmutableHashSet<TrackRole> Absent,
    Unconventionality Facets,
    Meter Meter,
    SongStructure Structure,
    IReadOnlyList<int> SectionIds,
    IReadOnlyList<int> Played,
    IReadOnlyDictionary<int, Meter> SectionMeters,
    IReadOnlyList<GeneratedSection> Sections,
    IReadOnlyDictionary<int, SoloPlan> Solos,
    IReadOnlyDictionary<TrackRole, Soloist> Soloists,
    ImmutableHashSet<RhythmPart> Pinned,
    SongAssembly Form,
    bool Repeats,
    bool Departs,
    StateMap CommonStateMap,
    Swing Swing,
    Scale Scale,
    DrumJob DrumJob,
    SongSound Sound,
    Mood Mood
)
{
    /// <summary>How loud and busy each appearance is meant to be, its section's own as it appears.</summary>
    public IReadOnlyList<double> Energies => field ??= [..Sections.Select(x => x.Energy)];

    /// <summary>
    ///     Whether the appearance after one at a place is louder enough to be lifted into, as the sections give it: the energy's
    ///     rise times the coupling of the section it lifts from, over the cues' threshold (<see cref="LiftCues.Threshold" />).
    /// </summary>
    public bool LiftsInto(int index) =>
        index + 1 < Energies.Count && LiftCues.Lifts(LiftCues.Lift(Energies[index], Energies[index + 1], SectionAt(index).Rhythm.Coupling));

    /// <summary>Whether the appearance after one at a place drops, the band falling silent or filtered into it (<see cref="SongAssembly.Drops" />).</summary>
    public bool DropsInto(int index) =>
        index + 1 < Form.Map.Sections.Length && Form.Drops.Any(x => Math.Abs(x - Form.Map.Sections[index + 1].Start) < 1e-9);

    /// <summary>
    ///     Where the song plays in stop time, its phrases' start, end and bar, as drawn, decided once for the stages before
    ///     stop time that keep to it (<see cref="Composition.StopTime" />); those after keep to what it played (<see cref="SongDraft.Stopped" />).
    /// </summary>
    public ImmutableArray<(double Start, double End, double BarDuration)> StopTime => Stopping.Phrases;

    /// <summary>
    ///     Where the song plays in stop time (<see cref="StopTime" />), where it would with no value set (<c>Unset</c>), and what
    ///     each appearance drew and played of it, by its place, none where the song is made without it (<see cref="SongSets.Stops" />).
    /// </summary>
    public (ImmutableArray<(double Start, double End, double BarDuration)> Phrases, ImmutableArray<(double Start, double End, double BarDuration)> Unset, ImmutableArray<SectionValueTrace> Values) Stopping =>
        _stopTime ??= StopTimeSkipped ? ([], [], []) : Composition.StopTime.Phrases(this) is var (phrases, unset, values) ? ([..phrases], [..unset], values) : default;

    /// <summary>Whether the song is made without its stop time, as a listening test compares it, which every stage keeping to it then keeps to.</summary>
    public bool StopTimeSkipped { get; private init; }

    /// <summary>Every section's energy against the song's, its own layers of it as drawn, by its id, below 0 the quieter, which how far the song's sections stray on the average is measured by.</summary>
    public required ImmutableDictionary<int, double> SectionEnergies { get; init; }

    /// <summary>
    ///     Each appearance's section's energy against the song's as it plays it, by its place among the song's sections: its
    ///     variant's, the section's drawn or set (<see cref="SongSets.Energy" />), before the appearance's step by its place.
    /// </summary>
    public required ImmutableArray<double> SectionEnergiesAt { get; init; }

    /// <summary>
    ///     Whether each appearance is louder than the song, by its place among the song's sections: where a heavy section plays
    ///     heavy (<see cref="SectionFormKind.Heavy" />) and the song's last such return may sing its melody up (<see cref="OctaveUp" />).
    /// </summary>
    public required ImmutableArray<bool> Louder { get; init; }

    /// <summary>What the song's edits came to (<see cref="SongEdits" />).</summary>
    public required SongEdits Edits { get; init; }

    /// <summary>The values the editor sets its parts in its sections, which the stages after assembly play too (<see cref="SongSets" />).</summary>
    public required SongSets Sets { get; init; }

    /// <summary>What every appearance drew and plays of who solos and how, why a rule plays a set otherwise, and where the song placed its solo part's own solo (<see cref="Composition.SoloValues" />).</summary>
    public required SoloValues Soloing { get; init; }

    /// <summary>What every section drew and plays of its meter, by its id, and what a meter set reaches beyond it (<see cref="MeterValue" />).</summary>
    public required ImmutableDictionary<int, MeterValue> MeterValues { get; init; }

    /// <summary>What the meters the editor sets reach song-wide, as the song would play with every one of them as drawn; none where none plays another than drawn (<see cref="Composition.MetersReach" />).</summary>
    public required MetersReach? MetersReach { get; init; }

    /// <summary>
    ///     Every section's drums, by its id, and what each drum drew and plays of its role there (<see cref="SectionDrums.RoleValues" />),
    ///     each drum of the song's heard in one of them.
    /// </summary>
    public required ImmutableDictionary<int, SectionDrums> Drums { get; init; }

    /// <summary>Every section's drums as the song would play them with none of their roles set, each drum heard in one of them, the very drums where none is set otherwise than drawn.</summary>
    public required ImmutableDictionary<int, SectionDrums> DrumsUnset { get; init; }

    /// <summary>What a section drew and plays of a drum's role, none where the song has no such drum (<see cref="SongSets.DrumRoleDevices" />).</summary>
    public SectionValueTrace? DrumRoleAt(int sectionId, Settable entry) => Drums[sectionId].RoleValues.FirstOrDefault(x => x.Choice == entry.Name);

    /// <summary>The takes the song is given, which every stream placed in a section is drawn by (<see cref="SongTakes" />).</summary>
    public required SongTakes Takes { get; init; }

    /// <summary>What the song drew for every value it can be given, where it was given another too (<see cref="SongChoices" />).</summary>
    public required SongChoices Chose { get; init; }

    private (ImmutableArray<(double Start, double End, double BarDuration)> Phrases, ImmutableArray<(double Start, double End, double BarDuration)> Unset, ImmutableArray<SectionValueTrace> Values)? _stopTime;

    /// <summary>
    ///     Where the band strikes ensemble hits, each bar's start, end and length, as drawn, decided once for the stages before
    ///     stop time that keep to it, as its own phrases (<see cref="Composition.StopTime.HitBars" />).
    /// </summary>
    public ImmutableArray<(double Start, double End, double BarDuration)> EnsembleHits => Hitting.Bars;

    /// <summary>
    ///     Where the band strikes ensemble hits (<see cref="EnsembleHits" />), where it would with no value set (<c>Unset</c>),
    ///     and what each section drew and played of them, as its appearances play it, none where the song is made without stop
    ///     time (<see cref="SongSets.EnsembleHits" />).
    /// </summary>
    public (ImmutableArray<(double Start, double End, double BarDuration)> Bars, ImmutableArray<(double Start, double End, double BarDuration)> Unset, ImmutableDictionary<SectionVariant, HeldDevice> Values) Hitting =>
        field.Bars.IsDefault ? field = StopTimeSkipped ? ([], [], ImmutableDictionary<SectionVariant, HeldDevice>.Empty)
            : Composition.StopTime.HitBars(this) is var (bars, unset, values) ? ([..bars], [..unset], values) : default : field;

    /// <summary>
    ///     Which sections push their chord changes, as their appearances play them, decided once, by the first reader, after the
    ///     polymeters it reads, and recorded (<see cref="Composition.Pushes.Pushing" />); every reader passes the polymeters the
    ///     draft carries from their stage, a later call with others an error.
    /// </summary>
    public ImmutableDictionary<SectionVariant, HeldDevice> Pushing(ImmutableDictionary<SectionVariant, SectionValueTrace> polymeters)
    {
        if (_pushing is { } decided)
            return ReferenceEquals(decided.Polymeters, polymeters)
                ? decided.Pushing
                : throw new InvalidOperationException("The pushes are decided once, after the polymeters; a later reader passed other polymeters.");
        _pushing = (polymeters, Composition.Pushes.Pushing(this, polymeters));
        return _pushing.Value.Pushing;
    }

    private (ImmutableDictionary<SectionVariant, SectionValueTrace> Polymeters, ImmutableDictionary<SectionVariant, HeldDevice> Pushing)? _pushing;

    /// <summary>Whether each appearance is slid down into with a surf drop, should the lift into it be louder (<see cref="Composition.SurfDrops.Drops" />).</summary>
    public ImmutableArray<bool> SurfDrops => field.IsDefault ? field = Composition.SurfDrops.Drops(this) : field;

    /// <summary>Every section's ghost notes' draws, as its appearances play it, none where it ghosts none, and what it drew and played of them (<see cref="Composition.Ghosts.Draws" />).</summary>
    public ImmutableDictionary<SectionVariant, (ImmutableArray<double>? Draws, SectionValueTrace Value)> Ghosts => field ??= Composition.Ghosts.Draws(this);

    /// <summary>The hi-hat rolls the song plays, before a fill or stop time keeps one out (<see cref="Composition.HatRolls.Planned" />).</summary>
    public (ImmutableArray<(double From, double To, int Rate)> Rolls, ImmutableArray<SectionValueTrace> Values) HatRolls => field.Rolls.IsDefault ? field = Composition.HatRolls.Planned(this) : field;

    /// <summary>Whether the song's snare flams in its fills and drags into its backbeats (<see cref="Composition.DrumOrnaments.Rudiments" />).</summary>
    public (bool Flams, bool Drags) Rudiments => _rudiments ??= Composition.DrumOrnaments.Rudiments(this);

    private (bool Flams, bool Drags)? _rudiments;

    /// <summary>The ornaments the song's lines play (<see cref="Composition.Ornaments.Played" />).</summary>
    public ImmutableArray<(Ornament Ornament, ByConvention Chance, double Share, double Seconds, double Beats)> Ornaments => field.IsDefault ? field = Composition.Ornaments.Played(this) : field;

    /// <summary>
    ///     The song's first chorus where it plays and its place among the sections, which a hook intro quotes (<see
    ///     cref="IntroKind.Hook" />); none for a song without a chorus.
    /// </summary>
    public (SectionSpan Span, int Index)? FirstChorus =>
        Form.Map.Sections.Select((x, i) => (Span: x, Index: i)).Cast<(SectionSpan Span, int Index)?>().FirstOrDefault(x => Structure.Roles[x!.Value.Span.SectionId] == SectionRole.Chorus);

    /// <summary>
    ///     The section an intro before the first is made of, whose sound it plays in: the chorus a hook intro quotes, or the
    ///     first section, which an intro's entries, a count-in or a cold start lead into.
    /// </summary>
    public SectionSpan IntroSource => Form.Map.Sections[Form.Map.Intro.Source];

    /// <summary>Each appearance's variant of its section, by its place among the song's sections: the section itself, or the appearance where it has edits of its own (<see cref="SectionVariant" />).</summary>
    public required ImmutableArray<SectionVariant> VariantsAt { get; init; }

    /// <summary>Each appearance by what it is, by its place among the song's sections (<see cref="Appearance" />).</summary>
    public required ImmutableArray<Appearance> AppearancesAt { get; init; }

    /// <summary>A variant as made: the section, or the appearance's own variant of it (<see cref="SectionGenerator.For" />).</summary>
    public required Func<SectionVariant, GeneratedSection> MadeOf { get; init; }

    /// <summary>
    ///     Every section a stage decides once for, as its appearances play it: each section the song's form has, in its order,
    ///     then each appearance's own variant, in the song's, so that a song without one decides as it always did.
    /// </summary>
    public ImmutableArray<SectionVariant> Variants => field.IsDefault ? field = [..SectionIds.Distinct().Select(SectionVariant.Of), ..VariantsAt.Where(x => x.Own is not null)] : field;

    /// <summary>The variant an appearance plays, by its place among the song's sections.</summary>
    public SectionVariant VariantAt(int index) => VariantsAt[index];

    /// <summary>
    ///     The section as an appearance plays it, by its place among the song's sections: its own variant, or the section, as
    ///     made, before the appearance's energy step, rests and texture, which <see cref="Sections" /> holds.
    /// </summary>
    public GeneratedSection SectionAt(int index) => MadeOf(VariantsAt[index]);

    /// <summary>A variant as made, the section itself or an appearance's own.</summary>
    public GeneratedSection SectionOf(SectionVariant variant) => MadeOf(variant);

    /// <summary>The appearance whose own variant a variant is, by its place among the song's sections; none for the section itself.</summary>
    public int? AppearanceOf(SectionVariant variant) => variant.Own is null ? null : VariantsAt.IndexOf(variant);

    /// <summary>
    ///     Records what a stage decides for a variant, until disposed, as its appearance's own (<see cref="StateTraceEntry.Appearance" />),
    ///     the section's as its own.
    /// </summary>
    public IDisposable Recording(SectionVariant variant) => AppearanceOf(variant) is { } index ? StateTrace.Of(index) : NoScope.Instance;

    private sealed class NoScope : IDisposable
    {
        public static NoScope Instance { get; } = new();

        public void Dispose()
        {
        }
    }

    /// <summary>The takes as a variant plays them, an appearance's own winning over every appearance's (<see cref="SongTakes.At" />).</summary>
    public SongTakes TakesOf(SectionVariant variant) => variant.Own is { } own ? Takes.At(own) : Takes;

    /// <summary>The sets as a variant plays them, an appearance's own choices in place of every appearance's (<see cref="SongSets.At" />).</summary>
    public SongSets SetsOf(SectionVariant variant) => variant.Own is { } own ? Sets.At(own) : Sets;

    // the takes as the appearance at a place plays them
    private SongTakes TakesAt(int index) => Takes.At(AppearancesAt[index]);

    /// <summary>A stage's own stream.</summary>
    public IGenerationContext Stream(SongStream stream) => SongGenerator.CreateStream(Seed, stream);

    /// <summary>A stage's own stream for each place that is no section's, such as a track, a part or a facet.</summary>
    public IGenerationContext Stream(SongStream stream, long place) => SongGenerator.CreateStream(Seed, stream, place);

    /// <summary>A section's key, which a stream of the section is keyed by (<see cref="SongStructure.KeyOf" />).</summary>
    public SectionKey KeyOf(int sectionId) => Structure.KeyOf(sectionId);

    /// <summary>A stage's own stream for each section, by its key, as a take of the section has it (<see cref="SongTakes" />).</summary>
    public IGenerationContext Stream(SongStream stream, SectionKey section) => Taken(Takes, Placed(Seed, stream, section.Value), stream, StreamPlace.Of(section), section, null);

    /// <summary>A stage's own stream for each section, by its key, and a place in it, such as a track, as a take of the section has it.</summary>
    public IGenerationContext Stream(SongStream stream, SectionKey section, long other) =>
        Taken(Takes, Seeds.Derive(Placed(Seed, stream, section.Value), other), stream, StreamPlace.Of(section), section, other);

    /// <summary>
    ///     A stage's own stream for each section as an appearance plays it (<see cref="SectionVariant" />), by its section's key,
    ///     as the variant's takes have it, so that a variant draws as its section does where no take of its own reaches the stream.
    /// </summary>
    public IGenerationContext Stream(SongStream stream, SectionVariant variant) =>
        Taken(TakesOf(variant), Placed(Seed, stream, KeyOf(variant.Id).Value), stream, StreamPlace.Of(KeyOf(variant.Id)), KeyOf(variant.Id), null);

    /// <summary>A stage's own stream for each section as an appearance plays it (<see cref="Stream(SongStream, SectionVariant)" />), and a place in it, such as a track.</summary>
    public IGenerationContext Stream(SongStream stream, SectionVariant variant, long other) =>
        Taken(TakesOf(variant), Seeds.Derive(Placed(Seed, stream, KeyOf(variant.Id).Value), other), stream, StreamPlace.Of(KeyOf(variant.Id)), KeyOf(variant.Id), other);

    /// <summary>A stage's own stream for each pair of places that are no section's, such as a pair of parts.</summary>
    public IGenerationContext Stream(SongStream stream, long place, long other) => new GenerationContext(Seeds.Derive(Placed(Seed, stream, place), other));

    /// <summary>
    ///     A stage's own stream for each appearance, by its place among those played (<see cref="Played" />), keyed by its
    ///     section and what the appearance is (<see cref="IdentityOf" />), so that an appearance added or moved before it leaves
    ///     it as it was, as a take of its section has it.
    /// </summary>
    public IGenerationContext AppearanceStream(SongStream stream, int index) =>
        Taken(TakesAt(index), Placed(Seed, stream, Form.Map.Appearances[index]), stream, StreamPlace.OfAppearance(index), KeyOf(Form.Map.Sections[index].SectionId), null);

    /// <summary>A stage's own stream for each appearance (<see cref="AppearanceStream(SongStream, int)" />) and another place in it, such as a track.</summary>
    public IGenerationContext AppearanceStream(SongStream stream, int index, int other) =>
        Taken(TakesAt(index), Seeds.Derive(Placed(Seed, stream, Form.Map.Appearances[index]), other), stream, StreamPlace.OfAppearance(index), KeyOf(Form.Map.Sections[index].SectionId), other);

    /// <summary>
    ///     A stage's own stream for each place in the song, by its position (<see cref="SongMap.PlaceKey" />), as a take of the
    ///     section it is taken in has it (<see cref="SongMap.TakenIn" />).
    /// </summary>
    public IGenerationContext PlaceStream(SongStream stream, double position) => new GenerationContext(TakenAt(Placed(Seed, stream, Form.Map.PlaceKey(position)), stream, position));

    /// <summary>A stage's own stream for each place in the song (<see cref="PlaceStream(SongStream, double)" />) and a track's own in it.</summary>
    public IGenerationContext PlaceStream(SongStream stream, double position, int track) =>
        new GenerationContext(TakenAt(Seeds.Derive(Placed(Seed, stream, Form.Map.PlaceKey(position)), track), stream, position, track));

    /// <summary>
    ///     A seed a stage derives itself from a stream's for a place in the song by its position, as a take of the section it is
    ///     taken in has it, as the appearance there plays the takes (<see cref="PlaceStream(SongStream, double)" />).
    /// </summary>
    public ulong TakenAt(ulong seed, SongStream stream, double position) => TakenAt(seed, stream, position, null);

    private ulong TakenAt(ulong seed, SongStream stream, double position, long? other) => Takes.ApplyAt(seed, stream, Form.Map, KeyOf, AppearancesAt, position, other);

    /// <summary>
    ///     A drums' line's seed as the takes have it (<see cref="TakenAt(ulong, SongStream, double)" />), and drawn again by a
    ///     take of the fill into the appearance it starts, if it starts one where a fill may play and the drums keep time
    ///     (<see cref="Take.Fill" />), so that a take no fill can play, not applied, leaves the song as it was.
    /// </summary>
    /// <param name="hasFill">Whether a fill may play before the line (<see cref="FillLine.HasFill" />).</param>
    internal ulong FillTakenAt(ulong seed, double position, bool hasFill) =>
        TakenAt(seed, SongStream.Fills, position) is var taken && hasFill && DrumJob == DrumJob.Groove ? Takes.ApplyFillAt(taken, Form.Map, KeyOf, AppearancesAt, position) : taken;

    /// <summary>A stream's own seed for a place, before any take: the song's seed's, by the stream, by the place.</summary>
    internal static ulong Placed(ulong seed, SongStream stream, long place) => Seeds.Derive(Seeds.Derive(seed, (int)stream), place);

    /// <summary>A placed stream as the takes have it (<see cref="SongTakes.Apply(ulong, SongStream, StreamPlace, SectionKey?, long?)" />).</summary>
    private static GenerationContext Taken(SongTakes takes, ulong seed, SongStream stream, StreamPlace place, SectionKey section, long? other) => new(takes.Apply(seed, stream, place, section, other));

    /// <summary>A facet's value as the rhythm's unconventionality, for a choice that leans by it.</summary>
    public RhythmicUnconventionality Of(Facet facet) => new(Facets[facet]);

    /// <summary>The parts the song plays, by their tracks.</summary>
    public IReadOnlyDictionary<int, TrackRole> Playing => Tracks.Definitions.Where(x => !Absent.Contains(x.Value.Role)).ToDictionary(x => x.Key, x => x.Value.Role);

    /// <summary>Every part, by its track.</summary>
    public IReadOnlyDictionary<int, TrackRole> Roles => Tracks.Definitions.ToDictionary(x => x.Key, x => x.Value.Role);

    /// <summary>A part's track, by its role.</summary>
    public KeyValuePair<int, IInstrumentTrack> Track(TrackRole role) => Tracks.Definitions.Single(x => x.Value.Role == role);

    /// <summary>The track a part draws as: the riff's for its twin, which plays as the riff does, and any other's own.</summary>
    public int DrawsAs(int track) => Tracks.Definitions[track].Role == TrackRole.RiffTwin ? Track(TrackRole.Riff).Key : track;

    /// <summary>
    ///     Everything the song of the seed decides before it is put together, every stage drawing from its own random
    ///     sequence, derived from the seed by the stage, so that a change to what one stage draws leaves the others' as they
    ///     were; what is given used in place of its draw, which is made all the same.
    /// </summary>
    /// <param name="overrides">What a test or a request sets in place of the song's own draws.</param>
    /// <param name="stopTimeSkipped">Whether the song is made without its stop time, so that a drum solo over the band's hits rests the band as any drum solo does.</param>
    /// <param name="cancellation">Gives the song up between its sections, which draw nothing to check it.</param>
    internal static SongDecisions Draw(ulong seed, SongOverrides overrides, bool stopTimeSkipped, CancellationToken cancellation)
    {
        // every stage draws from its own random sequence, derived from the seed by the stage, so a change to what one
        // stage draws leaves what the others draw as it was
        var root = new GenerationContext(seed);
        IGenerationContext Stream(SongStream stream) => SongGenerator.CreateStream(seed, stream);
        var genre = overrides.Genre ?? Genre.None;

        // how far the song strays from convention, and every facet of it, drawn around the song's; the rhythm strays as
        // the groove does, which every rhythm layer from the tracks' own on is scaled by
        // drawn when it is given too, so that the song can say what it chose
        var drawnBase = Unconventionality.DrawBase(Stream(SongStream.Rhythm));
        var unconventionalityBase = overrides.Base ?? drawnBase;
        var songUnconventionality = Unconventionality.Generate(unconventionalityBase, facet => SongGenerator.CreateStream(seed, SongStream.Unconventionality, (int)facet));
        var drawnFacets = songUnconventionality.Facets;
        if (overrides.Facets is { } facets)
            songUnconventionality = songUnconventionality with { Facets = songUnconventionality.Facets.SetItems(facets) };
        // its values read at its facets, a value's plain and wild ends leaning a plain and a wild song
        genre = genre.AtSong(songUnconventionality);
        StateTrace.RecordSong(TracePoints.SongUnconventionality, $"{songUnconventionality.Base:F2}", songUnconventionality);
        // its mood, either drawn within the genre's span, at the song's unconventionality, or the songs' own, each from a
        // sequence of its own, drawn when it is given too, so that the rest is as it was
        double MoodOf(GenreChoice choice, SongStream stream) =>
            SongGenerator.MoodIn(Stream(stream), genre.Range(choice, songUnconventionality.Base) ?? Mood.SongsSpan);
        var drawnMood = new Mood(MoodOf(GenreChoices.Darkness, SongStream.Darkness), MoodOf(GenreChoices.Intensity, SongStream.Intensity));
        var mood = new Mood(overrides.Darkness ?? drawnMood.Darkness, overrides.Intensity ?? drawnMood.Intensity);
        StateTrace.RecordSong(TracePoints.Mood, $"{mood.Darkness:F2} {mood.Intensity:F2}", mood);
        // its options leaned by its mood, every draw after taking them so
        genre = genre.AtMood(mood, songUnconventionality.Base);
        var rhythmicUnconventionality = new RhythmicUnconventionality(songUnconventionality[Facet.Groove]) { GrooveHold = RhythmicUnconventionality.HoldOf(genre) };
        // a facet's value as the rhythm's unconventionality, for a choice that leans by it
        RhythmicUnconventionality Of(Facet facet) => new(songUnconventionality[facet]);
        StateTrace.RecordSong(TracePoints.SongRhythm, $"{rhythmicUnconventionality.Value:F2}", rhythmicUnconventionality);
        // the parts the song leaves out, the pad, the counter-melody and the drums now and then, each from a sequence
        // of its own, and any given in or out
        var absent = SongParts.DrawAbsent(part => SongGenerator.CreateStream(seed, SongStream.Parts, (int)part), overrides.Parts, songUnconventionality, genre);
        // and those it would have left out, drawn again from their sequences where any is given
        var drawnAbsent = overrides.Parts is null ? absent : SongParts.DrawAbsent(part => SongGenerator.CreateStream(seed, SongStream.Parts, (int)part), null, songUnconventionality, genre);
        StateTrace.RecordSong(TracePoints.SongParts, string.Join(", ", absent.Order()), absent);
        // the parts the song pins to their figures, a genre's, each from a sequence of its own
        var pinned = DrumRoles.DrawPinned(part => SongGenerator.CreateStream(seed, SongStream.Pins, (int)part), songUnconventionality[Facet.Groove], genre);
        StateTrace.RecordSong(TracePoints.PinnedDrums, string.Join(", ", pinned.Order()), pinned);
        var tracks = SongTracks.Create(
            Stream(SongStream.Drums),
            Stream(SongStream.Panning),
            role => SongGenerator.CreateStream(seed, SongStream.PartTracks, (int)role),
            absent,
            rhythmicUnconventionality,
            track => SongGenerator.CreateStream(seed, SongStream.Drums, track),
            track => SongGenerator.CreateStream(seed, SongStream.DrumStrokes, track),
            track => SongGenerator.CreateStream(seed, SongStream.DrumRoles, track),
            Stream(SongStream.DrumGroup),
            // the drums given make the setup, which the song still draws its own drums by, so that the rest is as it was
            overrides.DrumPieces is { } pieces ? DrumPieces.SetupOf(pieces) : overrides.DrumSetup ?? DrumSetups.Pick(Stream(SongStream.DrumSetup), rhythmicUnconventionality.Value, genre),
            overrides.DrumPieces is { } given ? DrumPieces.Of(given) : null,
            genre,
            part => SongGenerator.CreateStream(seed, SongStream.PartFeel, (int)part),
            songUnconventionality[Facet.Feel],
            songUnconventionality[Facet.Sound],
            pinned
        );
        StateTrace.RecordSong(TracePoints.DrumSetup, tracks.DrumSetup.ToString(), tracks.DrumSetup);

        // the song's chords gather around its unconventionality, and a section's around its own shift of it
        var harmonyContext = Stream(SongStream.Harmony);
        var unconventionality = new HarmonicUnconventionality(songUnconventionality[Facet.Chords], genre);
        // drawn when it is given too, so that the rest is as it was
        var drawnScale = Scales.Pick(harmonyContext, songUnconventionality[Facet.Scale], genre);
        var scale = overrides.Scale ?? drawnScale;
        StateTrace.RecordSong(TracePoints.SongHarmony, $"{unconventionality.Chords:F2} {scale.Name}", (unconventionality, scale));
        // the feel the song plays in, straight or a tuplet, from a sequence of its own, by its feel facet
        var feel = Feels.DrawSong(Stream(SongStream.Feel), songUnconventionality[Facet.Feel], genre);
        StateTrace.RecordSong(TracePoints.Feel, $"{feel}", feel);
        var songStateMap = CreateSongStateMap(Stream(SongStream.SongState), unconventionality, rhythmicUnconventionality)
            .MergeWith(Feels.At(StateDepths.Song, feel));
        // how busy the melody is, which a section moves
        var melodyBusyness = GenreRhythm.Of(genre, MelodyBusyness.Generate(Stream(SongStream.Melody)));

        // the song's form: one of the forms songs are written in, its sections playing their roles, or one of its own
        // the meter the song's bars are in
        var meter = overrides.Meter ?? Meter.Draw(Stream(SongStream.Meter), songUnconventionality[Facet.Feel], overrides.MeterOption, genre);
        // and the one it would have drawn, from its sequence again where one is given
        var drawnMeter = overrides.Meter is null && overrides.MeterOption is null ? meter : Meter.Draw(Stream(SongStream.Meter), songUnconventionality[Facet.Feel], null, genre);
        StateTrace.RecordSong(TracePoints.Meter, meter.ToString(), meter);

        // the song's key and tempo, drawn before its form, which how long the song plays takes after
        // the band of a genre's tempo range the song plays in, where the genre weighs them, from a sequence of its own
        TempoBand? band = genre.Pool<TempoBand>(GenreChoices.TempoBand) is { } bands
            ? Stream(SongStream.TempoBand).Pick(ByConvention.Weigh(SongGenerator.TempoBands, songUnconventionality[Facet.Feel], bands))
            : null;
        StateTrace.RecordSong(TracePoints.TempoBand, $"{band?.ToString() ?? "none"}", band);
        // drawn, and replaced where given, so that giving one leaves every other draw as it was
        var drawnCommon = CreateCommonStateMap(Stream(SongStream.Common), songUnconventionality[Facet.Feel], genre, band);
        var commonStateMap = overrides.Key is { } givenKey ? drawnCommon.With(StateKinds.KeyOffset, givenKey) : drawnCommon;
        commonStateMap = overrides.Tempo is { } givenTempo ? commonStateMap.With(StateKinds.Tempo, givenTempo) : commonStateMap;
        // a length given leans the form to it, by how long an appearance of each role plays on the average at the tempo
        var tempo = commonStateMap.GetStateValue(StateKinds.Tempo);
        double SecondsOf(double beats) => beats * Meter.SecondsPerBeat(tempo);
        // a length given, or one in a genre's range at the song's form, drawn from a stream of its own
        var target = overrides.Length
                     ?? (genre.Range(GenreChoices.Length, songUnconventionality[Facet.Form]) is { } lengths ? SongGenerator.LengthIn(Stream(SongStream.GenreLength), lengths) : null);
        var length = target is { } seconds
            ? new SongLength(seconds, (role, lean) => SecondsOf(SectionLength.Expected(songUnconventionality[Facet.Form], role, lean, genre) * meter.PatternDuration))
            : null;
        var structure = SongForms.Generate(Stream(SongStream.SongForm), Stream(SongStream.Structure), Stream(SongStream.SongEnds), songUnconventionality[Facet.Form], length, genre, !absent.Contains(TrackRole.Riff));
        // or the form given, the drawn made all the same; a riff section's not applied in a song without its riff to play
        var notApplied = ImmutableArray.CreateBuilder<NotApplied>();
        var overridden = ImmutableArray.CreateBuilder<Overridden>();
        var givenForm = overrides.Form;
        if (givenForm is not null && absent.Contains(TrackRole.Riff) && givenForm.Played.Count(id => givenForm.Base.Roles[id] == SectionRole.Intro) > 1)
        {
            notApplied.Add(new NotApplied("form", "the song has no riff for its riff section to play"));
            givenForm = null;
        }
        if (givenForm is not null)
        {
            structure = givenForm.Base;
            if (overrides.Length is not null && overrides.PlaysLean is not null)
                overridden.Add(new Overridden("length", "the song's sections keep their passes, its length following them"));
        }
        StateTrace.RecordSong(TracePoints.SongForm, string.Join(" ", structure.SectionIds.Select(x => structure.Roles[x])), structure);
        // the sections as drawn or given, the base, which every section's own draws read, and in the order they play, which
        // every rule about a place reads, the same where no order is given
        var drawn = structure.SectionIds.ToArray();
        var sectionIds = givenForm?.Played.ToArray() ?? drawn;
        // each appearance of the order by what it is, wherever it plays: its section's appearance in the base, and another
        // of it played again
        FormPlace[] order = givenForm?.Order is { } edited ? [..edited] : [..drawn.Select((_, index) => new FormPlace(index, 0))];

        // how loud and busy each section is meant to be, from the song's and where and how often the section plays
        var dynamicsContext = Stream(SongStream.Dynamics);
        songStateMap = songStateMap.MergeWith(SectionEnergy.GenerateSong(dynamicsContext, genre));
        // and moved by its intensity where its energy follows it, from a sequence of its own
        songStateMap = songStateMap.MergeWith(SectionEnergy.GenerateMood(Stream(SongStream.MoodEnergy), genre, songUnconventionality[Facet.Form], mood.Intensity));
        var sectionEnergies = SectionEnergy.GenerateSections(dynamicsContext, id => SongGenerator.CreateStream(seed, SongStream.Dynamics, structure.KeyOf(id)), drawn, SectionEnergy.ContrastOf(genre));
        foreach (var (id, layers) in sectionEnergies.OrderBy(x => x.Key))
            StateTrace.RecordSection(TracePoints.SectionEnergyAgainstSong, SectionGenerator.SectionTrace, id, $"{layers.GetStateValue(CompositionStateKinds.Energy):F2}",
                layers.GetStateValue(CompositionStateKinds.Energy));

        // what the drums do, decided before the sections, whose texture leaves no section to drums that only mark the form
        var drumJob = DrumMarks.Draw(Stream(SongStream.DrumJob), songUnconventionality[Facet.Groove], genre);
        StateTrace.RecordSong(TracePoints.DrumJob, drumJob.ToString(), drumJob);

        // whether the song leaves its time at all, its sections then drawing half or double time, a tempo or a meter of their
        // own, from a sequence of its own
        var departs = Stream(SongStream.TimeChanges).TestProbability(Groove.DepartChance.At(songUnconventionality[Facet.Groove], genre.Chance(GenreChoices.TimeChanges, "songs")));
        StateTrace.RecordSong(TracePoints.TimeChanges, $"{departs}", departs);
        // which of its sections' courses' readers it plays, the loop's gate and the time feel, a genre's, from a sequence of its own
        var readers = Stream(SongStream.CourseReaders);
        (bool Gate, bool Feel) courseReaders = (readers.TestProbability(SectionCourses.GateChance.At(songUnconventionality[Facet.Form], genre.Chance(GenreChoices.CourseReaders, "gate"))),
            readers.TestProbability(SectionCourses.FeelChance.At(songUnconventionality[Facet.Form], genre.Chance(GenreChoices.CourseReaders, "feel"))));
        StateTrace.RecordSong(TracePoints.CourseReaders, $"{courseReaders}", courseReaders);
        // each part that plays the chords the few figures it breaks them in through the song, from a sequence of its own, by the
        // chords facet
        var arpeggios = tracks.Definitions.Where(x => x.Value.Role.PlaysChords()).ToImmutableDictionary(x => x.Key, x =>
        {
            var vocabulary = Arpeggios.DrawVocabulary(SongGenerator.CreateStream(seed, SongStream.ArpeggioVocabulary, x.Key), SongGenerator.CreateStream(seed, SongStream.ArpeggioRhythm, x.Key),
                SongGenerator.CreateStream(seed, SongStream.ArpeggioColour, x.Key),
                songUnconventionality[Facet.Chords], genre, x.Value.Role.Source(), ((PitchInstrumentTrack)x.Value).InstrumentCode);
            StateTrace.Record(TracePoints.ArpeggioVocabulary, x.Key, 0, 0, StateMap.Default, 0, string.Join(", ", vocabulary), vocabulary);
            return vocabulary;
        });
        var sets = new SongSets(overrides.Sets ?? []);
        // the takes the song is given, which its sections' streams and every stream placed in a section are drawn by
        var takes = new SongTakes(overrides.Takes ?? [], tracks.Definitions.ToDictionary(x => x.Key, x => x.Value.Role));
        var partRhythms = GenreChoices.Rhythms.Values.ToImmutableDictionary(x => x.Name, x => x.Options.ToImmutableDictionary(o => o.Name, o => ((genre.Names(x) ? genre.Shift(x, o.Name) : 0) + 1) / 2));
        StateTrace.RecordSong(TracePoints.PartRhythms, string.Join("; ", partRhythms.Select(x => x.Key)), partRhythms);
        var sectionGenerator = new SectionGenerator(
            root,
            Seeds.Derive(seed, (int)SongStream.Sections),
            structure.KeyOf,
            takes,
            sets,
            tracks,
            songUnconventionality,
            melodyBusyness,
            scale,
            songStateMap,
            sectionEnergies,
            SectionEnergy.MeanDistance(drawn.Select(id => sectionEnergies[id].GetStateValue(CompositionStateKinds.Energy))),
            PercussionSections.GenerateSong(Stream(SongStream.Percussion)),
            commonStateMap.GetStateValue(StateKinds.KeyOffset),
            absent,
            drumJob,
            departs,
            courseReaders,
            arpeggios,
            genre
        );
        // how the song starts and ends around its sections, decided before them: the one the song ends with leads home
        // to the tonic, where the ending lands
        var formGenerator = new SongFormGenerator(
            Stream(SongStream.Form),
            Stream(SongStream.Intro),
            Stream(SongStream.Drops),
            Stream(SongStream.DropKind),
            Stream(SongStream.BuildRoll),
            Stream(SongStream.OpeningAlone),
            genre,
            Of(Facet.Form),
            tracks.Definitions.ToDictionary(x => x.Key, x => x.Value.Role),
            !absent.Contains(TrackRole.Drum),
            drumJob == DrumJob.Groove,
            Stream(SongStream.HookIntro),
            SongParts.All.Except(absent).ToHashSet(),
            takes,
            structure.KeyOf
        );
        var plan = formGenerator.Plan(sectionIds);
        // a section in a meter of its own now and then, a chorus the likelier, each drawing from a stream of its own, or the
        // one the editor sets it
        var meterValues = SectionMeter.Generate(
            id => SongGenerator.CreateStream(seed, SongStream.SectionMeter, structure.KeyOf(id)),
            meter,
            id => sectionGenerator.Facets(id)[Facet.Feel],
            drawn,
            sectionIds[0],
            structure.Roles,
            genre,
            departs,
            sets,
            structure.KeyOf
        );
        var phrasePool = genre.Pool<int>(GenreChoices.Phrases, GenreChoices.PhrasesName);
        // a section's meter in its phrases, the one it plays and the one it drew alike, each drawn from a stream of its own:
        // its pattern several phrases where a genre has longer progressions, by its own facet, as every section's meter is,
        // and its phrase of three bars or of four and two now and then
        Meter Phrased(int id, Meter sectionMeter)
        {
            var phrased = phrasePool is null
                ? sectionMeter
                : sectionMeter with
                {
                    Phrases = SongGenerator.CreateStream(seed, SongStream.SectionPhrases, structure.KeyOf(id))
                        .Pick(ByConvention.Weigh(GenreChoices.PhraseWeights, sectionGenerator.Facets(id)[Facet.Form], phrasePool))
                };
            return phrased with
            {
                PhraseBars = PhraseLengths.Draw(SongGenerator.CreateStream(seed, SongStream.SectionPhraseBars, structure.KeyOf(id)), sectionGenerator.Facets(id)[Facet.Form], genre, phrased.Phrases)
            };
        }
        meterValues = meterValues.ToImmutableDictionary(x => x.Key, x => x.Value with { Drawn = Phrased(x.Key, x.Value.Drawn), Used = Phrased(x.Key, x.Value.Used) });
        var sectionMeters = meterValues.ToImmutableDictionary(x => x.Key, x => x.Value.Used);
        StateTrace.RecordSong(TracePoints.SectionMeter, string.Join(", ", sectionMeters.Select(x => $"{x.Key} {x.Value}")), sectionMeters);
        // the sections the editor sets a meter other than they drew, and every section's meter with some of theirs as drawn,
        // which the song's swing as drawn is reckoned by, and what each set reaches song-wide
        int[] metersSet = [..meterValues.Where(x => !x.Value.Used.Equals(x.Value.Drawn)).Select(x => x.Key).Order()];
        ImmutableDictionary<int, Meter> DrawnAt(IEnumerable<int> ids) => ids.Aggregate(sectionMeters, (meters, id) => meters.SetItem(id, meterValues[id].Drawn));
        var drawnMeters = DrawnAt(metersSet);
        // how the song swings, which its tempo sets the notes of, every meter of its sections, the base's, so that an order
        // edited leaves it as it was, from a stream of its own
        Swing SwingOver(ImmutableDictionary<int, Meter> meters, double? given) =>
            Groove.Generate(Stream(SongStream.Groove), commonStateMap.GetStateValue(StateKinds.Tempo), songUnconventionality[Facet.Feel], meter, meters.Values, given, genre);
        var swing = SwingOver(sectionMeters, overrides.Swing);
        // and the swing it would have drawn, from its sequence again where one is given or a meter set, by the meters drawn
        var drawnSwing = overrides.Swing is null && metersSet.Length == 0 ? swing : SwingOver(drawnMeters, null);
        // and whether a bar of three pulses waltzes, a decision of its own from a stream of its own
        Swing Waltzed(ImmutableDictionary<int, Meter> meters, Swing swung) =>
            Groove.Waltz(Stream(SongStream.Waltz), commonStateMap.GetStateValue(StateKinds.Tempo), songUnconventionality[Facet.Feel], meter, meters.Values, swung, genre);
        swing = Waltzed(sectionMeters, swing);
        StateTrace.RecordSong(TracePoints.Swing, $"{swing.Delay:F3} of {swing.Period}, lilt {swing.Lilt:F3}, waltz {swing.Waltz:F3}", swing);
        // a hook intro where the song has a chorus to quote, and where it has none another of the genre's intros
        var hookPlanned = plan.Intro == IntroKind.Hook;
        var hook = SongFormGenerator.HookOf(sectionIds, structure.Roles, sectionMeters);
        if (plan.Intro == IntroKind.Hook && hook is null)
            plan = formGenerator.WithoutHook(plan);
        // or none, where it is given off, its draws made all the same; one given on plays where the song draws one
        if (overrides.Intro == false)
            plan = plan with { Intro = IntroKind.Cold, HalfCountIn = false, First = null };
        else if (overrides.Intro == true && plan.Intro == IntroKind.Cold)
            overridden.Add(new Overridden("intro", "the song starts with its first section"));
        // an intro's entries over the first section's first phrase, as long as its phrase is, one taken in a hook's place too
        if (plan.Intro == IntroKind.Entries && !plan.Window.IsBefore)
            plan = plan with { Window = plan.Window with { Bars = sectionMeters[sectionIds[0]].PhraseBars } };
        StateTrace.RecordSong(TracePoints.OpeningAlone, $"{plan.First?.ToString() ?? "none"}", plan.First);

        // every section's drums, drawn before the sections are made, every drum of the song's groove in one of them at
        // least, from a stream of its own, where the song plays drums
        // a section's place in the form, its drums drawn by it
        SectionPlan PlanOf(int id) => new(id, id == plan.TonicHomeSectionId, id == sectionIds[0], structure.Roles[id], sectionMeters[id]);
        // every section's, the base's, the order's first first, whose harmony a loop's planning reads
        var plannedDrums = drawn.Prepend(sectionIds[0]).Distinct().ToImmutableDictionary(id => id, id => sectionGenerator.DrawDrums(PlanOf(id)));
        // every drum of the song's in a section, those drawn again as a section of the kit as a plan has them
        ImmutableDictionary<int, SectionDrums> Covered(ImmutableDictionary<int, SectionDrums> planned, Func<int, SectionDrums> asKit) => absent.Contains(TrackRole.Drum)
            ? planned
            : DrumCoverage.Cover(Stream(SongStream.DrumCoverage), tracks.SongDrums, planned, drawn.CountBy(x => x).ToDictionary(), asKit);
        // and with their drums' roles set, each drum joined where the song joins it with none set, so that a role set moves
        // another section's drums only to keep every drum heard (DrumCoverage.CoverAlike), its drums with none set beside them
        (ImmutableDictionary<int, SectionDrums> Drums, ImmutableDictionary<int, SectionDrums> Unset) CoveredAsSet(ImmutableDictionary<int, SectionDrums> planned, Func<int, SectionDrums> asKit)
        {
            var unset = Covered(planned.ToImmutableDictionary(x => x.Key, x => x.Value.Unset()), id => asKit(id).Unset());
            return (absent.Contains(TrackRole.Drum) ? planned
                : DrumCoverage.CoverAlike(Stream(SongStream.DrumCoverage), tracks.SongDrums, planned, unset, drawn.CountBy(x => x).ToDictionary(), asKit), unset);
        }
        var (sectionDrums, unsetDrums) = CoveredAsSet(plannedDrums, id => sectionGenerator.DrawDrums(PlanOf(id), isPercussionOnly: false));
        // what each section drew and plays of its drums' roles, recorded once every drum is heard, for its every appearance
        foreach (var (id, drums) in sectionDrums.OrderBy(x => x.Key))
            foreach (var value in drums.RoleValues)
                SongSets.Record(id, value);
        // what the meters set reach song-wide, as the song would play with every one of them as drawn: its swing and its waltz
        // and its hook intro, the riff intro's added once the sections are made
        bool HookOver(ImmutableDictionary<int, Meter> meters) => hookPlanned && overrides.Intro != false && SongFormGenerator.HookOf(sectionIds, structure.Roles, meters) is not null;
        Swing SwungOver(ImmutableDictionary<int, Meter> meters) => Waltzed(meters, SwingOver(meters, overrides.Swing));
        var metersReach = metersSet.Length == 0 ? null : new MetersReach(SwungOver(drawnMeters), HookOver(drawnMeters));
        // what a section's meter set reaches beyond its bars, as the song would play with its meter as drawn and every other
        // section's as it plays: its loop, its cadence's deceiving, its breakdown and, in a song with drums, the drums of every
        // section, each drawn again from its own stream as the song drew it, nothing traced; and whether it takes a part in
        // moving the swing, the waltz or the hook intro song-wide, alone among the sets or beside them (MeterReach)
        MeterReach ReachOf(int id)
        {
            using var pause = StateTrace.Pause();
            var drawnPlan = PlanOf(id) with { Meter = meterValues[id].Drawn };
            var (drawnLooped, drawnDeceives) = sectionGenerator.InMeter(drawnPlan);
            var drawnDrums = CoveredAsSet(plannedDrums.SetItem(id, sectionGenerator.DrawDrums(drawnPlan, drawnLooped, null)),
                other => other == id ? sectionGenerator.DrawDrums(drawnPlan, drawnLooped, false) : sectionGenerator.DrawDrums(PlanOf(other), isPercussionOnly: false)).Drums;
            // the meters with this set alone of them, and with every set but this
            var (alone, without) = (DrawnAt(metersSet.Where(x => x != id)), DrawnAt([id]));
            var (swingAlone, swingWithout) = (SwungOver(alone), SwungOver(without));
            return new MeterReach(drawnLooped, sectionGenerator.BreaksDown(drawnPlan, drawnLooped), drawnDeceives,
                absent.Contains(TrackRole.Drum) ? [] : [..sectionDrums.Keys.Order().Where(x => !sectionDrums[x].PlaysAs(drawnDrums[x]))],
                !swingAlone.PairsAs(metersReach!.DrawnSwing) || !swingWithout.PairsAs(swing),
                Math.Abs(swingAlone.Waltz - metersReach.DrawnSwing.Waltz) > 1e-9 || Math.Abs(swingWithout.Waltz - swing.Waltz) > 1e-9,
                HookOver(alone) != metersReach.DrawnHookIntro || HookOver(without) != HookOver(sectionMeters));
        }
        meterValues = meterValues.ToImmutableDictionary(x => x.Key, x => metersSet.Contains(x.Key) ? x.Value with { Reach = ReachOf(x.Key) } : x.Value);
        // how many times more a song that fades or strips plays its last section, by how often the section plays its pattern
        static int Fading(EndingKind ending, int plays) => ending is not (EndingKind.Fade or EndingKind.Strip) ? 0 : plays == 1 ? 2 : 1;
        bool Repeats(bool drawn, int fades) =>
            drawn && fades == 0 && sectionIds.Take(sectionIds.Length - 1).Contains(sectionIds[^1]) && structure.Roles[sectionIds[^1]] is not (SectionRole.Outro or SectionRole.Intro);
        // a last section that came back before played once more now and then, drawn here, which the length takes in
        var lastRepeatDrawn = Stream(SongStream.LastRepeat).TestProbability(SongForms.LastRepeatChance.At(songUnconventionality[Facet.Form], genre.Chance(GenreChoices.LastRepeat, "songs")));
        // or as given
        var lastRepeat = overrides.LastRepeat ?? lastRepeatDrawn;
        // a length given leans every section's plays alike, the lean whose song comes nearest it, the ending's plays too
        var playsLean = overrides.PlaysLean ?? length?.NearestLean(lean =>
        {
            // a deceiving section's last pass played again, its harmony drawn by its own draws whatever the lean, every
            // section's in the song's order, the first's first, which a loop's takes; each at its plays as drawn, never a
            // length the editor sets, so that the lean found and every section not set play as they would with no set, and a
            // section set plays its set's, the song longer or shorter by the difference; a known gap: every section's meter as
            // set, so that a meter set leans every section's passes anew where no lean is given, as the page always gives it
            var plays = drawn.Prepend(sectionIds[0]).Distinct().ToDictionary(id => id, id => sectionGenerator.PlannedPlays(id, structure.Roles[id], lean, sectionMeters[id].Phrases) is var drawn
                                                                            && sectionGenerator.Deceives(PlanOf(id)) && drawn >= 2 ? drawn + 1 : drawn);
            var fades = Fading(plan.Ending, plays[sectionIds[^1]]);
            var appearances = sectionIds.Length + (Repeats(lastRepeat, fades) ? 1 : 0);
            // and the intro's bars before the first section
            return SecondsOf(sectionIds.Sum(id => plays[id] * sectionMeters[id].PatternDuration)
                             + (appearances - sectionIds.Length + fades) * plays[sectionIds[^1]] * sectionMeters[sectionIds[^1]].PatternDuration
                             + SongFormGenerator.IntroDuration(plan, sectionMeters[sectionIds[0]], hook is { } quoted ? sectionMeters[quoted] : null));
        }) ?? 0;
        StateTrace.RecordSong(TracePoints.PlaysLean, $"{playsLean:F3}{(length is null ? "" : " for a length")}", (playsLean, length is not null));
        // every section is generated once, where it first plays
        var generateSection = ((Func<int, GeneratedSection>)(id => sectionGenerator.Generate(PlanOf(id), sectionDrums[id], playsLean)))
            .CacheGeneratedValues();
        // the first made first, whose harmony a section of a loop plays (SectionGenerator.Loop); every section draws from
        // sequences of its own, so the order they are made in changes none of them
        generateSection(sectionIds[0]);
        // and its melody placed afresh every time it plays, varied from the first as far as the song improvises
        var improvisation = MelodyLayers.GenerateImprovisation(Stream(SongStream.MelodyImprovisation), songUnconventionality[Facet.Melody]);
        StateTrace.RecordSection(TracePoints.MelodyImprovisation, SongTracks.MelodyTrack, 0, $"{improvisation:F2}", improvisation);
        // a song that fades out plays its last section once more, over which it fades, twice where it plays its pattern
        // only once, so that the fade takes two plays of its pattern at least, by the section's plays, a length set for every
        // appearance among them; a known gap: not by a variant's, so that a last appearance set a length of its own fades by
        // its section's plays
        var fading = Fading(plan.Ending, generateSection(sectionIds[^1]).Plays);
        // and a last section that came back before played once more now and then, as a last chorus is, where it does not
        // fade, from a stream of its own, the last section's lift moving to it
        var repeats = Repeats(lastRepeat, fading);
        if (overrides.LastRepeat == true && !repeats)
            overridden.Add(new Overridden("lastRepeat", fading > 0 ? "the song fades over its last section" : "the last section plays once where it never came back before"));
        int[] played = [..sectionIds, ..(repeats ? [sectionIds[^1]] : Array.Empty<int>()), ..Enumerable.Repeat(sectionIds[^1], fading)];
        // each appearance by what it is, its identity: the order's by its section's appearance in the base and its copy, the
        // tail's counted on after the base's, as many times as its section played before it where no order is given; and its
        // key by its section's and its identity, so that an appearance added or moved before it leaves it as it was
        ImmutableArray<(int Ordinal, int Copy)> identities =
        [
            ..order.Select(x => (drawn.Take(x.Base).Count(id => id == drawn[x.Base]), x.Copy)),
            ..played.Skip(sectionIds.Length).Select((id, tail) => (drawn.Count(x => x == id) + played.Skip(sectionIds.Length).Take(tail).Count(x => x == id), 0))
        ];
        // a take or a set of a section the song does not play now not applied, the section named by its role where it has one
        string NoSection(SectionKey section) => section.Value < 0 && Enum.IsDefined((SectionRole)~section.Value) ? $"the song has no {SongDescriptions.RoleName((SectionRole)~section.Value).ToLowerInvariant()} now" : "the song has no such section now";
        foreach (var take in overrides.Takes ?? [])
            if (take.Section is { } key && !played.Any(id => structure.KeyOf(id) == key))
                notApplied.Add(new NotApplied("take", NoSection(key)) { Section = key.Value, Part = PartOf(take), Concern = ConcernOf(take), Fill = FillOf(take), Letter = take.Letter, Appearance = take.Appearance });
        // a list in a bracket, of no section, said where it lands (LanePoints)
        foreach (var set in overrides.Sets ?? [])
            if (set.Bracket is null && !played.Any(id => structure.KeyOf(id) == set.Section))
                notApplied.Add(new NotApplied("set", NoSection(set.Section)) { Section = set.Section.Value, Choice = set.Choice, Part = PartOfSet(set), Appearance = set.Appearance });
        StateTrace.RecordSong(TracePoints.AppearanceIdentities, string.Join(", ", identities.Select(x => $"{x.Ordinal}.{x.Copy}")), identities);
        ImmutableArray<long> appearances = [..played.Select((id, index) => Seeds.Key(structure.KeyOf(id).Value, IdentityOf(identities[index])))];
        // an appearance with edits of its own made as a variant of its section, its takes and sets over the section's and its
        // harmony drawn by them, its trace recorded as the appearance's (StateTraceEntry.Appearance); the very section
        // otherwise, so that a song without such edits is as it was
        Appearance AppearanceAt(int index) => new(identities[index].Ordinal, identities[index].Copy);
        bool IsVariant(int index) => takes.HasOwn(structure.KeyOf(played[index]), AppearanceAt(index)) || sets.HasOwn(structure.KeyOf(played[index]), AppearanceAt(index));
        var variantAt = ((Func<int, GeneratedSection>)(index =>
        {
            using var recording = StateTrace.Of(index);
            return sectionGenerator.For(AppearanceAt(index)).Generate(PlanOf(played[index]), sectionDrums[played[index]], playsLean);
        })).CacheGeneratedValues();
        GeneratedSection MadeAt(int index) => IsVariant(index) ? variantAt(index) : generateSection(played[index]);
        ImmutableArray<int> variants = [..Enumerable.Range(0, played.Length).Where(IsVariant)];
        StateTrace.RecordSong(TracePoints.Variants, string.Join(", ", variants), variants);
        // a take or a set of an appearance the song does not play now not applied
        foreach (var take in overrides.Takes ?? [])
            if (take.Appearance is { } at && played.Any(id => structure.KeyOf(id) == take.Section) && !played.Where((id, index) => structure.KeyOf(id) == take.Section && AppearanceAt(index) == at).Any())
                notApplied.Add(new NotApplied("take", NoAppearance(at)) { Section = take.Section?.Value, Part = PartOf(take), Concern = ConcernOf(take), Fill = FillOf(take), Letter = take.Letter, Appearance = at });
        foreach (var set in overrides.Sets ?? [])
            if (set.Appearance is { } at && played.Any(id => structure.KeyOf(id) == set.Section) && !played.Where((id, index) => structure.KeyOf(id) == set.Section && AppearanceAt(index) == at).Any())
                notApplied.Add(new NotApplied("set", NoAppearance(at)) { Section = set.Section.Value, Choice = set.Choice, Part = PartOfSet(set), Appearance = at });
        // and who plays set of a part the song leaves out, which no appearance plays, where its appearance is played, told already
        // where it is not
        foreach (var set in overrides.Sets ?? [])
            if (set.Choice == SongSets.Plays.Name && absent.Contains(SongSets.PartOf(set.Option!))
                && played.Where((id, index) => structure.KeyOf(id) == set.Section && (set.Appearance is not { } at || AppearanceAt(index) == at)).Any())
                notApplied.Add(new NotApplied("set", $"the song has no {SongDescriptions.PartName(SongSets.PartOf(set.Option!))}")
                    { Section = set.Section.Value, Choice = set.Choice, Part = set.Option, Appearance = set.Appearance });
        // and an instrument or a sound set a part the song leaves out alike
        foreach (var set in overrides.Sets ?? [])
            if (SongSets.PartOfEntry(set.Choice, set.Option) is { } part && absent.Contains(part) && set.Bracket is null
                && played.Where((id, index) => structure.KeyOf(id) == set.Section && (set.Appearance is not { } at || AppearanceAt(index) == at)).Any())
                notApplied.Add(new NotApplied("set", $"the song has no {SongDescriptions.PartName(part)}")
                    { Section = set.Section.Value, Choice = set.Choice, Part = SongSets.NameOfPart(part), Appearance = set.Appearance });
        // and a drum's role set of a drum the song does not have, in a song with drums, where its section is played
        foreach (var set in overrides.Sets ?? [])
            if (SongSets.DrumOfEntry(set.Choice) is { } drum && !absent.Contains(TrackRole.Drum) && !tracks.SongDrums.Contains(drum) && played.Any(id => structure.KeyOf(id) == set.Section))
                notApplied.Add(new NotApplied("set", $"the song has no {drum.Name.ToLowerInvariant()}")
                    { Section = set.Section.Value, Choice = set.Choice, Part = SongSets.NameOfPart(TrackRole.Drum), Appearance = set.Appearance });
        // a stream of each appearance's own, as a take of its section has it, as the song's are (AppearanceStream)
        IGenerationContext AppearanceStream(SongStream stream, int index) =>
            new GenerationContext(takes.Apply(Placed(seed, stream, appearances[index]), stream, StreamPlace.OfAppearance(index), structure.KeyOf(played[index]), null));
        StateTrace.RecordSong(TracePoints.LastRepeat, $"{repeats}", repeats);
        // and its first pass a breakdown now and then, a genre's, from a stream of its own
        var breakdownChorus = Stream(SongStream.BreakdownChorus).TestProbability(SongForms.BreakdownChorusChance.At(songUnconventionality[Facet.Form], genre.Chance(GenreChoices.LastRepeat, "breakdown")))
                              && repeats;
        StateTrace.RecordSong(TracePoints.BreakdownChorus, $"{breakdownChorus}", breakdownChorus);
        // the later in the song, the more, and with the energy of its own place in the song against the section's average,
        // its parts only joining as it comes back
        // its section's arc measured as the section's energy measures it, by the form's places, a last repeat and a fade
        // left out, so that each appearance's energy is its own place's in the played song
        double Place(int index) => played.Length > 1 ? index / (double)(played.Length - 1) : 0.5;
        double FormPlace(int index) => drawn.Length > 1 ? index / (double)(drawn.Length - 1) : 0.5;
        var averagePlaces = drawn.Select((id, index) => (id, index)).GroupBy(x => x.id).ToDictionary(x => x.Key, x => x.Average(y => FormPlace(y.index)));
        var restedBefore = new Dictionary<int, ImmutableHashSet<TrackRole>>();
        var solos = new Dictionary<int, SoloPlan>();
        var sections = new List<GeneratedSection>();
        // how loud and busy each appearance is meant to be: its section's energy, its variant's where it has one, stepped by its
        // place in the song
        var energySteps = played.Select((id, index) => SectionEnergy.AppearanceStep(Place(index), averagePlaces[id], SectionEnergy.ContrastOf(genre))).ToArray();
        List<double> energies = [..played.Select((id, index) => MadeAt(index).Energy + energySteps[index])];
        // the parts held back at the song's start, each entering at a later section, from a stream of their own
        var lateEntries = LateEntries.Generate(
            Stream(SongStream.LateEntries),
            played,
            [..energies],
            songUnconventionality[Facet.Form],
            absent
        );
        // but the part the song opens on alone, which plays from the start, its draws made all the same; and the riff of an
        // intro a later section plays the lines of, which the intro plays steady, its riff in it whatever it draws, so that the
        // section is heard to play it again, the assembly bringing it in first (SongFormGenerator.Assemble)
        if (plan.First is { } opening)
            lateEntries = lateEntries.Remove(opening);
        var riffIntro = structure.Roles[played[0]] == SectionRole.Intro && played.Any(id => generateSection(id).LinesFrom == played[0]);
        // and as it would with every meter set as drawn, a section looping the intro or not as it would, its riff held back or not
        if (metersReach is not null)
            metersReach = metersReach with
            {
                RiffIntro = riffIntro, RiffLate = lateEntries.ContainsKey(TrackRole.Riff),
                DrawnRiffIntro = structure.Roles[played[0]] == SectionRole.Intro
                                 && played.Any(id => meterValues[id].Reach is { } reach ? reach.DrawnLooped : generateSection(id).LinesFrom == played[0])
            };
        if (riffIntro)
            lateEntries = lateEntries.Remove(TrackRole.Riff);
        StateTrace.RecordSong(TracePoints.LateEntries, string.Join(", ", lateEntries.Select(x => $"{x.Key} at {x.Value}")), lateEntries);
        // every appearance's parts, a part held back yet soloing no sooner than it comes in
        IReadOnlyCollection<TrackRole>[] partsAt = [..played.Select((_, index) => SongParts.All.Except(absent).Except(lateEntries.Where(x => index < x.Value).Select(x => x.Key)).ToArray())];
        // no solo over a breakdown, whose band rests to its chugs, nor over a calm section, whose guitars rest to its broken
        // chords, nor over a breakdown chorus, built up from the voice
        // nor over the head played out, a cycle's last pass of three or more, the head, the solos and the head again, its body's
        // last sections, from a sequence of its own
        int[] body = [..played.Select((id, index) => (id, index)).Where(x => structure.Roles[x.id] is not (SectionRole.Intro or SectionRole.Outro)).Select(x => x.index)];
        // the head the form's own last pass, and every appearance the song adds after it, a last repeat's and a fade's,
        // which replay it
        var formBody = body.Where(x => x < sectionIds.Length).ToArray();
        var headsOut = Stream(SongStream.HeadOut).TestProbability(SongForms.HeadOutChance.At(songUnconventionality[Facet.Form])) && structure.Pass > 0 && formBody.Length >= 3 * structure.Pass;
        var head = headsOut ? formBody[^structure.Pass..].Concat(body.Where(x => x >= sectionIds.Length)).ToHashSet() : [];
        StateTrace.RecordSong(TracePoints.HeadOut, $"{headsOut}", headsOut);
        // nor over the appearances a stripped song adds for its ending, whose parts leave one by one, which a solo resting
        // them would leave none of
        bool Strips(int index) => plan.Ending == EndingKind.Strip && index >= played.Length - fading;
        // the rule keeping every solo out of an appearance, with its words, none where it plays one
        (StageRule Rule, string Cause)? KeepsOut(int index) =>
            generateSection(played[index]) is { Breakdown: true } ? (StageRule.Breakdown, "a breakdown plays no solo, its band resting to its chugs")
            : generateSection(played[index]) is { Form.Kind: SectionFormKind.Calm } ? (StageRule.Calm, "a calm section plays no solo, its guitars resting to its broken chords")
            : breakdownChorus && index == sectionIds.Length - 1 ? (StageRule.Breakdown, "a breakdown chorus builds up from the voice, with no solo")
            : head.Contains(index) ? (StageRule.Requires, "the head played out plays the tune, with no solo")
            : Strips(index) ? (StageRule.Requires, "the song's ending leaves its parts one by one, with none left to solo over")
            : null;
        bool PlaysNoSolo(int index) => KeepsOut(index) is not null;
        // a later appearance played as a solo now and then, each from a sequence of its own, by the section's facets, and
        // one the soloist's where the song has it, in an appearance that plays one; and what a solo set there takes of its
        // draws, made all the same
        SoloDraw[] soloDraws = [..played.Select((id, index) => Composition.Solos.DrawWhole(AppearanceStream(SongStream.Solos, index), index, structure.Roles[id], generateSection(id).Facets, partsAt[index], genre))];
        var placedSolos = Composition.Solos.WithSoloist(
            Stream(SongStream.SoloistSolo),
            [..soloDraws.Select(x => x.Solo)],
            [..played.Select(id => structure.Roles[id])],
            [..played.Select(id => generateSection(id).Facets[Facet.Melody])],
            [..SongParts.All.Except(absent)],
            [..played.Select((_, index) => PlaysNoSolo(index))],
            genre
        );
        // the appearance the song placed its solo part's own solo in, where it placed one
        var soloistPlace = Enumerable.Range(0, played.Length).Where(index => !ReferenceEquals(placedSolos[index], soloDraws[index].Solo)).Cast<int?>().FirstOrDefault();
        // and its solo's ways, each from a sequence of its own, drawn whatever the solo: a pitched solo trading with the drums
        // now and then, a solo on the melody rolling round the tune, one played by two parts together a third apart, a
        // pitched solo's later passes backed, which part backs it and whether it plays left to the appearance
        // (GeneratedSection.Appear), and a drum solo over the band's hits
        SoloWaysDrawn[] soloWays =
        [
            ..played.Select((id, index) =>
            {
                var facets = generateSection(id).Facets;
                var trades = Composition.Solos.DrawTrade(AppearanceStream(SongStream.SoloTrades, index), facets[Facet.Melody], genre);
                var rolls = Composition.Solos.DrawRolls(AppearanceStream(SongStream.SoloRolls, index), facets[Facet.Melody], genre);
                var (twins, twinStep) = Composition.Solos.DrawTwin(AppearanceStream(SongStream.SoloTwins, index), facets[Facet.Melody], genre);
                var (backs, backKind) = Composition.Solos.DrawBackground(AppearanceStream(SongStream.SoloBackgrounds, index), facets[Facet.Form], genre);
                var (hits, second) = Composition.Solos.DrawHits(AppearanceStream(SongStream.SoloHits, index), facets[Facet.Groove], genre);
                return new SoloWaysDrawn(trades, rolls, twins, twinStep, backs, backKind, hits, second);
            })
        ];
        // and who solos and how as the editor sets it over what each appearance drew (SongSets.Soloing, SongSets.SoloWays),
        // none where it plays none, the drums marking the form soloing and trading in none, recorded with what it would play
        // with none set; the appearances a twin joins, which the trace records
        var soloValues = ImmutableDictionary.CreateBuilder<(int, string, string), SectionValueTrace>();
        var soloCauses = ImmutableDictionary.CreateBuilder<(int, string, string), string>();
        SoloPlace[] soloPlaces =
        [
            ..played.Select((id, index) => new SoloPlace(index, id, structure.KeyOf(id), sets.At(AppearanceAt(index)), soloDraws[index], placedSolos[index], soloWays[index],
                partsAt[index], [..SongParts.All.Except(absent)], KeepsOut(index), drumJob != DrumJob.Groove, stopTimeSkipped))
        ];
        SoloDecision.Decided[] soloDecided = [..soloPlaces.Select(SoloDecision.Decide)];
        foreach (var (decided, index) in soloDecided.Select((x, i) => (x, i)))
        {
            foreach (var value in decided.Values)
                soloValues[(index, value.Choice, value.Option!)] = value;
            foreach (var (key, cause) in decided.Causes)
                soloCauses[(index, key.Choice, key.Option)] = cause;
        }
        // the parts a solo set otherwise than it would play unset moves in each appearance, which its section's later
        // appearances follow
        var soloMoved = ImmutableDictionary.CreateBuilder<int, ImmutableHashSet<TrackRole>>();
        for (var index = 0; index < played.Length; index++)
        {
            cancellation.ThrowIfCancellationRequested();
            var id = played[index];
            var solo = soloDecided[index].Solo;
            var energyStep = energySteps[index];
            var section = MadeAt(index).Appear(
                IdentityOf(identities[index]),
                SongMap.TimesBefore(played, index) == 0,
                Tilt.Of(MelodyLayers.ImprovisationGrowth, Place(index)).Chance(improvisation, 1),
                energyStep,
                energies[index] > songStateMap.GetStateValue(CompositionStateKinds.Energy) + 1e-9,
                restedBefore.GetValueOrDefault(id, []),
                // an intro of entries builds the first section's parts up itself, and an intro a verse plays over plays steady;
                // and a stripped song's appearances added for its ending, whose parts leave one by one as their texture
                index == 0 && (plan.Intro == IntroKind.Entries || riffIntro) || Strips(index),
                solo,
                [..lateEntries.Where(x => index < x.Value).Select(x => x.Key)],
                // and the part the song opens on alone in the first
                [..lateEntries.Where(x => index == x.Value).Select(x => x.Key), ..index == 0 && plan.First is { } first ? [first] : Array.Empty<TrackRole>(), ..index == 0 && riffIntro ? [TrackRole.Riff] : Array.Empty<TrackRole>()],
                breakdownChorus && index == sectionIds.Length - 1,
                // and the values the editor sets the appearance that land in it, as it has them, its own over its section's
                new AppearanceSets(sets.At(AppearanceAt(index)), id, structure.KeyOf(id), index)
            );
            // as loud as its energy's step from the section's, by the lift's measure of loudness, so that its last chorus
            // plays the louder, and its energy the appearance's, which the fills and the lifts into it read
            section = section with
            {
                Timeline = section.Timeline.MergeStateMap(StateMap.FromStates([StateKinds.Velocity.CreateState(FormLayers.LiftVelocity * energyStep)])),
                Energy = section.Energy + energyStep
            };
            StateTrace.RecordSection(TracePoints.AppearanceEnergy, SectionGenerator.SectionTrace, id, $"{section.Energy:F2}", (index, section.Energy));
            // and its backgrounds as the appearance, arranged, backs its solo, set or not
            var (backgrounds, backgroundsCause) = SoloDecision.DecideBackgrounds(soloPlaces[index], section.BackingCause);
            soloValues[(index, backgrounds.Choice, backgrounds.Option!)] = backgrounds;
            if (backgroundsCause is not null)
                soloCauses[(index, backgrounds.Choice, backgrounds.Option!)] = backgroundsCause;
            if (section.Resting.SymmetricExcept(section.RestingWith(soloDecided[index].Unset)) is { IsEmpty: false } moved)
                soloMoved[index] = moved;
            if (solo is not null)
            {
                solos[index] = solo;
                StateTrace.RecordSection(TracePoints.Solo, SectionGenerator.SectionTrace, id, $"{string.Join(", ", solo.Soloists)} {solo.Mode}", (index, solo));
                if (soloDecided[index].Twinned)
                    StateTrace.RecordSection(TracePoints.SoloTwin, SectionGenerator.SectionTrace, id, $"{solo.Soloists[^1]}", (index, solo.Soloists[^1]));
            }
            if (section.Background is { } background)
                StateTrace.RecordSection(TracePoints.SoloBackground, SectionGenerator.SectionTrace, id, $"{background.Part} {background.Kind}", (index, background.Part, background.Kind));
            restedBefore[id] = section.Resting;
            StateTrace.RecordSection(TracePoints.Arrangement, SectionGenerator.SectionTrace, id, string.Join(", ", section.Resting.Order()), section.Resting);
            if (section.Voiced)
                StateTrace.RecordSection(TracePoints.Voice, SectionGenerator.SectionTrace, id, $"{index}", index);
            StateTrace.RecordSection(TracePoints.Texture, SectionGenerator.SectionTrace, id, $"{section.TextureKind}", (index, section.TextureKind, section.PhraseSilent, section.AloneParts));
            sections.Add(section);
        }
        ImmutableArray<int> heavy = [..sections.Select((x, i) => (x, i)).Where(x => x.x.Form.Kind == SectionFormKind.Heavy).Select(x => x.i)];
        StateTrace.RecordSong(TracePoints.HeavyAppearances, string.Join(", ", heavy), heavy);

        // every part that solos a soloist of its own, whose solos sound like one player's, and the solo part wherever it plays,
        // whose answers are in its solos' vocabulary, each from a sequence of its own, by the melody facet, and the drummer by
        // the fills facet
        var soloing = solos.Values.SelectMany(x => x.Soloists);
        // and the riff where its twin leads a section, played as the riff's solos are
        if (sections.Any(x => x.TwinLead))
            soloing = soloing.Append(TrackRole.Riff);
        if (!absent.Contains(TrackRole.Solo) && tracks.Definitions.Values.Any(x => x.Role == TrackRole.Solo))
            soloing = soloing.Append(TrackRole.Solo);
        var soloists = soloing.Distinct().ToDictionary(
            role => role,
            role => Soloist.Generate(
                SongGenerator.CreateStream(seed, SongStream.Soloist, (int)role),
                songUnconventionality[role == TrackRole.Drum ? Facet.Fills : Facet.Melody],
                songUnconventionality[Facet.Sound],
                role == TrackRole.Drum ? Soloist.DrumsProgram : tracks.Definitions.Values.OfType<PitchInstrumentTrack>().Single(x => x.Role == role).InstrumentCode,
                genre.Chance(GenreChoices.Effects, "soloBends"),
                genre.Chance(GenreChoices.SoloLanding, "runs"),
                VelocityLayers.SpreadOf(genre)) with
            {
                // and whether it ghosts its licks, a pitched soloist's, from a sequence of its own
                Ghosts = role != TrackRole.Drum && SongGenerator.CreateStream(seed, SongStream.SoloGhosts, (int)role)
                    .TestProbability(Articulations.SoloGhostChance.At(songUnconventionality[Facet.Sound], genre.Chance(GenreChoices.Articulation, "soloGhosts"))),
                // and how often its phrases come in on a pickup, a pitched soloist's, a drummer's opening on its groove at the bar
                PickupChance = role == TrackRole.Drum ? 0 : Soloist.PickupChances.At(songUnconventionality[Facet.Melody], genre.Chance(GenreChoices.SoloStyle, "pickups")),
                // and how often it approaches a note chromatically, a pitched soloist's
                ChromaticChance = role == TrackRole.Drum ? 0 : Soloist.ChromaticChances.At(songUnconventionality[Facet.Melody], genre.Chance(GenreChoices.SoloStyle, "chromatic")),
                // and how often it displaces a motif it restates, a pitched soloist's
                DisplaceChance = role == TrackRole.Drum ? 0 : Soloist.DisplaceChances.At(songUnconventionality[Facet.Melody]),
                // and whether it riffs on the band's rhythm, a pitched soloist's, from a sequence of its own
                Riffs = role != TrackRole.Drum && SongGenerator.CreateStream(seed, SongStream.SoloRhythm, (int)role)
                    .TestProbability(Soloist.RiffChances.At(songUnconventionality[Facet.Melody], genre.Chance(GenreChoices.SoloStyle, "rhythm"))),
                // and whether it leaves space, a pitched soloist's, from a sequence of its own
                Spacious = role != TrackRole.Drum && SongGenerator.CreateStream(seed, SongStream.SoloSpace, (int)role)
                    .TestProbability(Soloist.SpaceChances.At(songUnconventionality[Facet.Melody], genre.Chance(GenreChoices.SoloStyle, "space"))),
                // and its patterns, a pitched soloist's, each from a sequence of its own
                OwnFigures = role != TrackRole.Drum && SongGenerator.CreateStream(seed, SongStream.SoloOwnFigures, (int)role)
                    .TestProbability(Soloist.OwnFigureChances.At(songUnconventionality[Facet.Melody], genre.Chance(GenreChoices.SoloPatterns, "figures"))),
                Repeats = role != TrackRole.Drum && SongGenerator.CreateStream(seed, SongStream.SoloRepeats, (int)role)
                    .TestProbability(Soloist.RepeatChances.At(songUnconventionality[Facet.Melody], genre.Chance(GenreChoices.SoloPatterns, "repeats"))),
                Settles = role != TrackRole.Drum && SongGenerator.CreateStream(seed, SongStream.SoloSettles, (int)role)
                    .TestProbability(Soloist.SettleChances.At(songUnconventionality[Facet.Melody], genre.Chance(GenreChoices.SoloPatterns, "settles")))
            });
        // and a pitched soloist's own figures, from a sequence of their own
        soloists = soloists.ToDictionary(x => x.Key, x => x.Key == TrackRole.Drum ? x.Value
            : x.Value.DrawFigures(SongGenerator.CreateStream(seed, SongStream.SoloFigures, (int)x.Key), songUnconventionality[Facet.Melody]));
        foreach (var (role, soloist) in soloists)
            StateTrace.RecordSong(TracePoints.Soloist, $"{role}", (role, soloist));

        // the song put together as planned, and the lines the drums mark, then every stage after it in its order
        cancellation.ThrowIfCancellationRequested();
        // a section's last bar cut short before the next now and then, each from a stream of its own, by its own facet
        var shortBars = ShortBars.Draw(id => SongGenerator.CreateStream(seed, SongStream.ShortBars, structure.KeyOf(id)), drawn.Distinct(), id => sectionGenerator.Facets(id)[Facet.Form], genre, departs);
        StateTrace.RecordSong(TracePoints.ShortBars, string.Join(", ", shortBars.Order()), shortBars);
        ImmutableArray<Appearance> appearancesAt = [..Enumerable.Range(0, played.Length).Select(AppearanceAt)];
        var form = formGenerator.Assemble(plan, played, appearances, appearancesAt, sections, shortBars, plan.Intro == IntroKind.Hook ? hook : null, riffIntro);
        // and a bar pattern's take the section does not play, a section or an appearance not played told already: one
        // appearance's by that appearance as it was made, a variant's its own
        foreach (var take in overrides.Takes ?? [])
            if (take is { Part: { } part, Letter: { } letter }
                && played.Select((id, index) => (id, index)).Where(x => structure.KeyOf(x.id) == take.Section && (take.Appearance is not { } own || AppearanceAt(x.index) == own)).ToArray() is [var first, ..] at
                && LetterNotPlayed(take.Appearance is null ? generateSection(first.id) : MadeAt(first.index), [..at.Select(x => sections[x.index])], part.Source(), letter, x => structure.Roles[x]) is { } reason)
                notApplied.Add(new NotApplied("take", reason) { Section = take.Section?.Value, Part = PartOf(take), Concern = ConcernOf(take), Fill = FillOf(take), Letter = letter, Appearance = take.Appearance });
        // and a fill's take no fill can play, a section or an appearance not played told already: in a song without drums or
        // whose drums mark its form, and where none of the appearances it reaches starts at a line the drums may fill into, as
        // the form put together has its lines, decided before the fills it draws again: a first section with no intro to fill
        // from, one whose drums rest or come in late, a count-in's line, which lands alone
        foreach (var take in overrides.Takes ?? [])
            if (take is { Fill: true, Section: { } key }
                && played.Select((id, index) => index).Where(index => structure.KeyOf(played[index]) == key && (take.Appearance is not { } own || AppearanceAt(index) == own)).ToArray() is { Length: > 0 } at
                && (absent.Contains(TrackRole.Drum) ? "the song has no drums now"
                    : drumJob == DrumJob.Marks ? "the song's drums mark its form, playing no fills"
                    : !at.Any(index => form.Lines.Any(x => x.HasFill && Math.Abs(x.Position - form.Map.Sections[index].Start) < 1e-6)) ? "no fill can lead into it there now"
                    : null) is { } reason)
                notApplied.Add(new NotApplied("take", reason) { Section = key.Value, Part = PartOf(take), Fill = true, Appearance = take.Appearance });
        // and a part's take across the song where nothing of the part plays in any appearance: one with notes of its own
        // absent, resting, left out or with no notes in every section, and the soloist, whose notes are added after the
        // sections, soloing in none
        foreach (var take in overrides.Takes ?? [])
            if (take is { Section: null, Part: { } across }
                && (across.Source().HasNotesOfItsOwn()
                    ? sections.All(x => x.Absent.Contains(across.Source()) || x.Resting.Contains(across.Source()) || !x.HasNotes(across.Source()))
                    : !solos.Values.Any(x => x.Soloists.Contains(across.Source()))))
                notApplied.Add(new NotApplied("take", $"nothing of the {SongDescriptions.PartName(across.Source())} plays in the song now") { Part = PartOf(take) });
        return new SongDecisions(
            seed, genre, tracks, absent, songUnconventionality, meter, structure, sectionIds, played, sectionMeters, sections,
            solos, soloists, pinned, form, repeats, departs, commonStateMap, swing, scale, drumJob,
            // the song's effects, decided before its notes, the part playing its strong one among those it plays
            Expression.DrawSound(Stream(SongStream.Effects), songUnconventionality[Facet.Sound], genre, tracks.Definitions,
                tracks.Definitions.Where(x => !absent.Contains(x.Value.Role)).Select(x => x.Key).ToHashSet(),
                effect => SongGenerator.CreateStream(seed, SongStream.StrongEffects, (int)effect)), mood)
        {
            StopTimeSkipped = stopTimeSkipped, SectionEnergies = sectionEnergies.ToImmutableDictionary(x => x.Key, x => x.Value.GetStateValue(CompositionStateKinds.Energy)),
            SectionEnergiesAt = [..played.Select((id, index) => (IsVariant(index) ? sectionGenerator.For(AppearanceAt(index)) : sectionGenerator).EnergyAgainstSong(id))],
            Louder = [..energies.Select(x => x > songStateMap.GetStateValue(CompositionStateKinds.Energy) + 1e-9)],
            Edits = new SongEdits(notApplied.ToImmutable(), overridden.ToImmutable()),
            Sets = sets,
            Soloing = new SoloValues(soloValues.ToImmutable(), soloCauses.ToImmutable(), soloistPlace, soloMoved.ToImmutable()),
            MeterValues = meterValues,
            MetersReach = metersReach,
            Drums = sectionDrums,
            DrumsUnset = unsetDrums,
            Takes = takes,
            Chose = new SongChoices(drawnBase, drawnFacets, [..SongParts.All.Except(drawnAbsent)], drawnMood, drawnScale, drawnMeter,
                drawnCommon.GetStateValue(StateKinds.Tempo), drawnCommon.GetStateValue(StateKinds.KeyOffset), drawnSwing.Amount),
            VariantsAt = [..Enumerable.Range(0, played.Length).Select(index => IsVariant(index) ? new SectionVariant(played[index], AppearanceAt(index)) : SectionVariant.Of(played[index]))],
            AppearancesAt = appearancesAt,
            // a variant made where its appearance plays, the section itself once where it first plays
            MadeOf = variant => variant.Own is { } own ? variantAt(Enumerable.Range(0, played.Length).First(index => played[index] == variant.Id && AppearanceAt(index) == own)) : generateSection(variant.Id)
        };
    }

    /// <summary>Why an edit of one appearance of a section the song plays is not applied: the song does not play that appearance now.</summary>
    private static string NoAppearance(Appearance appearance) =>
        appearance.Copy > 0 ? "its added appearance is not in the song now" : "its appearance is not in the song now";

    /// <summary>A take's part by its name as the view gives it, none for its section's every draw, so that whoever edited it can tell which take was not applied.</summary>
    private static string? PartOf(Take take) => take.Part is { } part ? GenreChoices.Name(part.ToString()) : null;

    /// <summary>The part a who-plays set names, as a take's part is named, its option; none for another set (<see cref="SongSets.Plays" />).</summary>
    private static string? PartOfSet(Set set) => set.Choice == SongSets.Plays.Name ? set.Option : null;

    /// <summary>Whether a take is of the fill into its section, none for another, so that whoever edited it can tell which take was not applied.</summary>
    private static bool? FillOf(Take take) => take.Fill ? true : null;

    /// <summary>A take's concern by its name as the request gives it, none for a take of every draw, so that whoever edited it can tell which take was not applied.</summary>
    private static string? ConcernOf(Take take) => take.Concern is { } concern ? GenreChoices.Name(concern.ToString()) : null;

    /// <summary>
    ///     Why a section does not play a part's bar pattern that a take addresses (<see cref="Take.Letter" />), none where it
    ///     does: a loop's bass or riff playing the lines of the section it loops, a part that plays nothing of its own in any
    ///     of its appearances, absent, resting, left out by its form or its breakdown, or with no notes, and a letter past the
    ///     part's patterns there.
    /// </summary>
    /// <param name="section">The section as it was made.</param>
    /// <param name="appearances">Its appearances as they play.</param>
    /// <param name="part">The part, a riff's twin its riff.</param>
    /// <param name="roleOf">A section's role, by its id, which names the section a loop plays the lines of.</param>
    private static string? LetterNotPlayed(GeneratedSection section, ImmutableArray<GeneratedSection> appearances, TrackRole part, int letter, Func<int, SectionRole> roleOf)
    {
        var name = SongDescriptions.PartName(part);
        if (section.LinesFrom is { } source && part is TrackRole.Bass or TrackRole.Riff)
            return $"the {name} plays the {SongDescriptions.RoleName(roleOf(source)).ToLowerInvariant()}'s lines there";
        if (appearances.All(x => x.Absent.Contains(part) || x.Resting.Contains(part) || !x.HasNotes(part)))
            return $"nothing of the {name} plays in that section now";
        return letter < section.Patterns.GetValueOrDefault(part) ? null : $"there is no bar pattern {(char)('A' + letter)} of the {name} in that section now";
    }

    /// <summary>
    ///     An appearance's identity as its draws are keyed by: its section's appearance in the base, as many times as the
    ///     section played before it there, and another of it played again its own by its copy.
    /// </summary>
    internal static long IdentityOf((int Ordinal, int Copy) identity) => identity.Copy == 0 ? identity.Ordinal : Seeds.Key(identity.Ordinal, identity.Copy);

    /// <summary>
    ///     The song's layer of the generation state, which every section starts from: its rhythm, its note walk, and
    ///     the first entries of the chord pool, which the song's chords make the likeliest.
    /// </summary>
    private static StateMap CreateSongStateMap(
        IGenerationContext context,
        HarmonicUnconventionality unconventionality,
        RhythmicUnconventionality rhythmicUnconventionality
    )
    {
        return new StateMapBuilder(Layers.Song, perTrack: false)
            .AddRhythmLayer(rhythmicUnconventionality.Lean(RhythmLayers.Song))
            .Add(CompositionStateKinds.Rhythm.MaxRank, 2)
            .Add(CompositionStateKinds.Rhythm.Fullness, RhythmSettings.Fullness)
            .Add(CompositionStateKinds.Rhythm.Variation, RhythmSettings.Variation)
            .AddNoteWalkLayer()
            .Add(CompositionStateKinds.ChordPool.Collection, LayerStates.CreateChordPool(unconventionality))
            .Add(CompositionStateKinds.ChordPool.Index, LayerStates.ChordPoolIndex)
            .ToStateMap(context);
    }

    /// <summary>The song's key and tempo as it draws them, whether or not they are given.</summary>
    /// <param name="feel">The feel facet of the song's unconventionality, by which a genre's range of tempos is eased between its ends.</param>
    /// <param name="band">The third of the genre's tempo range the song plays in; none for the whole of it.</param>
    private static StateMap CreateCommonStateMap(IGenerationContext context, double feel, Genre genre, TempoBand? band)
    {
        return new StateMapBuilder(Layers.Song, perTrack: false)
            .Add(StateKinds.KeyOffset, Generators.Int(0, 12))
            // the dyadic draw of the tempo, or, where a genre gives a range of it, a tempo in the range at the song's feel,
            // leaning to its middle, or to an end as the genre has it
            .Add(StateKinds.Tempo, genre.Range(GenreChoices.Tempo, feel) is { } range ? c => SongGenerator.TempoIn(c, band is { } b ? SongGenerator.InBand(range, b) : range) : SongGenerator.TempoGenerator)
            .AddNoteDurationLayer()
            .ToStateMap(context);
    }

}

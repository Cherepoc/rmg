using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     Another take of a section's draws, or of one part's in it, as the editor asks for it (<see cref="SongOverrides.Takes" />):
///     its streams drawn again from seeds of the take's own, every other draw as it was. Take 0 is the song's own: given a
///     part under its section's take, it keeps the original, the part drawing its own as the song made them over what the
///     section shares taken again.
/// </summary>
/// <param name="Section">
///     The section, by what it is (<see cref="SongStructure.KeyOf" />), wherever it plays; none for a part across the song,
///     its draws taken again in every section, numbered from 1, after every take of a section, so that a section's take, its
///     part's and that part's take 0 there beat it; of no letter, concern nor appearance.
/// </param>
/// <param name="Part">The part whose draws are taken again in it; none for the section's every draw.</param>
/// <param name="Number">Which take, from 1, each its own draw; 0 a part's original kept.</param>
/// <param name="Letter">
///     The part's bar pattern whose bars are taken again, by its letter's index in the part's scheme in the section, 0 its
///     A to 25 its Z, every bar of that letter wherever the section plays, over the part's own take, numbered from 1; none
///     for every draw of the part. A riff's twin's is its riff's. The drums' redraws the letter's bar seeds of every drum,
///     the bars a drum sits out and the strokes it changes to staying as they were; a melody's letter that borrows another's
///     rhythm keeps that rhythm, its notes its own, and a take of the letter it borrows from moves its borrowers' rhythm too
///     (<see cref="PhraseScheme.Borrowed" />).
/// </param>
public sealed record Take(SectionKey? Section, TrackRole? Part, long Number, int? Letter)
{
    /// <summary>
    ///     The one appearance of the section the take plays in, none for every appearance: there it wins over a take for every
    ///     appearance, its section's or its part's, which still reach it where it has none of its own; its number names the
    ///     same draw as the take for every appearance of that number, the appearance only saying where it plays.
    /// </summary>
    public Appearance? Appearance { get; init; }

    /// <summary>
    ///     What of the section the take draws again, its chords or who plays, over the section's every draw, which takes the
    ///     rest; none for every draw of the section or its part's. Only of a section's take, numbered from 0, 0 its original
    ///     kept under the section's take, as a part's is (<see cref="SongTakes.ConcernOf" />).
    /// </summary>
    public TakeConcern? Concern { get; init; }

    /// <summary>
    ///     Whether the take is of the drums' fill into the section, its line at the start of each appearance, or of the one
    ///     appearance's: that line's fill and landing drawn again over the drums' seed as their own take or their section's has
    ///     it, every other line as it was; of the drums', of no letter nor concern, numbered from 1.
    /// </summary>
    public bool Fill { get; init; }
}

/// <summary>
///     What of a section a take draws again apart from the rest (<see cref="Take.Concern" />), each by a number of its own,
///     which its seed folds in and which must stay as it is.
/// </summary>
public enum TakeConcern
{
    /// <summary>Its chord changes: its scale and home, how often its chords change, its progression and its chords' scales and devices, whether it loops, its chords' shapes' pool.</summary>
    Chords = 1,

    /// <summary>Who plays: the parts it rests, the first time it plays and later, and its textures.</summary>
    Plays = 2
}

/// <summary>
///     An appearance of a section by what it is, wherever it plays: how many times the section played before it in the song's
///     drawn form, and its copy, 0 for the drawn appearance and from 1 for one the order plays again (<see cref="FormPlace" />);
///     a last repeat and a fade counted on after the drawn form's appearances.
/// </summary>
public readonly record struct Appearance(int Ordinal, int Copy);

/// <summary>
///     A section as an appearance plays it, which a stage decides once for: the section itself, as every appearance without
///     edits of its own plays it, or one appearance's own variant of it (<see cref="SectionGenerator.For" />).
/// </summary>
/// <param name="Id">The section's id.</param>
/// <param name="Own">The appearance whose own edits the variant plays; none for the section itself.</param>
internal readonly record struct SectionVariant(int Id, Appearance? Own)
{
    /// <summary>The section itself.</summary>
    public static SectionVariant Of(int id) => new(id, null);
}

/// <summary>
///     The takes a song is given, applied where a section's streams are made (<see cref="SectionGenerator" />): a stream of a
///     part's own drawn from the part's take where it has one, else from its section's, and a stream the section's parts
///     share from the section's alone, a part's take leaving its chords, who plays and its feel as they were.
/// </summary>
public sealed class SongTakes
{
    /// <summary>
    ///     The domain a take's seed is mixed through, a 64-bit constant no stream or place is, so that a take's seed is one
    ///     nothing else derives: <c>Derive(Derive(S, TakeDomain), Key(entry, n))</c>, S the stream's own seed.
    /// </summary>
    public const long TakeDomain = 0x5441_4B45_0000_0001;

    /// <summary>
    ///     The marker a bar pattern's take folds into its key after its section and part, a 64-bit constant no part is, so
    ///     that a letter's take of a number draws apart from its part's take of that number (<see cref="ApplyLetter" />).
    /// </summary>
    public const long LetterDomain = 0x4C45_5454_4552_0001;

    /// <summary>
    ///     The marker a concern's take folds into its key after its section, a 64-bit constant no part is, so that a concern's
    ///     take of a number draws apart from its section's take of that number (<see cref="Take.Concern" />).
    /// </summary>
    public const long ConcernDomain = 0x434F_4E43_4552_0001;

    /// <summary>
    ///     The marker a part's take across the song folds into its key in place of a section, a 64-bit constant no section key
    ///     is, so that it draws apart from every section's take of its part of that number (<see cref="Take.Section" />).
    /// </summary>
    public const long PartDomain = 0x5041_5254_0000_0001;

    /// <summary>
    ///     The marker a fill's take folds into its key after its section and part, a 64-bit constant no part nor letter is, so
    ///     that a fill's take of a number draws apart from its part's take of that number (<see cref="Take.Fill" />).
    /// </summary>
    public const long FillDomain = 0x4649_4C4C_0000_0001;

    private readonly ImmutableDictionary<(long Section, TrackRole? Part, TakeConcern? Concern, Appearance? At), long> _numbers;

    // a part's bar patterns' takes, by their section, part, a riff's twin's its riff, letter and appearance
    private readonly ImmutableDictionary<(long Section, TrackRole Part, int Letter, Appearance? At), long> _letters;

    // the parts' takes across the song, by their part, a riff's twin's its riff
    private readonly ImmutableDictionary<TrackRole, long> _across;

    // the takes of the drums' fill into a section, by the section and appearance
    private readonly ImmutableDictionary<(long Section, Appearance? At), long> _fills;

    // every track's part, by its number, which a stream by a track is drawn by
    private readonly IReadOnlyDictionary<int, TrackRole> _roles;

    // the appearance the takes are read in, its own winning over every appearance's; none for every appearance's alone
    private readonly Appearance? _at;

    /// <param name="roles">Every track's part, by its number, which a stream by a track is drawn by (<see cref="StreamScope.ByTrack" />).</param>
    public SongTakes(IEnumerable<Take> takes, IReadOnlyDictionary<int, TrackRole> roles)
    {
        var given = takes.ToArray();
        if (given.Any(x => x.Concern is not null && (x.Part is not null || x.Letter is not null)))
            throw new ArgumentException("A concern's take is of a section's, of no part nor letter.", nameof(takes));
        if (given.Any(x => x.Section is null && (x.Part is null || x.Letter is not null || x.Concern is not null || x.Appearance is not null)))
            throw new ArgumentException("A take across the song is of a part's, of no letter, concern nor appearance.", nameof(takes));
        if (given.Any(x => x.Fill && (x.Section is null || x.Part != TrackRole.Drum || x.Letter is not null || x.Concern is not null)))
            throw new ArgumentException("A fill's take is of the drums' in a section, of no letter nor concern.", nameof(takes));
        _fills = given.Where(x => x.Fill).ToImmutableDictionary(x => (x.Section!.Value.Value, x.Appearance), x => x.Number);
        var sectioned = given.Where(x => x.Section is not null && !x.Fill).ToArray();
        _numbers = sectioned.Where(x => x.Letter is null).ToImmutableDictionary(x => (x.Section!.Value.Value, x.Part?.Source(), x.Concern, x.Appearance), x => x.Number);
        _letters = sectioned.Where(x => x.Letter is not null).ToImmutableDictionary(
            x => (x.Section!.Value.Value, x.Part?.Source() ?? throw new ArgumentException("A bar pattern's take is of a part's.", nameof(takes)), x.Letter!.Value, x.Appearance), x => x.Number);
        _across = given.Where(x => x.Section is null).ToImmutableDictionary(x => x.Part!.Value.Source(), x => x.Number);
        _roles = roles;
    }

    private SongTakes(SongTakes takes, Appearance at)
    {
        _numbers = takes._numbers;
        _letters = takes._letters;
        _across = takes._across;
        _fills = takes._fills;
        _roles = takes._roles;
        _at = at;
    }

    /// <summary>The takes as an appearance of a section plays them, its own winning over every appearance's (<see cref="Take.Appearance" />).</summary>
    public SongTakes At(Appearance appearance) => new(this, appearance);

    /// <summary>Whether an appearance of a section has a take of its own, which it is made apart from the section's other appearances by (a variant).</summary>
    public bool HasOwn(SectionKey section, Appearance appearance) =>
        _numbers.Keys.Any(x => x.Section == section.Value && x.At == appearance) || _letters.Keys.Any(x => x.Section == section.Value && x.At == appearance);

    /// <summary>
    ///     A part's bar pattern's seed as the takes have it (<see cref="PatternGenerator.DrawSeeds" />): drawn again from the
    ///     take of its letter where it has one, mixed with the section, the part, the letter and the take's number, over the
    ///     seed as the part's or its section's take already has it; as it is where none is given.
    /// </summary>
    /// <param name="seed">The bar pattern's seed, derived from the part's stream as its own take has it.</param>
    /// <param name="part">The part, a riff's twin's its riff's (<see cref="TrackRoles.Source" />).</param>
    /// <param name="letter">The pattern's letter in the part's scheme in the section, 0 its A.</param>
    public ulong ApplyLetter(ulong seed, SectionKey section, TrackRole part, int letter) =>
        _at is { } at && _letters.TryGetValue((section.Value, part.Source(), letter, at), out var number) || _letters.TryGetValue((section.Value, part.Source(), letter, null), out number)
            ? Seeds.Derive(Seeds.Derive(seed, TakeDomain), Seeds.Key(Seeds.Key(Seeds.Key(Seeds.Key(section.Value, (long)part.Source()), LetterDomain), letter), number))
            : seed;

    /// <summary>
    ///     A stream's seed as the takes have it: drawn again from the take of the part it is its own where it has one, else
    ///     from the take of its concern where it is one the section's parts share and has one, else from its section's, an
    ///     appearance's own before every appearance's, else from its part's take across the song, mixed with the take's entry,
    ///     the section and the part, the concern or the part across the song, so that two takes of one number at two addresses
    ///     draw apart; as it is where none is given.
    /// </summary>
    /// <param name="seed">The stream's own seed.</param>
    /// <param name="part">The part the stream is its own, by its tag (<see cref="PartOf" />); none for one the section's parts share.</param>
    /// <param name="concern">The concern a stream the section's parts share is of (<see cref="ConcernOf" />); none for one only the section's every draw takes.</param>
    public ulong Apply(ulong seed, SectionKey section, TrackRole? part, TakeConcern? concern)
    {
        // the appearance's own part's take, then its own concern's, then its own section's, then every appearance's part's,
        // concern's and section's, and last the part's across the song
        if (_at is { } at)
        {
            if (part is { } role && _numbers.TryGetValue((section.Value, role, null, at), out var own))
                return PartTake(seed, section, role, own);
            if (concern is { } of && _numbers.TryGetValue((section.Value, null, of, at), out var concerned))
                return ConcernTake(seed, section, of, concerned);
            if (_numbers.TryGetValue((section.Value, null, null, at), out var whole))
                return SectionTake(seed, section, whole);
        }
        if (part is { } every && _numbers.TryGetValue((section.Value, every, null, null), out var everyOwn))
            return PartTake(seed, section, every, everyOwn);
        if (concern is { } everyOf && _numbers.TryGetValue((section.Value, null, everyOf, null), out var everyConcerned))
            return ConcernTake(seed, section, everyOf, everyConcerned);
        if (_numbers.TryGetValue((section.Value, null, null, null), out var everyWhole))
            return SectionTake(seed, section, everyWhole);
        return part is { } across && _across.TryGetValue(across.Source(), out var acrossNumber) ? AcrossTake(seed, across.Source(), acrossNumber) : seed;
    }

    private static ulong AcrossTake(ulong seed, TrackRole role, long number) => Seeds.Derive(Seeds.Derive(seed, TakeDomain), Seeds.Key(Seeds.Key(PartDomain, (long)role), number));

    private static ulong PartTake(ulong seed, SectionKey section, TrackRole role, long number) =>
        number == 0 ? seed : Seeds.Derive(Seeds.Derive(seed, TakeDomain), Seeds.Key(Seeds.Key(section.Value, (long)role), number));

    private static ulong SectionTake(ulong seed, SectionKey section, long number) => Seeds.Derive(Seeds.Derive(seed, TakeDomain), Seeds.Key(Seeds.Key(section.Value, -1), number));

    private static ulong ConcernTake(ulong seed, SectionKey section, TakeConcern concern, long number) => number == 0
        ? seed
        : Seeds.Derive(Seeds.Derive(seed, TakeDomain), Seeds.Key(Seeds.Key(Seeds.Key(Seeds.Key(section.Value, -1), ConcernDomain), (long)concern), number));

    /// <summary>
    ///     A song's stream's seed for a place in a section as the takes have it, by the stream's tag (<see cref="TagOf" />): a
    ///     stream of the song's plan as it was, one the section's parts share drawn again by the section's take, a part's by its
    ///     part's or its section's, and one by a track by its track's part's; a place in no section, an intro's own, as it was.
    ///     Each is recorded as the trace's (<see cref="TracePoints.TakenStream" />), by its place as its stage has it.
    /// </summary>
    /// <param name="seed">The stream's own seed for the place, derived as it is without a take.</param>
    /// <param name="place">The place as its stage has it, a section, an appearance or a position.</param>
    /// <param name="section">The section the place is in (<see cref="SongMap.TakenIn" />); none in an intro of its own.</param>
    /// <param name="other">The place in the section after it, if any: the track a stream by a track is drawn by (<see cref="StreamScope.ByTrack" />), a riff's twin's its riff's.</param>
    internal ulong Apply(ulong seed, SongStream stream, StreamPlace place, SectionKey? section, long? other)
    {
        var tag = TagOf(stream);
        var part = tag.Scope switch
        {
            StreamScope.Song => throw new InvalidOperationException($"The song's stream {stream} is drawn by no section, yet a section's place is given it."),
            StreamScope.Part => tag.Part,
            StreamScope.ByTrack => other is >= int.MinValue and <= int.MaxValue && _roles.TryGetValue((int)other, out var role)
                ? role.Source()
                : throw new ArgumentOutOfRangeException(nameof(other), other, $"The stream {stream} is drawn by a track, which the song has not."),
            _ => null
        };
        // a song's stream of no concern, which only its section's every draw takes
        var taken = section is not { } key || tag.Scope == StreamScope.Plan ? seed : Apply(seed, key, part, null);
        if (StateTrace.IsRunning)
            StateTrace.RecordSong(TracePoints.TakenStream, $"{stream} at {place}", new TakenStream(stream, place, part, seed, taken));
        return taken;
    }

    /// <summary>
    ///     A drums' line's seed as a take of the fill into the section it starts has it (<see cref="Take.Fill" />): drawn again
    ///     from the take of the fill where it has one, the appearance's own before every appearance's, mixed with the section, the
    ///     drums and the take's number, over the seed as the drums' take or their section's already has it; as it is where none
    ///     is given.
    /// </summary>
    public ulong ApplyFill(ulong seed, SectionKey section) =>
        _at is { } at && _fills.TryGetValue((section.Value, at), out var number) || _fills.TryGetValue((section.Value, null), out number)
            ? Seeds.Derive(Seeds.Derive(seed, TakeDomain), Seeds.Key(Seeds.Key(Seeds.Key(section.Value, (long)TrackRole.Drum), FillDomain), number))
            : seed;

    /// <summary>
    ///     A drums' line's seed by its position (<see cref="ApplyFill" />): a line at an appearance's start, the fill into it,
    ///     as the appearance plays the takes; any other line, within a section or into the ending, as it is.
    /// </summary>
    /// <param name="appearances">Each appearance by what it is, by its place among the song's sections.</param>
    internal ulong ApplyFillAt(ulong seed, SongMap map, Func<int, SectionKey> keyOf, IReadOnlyList<Appearance> appearances, double position) =>
        map.Sections.Select((span, index) => (span, index)).FirstOrDefault(x => Math.Abs(x.span.Start - position) < 1e-6) is { span: { } into } found
            ? At(appearances[found.index]).ApplyFill(seed, keyOf(into.SectionId))
            : seed;

    /// <summary>
    ///     A song's stream's seed for a position in the song as the takes have it (<see cref="Apply(ulong, SongStream, StreamPlace, SectionKey?, long?)" />),
    ///     the section it is taken in looked up on the song's map (<see cref="SongMap.TakenIn" />), as the appearance there plays
    ///     the takes, its own winning (<see cref="At" />).
    /// </summary>
    /// <param name="appearances">Each appearance by what it is, by its place among the song's sections.</param>
    internal ulong ApplyAt(ulong seed, SongStream stream, SongMap map, Func<int, SectionKey> keyOf, IReadOnlyList<Appearance> appearances, double position, long? other) =>
        map.TakenIn(position) is { } span && map.Sections.IndexOf(span) is >= 0 and var index
            ? At(appearances[index]).Apply(seed, stream, StreamPlace.At(position), keyOf(span.SectionId), other)
            : Apply(seed, stream, StreamPlace.At(position), null, other);

    /// <summary>
    ///     Where a song's stream is placed, which a take of a section or a part reaches: every stream's, none by default, so
    ///     that a stream added is placed by hand.
    /// </summary>
    internal static StreamTag TagOf(SongStream stream) => stream switch
    {
        // the song's own, drawn by no section: its facets, its parts and tracks, its sound and a soloist's style, and the
        // sequences drawn across its appearances in turn, which a take cannot reach without a place of its own
        SongStream.Rhythm or SongStream.Drums or SongStream.Harmony or SongStream.SongState or SongStream.Melody or SongStream.Common or SongStream.Structure
            or SongStream.Sections or SongStream.Form or SongStream.Percussion or SongStream.DrumStrokes or SongStream.DrumRoles or SongStream.DrumSetup
            or SongStream.MelodyImprovisation or SongStream.Intro or SongStream.Groove or SongStream.Panning or SongStream.SongForm or SongStream.Meter
            or SongStream.Unconventionality or SongStream.Feel or SongStream.Parts or SongStream.PartSound or SongStream.Effects or SongStream.Soloist
            or SongStream.LateEntries or SongStream.LastRepeat or SongStream.SongEnds or SongStream.DrumCoverage or SongStream.UnheardLandings or SongStream.Kit
            or SongStream.PartFeel or SongStream.SoloistSolo or SongStream.GenreLength or SongStream.HookIntro or SongStream.Strum or SongStream.Reharmonisation
            or SongStream.Legato or SongStream.Roll or SongStream.Pins or SongStream.Stabs or SongStream.Ornaments or SongStream.Room or SongStream.Insertion
            or SongStream.DrumJob or SongStream.StrongEffects or SongStream.Tone or SongStream.Tape or SongStream.Pinch or SongStream.OpeningAlone
            or SongStream.PartTracks or SongStream.DrumGroup or SongStream.LetRing or SongStream.Darkness or SongStream.Intensity or SongStream.BreakdownChorus
            or SongStream.FrameArpeggio or SongStream.DeadNotes or SongStream.TempoBand or SongStream.SoloGhosts or SongStream.TimeChanges or SongStream.Stops
            or SongStream.SoloSpace or SongStream.SoloRhythm or SongStream.ReharmonisationKinds or SongStream.MoodEnergy or SongStream.TremoloThrough
            or SongStream.HeadOut or SongStream.SoloFigures or SongStream.SoloOwnFigures or SongStream.SoloRepeats or SongStream.SoloSettles
            or SongStream.ArpeggioVocabulary or SongStream.ArpeggioRhythm or SongStream.ArpeggioColour or SongStream.MutatingSongs or SongStream.Waltz
            or SongStream.DoublingDelay or SongStream.CourseReaders => StreamTag.Song,
        // the song's plan, its form, keys, tempos and energies, its sound and who solos, placed by a section but never taken
        // again, so that a take leaves the song's length, keys, tempo plan, a part's instrument, whether a section solos and
        // the mix's dip at its end, which the section before owns, as they were
        SongStream.SectionKey or SongStream.KeyChange or SongStream.KeyPreparation or SongStream.SectionTempo or SongStream.TempoRamps or SongStream.SectionMeter
            or SongStream.SectionPhrases or SongStream.SectionPhraseBars or SongStream.ShortBars or SongStream.Rubato or SongStream.Dynamics
            or SongStream.InstrumentsOverTime or SongStream.InstrumentFamilies or SongStream.Solos or SongStream.MixFilter => StreamTag.Plan,
        // what the section's parts share: its chords' devices, the band's stops, hits and drops, its figures, how a solo plays,
        // and a doubling or a soloist's line, which joins two parts or none fixed
        SongStream.Polymeter or SongStream.SoloLines or SongStream.SoloChords or SongStream.SoloMotifs or SongStream.SoloPickups
            or SongStream.LineDoubling or SongStream.TwinTimbres or SongStream.BlockHarmony or SongStream.Drops or SongStream.DropKind or SongStream.BuildRoll
            or SongStream.StopTime or SongStream.Pushes or SongStream.SectionPedal or SongStream.InnerLines or SongStream.Figures
            or SongStream.SoloTrades or SongStream.SoloTwins or SongStream.CallAndResponse or SongStream.EnsembleHits or SongStream.StopReturns
            or SongStream.SoloHits or SongStream.SurfDrops or SongStream.SoloRolls or SongStream.Suspensions or SongStream.FiguresUnderSolos
            or SongStream.SoloBackgrounds or SongStream.Strums => StreamTag.Section,
        // a part's own: the drums' fills, solos, rolls, marks and ghosts, and a line's runs into a change
        SongStream.Fills or SongStream.DrumSolo or SongStream.DrumSoloStacks or SongStream.DrumSoloFeet or SongStream.DrumSoloPlayers or SongStream.HatRolls
            or SongStream.DrumMarks or SongStream.Mutations or SongStream.DrumSoloOstinato or SongStream.DrumSoloStickings or SongStream.DrumSoloMotifs
            or SongStream.Ghosts or SongStream.DrumSoloFlams or SongStream.DrumSoloThemes or SongStream.DrumSoloSounds or SongStream.DrumSoloPickups
            or SongStream.FillFeet or SongStream.MutatingSections => StreamTag.Of(TrackRole.Drum),
        SongStream.MelodyFills or SongStream.MelodyChords => StreamTag.Of(TrackRole.Melody),
        SongStream.BassFills or SongStream.WalkUps => StreamTag.Of(TrackRole.Bass),
        SongStream.CounterFills or SongStream.CounterRuns => StreamTag.Of(TrackRole.CounterMelody),
        SongStream.LineChords or SongStream.RiffTurnarounds => StreamTag.Of(TrackRole.Riff),
        SongStream.SoloAnswers or SongStream.SoloAnswerVoicings or SongStream.SoloAnswerMotifs => StreamTag.Of(TrackRole.Solo),
        // drawn by a track, its part the track's, a riff's twin's its riff's: a part's expression, a figure's sounds and its
        // loosening, a chord part's broken pulse and tremolo, the snare's ornaments
        SongStream.Expression or SongStream.DrumOrnaments or SongStream.LooseFigures
            or SongStream.Tremolo or SongStream.TremoloBuild or SongStream.BrokenPulse or SongStream.FigureSounds => StreamTag.ByTrack,
        _ => throw new ArgumentOutOfRangeException(nameof(stream), stream, "A song's stream is placed by its tag, which every stream has.")
    };

    /// <summary>
    ///     The part a section's stream is its own, which a take of the part draws again; none for a stream its parts share, its
    ///     chords, who plays, its feel and its form, or one drawn by a track. A stream added says which, or fails here.
    /// </summary>
    internal static TrackRole? PartOf(SectionStream stream) => stream switch
    {
        SectionStream.MelodyAnswer or SectionStream.MelodyLeading or SectionStream.MelodyImprovisation or SectionStream.Hook or SectionStream.HookMoves
            or SectionStream.MelodyRhythms or SectionStream.SungEighths or SectionStream.TripletFlow or SectionStream.LineScale or SectionStream.MelodyBusyness
            or SectionStream.RegisterFreedom => TrackRole.Melody,
        // and a part's own devices, the bass's octaves, its alternating root and fifth and its boogie, the riff's power
        // chords, its drone, its hook and its twin's lead
        SectionStream.BassImprovisation or SectionStream.BassLeading or SectionStream.OctaveBass or SectionStream.AlternatingBass or SectionStream.Boogie => TrackRole.Bass,
        SectionStream.CounterLeading or SectionStream.CounterImprovisation => TrackRole.CounterMelody,
        SectionStream.Riff or SectionStream.RiffLeading or SectionStream.RiffImprovisation or SectionStream.RiffLineScale or SectionStream.PowerChords or SectionStream.Drone
            or SectionStream.RiffHook or SectionStream.TwinLead => TrackRole.Riff,
        SectionStream.Arpeggio => TrackRole.Chords,
        SectionStream.RhythmArpeggio => TrackRole.Rhythm,
        // the drums' streams by a drum's track their track's part's (IsByTrack)
        SectionStream.Percussion or SectionStream.Kit or SectionStream.KitCompanion or SectionStream.Drums => TrackRole.Drum,
        // what its parts share: its chords, who plays, its feel, its bars' states and its form
        SectionStream.Scale or SectionStream.Home or SectionStream.HarmonicRhythm or SectionStream.Progression or SectionStream.NamedProgression
            or SectionStream.Turnaround or SectionStream.CadenceRaise or SectionStream.DominantChords or SectionStream.ChordScales or SectionStream.ChordOwnScales
            or SectionStream.Mediants or SectionStream.MinorMediants or SectionStream.HeldHome or SectionStream.PassingChords or SectionStream.Vamp
            or SectionStream.Planing or SectionStream.PlaningModes or SectionStream.DeceptiveCadence or SectionStream.CadentialSixFour or SectionStream.Loop
            or SectionStream.VerseOverRiff or SectionStream.ChordPool or SectionStream.Arrangement or SectionStream.Length or SectionStream.Unconventionality
            or SectionStream.TimeFeel or SectionStream.Feel or SectionStream.Chugs or SectionStream.Breakdown or SectionStream.SectionState or SectionStream.SectionPool
            or SectionStream.BarStates or SectionStream.PhraseScheme or SectionStream.Form or SectionStream.Course => null,
        // drawn by a track, its part the track's (IsByTrack)
        SectionStream.DrumPresence or SectionStream.DrumStrokes or SectionStream.DrumRoles or SectionStream.DrumBindings or SectionStream.DrumFeels
            or SectionStream.PitchedTracks or SectionStream.DrumTracks or SectionStream.ArpeggioOrder or SectionStream.CalmArpeggio => null,
        _ => throw new ArgumentOutOfRangeException(nameof(stream), stream, "A section's stream is a part's or none, which every stream says.")
    };

    /// <summary>
    ///     The concern a section's stream is of, which a take of the concern draws again over its section's take
    ///     (<see cref="Take.Concern" />); none for one only the section's every draw takes, or a part's own.
    /// </summary>
    internal static TakeConcern? ConcernOf(SectionStream stream) => stream switch
    {
        // its chord changes: everything its harmony draws, its scale among them so that its chords kept keep their mode, whether
        // it loops another's, and its chords' shapes' pool
        SectionStream.Scale or SectionStream.Home or SectionStream.HarmonicRhythm or SectionStream.Progression or SectionStream.NamedProgression
            or SectionStream.Turnaround or SectionStream.CadenceRaise or SectionStream.DominantChords or SectionStream.ChordScales or SectionStream.ChordOwnScales
            or SectionStream.Mediants or SectionStream.MinorMediants or SectionStream.HeldHome or SectionStream.PassingChords or SectionStream.Vamp
            or SectionStream.Planing or SectionStream.PlaningModes or SectionStream.DeceptiveCadence or SectionStream.CadentialSixFour or SectionStream.Loop
            or SectionStream.VerseOverRiff or SectionStream.ChordPool => TakeConcern.Chords,
        // who plays: the parts it rests, the first time and later, and its textures
        SectionStream.Arrangement => TakeConcern.Plays,
        // the rest of what its parts share, its feel, its bars' states, its devices and its form, which only its every draw takes;
        // the draws of its chords' shapes among its state's and its bars' states' drawn as its chords are (SectionGenerator.ChordsStream)
        SectionStream.Length or SectionStream.Unconventionality or SectionStream.TimeFeel or SectionStream.Feel or SectionStream.Chugs or SectionStream.Breakdown
            or SectionStream.SectionState or SectionStream.SectionPool or SectionStream.BarStates or SectionStream.PhraseScheme or SectionStream.Form
            or SectionStream.Course => null,
        // a part's own and those drawn by a track, which its part's take draws again
        SectionStream.MelodyAnswer or SectionStream.MelodyLeading or SectionStream.MelodyImprovisation or SectionStream.Hook or SectionStream.HookMoves
            or SectionStream.MelodyRhythms or SectionStream.SungEighths or SectionStream.TripletFlow or SectionStream.LineScale or SectionStream.MelodyBusyness
            or SectionStream.RegisterFreedom or SectionStream.BassImprovisation or SectionStream.BassLeading or SectionStream.OctaveBass or SectionStream.AlternatingBass
            or SectionStream.Boogie or SectionStream.CounterLeading or SectionStream.CounterImprovisation or SectionStream.Riff or SectionStream.RiffLeading
            or SectionStream.RiffImprovisation or SectionStream.RiffLineScale or SectionStream.PowerChords or SectionStream.Drone or SectionStream.RiffHook
            or SectionStream.TwinLead or SectionStream.Arpeggio or SectionStream.RhythmArpeggio or SectionStream.Percussion or SectionStream.Kit
            or SectionStream.KitCompanion or SectionStream.Drums or SectionStream.DrumPresence or SectionStream.DrumStrokes or SectionStream.DrumRoles
            or SectionStream.DrumBindings or SectionStream.DrumFeels or SectionStream.PitchedTracks or SectionStream.DrumTracks or SectionStream.ArpeggioOrder
            or SectionStream.CalmArpeggio => null,
        _ => throw new ArgumentOutOfRangeException(nameof(stream), stream, "A section's stream is of a concern or none, which every stream says.")
    };

    /// <summary>
    ///     Whether a section's stream decides its place in the form, which no take draws again, so that a take leaves the song's
    ///     form as it was: how many times it plays its pattern, and how far it strays from convention, its facets, which lean
    ///     that, every draw they lean taken all the same.
    /// </summary>
    internal static bool IsForm(SectionStream stream) => stream is SectionStream.Length or SectionStream.Unconventionality;

    /// <summary>Whether a section's stream is drawn by a track, its place, the track's part its own whatever the stream's tag.</summary>
    internal static bool IsByTrack(SectionStream stream) => stream is SectionStream.PitchedTracks or SectionStream.DrumTracks or SectionStream.CalmArpeggio
        or SectionStream.ArpeggioOrder or SectionStream.DrumStrokes or SectionStream.DrumPresence or SectionStream.DrumRoles or SectionStream.DrumBindings or SectionStream.DrumFeels;
}

/// <summary>Where a song's stream is placed, which decides what a take reaches of it (<see cref="SongTakes.TagOf" />).</summary>
internal enum StreamScope
{
    /// <summary>The song's own, placed by no section, which no take reaches.</summary>
    Song,

    /// <summary>Placed by a section but the song's plan, its form, keys, tempos and energies, its sound and who solos, which no take draws again.</summary>
    Plan,

    /// <summary>Placed by a section and shared by its parts, which the section's take draws again and a part's leaves.</summary>
    Section,

    /// <summary>Placed by a section and a part's own, which the part's take draws again, or else its section's.</summary>
    Part,

    /// <summary>Placed by a section and a track, the track's part's own (<see cref="Part" />).</summary>
    ByTrack
}

/// <summary>A song's stream's place (<see cref="StreamScope" />), and the part it is its own where it is a part's.</summary>
internal readonly record struct StreamTag(StreamScope Scope, TrackRole? Part)
{
    public static StreamTag Song => new(StreamScope.Song, null);
    public static StreamTag Plan => new(StreamScope.Plan, null);
    public static StreamTag Section => new(StreamScope.Section, null);
    public static StreamTag ByTrack => new(StreamScope.ByTrack, null);

    /// <summary>A part's own stream.</summary>
    public static StreamTag Of(TrackRole part) => new(StreamScope.Part, part);
}

/// <summary>A place a song's stream is drawn by in a section, as its stage has it: the section's key, an appearance's index or a position in beats.</summary>
internal readonly record struct StreamPlace(SectionKey? Section, int? Appearance, double? Position)
{
    public static StreamPlace Of(SectionKey section) => new(section, null, null);
    public static StreamPlace OfAppearance(int index) => new(null, index, null);
    public static StreamPlace At(double position) => new(null, null, position);

    public override string ToString() => Section is { } key ? $"section {key.Value}" : Appearance is { } index ? $"appearance {index}" : $"beat {Position}";
}

/// <summary>A placed song stream's seed as the takes have it (<see cref="TracePoints.TakenStream" />).</summary>
/// <param name="Place">Its place as its stage has it.</param>
/// <param name="Part">The part whose take it is drawn by, a part's own or by a track; none for the section's.</param>
/// <param name="Own">Its seed without a take.</param>
/// <param name="Taken">Its seed as the takes have it.</param>
internal sealed record TakenStream(SongStream Stream, StreamPlace Place, TrackRole? Part, ulong Own, ulong Taken);

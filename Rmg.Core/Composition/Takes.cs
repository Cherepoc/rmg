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
/// <param name="Section">The section, by what it is (<see cref="SongStructure.KeyOf" />), wherever it plays.</param>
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
public sealed record Take(SectionKey Section, TrackRole? Part, long Number, int? Letter)
{
    /// <summary>
    ///     The one appearance of the section the take plays in, none for every appearance: there it wins over a take for every
    ///     appearance, its section's or its part's, which still reach it where it has none of its own; its number names the
    ///     same draw as the take for every appearance of that number, the appearance only saying where it plays.
    /// </summary>
    public Appearance? Appearance { get; init; }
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

    private readonly ImmutableDictionary<(long Section, TrackRole? Part, Appearance? At), long> _numbers;

    // a part's bar patterns' takes, by their section, part, a riff's twin's its riff, letter and appearance
    private readonly ImmutableDictionary<(long Section, TrackRole Part, int Letter, Appearance? At), long> _letters;

    // every track's part, by its number, which a stream by a track is drawn by
    private readonly IReadOnlyDictionary<int, TrackRole> _roles;

    // the appearance the takes are read in, its own winning over every appearance's; none for every appearance's alone
    private readonly Appearance? _at;

    /// <param name="roles">Every track's part, by its number, which a stream by a track is drawn by (<see cref="StreamScope.ByTrack" />).</param>
    public SongTakes(IEnumerable<Take> takes, IReadOnlyDictionary<int, TrackRole> roles)
    {
        var given = takes.ToArray();
        _numbers = given.Where(x => x.Letter is null).ToImmutableDictionary(x => (x.Section.Value, x.Part, x.Appearance), x => x.Number);
        _letters = given.Where(x => x.Letter is not null).ToImmutableDictionary(
            x => (x.Section.Value, x.Part?.Source() ?? throw new ArgumentException("A bar pattern's take is of a part's.", nameof(takes)), x.Letter!.Value, x.Appearance), x => x.Number);
        _roles = roles;
    }

    private SongTakes(SongTakes takes, Appearance at)
    {
        _numbers = takes._numbers;
        _letters = takes._letters;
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
    ///     from its section's, an appearance's own before every appearance's, mixed with the take's entry, the section and the
    ///     part, so that two takes of one number at two addresses draw apart; as it is where neither is given.
    /// </summary>
    /// <param name="seed">The stream's own seed.</param>
    /// <param name="part">The part the stream is its own, by its tag (<see cref="PartOf" />); none for one the section's parts share.</param>
    public ulong Apply(ulong seed, SectionKey section, TrackRole? part)
    {
        // the appearance's own part's take, then its own section's, then every appearance's part's and section's
        if (_at is { } at)
        {
            if (part is { } role && _numbers.TryGetValue((section.Value, role, at), out var own))
                return PartTake(seed, section, role, own);
            if (_numbers.TryGetValue((section.Value, null, at), out var whole))
                return SectionTake(seed, section, whole);
        }
        if (part is { } every && _numbers.TryGetValue((section.Value, every, null), out var everyOwn))
            return PartTake(seed, section, every, everyOwn);
        return _numbers.TryGetValue((section.Value, null, null), out var everyWhole) ? SectionTake(seed, section, everyWhole) : seed;
    }

    private static ulong PartTake(ulong seed, SectionKey section, TrackRole role, long number) =>
        number == 0 ? seed : Seeds.Derive(Seeds.Derive(seed, TakeDomain), Seeds.Key(Seeds.Key(section.Value, (long)role), number));

    private static ulong SectionTake(ulong seed, SectionKey section, long number) => Seeds.Derive(Seeds.Derive(seed, TakeDomain), Seeds.Key(Seeds.Key(section.Value, -1), number));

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
        var taken = section is not { } key || tag.Scope == StreamScope.Plan ? seed : Apply(seed, key, part);
        if (StateTrace.IsRunning)
            StateTrace.RecordSong(TracePoints.TakenStream, $"{stream} at {place}", new TakenStream(stream, place, part, seed, taken));
        return taken;
    }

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

    /// <summary>The part a section's stream is its own, which a take of the part draws again; none for a stream its parts share, its chords, who plays, its feel and its form.</summary>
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
        _ => null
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

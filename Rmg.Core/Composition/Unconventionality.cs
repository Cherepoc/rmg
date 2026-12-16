using System.Collections.Immutable;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>A side of the music that strays from convention by its own measure, every choice leaning by one of them.</summary>
public enum Facet
{
    /// <summary>The tuplets and groupings the rhythm plays in, the meter and the swing.</summary>
    Feel,

    /// <summary>How the rhythm moves its speed, its phase and its density, and the drums' roles.</summary>
    Groove,

    /// <summary>The fills: their spans, what they do with the groove, their runs.</summary>
    Fills,

    /// <summary>The song's form, its intro and ending, the sections' lengths and the parts they leave out.</summary>
    Form,

    /// <summary>The chords' shapes.</summary>
    Chords,

    /// <summary>How closely the progressions keep to their rules.</summary>
    Progression,

    /// <summary>The scales, the melodies' and riffs' line scales and the key change.</summary>
    Scale,

    /// <summary>The melody's improvisation and its answers.</summary>
    Melody,

    /// <summary>How the parts sound: their instruments over the song, articulations, bends and vibrato, and effects.</summary>
    Sound
}

/// <summary>
///     How far a song or a section strays from convention, from 0, the plainest, to 1, the wildest: a base, and a value
///     for every facet drawn around it, each from a sequence of its own, so that a song may be plain in one way and wild
///     in another. Every value strays in log-odds, the less the nearer it is to an end and not at all there, so that a
///     base of 0 makes every facet 0 and one of 1 every facet 1; a section moves every facet a little the same way.
/// </summary>
/// <param name="Base">The song's value, which the facets are drawn around.</param>
/// <param name="Facets">Every facet's value.</param>
public sealed record Unconventionality(double Base, ImmutableDictionary<Facet, double> Facets)
{
    /// <summary>
    ///     Where a generated song's base gathers: the middle, where every choice is tuned and a genre says what its songs do,
    ///     plainer and wilder songs about as likely.
    /// </summary>
    public const double BaseCentre = 0.5;

    /// <summary>
    ///     How far a generated song's base strays from its centre (<see cref="BaseCentre" />), as the scale of a logistic
    ///     draw in log-odds: half the songs between about 0.37 and 0.63, and every value possible, ever rarer towards the
    ///     ends, above 0.75 or below 0.25 in about one song in ten each.
    /// </summary>
    public const double BaseSpread = 0.5;

    /// <summary>
    ///     How far a facet strays from the base, as the scale of a logistic draw in log-odds about it: freely about the
    ///     middle, less and less towards an end the nearer the base is to it, and not at all at an end, every value
    ///     between possible.
    /// </summary>
    public const double FacetSpread = 0.35;

    /// <summary>How far a section moves a facet, as the scale of a logistic draw in log-odds about it: a little.</summary>
    public const double SectionShift = 0.1;


    /// <summary>A facet's value.</summary>
    public double this[Facet facet] => Facets[facet];

    /// <summary>A song's: the base given, and every facet drawn around it from its own sequence.</summary>
    /// <param name="streams">The sequence of every facet.</param>
    public static Unconventionality Generate(double @base, Func<Facet, IGenerationContext> streams)
    {
        return new Unconventionality(@base, Enum.GetValues<Facet>().ToImmutableDictionary(x => x, x => Around(@base, FacetSpread, streams(x))));
    }

    /// <summary>A section's: every facet of the song's moved a little, each from its own sequence.</summary>
    public Unconventionality GenerateSection(Func<Facet, IGenerationContext> streams)
    {
        return this with { Facets = Facets.ToImmutableDictionary(x => x.Key, x => Around(x.Value, SectionShift, streams(x.Key))) };
    }

    /// <summary>
    ///     A generated song's base, drawn about its centre (<see cref="BaseCentre" />, <see cref="BaseSpread" />), in place
    ///     of a supplied one, which is used as given.
    /// </summary>
    public static double DrawBase(IGenerationContext context)
    {
        return Around(BaseCentre, BaseSpread, context);
    }

    /// <summary>
    ///     A value drawn about the one given, its centre, by one law for the base, the facets and the sections: a logistic
    ///     draw in log-odds of the spread's scale, so that the values gather about the centre, every one between the ends
    ///     possible and ever rarer towards them, the less spread the nearer the centre is to an end, and none at one.
    /// </summary>
    private static double Around(double centre, double spread, IGenerationContext context)
    {
        var draw = context.GenerateDouble();
        return centre is 0 or 1 ? centre : Logistic(Math.Log(centre / (1 - centre)) + spread * Math.Log(draw / (1 - draw)));
    }

    private static double Logistic(double logOdds) => 1 / (1 + Math.Exp(-logOdds));
}

/// <summary>
///     What is given in place of the song's own draws, each used as given, and the genre its draws keep to; none for the
///     song as its seed makes it.
/// </summary>
/// <param name="Meter">The meter the song's bars are in, its groups in the order given.</param>
/// <param name="MeterOption">The meter given by its place in <see cref="Composition.Meter.Options" />, its groups' order drawn.</param>
/// <param name="Tempo">The tempo given, as a multiple of <see cref="Composition.Meter.BaseTempo" />, which need not be one the song may draw.</param>
/// <param name="Key">The key given, as semitones above C, from 0 to 11.</param>
/// <param name="Base">The song's unconventionality's base, from 0 to 1, which its facets are drawn around.</param>
/// <param name="Facets">Facets set outright, from 0 to 1, over those drawn: the song's, its sections straying a little around each as around a drawn one, but at an end.</param>
/// <param name="Parts">The parts given in the song (true) or out of it (false) (<see cref="SongParts" />).</param>
/// <param name="DrumSetup">The drums the song plays: the kit, the kit and percussion, or percussion.</param>
/// <param name="DrumPieces">
///     The drums the song plays, by their names (<see cref="Composition.DrumPieces" />), in place of those it draws, which
///     make its setup.
/// </param>
/// <param name="Scale">The scale the song starts in, on its key, which its sections may change as its scale facet allows.</param>
/// <param name="Swing">
///     How much the song swings its pairs and lilts its threes, where its meters group its notes so, from 0, straight, to 1,
///     the heaviest, a triplet's swing of a pair; 0 is straight.
/// </param>
/// <param name="Genre">The genre the song's draws keep to (<see cref="Composition.Genre" />), what is given winning over it.</param>
/// <param name="Length">How long the song is to play, in seconds, which its form leans to (<see cref="SongLength" />), and comes as near as it can.</param>
/// <param name="Darkness">How dark the song's mood is, from -1 to 1 (<see cref="Mood" />), as given, in place of the drawn.</param>
/// <param name="Intensity">How intense the song's mood is, from -1 to 1 (<see cref="Mood" />), as given, in place of the drawn.</param>
/// <param name="Form">
///     The form as given (<see cref="GivenForm" />), in place of the drawn, its sections' own draws reading its base and its
///     rules about places its order; a riff section's form, whose riff the song leaves out, not applied (<see cref="SongEdits" />).
/// </param>
/// <param name="PlaysLean">How a length leans every section's plays (<see cref="SongLength.NearestLean" />), as given, in place of the lean the length draws, so that the sections keep their passes.</param>
/// <param name="Intro">Whether the intro the song draws plays, a count-in, entries or a hook; given off, the song starts with its first section.</param>
/// <param name="Takes">Another take of a section's draws, of a part's in it or of its chords or who plays (<see cref="Take" />); a take of a section the song does not play not applied (<see cref="SongEdits" />).</param>
/// <param name="Sets">A part's rhythm, feel or figure in a section, set (<see cref="Set" />); a set of a section the song does not play not applied, and one a rule of the section overrides reported (<see cref="SongEdits" />).</param>
/// <param name="LastRepeat">Whether the last section plays once more, as given, in place of the drawn, where its rule lets it (<see cref="SongEdits" />).</param>
public sealed record SongOverrides(
    Meter? Meter = null,
    double? Base = null,
    ImmutableDictionary<Facet, double>? Facets = null,
    ImmutableDictionary<TrackRole, bool>? Parts = null,
    DrumSetup? DrumSetup = null,
    int? MeterOption = null,
    double? Tempo = null,
    int? Key = null,
    ImmutableHashSet<string>? DrumPieces = null,
    Scale? Scale = null,
    double? Swing = null,
    Genre? Genre = null,
    double? Length = null,
    double? Darkness = null,
    double? Intensity = null,
    GivenForm? Form = null,
    double? PlaysLean = null,
    bool? Intro = null,
    bool? LastRepeat = null,
    ImmutableArray<Take>? Takes = null,
    ImmutableArray<Set>? Sets = null
)
{
    public static SongOverrides None { get; } = new();

    /// <summary>Fails where a value given is outside what it may be.</summary>
    public void Check()
    {
        if (Base is < 0 or > 1 or double.NaN)
            throw new ArgumentOutOfRangeException(nameof(Base), Base, "An unconventionality is from 0 to 1.");
        if (Facets?.Values.Any(x => x is < 0 or > 1 or double.NaN) == true)
            throw new ArgumentOutOfRangeException(nameof(Facets), "A facet is from 0 to 1.");
        if (MeterOption is < 0 || MeterOption >= Composition.Meter.Options.Length)
            throw new ArgumentOutOfRangeException(nameof(MeterOption), MeterOption, $"A meter is one of the {Composition.Meter.Options.Length} options.");
        if (Tempo is <= 0 or double.NaN or double.PositiveInfinity)
            throw new ArgumentOutOfRangeException(nameof(Tempo), Tempo, "A tempo is a positive multiple of the base tempo.");
        if (Key is < 0 or > 11)
            throw new ArgumentOutOfRangeException(nameof(Key), Key, "A key is from 0 to 11.");
        if (Swing is < 0 or > 1 or double.NaN)
            throw new ArgumentOutOfRangeException(nameof(Swing), Swing, "A swing is from 0 to 1.");
        if (Scale is { } given && !Scales.All.Contains(given))
            throw new ArgumentOutOfRangeException(nameof(Scale), given.Name, "A scale is one of the scales.");
        if (Genre?.Choices.Any(x => x.Value.Values.Any(v => new[] { v.Plain, v.Tuned, v.Wild }.Any(a => a is < 0 or > 1 or double.NaN))) == true)
            throw new ArgumentOutOfRangeException(nameof(Genre), "A genre's amounts are from 0 to 1.");
        if (DrumPieces is { } pieces && (pieces.IsEmpty || !pieces.All(Composition.DrumPieces.IsPiece)))
            throw new ArgumentOutOfRangeException(nameof(DrumPieces), "Drums given are one or more of the drum pieces.");
        if (Length is <= 0 or double.NaN or double.PositiveInfinity)
            throw new ArgumentOutOfRangeException(nameof(Length), Length, "A length is a positive number of seconds.");
        if (Darkness is < -1 or > 1 or double.NaN)
            throw new ArgumentOutOfRangeException(nameof(Darkness), Darkness, "A mood is from -1 to 1.");
        if (Intensity is < -1 or > 1 or double.NaN)
            throw new ArgumentOutOfRangeException(nameof(Intensity), Intensity, "A mood is from -1 to 1.");
        if (DrumSetup is { } setup && !Enum.IsDefined(setup))
            throw new ArgumentOutOfRangeException(nameof(DrumSetup), setup, "A drum setup is one of the setups.");
        Form?.Check();
        if (Sets is { } sets)
            SongSets.Check(sets);
        // a bar pattern's take numbered from 1, of a part's letter from A to Z, a riff's twin's at its riff's address, a
        // concern's of a section's alone, from 0 as a part's, a part's across the song from 1, of no letter, concern nor
        // appearance, a riff's twin's at its riff's address, a fill's of the drums' in a section from 1, of no letter nor concern,
        // an appearance's own at an address of its own
        if (Takes is { } takes && (takes.Any(x => x.Number < (x.Part is null && x.Concern is null || x.Letter is not null || x.Section is null || x.Fill ? 1 : 0)
                                                  || x.Part is { } part && !Enum.IsDefined(part)
                                                  || x.Letter is { } letter && (x.Part is null || letter is < 0 or >= 26)
                                                  || x.Concern is { } concern && (!Enum.IsDefined(concern) || x.Part is not null || x.Letter is not null)
                                                  || x.Section is null && (x.Part is null || x.Letter is not null || x.Concern is not null || x.Appearance is not null)
                                                  || x.Fill && (x.Section is null || x.Part != TrackRole.Drum || x.Letter is not null || x.Concern is not null))
                                   || takes.DistinctBy(x => (x.Section, x.Letter is null && x.Section is not null ? x.Part : x.Part?.Source(), x.Letter, x.Concern, x.Fill, x.Appearance)).Count() < takes.Length))
            throw new ArgumentException(
                "A take is numbered from 1, a part's or a concern's from 0, its original kept, of one of the parts or none, a bar pattern's from 1, of a part's by its letter "
                + "from A to Z, a concern's of a section's alone, a part's across the song from 1, of no letter, concern nor appearance, a fill's of the drums' in a section from 1, and one at an address.",
                nameof(Takes));
        if (PlaysLean is { } lean && !(lean >= SongLength.Leans[0] && lean <= SongLength.Leans[^1]))
            throw new ArgumentOutOfRangeException(nameof(PlaysLean), PlaysLean, $"A lean of the plays is from {SongLength.Leans[0]} to {SongLength.Leans[^1]}.");
    }
}

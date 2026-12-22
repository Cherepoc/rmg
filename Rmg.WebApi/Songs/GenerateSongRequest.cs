using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;

namespace Rmg.WebApi.Songs;

/// <summary>
///     A song to generate: its seed, what is given in place of what it draws, and how it is to be heard. Every amount is
///     a step from 0 to 61 (<see cref="StepScale" />), a character of the page's settings each; anything left out is the song's own.
/// </summary>
/// <param name="Seed">
///     Seed of the song, in letters and digits (<see cref="Rmg.Core.Base62" />), all 64 of its bits, which a number in
///     JSON could not carry. None asks for a random one, which the response reports back, so a song heard once can be
///     asked for again.
/// </param>
/// <param name="Unconventionality">
///     How far the song strays from convention, from 0 for the plainest to 61 for the most experimental, which its
///     facets stray around. None lets the song draw its own, which keeps well away from both ends.
/// </param>
/// <param name="Facets">A facet of the unconventionality given outright, by its name, such as "chords".</param>
/// <param name="Volume">How loud the whole song plays, 61 as it is made. None is 61.</param>
/// <param name="Parts">
///     A part given, by its role's name: "melody", "chords", "bass", "pad", "counterMelody", "riff", "rhythm",
///     "riffTwin", "solo" or "drum".
/// </param>
/// <param name="DrumPieces">
///     The drum pieces the song plays, by their names (<c>/api/songs/options</c>), in place of those it draws, which make
///     its setup.
/// </param>
/// <param name="DrumGroups">A drum group's mix, by its name, such as "kick".</param>
/// <param name="Tempo">The tempo, by its step from 0, 40 beats a minute, through 31, 120, to 61, 240 (<see cref="TempoScale" />).</param>
/// <param name="Key">The key, as semitones above C, from 0 to 11.</param>
/// <param name="Meter">The meter, by its place among the meters a song may play in (<c>/api/songs/options</c>).</param>
/// <param name="Mode">The scale the song starts in, on its key, by its place among the scales (<c>/api/songs/options</c>).</param>
/// <param name="Swing">How much the song swings, from 0, straight, to 61, a triplet's swing, where its meter pairs its notes.</param>
/// <param name="Length">How long the song is to play, by its step (<see cref="LengthScale" />), which its form comes as near as it can.</param>
/// <param name="Darkness">How dark its mood is, from 0, the brightest, to 61, the darkest, the middle neither (<see cref="Mood" />).</param>
/// <param name="Intensity">How intense its mood is, from 0, the calmest, to 61, the fiercest, the middle neither (<see cref="Mood" />).</param>
/// <param name="GenreName">
///     The genre's name, which a link to the song shows, up to 63 bytes (<see cref="Genres.GenreStore" />), on one line
///     and read as it is written.
/// </param>
/// <param name="Skip">
///     Stages of the song left out, by their names (<see cref="SongGenerator.SkippableStages" />), as the page's listening
///     mode hears a song with and without a device; a server that listens only (<see cref="ServerSettings.IsListening" />).
/// </param>
/// <param name="Genre">
///     The genre the song's draws keep to: every choice it names (<c>/api/genres/choices</c>), and its options' amounts in
///     whole numbers (<see cref="Genres.GenreAmounts" />), each one, alike at every end, or three, at the plain end, in the
///     middle and at the wild: a pool's weights, a chance's chances and a value's in percents, a value's 50 as it is, and
///     the tempo's ends in beats a minute and its lean.
/// </param>
/// <param name="Form">
///     The form as the song drew it, echoed back from its view (<see cref="FormResponse" />), and the order its appearances
///     play in where edited; a server that edits (<see cref="ServerSettings.IsEditing" />).
/// </param>
/// <param name="PlaysLean">How a length leans every section's plays, echoed back from the view, so that a form edited keeps its passes.</param>
/// <param name="Intro">Whether the intro the song draws plays; false starts it with its first section.</param>
/// <param name="LastRepeat">Whether the last section plays once more, where its rule lets it.</param>
/// <param name="Sets">A part's rhythm, feel or figure set in a section, the section by its key as the view gives it (<see cref="Set" />).</param>
/// <param name="Takes">Another take of a section's draws or a part's in it, the section by its key as the view gives it (<see cref="Take" />).</param>
public sealed record GenerateSongRequest(
    string? Seed = null,
    int? Unconventionality = null,
    IReadOnlyDictionary<string, int>? Facets = null,
    int? Volume = null,
    IReadOnlyDictionary<string, PartRequest>? Parts = null,
    IReadOnlyDictionary<string, DrumGroupRequest>? DrumGroups = null,
    int? Tempo = null,
    int? Key = null,
    int? Meter = null,
    IReadOnlyList<string>? DrumPieces = null,
    int? Mode = null,
    int? Swing = null,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, JsonElement>>? Genre = null,
    int? Length = null,
    string? GenreName = null,
    IReadOnlyList<string>? Skip = null,
    int? Darkness = null,
    int? Intensity = null,
    FormRequest? Form = null,
    double? PlaysLean = null,
    bool? Intro = null,
    bool? LastRepeat = null,
    IReadOnlyList<TakeRequest>? Takes = null,
    IReadOnlyList<SetRequest>? Sets = null
)
{
    /// <summary>Whether the request edits the song, its form or its takes, which only a server that edits takes.</summary>
    public bool IsEdited => Form is not null || PlaysLean is not null || Intro is not null || LastRepeat is not null || Takes is not null || Sets is not null;

    /// <summary>A pan from -1, left, to 1, right, as its nearest step, the middle step in the middle.</summary>
    public static int ToPanStep(double pan) => StepScale.ToStep((pan + 1) / 2);

    private static double FromPanStep(int step) => 2 * StepScale.ToAmount(step) - 1;

    /// <summary>The stages the request leaves out, or says which is no stage that may be.</summary>
    public bool TryReadSkip(out ImmutableHashSet<string> skipped, out string? error)
    {
        skipped = [..Skip?.OfType<string>() ?? []];
        // a stage's name missing, which names no stage
        if (Skip?.Any(x => x is null) == true)
            return Fail("A stage left out is named, never null.", out error);
        if (skipped.FirstOrDefault(x => !SongGenerator.SkippableStages.Contains(x)) is { } unknown)
            return Fail($"{unknown} is not a stage a song may leave out. Those are {string.Join(", ", SongGenerator.SkippableStages)}.", out error);
        error = null;
        return true;
    }

    /// <summary>
    ///     Reads the request into what is given in place of the song's draws and how it is to be heard, or says what
    ///     cannot be read.
    /// </summary>
    public bool TryRead(out ulong? seed, out SongOverrides overrides, out SongMix mix, out string? error)
    {
        (seed, overrides, mix) = (null, SongOverrides.None, SongMix.None);

        if (Seed is not null)
        {
            if (Core.Base62.ToSeed(Seed) is not { } read)
                return Fail($"{Seed} is not a seed. A seed is up to {Core.Base62.SeedLength} letters and digits.", out error);
            seed = read;
        }

        if (!TryReadStep(Unconventionality, "Unconventionality", out error) || !TryReadStep(Volume, "Volume", out error) || !TryReadStep(Swing, "Swing", out error)
            || !TryReadStep(Length, "Length", out error) || !TryReadStep(Darkness, "Darkness", out error) || !TryReadStep(Intensity, "Intensity", out error))
            return false;

        var facets = ImmutableDictionary.CreateBuilder<Facet, double>();
        foreach (var (name, step) in Facets ?? ImmutableDictionary<string, int>.Empty)
        {
            if (!TryName<Facet>(name, out var facet))
                return Fail($"{name} is not a facet. Facets are {string.Join(", ", Enum.GetNames<Facet>())}.", out error);
            if (facets.ContainsKey(facet))
                return Fail($"The facet {name} is named twice.", out error);
            if (!TryReadStep(step, $"Facet {name}", out error))
                return false;
            facets[facet] = StepScale.ToAmount(step);
        }

        var parts = ImmutableDictionary.CreateBuilder<TrackRole, bool>();
        var partMixes = ImmutableDictionary.CreateBuilder<TrackRole, PartMix>();
        foreach (var (name, part) in Parts ?? ImmutableDictionary<string, PartRequest>.Empty)
        {
            if (!TryName<TrackRole>(name, out var role))
                return Fail($"{name} is not a part. Parts are {string.Join(", ", Enum.GetNames<TrackRole>())}.", out error);
            if (partMixes.ContainsKey(role))
                return Fail($"The part {name} is named twice.", out error);
            if (part is null)
                return Fail($"The {name} is given as nothing; leave it out instead.", out error);
            if (part.Instrument is < 0 or > 127)
                return Fail($"The {name}'s instrument {part.Instrument} is not a General MIDI program from 0 to 127.", out error);
            if (!TryReadStep(part.Volume, $"The {name}'s volume", out error)
                || !TryReadStep(part.Pan, $"The {name}'s pan", out error))
                return false;
            if (part.Plays is { } plays)
                parts[role] = plays;
            partMixes[role] = new PartMix(part.Instrument, StepScale.ToAmount(part.Volume ?? StepScale.Last), part.Pan is { } pan ? FromPanStep(pan) : null);
        }

        if (SongParts.LeaveNone(parts))
            return Fail("Every part is left out, so there is nothing to play.", out error);

        if (DrumPieces is { Count: 0 })
            return Fail("No drum pieces are given; leave the drums out instead.", out error);
        if (DrumPieces?.Any(x => x is null) == true)
            return Fail("A drum piece is given as nothing.", out error);
        if (DrumPieces?.FirstOrDefault(x => !Core.Composition.DrumPieces.IsPiece(x)) is { } unknown)
            return Fail($"{unknown} is not a drum piece. Pieces are {string.Join(", ", Core.Composition.DrumPieces.All.Select(x => x.Name))}.", out error);

        var groups = ImmutableDictionary.CreateBuilder<string, DrumGroupMix>();
        foreach (var (name, group) in DrumGroups ?? ImmutableDictionary<string, DrumGroupRequest>.Empty)
        {
            var known = SongMix.DrumGroupNames.FirstOrDefault(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase));
            if (known is null)
                return Fail($"{name} is not a drum group. Groups are {string.Join(", ", SongMix.DrumGroupNames)}.", out error);
            if (group is null)
                return Fail($"The {name} drums are given as nothing; leave them out instead.", out error);
            if (groups.ContainsKey(known))
                return Fail($"The {known} drums are named twice.", out error);
            if (!TryReadStep(group.Volume, $"The {name}'s volume", out error))
                return false;
            groups[known] = new DrumGroupMix(StepScale.ToAmount(group.Volume ?? StepScale.Last));
        }

        if (Tempo is < 0 or >= TempoScale.Steps)
            return Fail($"Tempo {Tempo} is not from 0 to {TempoScale.Steps - 1}.", out error);
        if (Key is < 0 or > 11)
            return Fail($"Key {Key} is not from 0 to 11.", out error);
        if (Meter is < 0 || Meter >= Core.Composition.Meter.Options.Length)
            return Fail($"Meter {Meter} is not one of the {Core.Composition.Meter.Options.Length} meters.", out error);
        if (Mode is < 0 || Mode >= Scales.All.Length)
            return Fail($"Mode {Mode} is not one of the {Scales.All.Length} scales.", out error);

        Genre? genre = null;
        if (GenreName is { } named && Encoding.UTF8.GetByteCount(named) > Genres.GenreStore.MaxNameBytes)
            return Fail($"A genre's name is {Genres.GenreStore.MaxNameBytes} bytes at the most.", out error);
        if (GenreName is { } shown && !IsShownAsWritten(shown))
            return Fail("A genre's name holds no line breaks, control characters or marks that turn its text round.", out error);
        if (Genre is not null)
        {
            var amounts = new Dictionary<string, IReadOnlyDictionary<string, ByConvention>>();
            foreach (var (name, options) in Genre)
            {
                if (options is null)
                    return Fail($"The genre's {name} is given as nothing; leave it out instead.", out error);
                if (GenreChoices.All.FirstOrDefault(x => x.Name == name) is not { } choice)
                    return Fail($"{name} is not a choice a genre may name (/api/genres/choices).", out error);
                var read = new Dictionary<string, ByConvention>();
                foreach (var (option, amount) in options)
                {
                    var (least, most) = Genres.GenreAmounts.RangeOf(choice, option);
                    if (ReadAmounts(amount, least, most) is not { } ends)
                        return Fail($"The genre's {name} {option} is not a whole number from {least} to {most}, or three of them.", out error);
                    read[option] = new ByConvention(Genres.GenreAmounts.ToAmount(choice, option, ends.Plain), Genres.GenreAmounts.ToAmount(choice, option, ends.Middle),
                        Genres.GenreAmounts.ToAmount(choice, option, ends.Wild));
                }

                amounts[name] = read;
            }

            genre = Core.Composition.Genre.Read(amounts, out error);
            if (genre is null)
                return false;
        }

        GivenForm? form = null;
        if (Form is { } given)
        {
            var roles = ImmutableDictionary.CreateBuilder<int, SectionRole>();
            foreach (var (id, name) in given.Roles ?? new Dictionary<string, string>())
            {
                if (!int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || !TryName<SectionRole>(name, out var role))
                    return Fail($"The form's section {id} is not an id with one of the roles.", out error);
                roles[number] = role;
            }
            form = new GivenForm(new SongStructure([..given.SectionIds ?? []], roles.ToImmutable(), given.Pass),
                given.Order is null ? null : [..given.Order.Select(x => new FormPlace(x.Base, x.Copy))]);
        }

        var takes = ImmutableArray.CreateBuilder<Take>();
        foreach (var take in Takes ?? [])
        {
            TrackRole? part = null;
            if (take.Part is { } name)
            {
                if (!TryName<TrackRole>(name, out var role))
                    return Fail($"A take's part {name} is not one of the parts.", out error);
                part = role;
            }
            TakeConcern? concern = null;
            if (take.Concern is { } concernName)
            {
                if (!TryName<TakeConcern>(concernName, out var of))
                    return Fail($"A take's concern {concernName} is not chords nor plays.", out error);
                concern = of;
            }
            if (take.Appearance is { Ordinal: < 0 } or { Copy: < 0 })
                return Fail("A take's appearance is an ordinal and a copy from 0.", out error);
            takes.Add(new Take(take.Section is { } key ? new SectionKey(key) : null, part, take.Take, take.Letter) { Appearance = AppearanceOf(take.Appearance), Concern = concern, Fill = take.Fill == true });
        }

        if (Sets?.Any(x => x.Appearance is { Ordinal: < 0 } or { Copy: < 0 }) == true)
            return Fail("A set's appearance is an ordinal and a copy from 0.", out error);
        var sets = ImmutableArray.CreateBuilder<Set>();
        foreach (var set in Sets ?? [])
        {
            // a section's, or a point list's in a bracket, named by it in place of a section
            Bracket? bracket = null;
            if (set.Bracket is { } bracketName)
            {
                if (!TryName<Bracket>(bracketName, out var place))
                    return Fail($"A set's bracket {bracketName} is not intro nor ending.", out error);
                bracket = place;
            }
            if ((set.Section is null) == (bracket is null))
                return Fail("A set names its section, or a point list its bracket in place of one.", out error);
            sets.Add(new Set(new SectionKey(set.Section ?? 0), set.Choice, set.Option, set.Value) { Appearance = AppearanceOf(set.Appearance), Bracket = bracket });
        }

        overrides = new SongOverrides(
            Base: Unconventionality is { } unconventionality ? StepScale.ToAmount(unconventionality) : null,
            Facets: facets.Count > 0 ? facets.ToImmutable() : null,
            Parts: parts.Count > 0 ? parts.ToImmutable() : null,
            DrumPieces: DrumPieces is null ? null : [..DrumPieces],
            MeterOption: Meter,
            Tempo: Tempo is { } tempo ? TempoScale.Multiplier(tempo) : null,
            Key: Key,
            Scale: Mode is { } mode ? Scales.All[mode] : null,
            Swing: Swing is { } swing ? StepScale.ToAmount(swing) : null,
            Genre: genre,
            Length: Length is { } length ? LengthScale.Seconds(length) : null,
            Darkness: Darkness is { } darkness ? Mood.OfAmount(StepScale.ToAmount(darkness)) : null,
            Intensity: Intensity is { } intensity ? Mood.OfAmount(StepScale.ToAmount(intensity)) : null,
            Form: form,
            PlaysLean: PlaysLean,
            Intro: Intro,
            LastRepeat: LastRepeat,
            Takes: Takes is null ? null : takes.ToImmutable(),
            Sets: Sets is null ? null : sets.ToImmutable()
        );
        // the form and the plays' lean as the song checks them, which the steps above cannot
        try
        {
            overrides.Check();
        }
        catch (ArgumentException ex)
        {
            return Fail(ex.Message, out error);
        }
        mix = new SongMix(StepScale.ToAmount(Volume ?? StepScale.Last), partMixes.ToImmutable(), groups.ToImmutable());
        return true;
    }

    /// <summary>An option's whole numbers, one alike at every end or three, at the plain end, in the middle and at the wild, each from the least to the most; none for anything else.</summary>
    private static (int Plain, int Middle, int Wild)? ReadAmounts(JsonElement amount, int least, int most)
    {
        int? Number(JsonElement x) => x.ValueKind == JsonValueKind.Number && x.TryGetInt32(out var value) && value >= least && value <= most ? value : null;
        if (Number(amount) is { } alike)
            return (alike, alike, alike);
        if (amount.ValueKind != JsonValueKind.Array || amount.GetArrayLength() != 3)
            return null;
        var ends = amount.EnumerateArray().Select(Number).ToArray();
        return ends.All(x => x is not null) ? (ends[0]!.Value, ends[1]!.Value, ends[2]!.Value) : null;
    }

    /// <summary>
    ///     Whether a name reads as it is written, on one line, wherever it is shown or written out: none of the control
    ///     characters, the line and paragraph separators, nor the marks that set the direction text runs in, which could
    ///     make a name read as another or break out of the line that names it.
    /// </summary>
    private static bool IsShownAsWritten(string name) =>
        !name.Any(x => char.IsControl(x) || char.GetUnicodeCategory(x) is UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator ||
                        x is '\u061C' or '\u200E' or '\u200F' or >= '\u202A' and <= '\u202E' or >= '\u2066' and <= '\u2069');

    private static bool TryReadStep(int? step, string what, out string? error)
    {
        error = null;
        return step is null or >= 0 and <= StepScale.Last || Fail($"{what} {step} is not a step from 0 to {StepScale.Last}.", out error);
    }

    /// <summary>A member of an enum by its name, whatever its case; not a number, nor a list of names, which parsing would take.</summary>
    private static bool TryName<T>(string name, out T value) where T : struct, Enum
    {
        var found = Enum.GetNames<T>().FirstOrDefault(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase));
        value = found is null ? default : Enum.Parse<T>(found);
        return found is not null;
    }

    private static Appearance? AppearanceOf(AppearanceRequest? appearance) => appearance is { } given ? new Appearance(given.Ordinal, given.Copy) : null;

    private static bool Fail(string message, out string? error)
    {
        error = message;
        return false;
    }
}

/// <param name="Plays">Whether the part is in the song, given; none for the song to draw it.</param>
/// <param name="Instrument">The General MIDI program it plays, the drums' kit; none for the song's own.</param>
/// <param name="Volume">How loud it plays, 61 as it is made; none is 61.</param>
/// <param name="Pan">Where it sits, from 0, left, through 31, the middle, to 61, right; none for the song's own.</param>
public sealed record PartRequest(bool? Plays = null, int? Instrument = null, int? Volume = null, int? Pan = null);

/// <param name="Volume">How loud its drums play, 61 as they are made; none is 61.</param>
public sealed record DrumGroupRequest(int? Volume = null);

/// <summary>A form given (<see cref="GivenForm" />): its sections' ids in the order drawn, each id's role by name, a cycle's pass, and the order played, where edited.</summary>
public sealed record FormRequest(IReadOnlyList<int>? SectionIds, IReadOnlyDictionary<string, string>? Roles, int Pass = 0, IReadOnlyList<PlaceRequest>? Order = null);

/// <summary>An appearance in an order given (<see cref="FormPlace" />): its place in the form drawn, and 0 for itself, more for another of it.</summary>
public sealed record PlaceRequest(int Base, int Copy);

/// <summary>
///     A take given (<see cref="Take" />): its section by its key as the view gives it, none for its part across the song, which
///     then names a part and no letter, concern nor appearance (<see cref="Take.Section" />); its part by name, none for the section's
///     every draw, its number from 1, and the part's bar pattern by its letter from 0, as the view's letters give it, none for
///     every draw of the part; and the one appearance it plays in, by its ordinal and copy as the view gives them, none for
///     every appearance (<see cref="Take.Appearance" />); and what of the section it draws again by its name, <c>chords</c> or
///     <c>plays</c>, none for every draw (<see cref="Take.Concern" />); and whether it is of the drums' fill into the section, with
///     the drums as its part (<see cref="Take.Fill" />).
/// </summary>
public sealed record TakeRequest(long? Section, string? Part, long Take, int? Letter = null, AppearanceRequest? Appearance = null, string? Concern = null, bool? Fill = null);

/// <summary>
///     A value set (<see cref="Set" />): its section by its key as the view gives it, the entry and its option by name, none for
///     an amount, such as a section's energy; a setting's value from 0 to 1, an amount's or a switch's, none for a pool's option,
///     a feel or a figure; and the one appearance it is set in, none for every appearance; or, a lane's point list's in place of
///     a section's appearance, its bracket, <c>intro</c> or <c>ending</c>, with no section (<see cref="Set.Bracket" />).
/// </summary>
public sealed record SetRequest(long? Section, string Choice, string? Option, double? Value, AppearanceRequest? Appearance = null, string? Bracket = null);

/// <summary>An appearance of a section (<see cref="Appearance" />): how many times its section played before it in the form drawn, and its copy, 0 for itself.</summary>
public sealed record AppearanceRequest(int Ordinal, int Copy);

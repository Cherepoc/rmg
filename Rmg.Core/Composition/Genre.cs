using System.Collections.Frozen;
using System.Collections.Immutable;
using Rmg.Core.Probabilities;

namespace Rmg.Core.Composition;

/// <summary>How a genre speaks of a choice (<see cref="GenreChoice" />).</summary>
public enum GenreChoiceKind
{
    /// <summary>
    ///     A pool: the options the choice keeps to, each its weights from 0 to 1 at the plain end, in the middle and at the
    ///     wild, drawn as the songs' own are (<see cref="ByConvention.Weigh{T}(IEnumerable{ValueTuple{T, ByConvention}}, double, Func{T, ByConvention?})" />):
    ///     one at 0 in the middle and above it at the wild end plays only the wilder a song is, one it does not name never,
    ///     and one alone always.
    /// </summary>
    Pool,

    /// <summary>
    ///     Chances, each its own, from 0 to 1 at the plain end, in the middle and at the wild: 1 at every end always, and
    ///     one not named never.
    /// </summary>
    Chances,

    /// <summary>Values, each its own: from 0, its least, through 1/2, as it is, to 1, its most; one not named as it is.</summary>
    Values,

    /// <summary>
    ///     A range, its options its ends, "from" and "to", each from 0 to 1, the first no greater, both named or neither, and
    ///     its "lean" within them, from 0, to its first, through 1/2, its middle, to 1, to its last, the middle where not named.
    /// </summary>
    Range
}

/// <param name="Name">How a genre names it, unique in its choice.</param>
/// <param name="Label">How the page shows it.</param>
/// <param name="Own">
///     Its amounts as the songs have them, at the plain end, in the middle and at the wild, which a genre that names its
///     choice starts from: a pool's option's weight, every end's heaviest 1; a chance's; a value's 1/2, as it is; a range's
///     end's.
/// </param>
public sealed record GenreOption(string Name, string Label, ByConvention Own)
{
    /// <summary>Its amount as the songs have it in the middle.</summary>
    public double Default => Own.Tuned;

    /// <summary>Whether the songs play it at all, at one end or another, which a genre starting from theirs keeps.</summary>
    public bool IsPlayed => Own.Plain > 0 || Own.Tuned > 0 || Own.Wild > 0;

    /// <summary>
    ///     What the page needs to know of it besides, such as a drum piece's families, "kit" and "percussion", or another
    ///     option it plays only with, "with:riff".
    /// </summary>
    public ImmutableArray<string> Tags { get; init; } = [];

    /// <summary>What the page shows over its name, such as how a scale sounds and its notes; none for most.</summary>
    public string Description { get; init; } = "";

    /// <summary>How the page shows it where room is short, such as a form's letters, "VCVCBC"; its label where it has none shorter.</summary>
    public string Short
    {
        get => field ?? Label;
        init;
    }
}

/// <summary>A choice a genre may speak of: one the songs draw already, with its options by stable names.</summary>
/// <param name="Name">How a genre names it, such as "meter" or "instrument.bass".</param>
/// <param name="Label">How the page shows it.</param>
public sealed record GenreChoice(string Name, string Label, GenreChoiceKind Kind, ImmutableArray<GenreOption> Options)
{
    /// <summary>How a range's ends read as numbers, which every range has; none for another kind.</summary>
    public RangeScale? Scale { get; init; }

    /// <summary>The facet a choice of values is read at, its plain, middle and wild ends by it (<see cref="Genre.AtSong" />); none for another kind.</summary>
    public Facet? Follows { get; init; }

    /// <summary>What it does, as the page shows it under it (<see cref="GenreChoiceDescriptions" />).</summary>
    public string Description => GenreChoiceDescriptions.Of(Name, Label);

    /// <summary>The option of the name; one the choice does not have is a mistake.</summary>
    public GenreOption this[string name] => OptionsByName.GetValue(this, static x => x.Options.DistinctBy(o => o.Name).ToFrozenDictionary(o => o.Name)).GetValueOrDefault(name)
                                            ?? throw new ArgumentOutOfRangeException(nameof(name), name, $"The choice {Name} has no option {name}.");

    // every choice's options by their names, the first of a name, made when first asked, as a pool reads its options by
    // name on every draw; kept beside the choice rather than in it, which would make it unequal to an equal one
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GenreChoice, FrozenDictionary<string, GenreOption>> OptionsByName = new();
}

/// <summary>
///     A genre: what it says of the choices the songs draw, every option's amounts at the plain end, in the middle and at the
///     wild, each from 0 to 1, a choice it does not name as the songs have it. Made by the page, which keeps it and sends
///     it; the songs know the choices (<see cref="GenreChoices" />), never a genre. It is not a facet, and leaves the
///     unconventionality as it is.
/// </summary>
/// <param name="Choices">Every choice it names, by its name, and its options' amounts, by theirs.</param>
public sealed record Genre(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>> Choices)
{
    /// <summary>No genre: every choice as the songs have it.</summary>
    public static Genre None { get; } = new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty);

    /// <summary>The song's mood it was leaned by (<see cref="AtMood" />), which a draw outside its choices leans by too, as the songs' chord shapes; a middling one where none.</summary>
    public Mood Mood { get; init; }

    /// <summary>Whether it names the choice.</summary>
    public bool Names(GenreChoice choice) => Choices.ContainsKey(choice.Name);

    /// <summary>The choices a mood took as the songs have them, which the genre names but does not give (<see cref="AtMood" />).</summary>
    public ImmutableHashSet<string> AsSongs { get; init; } = [];

    /// <summary>Whether it gives the choice: names it, other than as the songs have it.</summary>
    public bool Gives(GenreChoice choice) => Names(choice) && !AsSongs.Contains(choice.Name);

    /// <summary>The pool of a choice of an enum's members, each option named as the member is (<see cref="GenreChoices.Name" />).</summary>
    public Func<T, ByConvention?>? Pool<T>(GenreChoice choice) where T : struct, Enum => Pool<T>(choice, x => GenreChoices.Name(x.ToString()));

    /// <summary>
    ///     The pool of a choice, every option's weights at its ends by the option's name, none for one it leaves out or names
    ///     at none at every end, as a page's genre may, so that a pick of the others never counts it; none where the genre
    ///     does not name the choice, which is then as the songs have it.
    /// </summary>
    /// <param name="name">An option's name, as the choice gives it.</param>
    public Func<T, ByConvention?>? Pool<T>(GenreChoice choice, Func<T, string> name)
    {
        if (choice.Kind != GenreChoiceKind.Pool)
            throw new ArgumentException($"The choice {choice.Name} is not a pool.", nameof(choice));
        if (!Choices.TryGetValue(choice.Name, out var pool))
            return null;

        return option =>
        {
            var named = name(option);
            _ = choice[named];
            return pool.TryGetValue(named, out var weights) && (weights.Plain > 0 || weights.Tuned > 0 || weights.Wild > 0) ? weights : null;
        };
    }

    /// <summary>
    ///     The pool of a choice and the songs' own weights beside it, for one drawn in roles of its own weights, which the
    ///     pool leans by its weights over the songs' (<see cref="ByConvention.Lean{T}" />); none for an option it leaves
    ///     out, and none where the genre does not name the choice.
    /// </summary>
    public Func<T, (ByConvention Pool, ByConvention Songs)?>? Lean<T>(GenreChoice choice, Func<T, string> name) => Pool(choice, name) is { } pool
        ? option => pool(option) is { } weights ? (weights, choice[name(option)].Own) : null
        : null;

    /// <summary>
    ///     A chance's chances at its ends by its name as an entry names it, "choice.option" (<see cref="Settable.Names" />), as
    ///     <see cref="Chance(GenreChoice, string)" /> gives them.
    /// </summary>
    public ByConvention? Chance(string name)
    {
        var at = name.IndexOf('.');
        if (!Choices.TryGetValue(name[..at], out var chances))
            return null;
        return chances.TryGetValue(name[(at + 1)..], out var chance) ? chance : default(ByConvention);
    }

    /// <summary>
    ///     A chance's chances at its ends; never where the genre names the choice but not the chance; none where it does not
    ///     name the choice, for the chance as it is.
    /// </summary>
    public ByConvention? Chance(GenreChoice choice, string option)
    {
        Check(choice, GenreChoiceKind.Chances, option);
        if (!Choices.TryGetValue(choice.Name, out var chances))
            return null;
        return chances.TryGetValue(option, out var chance) ? chance : default(ByConvention);
    }

    /// <summary>
    ///     A range at a conventionality: its ends, from 0 to 1, the first no greater, and how it leans within them, from -1,
    ///     to its first, through 0, its middle, to 1, to its last, each eased between its own ends; none where it is not named.
    /// </summary>
    public (double From, double To, double Lean)? Range(GenreChoice choice, double conventionality)
    {
        if (choice.Kind != GenreChoiceKind.Range)
            throw new ArgumentException($"The choice {choice.Name} is not a range.", nameof(choice));
        if (!Choices.TryGetValue(choice.Name, out var range))
            return null;
        var lean = range.TryGetValue("lean", out var leaning) ? 2 * leaning.At(conventionality) - 1 : 0;
        return (range["from"].At(conventionality), range["to"].At(conventionality), lean);
    }

    /// <summary>
    ///     The genre as a song takes it: every value read at the song's facet its choice follows, so that its plain and
    ///     wild ends lean a plain and a wild song, alike at every end after.
    /// </summary>
    public Genre AtSong(Unconventionality facets) => this with
    {
        Choices = Choices.ToImmutableDictionary(x => x.Key, x => GenreChoices.All.FirstOrDefault(c => c.Name == x.Key) is { Kind: GenreChoiceKind.Values, Follows: { } facet }
            ? x.Value.ToImmutableDictionary(o => o.Key, o => o.Value.At(facets[facet]) is var at ? new ByConvention(at, at, at) : default)
            : x.Value)
    };

    /// <summary>
    ///     The genre as a song of a mood takes it (<see cref="Mood.Leans" />): a pool's options weighed by their odds under
    ///     the mood, the heaviest as heavy as it was; a chance's odds moved alike; a range's lean moved toward the end the
    ///     mood leans to; a choice the genre does not name taken as the songs have it where its options' own amounts are the
    ///     songs' draw, and left as it is where they are not; nothing added nor taken away, an option at none staying none,
    ///     but past the genre's span of darkness at the song's conventionality: there a pool the darkness leans, of the songs'
    ///     draw, reaches the songs' own options that lean the mood's way, the farther the more, none at the span's edge and
    ///     wholly at the end beyond it, so that a genre given a mood it never draws is heard in it.
    /// </summary>
    public Genre AtMood(Mood mood, double conventionality)
    {
        var (from, to, _) = Range(GenreChoices.Darkness, conventionality) ?? Mood.SongsSpan;
        var (darkest, brightest) = (Mood.OfAmount(to), Mood.OfAmount(from));
        // how far past the span the darkness is, and on which side, the darker or the brighter
        var (past, side) = mood.Darkness > darkest + 1e-9 ? ((mood.Darkness - darkest) / (1 - darkest), 1)
            : mood.Darkness < brightest - 1e-9 ? ((brightest - mood.Darkness) / (brightest + 1), -1)
            : (0.0, 0);
        if (mood == default && past == 0)
            return this;
        var (choices, songs) = (Choices, AsSongs);
        foreach (var (choice, lean, asSongs) in Mood.Leans)
        {
            if (!choices.TryGetValue(choice.Name, out var options))
            {
                if (!asSongs)
                    continue;
                options = choice.Options.ToImmutableDictionary(x => x.Name, x => x.Own);
                songs = songs.Add(choice.Name);
            }
            // a range's options it leans, its lean, as the songs have them where the genre names none, and a value's alike
            else if (choice.Kind is GenreChoiceKind.Range or GenreChoiceKind.Values)
                options = options.AddRange(choice.Options.Where(x => !options.ContainsKey(x.Name) && lean(x.Name) != default).Select(x => KeyValuePair.Create(x.Name, x.Own)));

            // a pool the darkness leans, past the genre's span, blended with the songs' own options that lean to the side
            // it passed, so that past its darkest a genre grows no brighter, where their own amounts are the songs' draw, as the
            // scales' are and the chord shapes', drawn by their levels first, are not; each pool's weights a share of its own
            // at every end, an end the genre leaves empty playing the nearer end's first, as a pick of it would, so that a
            // step past the span reaches the songs' options a step and does not hand them that end
            else if (choice.Kind == GenreChoiceKind.Pool && asSongs && past > 0 && choice.Options.Any(x => lean(x.Name).Darkness != 0))
                options = Blended(ByConvention.Filled(options), choice.Options.Where(x => Math.Sign(lean(x.Name).Darkness) == side).ToImmutableDictionary(x => x.Name, x => x.Own), past);

            ByConvention Each(ByConvention value, Func<double, double> at) => new(at(value.Plain), at(value.Tuned), at(value.Wild));
            options = choice.Kind switch
            {
                GenreChoiceKind.Pool => Weighed(options, x => mood.Tilt(lean(x)).Odds),
                GenreChoiceKind.Chances => options.ToImmutableDictionary(x => x.Key, x => Each(x.Value, p => mood.Tilt(lean(x.Key)).Chance(p, 1))),
                GenreChoiceKind.Range or GenreChoiceKind.Values => options.ToImmutableDictionary(x => x.Key,
                    x => Each(x.Value, a => Math.Clamp(a + Mood.RangeShift * mood.Lean(lean(x.Key)), 0, 1))),
                _ => options
            };
            choices = choices.SetItem(choice.Name, options);
        }

        return this with { Choices = choices, Mood = mood, AsSongs = songs };

        // two pools' options together, the second's a share of the whole, each's weights as shares of its own at an end
        static ImmutableDictionary<string, ByConvention> Blended(ImmutableDictionary<string, ByConvention> pool, ImmutableDictionary<string, ByConvention> other, double share)
        {
            double Of(ImmutableDictionary<string, ByConvention> of, string name, Func<ByConvention, double> end) =>
                of.TryGetValue(name, out var value) && of.Sum(x => end(x.Value)) is var total and > 0 ? end(value) / total : 0;
            double At(string name, Func<ByConvention, double> end) => (1 - share) * Of(pool, name, end) + share * Of(other, name, end);
            return pool.Keys.Union(other.Keys).ToImmutableDictionary(x => x, x => new ByConvention(At(x, v => v.Plain), At(x, v => v.Tuned), At(x, v => v.Wild)));
        }

        // a pool's weights by their factors, at every end, the heaviest of an end as heavy as before
        static ImmutableDictionary<string, ByConvention> Weighed(ImmutableDictionary<string, ByConvention> pool, Func<string, double> factor)
        {
            double Scale(Func<ByConvention, double> end) =>
                pool.Max(x => end(x.Value)) is var before and > 0 && pool.Max(x => end(x.Value) * factor(x.Key)) is var after and > 0 ? before / after : 1;
            var (plain, tuned, wild) = (Scale(x => x.Plain), Scale(x => x.Tuned), Scale(x => x.Wild));
            return pool.ToImmutableDictionary(x => x.Key, x => new ByConvention(x.Value.Plain * factor(x.Key) * plain, x.Value.Tuned * factor(x.Key) * tuned, x.Value.Wild * factor(x.Key) * wild));
        }
    }

    /// <summary>A value's shift, from -1, its least, through 0, as it is, to 1, its most.</summary>
    public double Shift(GenreChoice choice, string option)
    {
        Check(choice, GenreChoiceKind.Values, option);
        return Choices.TryGetValue(choice.Name, out var values) && values.TryGetValue(option, out var value) ? 2 * value.Tuned - 1 : 0;
    }

    private static void Check(GenreChoice choice, GenreChoiceKind kind, string option)
    {
        if (choice.Kind != kind)
            throw new ArgumentException($"The choice {choice.Name} is not of {kind}.", nameof(choice));
        _ = choice[option];
    }

    /// <summary>
    ///     A genre read from its choices' names, its options' and their amounts at the plain end, in the middle and at the
    ///     wild, or what is wrong with it: a choice or an option the songs do not have, an amount outside 0 to 1, a pool that
    ///     keeps nothing, or a range not of two ends in order.
    /// </summary>
    public static Genre? Read(IReadOnlyDictionary<string, IReadOnlyDictionary<string, ByConvention>> choices, out string? error)
    {
        error = null;
        var read = ImmutableDictionary.CreateBuilder<string, ImmutableDictionary<string, ByConvention>>();
        foreach (var (name, options) in choices)
        {
            var choice = GenreChoices.All.FirstOrDefault(x => x.Name == name);
            if (choice is null)
            {
                error = $"{name} is not a choice a genre may name (/api/genres/choices).";
                return null;
            }

            if (options.Keys.FirstOrDefault(x => choice.Options.All(o => o.Name != x)) is { } unknown)
            {
                error = $"{unknown} is not an option of {name}.";
                return null;
            }

            if (options.Values.SelectMany(x => new[] { x.Plain, x.Tuned, x.Wild }).Any(x => x is < 0 or > 1 or double.NaN))
            {
                error = $"An amount of {name} is not from 0 to 1.";
                return null;
            }

            // a pool keeping options that weigh nothing at every end keeps none either, which no song can draw from
            if (choice.Kind == GenreChoiceKind.Pool && options.Values.All(x => x is { Plain: 0, Tuned: 0, Wild: 0 }))
            {
                error = $"The pool of {name} keeps none of its options.";
                return null;
            }

            if (choice.Kind == GenreChoiceKind.Range && !(options.TryGetValue("from", out var from) && options.TryGetValue("to", out var to)
                                                          && from.Plain <= to.Plain && from.Tuned <= to.Tuned && from.Wild <= to.Wild))
            {
                error = $"The range of {name} is from one end to the other, the first no greater at every end.";
                return null;
            }

            read[name] = options.ToImmutableDictionary(x => x.Key, x => x.Value);
        }

        return new Genre(read.ToImmutable());
    }
}

/// <summary>
///     How a range's ends read as numbers, as the page shows and gives them: their unit, the least and the most, and a
///     number of an amount from 0 to 1 and back.
/// </summary>
/// <param name="Unit">What the numbers count, such as "bpm" or "seconds".</param>
public sealed record RangeScale(string Unit, double Least, double Most, Func<double, double> NumberOf, Func<double, double> AmountOf);

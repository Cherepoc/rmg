using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A value the editor sets a part in a section, for every time it plays (<see cref="SongOverrides.Sets" />): one option
///     of a genre choice the song decides per section (<see cref="SongSets.Settable" />), a part's rhythm setting at its
///     value on the genre's scale, from 0 through 0.5, as the songs have it, to 1, or its feel or figure by the option.
/// </summary>
/// <param name="Section">The section, by what it is (<see cref="SongStructure.KeyOf" />), wherever it plays.</param>
/// <param name="Choice">The genre choice, by its name, such as "rhythm.bass", "feel.bass" or "figure.bass".</param>
/// <param name="Option">The choice's option: the rhythm's setting, or the feel or figure played.</param>
/// <param name="Value">A rhythm setting's value, from 0 to 1; none for a feel or a figure.</param>
public sealed record Set(SectionKey Section, string Choice, string Option, double? Value)
{
    /// <summary>The one appearance of the section the value is set in, none for every appearance, where it wins over a set for every appearance of its choice (<see cref="Take.Appearance" />).</summary>
    public Appearance? Appearance { get; init; }
}

/// <summary>
///     The values a song is set (<see cref="Set" />), each landing where its choice is decided, so that a set draws nothing
///     and every draw is made as it was: a part's rhythm as a difference from what it inherits, its genre's, added at the
///     part's layer in the section, so that every layer below still varies around it as around the genre's, a value set
///     back changing nothing; its feel as its own in the section (<see cref="StateDepths.SectionTrack" />); and a figure
///     in place of the one the section draws, where a rule of the section lets it play, and so a chords part's arpeggio.
/// </summary>
public sealed class SongSets
{
    private readonly ImmutableDictionary<(long Section, string Choice, string Option, Appearance? At), double?> _given;

    // the sets as the appearance read in has them, its own choices' in place of every appearance's
    private readonly ImmutableDictionary<(long Section, string Choice, string Option), double?> _sets;

    public SongSets(IEnumerable<Set> sets) : this(sets.ToImmutableDictionary(x => (x.Section.Value, x.Choice, x.Option, x.Appearance), x => x.Value), null)
    {
    }

    private SongSets(ImmutableDictionary<(long Section, string Choice, string Option, Appearance? At), double?> given, Appearance? at)
    {
        _given = given;
        // what an appearance sets of its own replaces every appearance's at its address: a pool's choice, whose one option it
        // is, or a rhythm's setting, the rhythm's others as every appearance has them
        (long, string, string?) Address((long Section, string Choice, string Option, Appearance? At) x) =>
            (x.Section, x.Choice, Settable[x.Choice].Kind == GenreChoiceKind.Values ? x.Option : null);
        var own = given.Keys.Where(x => x.At is { } a && a == at).Select(Address).ToHashSet();
        _sets = given.Where(x => x.Key.At is null ? !own.Contains(Address(x.Key)) : x.Key.At == at)
            .ToImmutableDictionary(x => (x.Key.Section, x.Key.Choice, x.Key.Option), x => x.Value);
    }

    /// <summary>The sets as an appearance of a section plays them, a choice it is set of its own in place of every appearance's of the choice.</summary>
    public SongSets At(Appearance appearance) => new(_given, appearance);

    /// <summary>Whether an appearance of a section is set a value of its own, which it is made apart from the section's other appearances by (a variant).</summary>
    public bool HasOwn(SectionKey section, Appearance appearance) => _given.Keys.Any(x => x.Section == section.Value && x.At == appearance);

    /// <summary>
    ///     The choices the editor sets per section, a part's rhythm, its feel and its figure, by their names: those the
    ///     song decides per section and part, which land where they are decided.
    /// </summary>
    public static ImmutableDictionary<string, GenreChoice> Settable { get; } =
        GenreChoices.Rhythms.Values.Concat(GenreChoices.PartFeels.Values).Concat(GenreChoices.Figures.Values).Concat(GenreChoices.PartArpeggios.Values).ToImmutableDictionary(x => x.Name);

    /// <summary>Whether sets are some: of settable choices and their options, a rhythm's with a value from 0 to 1 and a pool's with none, and one at an address.</summary>
    public static void Check(ImmutableArray<Set> sets)
    {
        foreach (var set in sets)
        {
            if (!Settable.TryGetValue(set.Choice, out var choice) || choice.Options.All(x => x.Name != set.Option))
                throw new ArgumentException($"{set.Choice} {set.Option} is no value a section's part is set.", nameof(sets));
            if (choice.Kind == GenreChoiceKind.Values ? set.Value is not (>= 0 and <= 1) : set.Value is not null)
                throw new ArgumentException($"{set.Choice} {set.Option} is set {(choice.Kind == GenreChoiceKind.Values ? "a value from 0 to 1" : "by its option alone")}.", nameof(sets));
        }
        // one value at an address: a setting of a rhythm, a pool's one option, in every appearance or one
        if (sets.DistinctBy(x => (x.Section, x.Choice, Settable[x.Choice].Kind == GenreChoiceKind.Values ? x.Option : null, x.Appearance)).Count() < sets.Length)
            throw new ArgumentException("A section's part is set one value at an address.", nameof(sets));
    }

    /// <summary>Every set, as given.</summary>
    public IEnumerable<Set> All => _given.Select(x => new Set(new SectionKey(x.Key.Section), x.Key.Choice, x.Key.Option, x.Value) { Appearance = x.Key.At });

    /// <summary>
    ///     A part's layer in a section as it is set, its rhythm's difference from the genre's and its feel, a pitched part's or
    ///     the drums' of a role; none where nothing is set it.
    /// </summary>
    internal StateMap Of(SectionKey section, RhythmPart part, Genre genre)
    {
        var rhythm = GenreChoices.Rhythms[part];
        var layer = StateMap.Default;
        if (GenreRhythm.Settings.Any(x => _sets.ContainsKey((section.Value, rhythm.Name, x.Name))))
        {
            double Inherited(string setting) => genre.Names(rhythm) ? genre.Shift(rhythm, setting) : 0;
            // a value set back at what it inherits, as the view gives it on the 0 to 1 scale, the inherited shift exactly
            double Given(string setting) => _sets.TryGetValue((section.Value, rhythm.Name, setting), out var value) && Math.Abs(2 * value!.Value - 1 - Inherited(setting)) > 1e-9
                ? 2 * value.Value - 1
                : Inherited(setting);
            layer = GenreRhythm.Of(Given).MergeWith(GenreRhythm.Of(Inherited, -1));
        }
        return Feel(section, part) is { } feel ? layer.MergeWith(Feels.At(StateDepths.SectionTrack, feel)) : layer;
    }

    /// <summary>The melody's busyness in a section as it is set, moved as far from the drawn as its value from the genre's.</summary>
    internal MelodyBusyness Busyness(SectionKey section, Genre genre, MelodyBusyness drawn)
    {
        var rhythm = GenreChoices.Rhythms[RhythmPart.Melody];
        if (!_sets.TryGetValue((section.Value, rhythm.Name, "busyness"), out var value))
            return drawn;
        var inherited = genre.Names(rhythm) ? genre.Shift(rhythm, "busyness") : 0;
        if (Math.Abs(2 * value!.Value - 1 - inherited) <= 1e-9)
            return drawn;
        return new MelodyBusyness(Math.Clamp(drawn.Value + GenreRhythm.BusynessRange * (2 * value!.Value - 1 - inherited), 0, 1));
    }

    /// <summary>The feel a part is set in a section, none where it plays its own.</summary>
    public int? Feel(SectionKey section, RhythmPart part) =>
        OptionOf(section, GenreChoices.PartFeels[part]) is { } name ? Feels.Weights.Single(x => Feels.NameOf(x.Feel) == name).Feel : null;

    /// <summary>
    ///     How a part that plays the chords is set to break them in a section, the figure of its song's vocabulary of the
    ///     pattern, in steady notes and no colour where its vocabulary has none; none where it plays what the section draws.
    /// </summary>
    internal ArpeggioFigure? Arpeggio(SectionKey section, TrackRole role, ImmutableArray<ArpeggioFigure> vocabulary)
    {
        if (!GenreChoices.PartArpeggios.TryGetValue(role, out var choice) || OptionOf(section, choice) is not { } name)
            return null;
        var pattern = Enum.GetValues<ArpeggioPattern>().Single(x => GenreChoices.Name(x.ToString()) == name);
        return pattern == ArpeggioPattern.None ? ArpeggioFigure.Whole : vocabulary.FirstOrDefault(x => x.Pattern == pattern) is { Pattern: not ArpeggioPattern.None } own ? own : new ArpeggioFigure(pattern, ArpeggioRhythm.Steady, ChordColour.None);
    }

    /// <summary>The figure a player is set in a section, by its name, none where it plays what the section draws.</summary>
    public string? Figure(SectionKey section, FigurePlayer player) => OptionOf(section, GenreChoices.Figures[player]);

    private string? OptionOf(SectionKey section, GenreChoice choice) =>
        _sets.Keys.Where(x => x.Section == section.Value && x.Choice == choice.Name).Select(x => x.Option).FirstOrDefault();
}

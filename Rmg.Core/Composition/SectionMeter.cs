using System.Collections.Immutable;
using Rmg.Core.Probabilities;

namespace Rmg.Core.Composition;

/// <summary>
///     A section in a meter of its own, every time it plays, by the feel facet of the section's unconventionality: never in
///     the plainest song, whose sections all keep its meter; rarely at the middle, a chorus or a bridge the likelier; and
///     every section but the first at the wild end. Its meter is another of the song's options, as the facet weighs them,
///     its groups in an order of their own; a meter given is the song's, which its sections stray from as a drawn one's.
/// </summary>
internal static class SectionMeter
{
    /// <summary>The chance a section, but the song's first, is in a meter of its own, before its contrast leans it.</summary>
    public static ByConvention Chance { get; } = new(0, 0.02, 1);

    /// <summary>Every section's meter, by its id, each drawing from a sequence of its own.</summary>
    /// <param name="sections">Every section's draws, by its id.</param>
    /// <param name="song">The song's meter, which its first section is in.</param>
    /// <param name="unconventionality">The feel facet of a section's unconventionality, by its id.</param>
    /// <param name="sectionIds">The song's sections, as drawn or given (<see cref="GivenForm.Base" />).</param>
    /// <param name="first">The section the song plays first, which is in the song's meter.</param>
    /// <param name="roles">What each section does in the song's form, by its id.</param>
    /// <param name="genre">The genre whose pool of the meters a section keeps to, the song's alone where it has no other.</param>
    /// <param name="departs">Whether the song leaves its time at all, which a section in a meter of its own does (<see cref="Groove.DepartChance" />).</param>
    public static ImmutableDictionary<int, Meter> Generate(
        Func<int, IGenerationContext> sections,
        Meter song,
        Func<int, double> unconventionality,
        IReadOnlyList<int> sectionIds,
        int first,
        IReadOnlyDictionary<int, SectionRole> roles,
        Genre genre,
        bool departs
    )
    {
        var songOption = Meter.OptionOf(song);
        var pool = genre.Pool<Meter>(GenreChoices.Meter, Meter.NameOf);
        var options = Meter.Options.Where((x, i) => i != songOption && (pool is null || pool(x.Meter) is not null)).ToArray();
        return sectionIds.Distinct().ToImmutableDictionary(id => id, id =>
        {
            var drawing = sections(id);
            var facet = unconventionality(id);
            var hasOwn = drawing.TestProbability(SectionContrast.Of(roles[id]).Chance(Chance.At(facet, genre.Chance(GenreChoices.SectionChanges, "meter")), 1)) && departs;
            // the first section sets the song's meter, as does a section with no other its facet allows, as a plain 4/4 song's
            // allows none where a genre gives it a chance and names no meters
            if (!hasOwn || id == first || options.Length == 0 || pool is null && options.All(x => x.Weight.At(facet) <= 0))
                return song;

            // another of the options the facet allows, drawn from the section's own sequence, whose draws touch no other's
            var others = ByConvention.Weigh(options.Select(x => (x.Meter, x.Weight)), facet, pool);
            return Meter.InAnOrder(drawing, drawing.Pick(others));
        });
    }
}

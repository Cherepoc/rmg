using System.Collections.Immutable;
using Rmg.Core.Probabilities;

namespace Rmg.Core.Composition;

/// <summary>
///     A section in a meter of its own, every time it plays, by the feel facet of the section's unconventionality: never in
///     the plainest song, whose sections all keep its meter; rarely at the middle, a chorus or a bridge the likelier; and
///     every section but the first at the wild end. Its meter is another of the song's options, as the facet weighs them,
///     its groups in an order of their own; a meter given is the song's, which its sections stray from as a drawn one's, and
///     one the editor sets a section its own.
/// </summary>
internal static class SectionMeter
{
    /// <summary>The chance a section, but the song's first, is in a meter of its own, before its contrast leans it.</summary>
    public static ByConvention Chance { get; } = new(0, 0.02, 1);

    /// <summary>
    ///     Every section's meter, by its id, each drawing from a sequence of its own, and the one the editor sets it
    ///     (<see cref="SongSets.Meter" />), what it drew beside it.
    /// </summary>
    /// <param name="sections">Every section's draws, by its id.</param>
    /// <param name="song">The song's meter, which its first section is in.</param>
    /// <param name="unconventionality">The feel facet of a section's unconventionality, by its id.</param>
    /// <param name="sectionIds">The song's sections, as drawn or given (<see cref="GivenForm.Base" />).</param>
    /// <param name="first">The section the song plays first, which is in the song's meter.</param>
    /// <param name="roles">What each section does in the song's form, by its id.</param>
    /// <param name="genre">The genre whose pool of the meters a section keeps to, the song's alone where it has no other.</param>
    /// <param name="departs">Whether the song leaves its time at all, which a section in a meter of its own does (<see cref="Groove.DepartChance" />).</param>
    /// <param name="sets">The values the editor sets the song's sections, a section's meter among them.</param>
    /// <param name="keyOf">A section's key, by its id, which a set names it by.</param>
    public static ImmutableDictionary<int, MeterValue> Generate(
        Func<int, IGenerationContext> sections,
        Meter song,
        Func<int, double> unconventionality,
        IReadOnlyList<int> sectionIds,
        int first,
        IReadOnlyDictionary<int, SectionRole> roles,
        Genre genre,
        bool departs,
        SongSets sets,
        Func<int, SectionKey> keyOf
    )
    {
        var songOption = Meter.OptionOf(song);
        var pool = genre.Pool<Meter>(GenreChoices.Meter, Meter.NameOf);
        var options = Meter.Options.Where((x, i) => i != songOption && (pool is null || pool(x.Meter) is not null)).ToArray();
        return sectionIds.Distinct().ToImmutableDictionary(id => id, id =>
        {
            var drawing = sections(id);
            var drawn = Draw(drawing, id);
            // or the meter the editor sets it, in a song that keeps its time too, as a time feel set is: one named as the drawn
            // the drawn, as the song's the song's, and another in an order of its groups drawn after the section's own draws;
            // but the first section's, which is the song's, recorded as it plays
            var name = Meter.NameOf(drawn);
            var used = sets.Decide(SongSets.Meter, id, keyOf(id), null, new SetValue(name, null), set => id == first ? new SetValue(name, null) : set).Option!;
            var meter = used == name ? drawn : used == Meter.NameOf(song) ? song : Meter.InAnOrder(drawing, SongSets.MeterOf(used));
            return new MeterValue(drawn, meter, id == first && sets.Of(SongSets.Meter, keyOf(id), null) is not null ? StageRule.First : null);
        });

        Meter Draw(IGenerationContext drawing, int id)
        {
            var facet = unconventionality(id);
            var hasOwn = drawing.TestProbability(SectionContrast.Of(roles[id]).Chance(Chance.At(facet, genre.Chance(GenreChoices.SectionChanges, "meter")), 1)) && departs;
            // the first section sets the song's meter, as does a section with no other its facet allows, as a plain 4/4 song's
            // allows none where a genre gives it a chance and names no meters
            if (!hasOwn || id == first || options.Length == 0 || pool is null && options.All(x => x.Weight.At(facet) <= 0))
                return song;

            // another of the options the facet allows, drawn from the section's own sequence, whose draws touch no other's
            var others = ByConvention.Weigh(options.Select(x => (x.Meter, x.Weight)), facet, pool);
            return Meter.InAnOrder(drawing, drawing.Pick(others));
        }
    }
}

/// <summary>
///     What a section drew and plays of its meter (<see cref="SongSets.Meter" />), its phrases the section's: what it plays
///     with nothing set, the song's first's the song's, and what it plays, a set's where one plays.
/// </summary>
/// <param name="Rule">The rule that plays a set otherwise, the first section's, whose meter is the song's; none where nothing is set or it plays.</param>
internal sealed record MeterValue(Meter Drawn, Meter Used, StageRule? Rule)
{
    /// <summary>What the song would play with the section's meter as drawn, where it plays another (<see cref="MeterReach" />); none where it plays the drawn.</summary>
    public MeterReach? Reach { get; init; }
}

/// <summary>
///     What a section's meter set reaches beyond its bars, as the song would play with the section's meter as drawn and every
///     other section's as it plays (<see cref="MeterValue.Reach" />), what it plays read from the section made: whether the
///     section would loop the first, which it does in the first's meter only, its cadence deceive, which a loop's plays as the
///     first's, and it break down, which a loop never does; the sections whose drums are drawn otherwise, its own kit with its
///     breakdown and every other the song's drums are spread over (<see cref="DrumCoverage" />), by their ids; and whether it
///     takes a part in moving the song's swing of its pairs and threes, its waltz or its hook intro, as it moves them alone
///     among the meters set or as the others do not without it (<see cref="MetersReach" />).
/// </summary>
internal sealed record MeterReach(bool DrawnLooped, bool DrawnBreaksDown, bool DrawnDeceives, ImmutableArray<int> KitsMoved, bool Swing, bool Waltz, bool HookIntro);

/// <summary>
///     What the meters the editor sets reach song-wide, as the song would play with every one of them as drawn: its swing and
///     its waltz, which every meter it plays shapes; whether it opens on its hook intro, which quotes a chorus in the first
///     section's bar; and whether its intro opens on its riff alone, as it does where a section loops it, and its riff
///     drawn to come in late, which such an intro holds back no more.
/// </summary>
internal sealed record MetersReach(Swing DrawnSwing, bool DrawnHookIntro)
{
    public bool RiffIntro { get; init; }

    public bool DrawnRiffIntro { get; init; }

    public bool RiffLate { get; init; }
}

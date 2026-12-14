using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;

namespace Rmg.Core.Composition;

/// <summary>
///     How loud and busy each section of a song is meant to be, its energy: the song's, a step for how often the section
///     recurs, the more the more chorus-like, one for where it plays on average in the song, rising towards the later
///     parts, and a random step of its own. A section's own state is drawn once, at its average place, and each of its
///     appearances steps from it by its own place (<see cref="AppearanceStep" />), so that a last chorus plays bigger than
///     its first. The energy leans the section's draws, such as its loudness, the drums' fullness and which drums
///     play, and the fills into it, never deciding them; a section follows it as far as its rhythm is conventional
///     (<see cref="RhythmicUnconventionality.Coupling" />), so that in a wild one a loud and sparse section is as likely
///     as not.
/// </summary>
internal static class SectionEnergy
{
    /// <summary>How far the song's energy spreads either way, which moves all its sections alike.</summary>
    public const double Song = 0.25;

    /// <summary>The step of the section whose recurrence is furthest from the song's average, up for the most recurrent, down for the rarest, and less of the others in proportion.</summary>
    public const double Recurrence = 0.5;

    /// <summary>The step of a section at the song's end, and less the earlier it plays, down to its negative at the start.</summary>
    public const double Arc = 0.5;

    /// <summary>How far a section's own random step spreads either way.</summary>
    public const double Section = 0.5;

    /// <summary>The odds of a draw's high side at a pull of 1.</summary>
    public const double HighOdds = 32;

    /// <summary>
    ///     How far an appearance of a section is from the section's energy: the arc's step for how much later or earlier in
    ///     the song it plays than the section does on average, so that its last chorus plays bigger than its first.
    /// </summary>
    /// <param name="contrast">How much the sections differ (<see cref="ContrastOf" />), which an appearance's step is times too.</param>
    public static double AppearanceStep(double place, double averagePlace, double contrast)
    {
        return contrast * Arc * 2 * (place - averagePlace);
    }

    /// <summary>The odds of the song's energy's high side at a genre's most (<see cref="GenreChoices.Dynamics" />), and its low side at its least.</summary>
    public const double GenreEnergyOdds = 8;

    /// <summary>The song's layer of the energy, leaning high or low as a genre's dynamics say, as it is where they say nothing.</summary>
    public static StateMap GenerateSong(IGenerationContext context, Genre genre)
    {
        var shift = genre.Shift(GenreChoices.Dynamics, "energy");
        var draw = Probabilities.Tilt.Of(GenreEnergyOdds, shift).SplineValue();
        return new StateMapBuilder(Layers.Song, perTrack: false)
            .Add(CompositionStateKinds.Energy, draw.Then(x => x * Song))
            .ToStateMap(context);
    }

    /// <summary>How far the fiercest song's intensity moves every section's energy, and the calmest's the other way: a section's own step.</summary>
    public const double MoodStep = Section;

    /// <summary>
    ///     The chance a song's energy follows its intensity, a conventional thing: every plain and every middling song's,
    ///     falling to none at the wildest, whose fierce song may play its sections quiet and its calm one loud.
    /// </summary>
    public static ByConvention MoodChance { get; } = new(1, 1, 0);

    /// <summary>
    ///     The song's intensity as a layer of its energy, every section's moved by it (<see cref="MoodStep" />), where the song
    ///     draws its energy to follow it, by its form's conventionality as a genre's dynamics follow it; none where it does not.
    ///     It adds to the song's own energy, which the genre's dynamics lean, so that a fierce song of a quiet genre is
    ///     louder than its calm one and still quieter than a loud genre's.
    /// </summary>
    public static StateMap GenerateMood(IGenerationContext context, Genre genre, double unconventionality, double intensity)
    {
        var step = context.TestProbability(MoodChance.At(unconventionality, genre.Chance(GenreChoices.MoodEnergy, "energy"))) ? intensity * MoodStep : 0;
        StateTrace.RecordSong(TracePoints.MoodEnergy, $"{step:F2}", step);
        return new StateMapBuilder(Layers.SongMood, perTrack: false)
            .Add(CompositionStateKinds.Energy, step)
            .ToStateMap(context);
    }

    /// <summary>How much a section's energy differs from the song's, by a genre's dynamics: half as much at its least, twice at its most.</summary>
    public static double ContrastOf(Genre genre) => Math.Pow(2, genre.Shift(GenreChoices.Dynamics, "contrast"));

    /// <summary>
    ///     Every section's layers of the energy, by its id, from the sections in the song's order: its recurrence, its
    ///     arc and its own step, each section's step from a stream of its own, so that a section's draw leaves every
    ///     other's as it was.
    /// </summary>
    /// <param name="own">The stream of a section's own step, by its id.</param>
    /// <param name="contrast">How much the sections differ, their steps times it (<see cref="ContrastOf" />).</param>
    public static ImmutableDictionary<int, StateMap> GenerateSections(IGenerationContext context, Func<int, IGenerationContext> own, IReadOnlyList<int> sectionIds, double contrast)
    {
        var places = sectionIds
            .Select((id, i) => (id, place: sectionIds.Count > 1 ? i / (double)(sectionIds.Count - 1) : 0.5))
            .GroupBy(x => x.id)
            .OrderBy(x => x.Key)
            .Select(x => (Id: x.Key, Count: x.Count(), Place: x.Average(p => p.place)))
            .ToArray();
        var meanCount = places.Average(x => x.Count);
        var maxDeviation = places.Max(x => Math.Abs(x.Count - meanCount));
        var step = Generators.SplineValue();

        return places.ToImmutableDictionary(
            x => x.Id,
            x => new StateMapBuilder(Layers.SectionRecurrence, perTrack: false)
                .Add(CompositionStateKinds.Energy, maxDeviation > 0 ? contrast * Recurrence * (x.Count - meanCount) / maxDeviation : 0)
                .ToStateMap(context)
                .MergeWith(
                    new StateMapBuilder(Layers.SectionArc, perTrack: false)
                        .Add(CompositionStateKinds.Energy, contrast * Arc * (2 * x.Place - 1))
                        .ToStateMap(context)
                )
                .MergeWith(
                    new StateMapBuilder(Layers.Section, perTrack: false)
                        .Add(CompositionStateKinds.Energy, step.Then(v => v * contrast * Section))
                        .ToStateMap(own(x.Id))
                )
        );
    }

    /// <summary>How little a section of the wildest facet follows its energy.</summary>
    public const double MaxDecoupling = 0.8;

    /// <summary>
    ///     How much of what a section's energy leans it to a facet follows, its draws' coupling: all at 0, a fifth at 1, the
    ///     rhythm's for its loudness and drums (<see cref="RhythmicUnconventionality.Coupling" />) and the sound's for its
    ///     instruments (<see cref="InstrumentsOverTime" />), so that a wild section's sound follows its energy as often as not.
    /// </summary>
    public static double Coupling(double unconventionality) => 1 - MaxDecoupling * unconventionality;

    /// <summary>
    ///     How a section's energy leans its draws: its pull, the energy times how far the draws follow it, their
    ///     coupling, such as the section's rhythm's for its loudness and drums and its harmony's for its scale, as the
    ///     odds of the high side, <see cref="HighOdds" /> to the power of the pull.
    /// </summary>
    public static Tilt Tilt(double energy, double coupling)
    {
        return Probabilities.Tilt.Of(HighOdds, energy * coupling);
    }

    /// <summary>How far a song's sections stray from its energy on the average, over its appearances, which a move of a section's sound leans from (<see cref="MoveChance" />).</summary>
    /// <param name="energies">Every appearance's energy against the song's.</param>
    public static double MeanDistance(IEnumerable<double> energies) => energies.Select(Math.Abs).DefaultIfEmpty().Average();

    /// <summary>
    ///     The chance a section moves a part's sound from the song's by its energy, a drum's role or an instrument
    ///     (<see cref="DrumRoles.DrawSection" />, <see cref="InstrumentsOverTime.Plan" />): the chance given, its odds leaned by
    ///     how much farther the section's energy strays from the song's than the song's sections do on the average, as far as
    ///     its draws follow it, so that a song moves where its energy strays the most, about as often as the chance has it.
    /// </summary>
    /// <param name="meanDistance">How far the song's sections stray from its energy on the average (<see cref="MeanDistance" />).</param>
    public static double MoveChance(double chance, double energy, double meanDistance, double coupling) =>
        Tilt(Math.Abs(energy) - meanDistance, coupling).Chance(chance, 1);

    /// <summary>
    ///     The options a section moves a part's sound to by its energy, weighed at its facet: each by its own ends, but the
    ///     plain end, which keeps only those going the energy's way, louder in a louder section and softer in a quieter, and
    ///     the part's own sound where it keeps none; then each leaned by the energy times how much louder it is than the part's
    ///     own (<see cref="Tilt" />), as far as the draws follow it.
    /// </summary>
    /// <param name="options">Each option, its weights at its ends, and how much louder it makes the part than its own sound.</param>
    /// <param name="stay">The part's own sound, which the plain end keeps where no option goes the energy's way.</param>
    /// <param name="energy">The section's energy against the song's, below 0 the quieter.</param>
    /// <param name="coupling">How far the section's draws follow its energy (<see cref="Coupling" />).</param>
    public static ImmutableArray<Weighted<T>> Moves<T>(IEnumerable<(T Option, ByConvention Weight, double Loudness)> options, T stay, double energy, double coupling, double unconventionality)
        where T : notnull
    {
        (T Option, ByConvention Weight, double Loudness)[] all = [..options];
        (T Option, ByConvention Weight)[] ends = [..all.Select(x => (x.Option, x.Loudness * energy > 0 ? x.Weight : x.Weight with { Plain = 0 }))];
        if (ends.All(x => x.Weight.Plain <= 0))
            ends = ends.Any(x => Equals(x.Option, stay))
                ? [..ends.Select(x => Equals(x.Option, stay) ? x with { Weight = x.Weight with { Plain = 1 } } : x)]
                : [..ends, (stay, new ByConvention(1, 0, 0))];
        var loudness = all.ToDictionary(x => x.Option, x => x.Loudness);
        return Tilt(energy, coupling).Weigh(ByConvention.Weigh(ends, unconventionality), x => loudness.GetValueOrDefault(x));
    }
}

/// <summary>A section's energy as a trace records it: its sum, and its pull, the part of it its rhythm follows.</summary>
public sealed record SectionEnergyTrace(double Energy, double Pull);

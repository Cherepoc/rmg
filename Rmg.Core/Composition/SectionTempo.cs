using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A section playing at a tempo of its own, by the feel facet of the section's unconventionality: never in the plainest
///     song, which keeps its tempo; now and then at the middle, a chorus or a bridge the likelier, a little slower or
///     faster most often; and every section but the first at the wild end, by any step. Drawn by appearance, a section
///     mostly keeps the tempo it played at, the wilder the less, and now and then, the wilder the oftener, takes the
///     tempo before it by a metric ratio, as a triplet's pulse becomes the beat. The tempo
///     changes where the section starts, eased into over the bar before half the time, but where it changes by a metric
///     ratio, which a pulse taken over is heard in; and the ending slows from the last section's.
/// </summary>
internal static class SectionTempo
{
    /// <summary>The chance a section, but the song's first, plays at a tempo of its own, before its contrast leans it.</summary>
    public static ByConvention Chance { get; } = new(0, 0.04, 1);

    /// <summary>
    ///     The tempos a section plays at, as multiples of the song's: a little slower or faster most often, and as far as
    ///     two thirds or half again as likely as any other at the wild end.
    /// </summary>
    public static ImmutableArray<(double Factor, ByConvention Weight)> Factors { get; } =
    [
        (0.9, new ByConvention(0.25, 0.25, 1)),
        (1 / 0.9, new ByConvention(0.25, 0.25, 1)),
        (0.8, new ByConvention(0.12, 0.12, 1)),
        (1.25, new ByConvention(0.12, 0.12, 1)),
        (0.75, new ByConvention(0.06, 0.06, 1)),
        (4 / 3.0, new ByConvention(0.06, 0.06, 1)),
        (2 / 3.0, new ByConvention(0.02, 0.02, 1)),
        (1.5, new ByConvention(0.02, 0.02, 1))
    ];

    /// <summary>
    ///     The chance a section that played before keeps the tempo it played at, by the feel facet: a chorus at its tempo,
    ///     every time in a plain song and never in the wildest, which draws every appearance's tempo anew.
    /// </summary>
    public static ByConvention KeepChance { get; } = new(1, 0.9, 0);

    /// <summary>
    ///     The chance a section's tempo is the one before it by a metric ratio, a pulse of the one becoming the beat of the
    ///     other, by the feel facet: never at the plain end.
    /// </summary>
    public static ByConvention ModulationChance { get; } = new(0, 0.05, 0.5);

    /// <summary>
    ///     What every appearance draws of its tempo, by its place, each from a sequence of its own (<see cref="Play" />): whether it
    ///     plays at a tempo of its own and which, whether it keeps the one it played at before, and whether it takes the one
    ///     before it by a metric ratio, and which.
    /// </summary>
    /// <param name="appearances">An appearance's draws, by its place.</param>
    /// <param name="unconventionality">The feel facet of a section's unconventionality, by its id, which its appearances lean by.</param>
    /// <param name="played">The song's sections as it plays them, by their ids.</param>
    /// <param name="roles">What each section does in the song's form, by its id.</param>
    /// <param name="genre">The genre whose chances of a section's own tempo and of one by a metric ratio an appearance draws (<see cref="GenreChoices.SectionChanges" />).</param>
    /// <param name="departs">Whether the song leaves its time at all, which a section at a tempo of its own does (<see cref="Groove.DepartChance" />).</param>
    public static ImmutableArray<Drawn> Draw(
        Func<int, IGenerationContext> appearances,
        Func<int, double> unconventionality,
        IReadOnlyList<int> played,
        IReadOnlyDictionary<int, SectionRole> roles,
        Genre genre,
        bool departs
    ) =>
    [
        ..played.Select((id, i) =>
        {
            var drawing = appearances(i);
            var facet = unconventionality(id);
            var hasOwn = drawing.TestProbability(SectionContrast.Of(roles[id]).Chance(Chance.At(facet, genre.Chance(GenreChoices.SectionChanges, "tempo")), 1)) && departs;
            var factor = drawing.Pick(ByConvention.Weigh(Factors, facet));
            var keeps = drawing.TestProbability(KeepChance.At(facet));
            var modulates = drawing.TestProbability(ModulationChance.At(facet, genre.Chance(GenreChoices.SectionChanges, "modulation"))) && departs;
            return new Drawn(hasOwn, factor, keeps, modulates, MetricRatios[drawing.GenerateInt(0, MetricRatios.Length)]);
        })
    ];

    /// <summary>What an appearance draws of its tempo (<see cref="Draw" />).</summary>
    public readonly record struct Drawn(bool HasOwn, double Factor, bool Keeps, bool Modulates, double Ratio);

    /// <summary>
    ///     Every appearance's tempo as a multiple of the song's, by its place, as it draws it (<see cref="Draw" />): the first
    ///     section's the song's; a section that played before at the tempo it played at, mostly; else now and then the tempo
    ///     before it by a metric ratio, within the factors' range; else its own, or the song's. An appearance the editor sets a
    ///     tempo plays it in place of the one it draws, so that the section's later appearances that keep theirs keep it, and
    ///     one after it taking its tempo by a metric ratio takes it from it; but the song's first appearance, which sets the
    ///     song's tempo, told as the rule it plays a set otherwise by.
    /// </summary>
    /// <param name="played">The song's sections as it plays them, by their ids.</param>
    /// <param name="given">The tempo the editor sets an appearance, by its place, as a multiple of the song's, none where it is set none (<see cref="SongSets.Tempo" />).</param>
    public static ImmutableArray<(double Tempo, StageRule? Rule)> Play(ImmutableArray<Drawn> draws, IReadOnlyList<int> played, Func<int, double?> given)
    {
        var tempos = new List<(double Tempo, StageRule? Rule)>();
        var last = new Dictionary<int, double>();
        var (lowest, highest) = (Factors.Min(x => x.Factor), Factors.Max(x => x.Factor));
        for (var i = 0; i < played.Count; i++)
        {
            var (id, draw) = (played[i], draws[i]);
            var modulated = i > 0 ? tempos[i - 1].Tempo * draw.Ratio : 1;
            // the first section sets the song's tempo
            var drawn = id == played[0] ? 1
                : draw.Keeps && last.TryGetValue(id, out var before) ? before
                : draw.Modulates && modulated >= lowest - 1e-9 && modulated <= highest + 1e-9 ? modulated
                : draw.HasOwn ? draw.Factor : 1;
            var set = given(i);
            tempos.Add(set is null ? (drawn, null) : i == 0 ? (drawn, StageRule.First) : (set.Value, null));
            last[id] = tempos[i].Tempo;
        }

        return [..tempos];
    }

    /// <summary>
    ///     The ratios of a tempo to the one before that a pulse of the one becomes the beat of the other at, as a triplet's
    ///     quarter does at 3:2: taken at once, never eased into, so that the pulse is heard taken over.
    /// </summary>
    public static ImmutableArray<double> MetricRatios { get; } = [1.5, 4 / 3.0, 2 / 3.0, 0.75];

    /// <summary>
    ///     The chance a change of tempo is eased into over the bar before, beat by beat, rather than taken at once, as likely
    ///     in every song; a genre's that takes its changes at once the less, a thrash band's (<see cref="GenreChoices.SectionChanges" />).
    /// </summary>
    public static ByConvention RampChance { get; } = new(0.5, 0.5, 0.5);


    /// <summary>
    ///     The tempo, as a multiple of the song's, from every section's start on, eased into over the bar before now and
    ///     then, beat by beat, evenly in its ratio, but for a metric one; none for a song that keeps its tempo.
    /// </summary>
    /// <param name="ramps">A change's draws, by the place among the song's sections of the section it changes to.</param>
    /// <param name="easeChance">The chance a change is eased into, the song's (<see cref="RampChance" />).</param>
    public static StateTimelineMap ToStateTimelineMap(ImmutableArray<double> tempos, SongMap map, double duration, Func<int, IGenerationContext> ramps, double easeChance)
    {
        // ReSharper disable once CompareOfFloatsByEqualityOperator
        if (tempos.All(x => x == 1))
            return StateTimelineMap.Create(duration);

        var items = new List<TimelineItem<double>>();
        for (var i = 0; i < map.Sections.Length; i++)
        {
            var (section, next) = (map.Sections[i], tempos[i]);
            if (i > 0)
            {
                var before = tempos[i - 1];
                var eases = ramps(i).TestProbability(easeChance);
                var ratio = next / before;
                if (eases && Math.Abs(ratio - 1) > 1e-9 && !MetricRatios.Any(x => Math.Abs(x - ratio) < 1e-9))
                {
                    // over the bar before the section, a short one's where the section before cuts it
                    var bar = map.BarBefore(section.Start);
                    var beats = (int)Math.Ceiling(bar - 1e-9);
                    for (var k = 0; k < beats; k++)
                        items.Add((before * Math.Pow(ratio, (k + 1) / (double)(beats + 1))).ToTimelineItem(section.Start - bar + k));
                }
            }

            items.Add(next.ToTimelineItem(section.Start));
        }

        IStateTimeline tempo = StateTimeline.Create(duration, StateKinds.Tempo, items).WithLayer("Section tempo");
        return new[] { tempo }.ToStateTimelineMap(duration);
    }
}

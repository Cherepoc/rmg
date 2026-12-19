using System.Collections.Immutable;
using Rmg.Core.Probabilities;

namespace Rmg.Core.Composition;

/// <summary>
///     Chooses the drums of a song and the drums that play in a section. Playing all the drums at once would only
///     be noise, so a section gets a lead for each role in the groove and a few drums that colour it.
/// </summary>
internal static class DrumKitGenerator
{
    /// <summary>
    ///     The drums a section plays, out of the song's: a lead for the ground, one for the backbeat and one to keep time,
    ///     so that a section keeps its backbeat and its time together, each drawn by weight among the drums that play the
    ///     role in the section, or where none does among those that may take it (<see cref="DrumRoles.MayLead" />), those
    ///     whose main role it is (<see cref="PercussionInstrumentDefinition.MainRole" />) or those a genre's pool of it names,
    ///     which then play it, the loud ones likelier the more
    ///     energy the section has, from the drum kit, or from the percussion in a section of percussion only, and in a kit
    ///     beside a lead of another main role a drum whose main role it is, in the role it plays; then the drums that colour the groove, none to <see cref="MaxColourGroups" />
    ///     groups of them (the toms, the accents, the percussion), more the more energy. What a drum plays there is its
    ///     role in the section, which a wild one may draw away from its main one, such as the snare keeping time while the
    ///     hi-hat plays the backbeat. A section
    ///     of percussion only plays its percussion's leads and more of it, up to
    ///     <see cref="PercussionSections.MaxActiveDrums" />. Last, now and then a drum doubles a lead, such as the clap on
    ///     the snare's backbeat or a shaker over the hi-hat: one that doubles (<see cref="PercussionInstrumentDefinition.Doubling" />)
    ///     and has an affinity for the lead's role, the likelier the more it has, as a clap now and then on the kick, and a
    ///     section doubles the likelier the more energy it has and the more eager the drum (<see cref="PercussionInstrumentDefinition.DoublingOdds" />).
    /// </summary>
    /// <param name="tilt">The section's pull of its energy.</param>
    /// <param name="roles">Every one of the song's drums' role in the section, as the song and the section draw it.</param>
    /// <param name="mayLead">Whether a drum may take a lead role none of the section's drums plays (<see cref="DrumRoles.MayLead" />).</param>
    /// <param name="set">
    ///     The drums the editor sets a role, each leading the role it is set before any drum the section draws into it, where its
    ///     group grooves, taking no other, and playing in the kit in the role it is set wherever it leads none, as a hi-hat set
    ///     to colour does, or another set drum leads its role (<see cref="SongSets.DrumRoleDevices" />); with none set, the kit as drawn.
    /// </param>
    /// <param name="companions">The sequence of whether a kit keeps a lead's companion of its role (<see cref="CompanionChance" />), apart from the kit's.</param>
    /// <param name="ownGround">Whether a drum whose main role is the ground leads it where the song has one, the kick, as a breakdown's plays with the riff.</param>
    public static SectionKit SelectKit(
        IGenerationContext context,
        IGenerationContext companions,
        ImmutableArray<PercussionInstrumentDefinition> songDrums,
        Tilt tilt,
        bool isPercussionOnly,
        IReadOnlyDictionary<PercussionInstrumentDefinition, DrumRole> roles,
        Func<PercussionInstrumentDefinition, DrumRole, bool> mayLead,
        IReadOnlyDictionary<PercussionInstrumentDefinition, DrumRole> set,
        bool ownGround
    )
    {
        var family = songDrums.Where(x => x.Family.HasFlag(isPercussionOnly ? DrumFamily.Percussion : DrumFamily.Kit)).ToArray();
        PercussionInstrumentDefinition Pick(IEnumerable<PercussionInstrumentDefinition> drums) =>
            PickWeighted(context, drums.Select(x => new Weighted<PercussionInstrumentDefinition>(tilt.Weigh(x.Weight, x.Loudness), x)), 1)[0];
        var kit = new List<PercussionInstrumentDefinition>();
        var leads = ImmutableDictionary.CreateBuilder<DrumRole, PercussionInstrumentDefinition>();
        foreach (var lead in LeadRoles)
        {
            // a lead of a group that grooves, or of one that grooves now and then where the section draws its drum into the
            // role, the toms keeping a tom groove's time, not of one that all but never does, such as the calls
            var grooving = family.Where(x => !leads.ContainsValue(x)
                                             && (DrumGroups.GroupOf(x).GrooveChance >= 1 || roles[x] == lead && DrumGroups.GroupOf(x).GrooveChance >= DrumGroups.LeadsFrom - 1e-9)).ToArray();
            // among the drums playing it, one whose own role it is where any is, so that a drum drawn into it from
            // another lead is left to lead its own, beside a colour's drawn into it, which leads none of its own, as the toms
            // keeping a tom groove's time beside the hi-hat
            var playing = grooving.Where(x => roles[x] == lead).ToArray();
            var own = grooving.Where(x => x.MainRole == lead).ToArray();
            // where none plays it, or a breakdown's ground, those that may take it, so that a genre's lead is one its pool names,
            // but a drum set another role
            var takers = grooving.Where(x => mayLead(x, lead) && (!set.TryGetValue(x, out var given) || given == lead)).ToArray();
            var candidates = ownGround && lead == DrumRole.Ground && own.Intersect(takers).ToArray() is { Length: > 0 } ground ? ground
                // the drums set to play it, before any the section draws into it
                : playing.Where(set.ContainsKey).ToArray() is { Length: > 0 } chosen ? chosen
                : playing.Intersect(own).ToArray() is { Length: > 0 } both ? [..both, ..playing.Where(x => !LeadRoles.Contains(x.MainRole))]
                : playing.Length > 0 ? playing : takers;
            if (candidates.Length == 0)
                continue;

            var picked = Pick(candidates);
            leads[lead] = picked;
            if (!kit.Contains(picked))
                kit.Add(picked);
            // and in a kit a drum whose main role it is, in the role it plays, as a jazz snare comps while the hi-hat plays the
            // backbeat, the likelier the louder it is against the lead, so that a hi-hat under a loud crash keeping time drops
            // out the louder the section; a section of percussion only fills its room with more of its drums after its leads
            if (!isPercussionOnly && !kit.Any(x => x.MainRole == lead) && own.Length > 0)
            {
                var companion = Pick(own);
                if (companions.TestProbability(tilt.Chance(CompanionChance, CompanionLean * (companion.Loudness - picked.Loudness))))
                    kit.Add(companion);
            }
        }

        // and every drum set a role, in the role it is set, where no lead took it in, as a drum set a role colours or keeps
        // time beside another leading it; none in a section of percussion only that is the kit's alone, which its rule keeps out
        kit.AddRange(songDrums.Where(x => set.ContainsKey(x) && !kit.Contains(x) && (!isPercussionOnly || family.Contains(x))));

        // every drum's role in the section, a lead's the one it leads
        var sectionRoles = songDrums.ToImmutableDictionary(x => x, x => roles[x]).SetItems(leads.Select(x => KeyValuePair.Create(x.Value, x.Key)));
        if (isPercussionOnly)
        {
            var more = family.Except(kit).Select(x => new Weighted<PercussionInstrumentDefinition>(tilt.Weigh(x.Weight, x.Loudness), x));
            kit.AddRange(PickWeighted(context, more, Math.Max(0, PercussionSections.MaxActiveDrums - kit.Count)));
            return new SectionKit([..kit], leads.ToImmutable(), sectionRoles, ImmutableDictionary<PercussionInstrumentDefinition, PercussionInstrumentDefinition>.Empty);
        }

        // the colour: the groups that hold no role, those of a lower chance of grooving now and then
        var colourGroups = DrumGroups.All
            .Where(x => !x.HoldsARole && x.Drums.Any(songDrums.Contains))
            .Where(x => x.GrooveChance >= 1 || context.TestProbability(tilt.Chance(x.GrooveChance, GetLoudness(x, songDrums))))
            .ToArray();
        var maxCount = Math.Min(MaxColourGroups, colourGroups.Length);
        ImmutableArray<Weighted<int>> counts =
        [
            ..Enumerable.Range(0, maxCount + 1).Select(x => new Weighted<int>(tilt.Weigh(ColourCountWeights[x], maxCount > 0 ? 2.0 * x / maxCount - 1 : 0), x))
        ];
        var count = context.Pick(counts);
        var groups = PickWeighted(context, colourGroups.Select(x => new Weighted<DrumGroup>(tilt.Weigh(x.SelectionWeight, GetLoudness(x, songDrums)), x)), count)
            .OrderBy(x => DrumGroups.All.IndexOf(x));
        foreach (var group in groups)
            kit.AddRange(
                PickWeighted(
                    context,
                    group.Drums.Where(songDrums.Contains).Except(kit).Select(x => new Weighted<PercussionInstrumentDefinition>(tilt.Weigh(x.Weight, x.Loudness), x)),
                    group.MaxActiveDrums
                )
            );

        var doubles = ImmutableDictionary.CreateBuilder<PercussionInstrumentDefinition, PercussionInstrumentDefinition>();
        // a lead that doubles itself, such as a shaker keeping time, is not doubled; a lead doubled in the role it leads in
        // the section, a hi-hat leading the backbeat by the drums at home there
        foreach (var (role, lead) in leads.Where(x => x.Value.Doubling <= 0))
        {
            // any of the song's drums that doubles and has an affinity for the lead's role, the percussion too, likelier
            // the more it has, so that a clap mostly doubles the snare and now and then the kick
            var candidates = songDrums
                .Where(x => x.Doubling > 0 && x.AffinityFor(role) > 0 && !kit.Contains(x) && !doubles.ContainsKey(x))
                .ToArray();
            // the likelier the more eager, and the more at home in the lead's role, the likeliest of them is, so that a
            // lead that only drums of another main role may double, as the kick, is seldom doubled
            if (candidates.Length == 0)
                continue;
            var eagerness = candidates.Max(x => x.DoublingOdds * x.AffinityFor(role));
            if (!context.TestProbability(new Tilt(tilt.LogOdds + Math.Log(eagerness)).Chance(DoublingChance, 1)))
                continue;

            doubles[PickWeighted(context, candidates.Select(x => new Weighted<PercussionInstrumentDefinition>(x.Doubling * x.AffinityFor(role), x)), 1)[0]] = lead;
        }

        return new SectionKit([..kit, ..doubles.Keys], leads.ToImmutable(), sectionRoles, doubles.ToImmutable());
    }

    /// <summary>
    ///     The chance a kit keeps beside a lead of another main role a drum whose main role the lead's role is, with no lean:
    ///     an equally loud pair's at every energy, a quieter companion's the less the louder the section.
    /// </summary>
    public const double CompanionChance = 0.97;

    /// <summary>How far a companion's loudness against its lead's leans the chance of keeping it, times its difference.</summary>
    public const double CompanionLean = 3;

    /// <summary>The chance a section has a drum double a lead that one may double, with no lean; the more energy, the likelier.</summary>
    public const double DoublingChance = 0.15;

    /// <summary>The share of its lead's beats a drum that accents the lead plays (<see cref="DrumBinding.Accent" />).</summary>
    public const double AccentShare = 0.5;

    /// <summary>
    ///     The chance a drum that colours a section plays on the feel of the lead of its main role, conventional: always in
    ///     the plainest section, and the less conventional the section, the likelier it crosses it, a tuplet against the
    ///     lead's for the whole section.
    /// </summary>
    public static ByConvention OnTheLeadsFeel { get; } = RhythmicUnconventionality.Ends(0.85, -1);

    /// <summary>The roles a section has a lead for, in the order it draws them.</summary>
    public static ImmutableArray<DrumRole> LeadRoles { get; } = [DrumRole.Ground, DrumRole.Backbeat, DrumRole.Time];

    /// <summary>How many groups of drums that colour the groove a section plays at most.</summary>
    public const int MaxColourGroups = 2;

    /// <summary>How likely a section is to play none, one or two groups of colour, with no lean; the more energy, the more.</summary>
    public static ImmutableArray<double> ColourCountWeights { get; } = [0.45, 0.42, 0.13];

    /// <summary>How loud a group leans in a song: its drums' loudness there, the likelier drums counting more.</summary>
    internal static double GetLoudness(DrumGroup group, ImmutableArray<PercussionInstrumentDefinition> songDrums)
    {
        var drums = group.Drums.Where(songDrums.Contains).ToArray();
        var weight = drums.Sum(x => x.Weight);
        return weight > 0 ? drums.Sum(x => x.Weight * x.Loudness) / weight : 0;
    }

    /// <summary>Picks up to <paramref name="count" /> distinct items, more likely the heavier ones.</summary>
    internal static List<T> PickWeighted<T>(IGenerationContext context, IEnumerable<Weighted<T>> items, int count)
    {
        var remaining = items.ToList();
        var result = new List<T>(count);
        while (result.Count < count && remaining.Count > 0)
        {
            var index = Generators.WeightedIndex([..remaining])(context);
            result.Add(remaining[index].Value);
            remaining.RemoveAt(index);
        }

        return result;
    }
}

/// <summary>
///     The drums a section plays; those of them that lead a role, the ground, the backbeat or time, by the role; every one
///     of the song's drums' role in the section; and those that double a lead, by the lead they double.
/// </summary>
public sealed record SectionKit(
    ImmutableArray<PercussionInstrumentDefinition> Drums,
    ImmutableDictionary<DrumRole, PercussionInstrumentDefinition> Leads,
    ImmutableDictionary<PercussionInstrumentDefinition, DrumRole> Roles,
    ImmutableDictionary<PercussionInstrumentDefinition, PercussionInstrumentDefinition> Doubles
);

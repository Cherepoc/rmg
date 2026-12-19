using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;

namespace Rmg.Tests.DrumKits;

/// <summary>
///     A kit's companion of a lead of another main role (<see cref="DrumKitGenerator.CompanionChance" />): the drum whose
///     main role the lead's role is, kept beside it the likelier the louder it is against the lead, the louder the section.
/// </summary>
public sealed class KitCompanionTest
{
    private const int Count = 2_000;

    private static readonly PercussionInstrumentDefinition[] SongDrums =
        [DrumDefinitions.Kick, DrumDefinitions.AcousticSnare, DrumDefinitions.HiHat, DrumDefinitions.Cymbal];

    /// <summary>The seeds whose kit keeps a drum, with the song's drums in the roles given, at a section's pull.</summary>
    private static int[] Keeping(PercussionInstrumentDefinition drum, Dictionary<PercussionInstrumentDefinition, DrumRole> roles, double pull) =>
    [
        ..Enumerable.Range(0, Count).Where(seed => DrumKitGenerator.SelectKit(new GenerationContext((ulong)seed), new GenerationContext((ulong)seed + Count), [..SongDrums],
            SectionEnergy.Tilt(pull, 1), false, roles, DrumRoles.MayLead(Genre.None), ImmutableDictionary<PercussionInstrumentDefinition, DrumRole>.Empty, false).Drums.Contains(drum))
    ];

    /// <summary>A loud crash keeping time, the hi-hat left in colour: the hi-hat under it the less the louder the section.</summary>
    [Test]
    public async Task AQuieterCompanion_IsKept_TheLessTheLouderTheSection()
    {
        var roles = new Dictionary<PercussionInstrumentDefinition, DrumRole>
        {
            [DrumDefinitions.Kick] = DrumRole.Ground, [DrumDefinitions.AcousticSnare] = DrumRole.Backbeat, [DrumDefinitions.HiHat] = DrumRole.Colour,
            [DrumDefinitions.Cymbal] = DrumRole.Time
        };
        double[] shares = [..new[] { -0.5, 0, 0.25, 0.5 }.Select(pull => Keeping(DrumDefinitions.HiHat, roles, pull).Length / (double)Count)];
        Console.WriteLine($"the hi-hat under a crash keeping time: {string.Join(", ", shares.Select(x => $"{x:P0}"))} at pulls -0.5, 0, 0.25, 0.5");
        foreach (var (quieter, louder) in shares.Zip(shares.Skip(1)))
            await Assert.That(louder).IsLessThan(quieter);
    }

    /// <summary>The hi-hat on the backbeat, a jazz drummer's foot, and the snare beside it as loud: kept alike at every energy.</summary>
    [Test]
    public async Task AnEquallyLoudCompanion_IsKeptAlike_AtEveryEnergy()
    {
        var roles = new Dictionary<PercussionInstrumentDefinition, DrumRole>
        {
            [DrumDefinitions.Kick] = DrumRole.Ground, [DrumDefinitions.AcousticSnare] = DrumRole.Colour, [DrumDefinitions.HiHat] = DrumRole.Backbeat,
            [DrumDefinitions.Cymbal] = DrumRole.Colour
        };
        var calm = Keeping(DrumDefinitions.AcousticSnare, roles, -1);
        Console.WriteLine($"the snare beside the hi-hat's backbeat: {calm.Length / (double)Count:P1}");
        await Assert.That(calm.Length).IsGreaterThan(Count * 9 / 10);
        foreach (var pull in new[] { 0, 0.5, 1 })
            await Assert.That(Keeping(DrumDefinitions.AcousticSnare, roles, pull)).IsEquivalentTo(calm, CollectionOrdering.Matching).Because($"pull {pull}");
    }
}

using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;

namespace Rmg.Tests.DrumKits;

public sealed class DrumRolesTest
{
    private static readonly PercussionInstrumentDefinition Spread = new(
        "Spread",
        [60],
        1,
        roles: [new(1, DrumRole.Ground), new(0.3, DrumRole.Time), new(0.3, DrumRole.Backbeat)]
    );

    [Test]
    public async Task ASectionsRole_AddsTheDifferenceOfItsPart_SoTheRhythmIsTheNewRolesAlone()
    {
        var context = new GenerationContext(1);
        var changed = Enumerable.Range(0, 2_000)
            .Select(_ => DrumRoles.SectionPart(DrumRole.Ground, DrumRoles.DrawSection(context, Spread, DrumRole.Ground, 1, Genre.None, 0, 0, 1, _ => 0), Genre.None))
            .First(x => !x.IsDefault);
        var role = (DrumRole)changed.GetStateValue(CompositionStateKinds.DrumRole).Value;
        var rhythm = DrumRoles.Parts[DrumRole.Ground].ToStateMap().MergeWith(changed);

        await Assert.That(changed.GetStateValue(CompositionStateKinds.DrumRole).Depth).IsEqualTo(StateDepths.Section);
        await Assert.That(rhythm.Except([CompositionStateKinds.DrumRole])).IsEqualTo(DrumRoles.Parts[role].ToStateMap());
    }

    [Test]
    public async Task APlainSongsDrum_PlaysItsMainRole_AndAWildSong_ReachesForTheOtherRolesMore()
    {
        double OffRoles(double unconventionality)
        {
            var context = new GenerationContext(1);
            return Enumerable.Range(0, 4_000)
                .Count(_ => (DrumRole)DrumRoles.GenerateSong(context, Spread, unconventionality, Genre.None)
                    .GetStateValue(CompositionStateKinds.DrumRole).Value != DrumRole.Ground) / 4_000.0;
        }

        // the plainest song's kick plays its main role, every time
        var context = new GenerationContext(1);
        var kicks = Enumerable.Range(0, 200).Select(_ => (DrumRole)DrumRoles.GenerateSong(context, DrumDefinitions.Kick, 0, Genre.None).GetStateValue(CompositionStateKinds.DrumRole).Value);
        await Assert.That(kicks.All(x => x == DrumRole.Ground)).IsTrue();
        // and a drum of several roles its own at the plain end, never another, a rule, and another now and then at the wild
        var (plain, wild) = (OffRoles(0), OffRoles(1));
        Console.WriteLine($"a drum of several roles off its own: {plain:P1} at the plain end, {wild:P1} at the wild");
        await Assert.That(plain).IsEqualTo(0);
        await Assert.That(wild).IsGreaterThan(0.05);
    }

    /// <summary>A rock kit's song roles: the hi-hat and the ride keeping time, the crash colouring, a conga too, which is no drum of the kit's.</summary>
    private static readonly ImmutableDictionary<PercussionInstrumentDefinition, DrumRole> RockRoles = new Dictionary<PercussionInstrumentDefinition, DrumRole>
    {
        [DrumDefinitions.Kick] = DrumRole.Ground,
        [DrumDefinitions.AcousticSnare] = DrumRole.Backbeat,
        [DrumDefinitions.HiHat] = DrumRole.Time,
        [DrumDefinitions.Ride] = DrumRole.Time,
        [DrumDefinitions.Cymbal] = DrumRole.Colour,
        [DrumDefinitions.Conga] = DrumRole.Ground
    }.ToImmutableDictionary();

    private static Genre Moving(double louder, double quieter) =>
        new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty.Add(GenreChoices.DrumRoleMoves.Name, ImmutableDictionary<string, ByConvention>.Empty
            .Add("louder", new ByConvention(louder, louder, louder)).Add("quieter", new ByConvention(quieter, quieter, quieter))));

    /// <summary>Every drum's section roles at the plain end, by the section's energy, many draws each.</summary>
    private static IEnumerable<(PercussionInstrumentDefinition Drum, double Energy, DrumRole Role)> PlainRoles(Genre genre)
    {
        var context = new GenerationContext(1);
        var loudness = DrumRoles.SongLoudness(RockRoles);
        foreach (var energy in new[] { -0.8, -0.3, 0, 0.3, 0.8 })
        foreach (var (drum, songRole) in RockRoles)
        foreach (var _ in Enumerable.Range(0, 200))
            yield return (drum, energy, DrumRoles.DrawSection(context, drum, songRole, 0, genre, energy, 0, 1, loudness));
    }

    [Test]
    public async Task APlainSection_KeepsItsSongsRoles_WhereAGenreMovesNone()
    {
        foreach (var (drum, energy, role) in PlainRoles(Genre.None))
            await Assert.That(role).IsEqualTo(RockRoles[drum]).Because($"{drum.Name} at {energy}");
    }

    /// <summary>
    ///     Where a genre moves a plain section's drums, a move goes the energy's way, a drum of the kit into a lead role from
    ///     colour or out of one: a louder section's time on the ride or the crash, the hi-hat leaving it, a quieter one's
    ///     ride leaving it; none at the song's energy.
    /// </summary>
    [Test]
    public async Task APlainSectionsMove_GoesTheEnergysWay_ADrumOfTheKitTakingOrLeavingALeadRole()
    {
        var loudness = DrumRoles.SongLoudness(RockRoles);
        var moves = PlainRoles(Moving(1, 1)).Where(x => x.Role != RockRoles[x.Drum]).ToArray();
        foreach (var (drum, energy, role) in moves)
        {
            var lean = DrumRoles.LoudnessIn(drum, role, loudness) - DrumRoles.LoudnessIn(drum, RockRoles[drum], loudness);
            await Assert.That(lean * energy).IsGreaterThan(0).Because($"{drum.Name} at {energy} to {role}");
            await Assert.That(drum.Family.HasFlag(DrumFamily.Kit)).IsTrue();
            await Assert.That(role == DrumRole.Colour || RockRoles[drum] == DrumRole.Colour).IsTrue();
        }

        var moved = moves.Select(x => (x.Drum, x.Role, Louder: x.Energy > 0)).Distinct().ToArray();
        await Assert.That(moved).Contains((DrumDefinitions.Cymbal, DrumRole.Time, true));
        await Assert.That(moved).Contains((DrumDefinitions.HiHat, DrumRole.Colour, true));
        await Assert.That(moved).Contains((DrumDefinitions.Ride, DrumRole.Colour, false));
    }
}

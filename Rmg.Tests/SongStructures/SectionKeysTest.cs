using System.Collections.Immutable;
using Rmg.Core.Composition;

namespace Rmg.Tests.SongStructures;

public sealed class SectionKeysTest
{
    /// <summary>A section is keyed by its role, whatever id its form numbers it by, so that a chorus draws as a chorus in any form.</summary>
    [Test]
    public async Task ASectionsKey_IsItsRole_WhateverItsId()
    {
        // verse, chorus, bridge, and an intro before them, numbered as the forms first play them
        var plain = new SongStructure([0, 1, 0, 1, 2, 1], ImmutableDictionary<int, SectionRole>.Empty
            .Add(0, SectionRole.Verse).Add(1, SectionRole.Chorus).Add(2, SectionRole.Bridge));
        var introduced = new SongStructure([3, 0, 1, 0, 1], ImmutableDictionary<int, SectionRole>.Empty
            .Add(0, SectionRole.Chorus).Add(1, SectionRole.Verse).Add(3, SectionRole.Intro));

        await Assert.That(introduced.KeyOf(0)).IsEqualTo(plain.KeyOf(1));
        await Assert.That(introduced.KeyOf(1)).IsEqualTo(plain.KeyOf(0));
    }

    /// <summary>A free section is keyed by its id, 0 or more, apart from every role's key, so that a free form's intro never shares a free section's streams.</summary>
    [Test]
    public async Task AFreeSectionsKey_IsItsId_ApartFromEveryRolesKey()
    {
        var free = new SongStructure([0, 1, 0, 2, 5], ImmutableDictionary<int, SectionRole>.Empty
            .Add(0, SectionRole.Free).Add(1, SectionRole.Free).Add(2, SectionRole.Free).Add(5, SectionRole.Intro));

        foreach (var id in new[] { 0, 1, 2 })
            await Assert.That(free.KeyOf(id).Value).IsEqualTo(id);
        var roles = Enum.GetValues<SectionRole>().Where(x => x != SectionRole.Free).Select(x => new SectionKey(~(long)x)).ToArray();
        await Assert.That(roles.All(x => x.Value < 0)).IsTrue();
        await Assert.That(roles.Distinct().Count()).IsEqualTo(roles.Length);
        await Assert.That(free.KeyOf(5)).IsEqualTo(new SectionKey(~(long)SectionRole.Intro));
    }

    /// <summary>An id the song has not fails rather than keying a stream.</summary>
    [Test]
    public async Task AnUnknownId_Fails()
    {
        var structure = new SongStructure([0], ImmutableDictionary<int, SectionRole>.Empty.Add(0, SectionRole.Verse));

        await Assert.That(() => structure.KeyOf(1)).Throws<ArgumentException>();
    }
}

using System.Reflection;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Lanes;

/// <summary>
///     Every kind of state the program makes classed for the editor (<see cref="LaneKinds" />), so that a new kind is classed
///     when it is made, and every lane's kind one a point can be joined to: the rendering's, and added or multiplied.
/// </summary>
public sealed class LaneKindsTest
{
    /// <summary>
    ///     Every kind the program makes, found in its types: each static field or property holding a kind, and each holding an
    ///     object of the program's that holds kinds, such as the rhythm's or the chord pool's, its own kinds and those of the
    ///     objects it holds in turn. No family is named per instance, so that none is made only as a song is.
    /// </summary>
    internal static IStateKind[] Made()
    {
        var assembly = typeof(StateKinds).Assembly;
        var holders = new Dictionary<Type, bool>();

        // whether a type is the program's and holds kinds, as the rhythm's kinds hold their period's
        bool Holds(Type type)
        {
            if (type.Assembly != assembly || !type.IsClass || typeof(IStateKind).IsAssignableFrom(type))
                return false;
            if (holders.TryGetValue(type, out var holds))
                return holds;
            holders[type] = false;
            return holders[type] = Members(type, BindingFlags.Instance | BindingFlags.Public).Any(x => typeof(IStateKind).IsAssignableFrom(x) || Holds(x));
        }

        var kinds = new Dictionary<long, IStateKind>();
        void Add(object? value)
        {
            switch (value)
            {
                case IStateKind kind:
                    kinds.TryAdd(kind.Key, kind);
                    break;
                case not null when Holds(value.GetType()):
                    foreach (var member in Values(value.GetType(), value, BindingFlags.Instance | BindingFlags.Public))
                        Add(member);
                    break;
            }
        }

        const BindingFlags statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (var type in assembly.GetTypes().Where(x => !x.ContainsGenericParameters))
            foreach (var value in Values(type, null, statics))
                Add(value);
        return [..kinds.Values];
    }

    // the types of a type's fields and properties, of a kind or a holder of kinds
    private static IEnumerable<Type> Members(Type type, BindingFlags flags) =>
        type.GetFields(flags).Select(x => x.FieldType).Concat(type.GetProperties(flags).Where(x => x.GetIndexParameters().Length == 0).Select(x => x.PropertyType));

    // the values of a type's fields and properties that may be a kind or hold kinds: of a class of the program's, or a kind
    private static IEnumerable<object?> Values(Type type, object? target, BindingFlags flags)
    {
        bool Candidate(Type x) => typeof(IStateKind).IsAssignableFrom(x) || x.Assembly == typeof(StateKinds).Assembly && x.IsClass;
        foreach (var field in type.GetFields(flags).Where(x => Candidate(x.FieldType)))
            yield return field.GetValue(target);
        foreach (var property in type.GetProperties(flags).Where(x => x.GetIndexParameters().Length == 0 && x.GetMethod is not null && Candidate(x.PropertyType)))
            yield return property.GetValue(target);
    }

    [Test]
    public async Task EveryKindMade_IsClassed_AndEveryRowNamesAKind()
    {
        var made = Made();
        var names = made.Select(x => x.Name).ToHashSet();

        var unclassed = made.Where(x => LaneKinds.Of(x) is null).Select(x => x.Name).Order().ToArray();
        var unknown = LaneKinds.All.Where(x => !names.Contains(x.Name)).Select(x => x.Name).ToArray();

        await Assert.That(unclassed).IsEmpty().Because($"kinds made and not classed in LaneKinds: {string.Join(", ", unclassed)}");
        await Assert.That(unknown).IsEmpty().Because($"rows naming no kind made: {string.Join(", ", unknown)}");
    }

    [Test]
    public async Task LaneKind_IsARenderKind_AddedOrMultiplied()
    {
        var lanes = Made().Where(x => LaneKinds.Of(x)?.Class == LaneClass.Lane).ToArray();
        var wrong = lanes
            .Where(x => x.Scope != StateScope.Render || x.Aggregation is not (Aggregation.Additive or Aggregation.Multiplicative))
            .Select(x => $"{x.Name} ({x.Scope}, {x.Aggregation})")
            .ToArray();

        await Assert.That(lanes.Length).IsEqualTo(LaneKinds.All.Count(x => x.Class == LaneClass.Lane));
        await Assert.That(wrong).IsEmpty().Because(string.Join(", ", wrong));
    }

    /// <summary>
    ///     Every kind classed a choice is the rendering's, its deepest layer's, and has one entry among the lanes of choices, the
    ///     instrument's alone, no part's but one with an instrument entry, whose options its points name.
    /// </summary>
    [Test]
    public async Task ChoiceKind_IsARenderKind_TheLowestLayersOwn_WithAnEntryOfItsOptions()
    {
        var choices = Made().Where(x => LaneKinds.Of(x)?.Class == LaneClass.Choice).ToArray();
        await Assert.That(choices.Select(x => x.Name)).IsEquivalentTo([CompositionStateKinds.Instrument.Name]);
        await Assert.That(choices.All(x => x is { Scope: StateScope.Render, Aggregation: Aggregation.LowestLayerWins })).IsTrue();
        await Assert.That(LaneEntries.Choices.Select(x => x.Kind)).IsEquivalentTo(choices);
        await Assert.That(LaneEntries.Choices.Intersect(LaneEntries.All)).IsEmpty();
        foreach (var lane in LaneEntries.Choices)
        {
            await Assert.That(lane is { IsChoice: true, IsLane: false, Adjustment: null, Owner: LaneOwner.Part }).IsTrue().Because(lane.Name);
            var parts = SongParts.All.Where(x => !lane.NotFor.Contains(x) && LaneEntries.ReadOnlyOn(lane, x) is null).ToArray();
            await Assert.That(parts).IsEquivalentTo(SongSets.Instruments.Keys);
            foreach (var part in parts)
                await Assert.That(SongSets.OptionsOf(lane, part)).IsEquivalentTo([..SongSets.Instruments[part].Options, SongSets.OwnChoice]);
        }
    }

    /// <summary>
    ///     Every kind classed a lane has one lane entry, and every read-only kind the render reads one or a reason it is drawn as no
    ///     lane of its own (<see cref="LaneEntries.NotDrawn" />); every entry's kind a number, a lane's or a read-only kind's, its
    ///     name its own, and the lanes it draws beside it read-only entries.
    /// </summary>
    [Test]
    public async Task EveryLaneAndReadOnlyKind_HasAnEntry_OrIsDrawnAsNone()
    {
        var made = Made().Where(x => x.Scope == StateScope.Render).ToArray();
        var entries = LaneEntries.All;
        var lanes = made.Where(x => LaneKinds.Of(x)?.Class == LaneClass.Lane).ToArray();
        var readOnly = made.Where(x => LaneKinds.Of(x)?.Class == LaneClass.ReadOnly).ToArray();

        await Assert.That(lanes.Select(x => entries.Count(e => e.Kind == x))).All().Satisfy(x => x.IsEqualTo(1));
        var missing = readOnly.Where(x => entries.Count(e => e.Kind == x) != 1 && !LaneEntries.NotDrawn.ContainsKey(x.Name)).Select(x => x.Name).ToArray();
        await Assert.That(missing).IsEmpty().Because($"read-only kinds with no entry and no reason: {string.Join(", ", missing)}");
        await Assert.That(LaneEntries.NotDrawn.Keys.Where(x => readOnly.All(k => k.Name != x) || entries.Any(e => e.Kind.Name == x))).IsEmpty();
        await Assert.That(entries.Where(x => LaneKinds.Of(x.Kind)?.Class is not (LaneClass.Lane or LaneClass.ReadOnly) || x.Kind.Scope != StateScope.Render).Select(x => x.Name)).IsEmpty();
        await Assert.That(entries.Where(x => LaneEntries.NumberOf(x.Kind.DefaultState.Value) is null).Select(x => x.Name)).IsEmpty();
        await Assert.That(entries.Select(x => x.Name).Distinct().Count()).IsEqualTo(entries.Length);
        await Assert.That(entries.SelectMany(x => x.Beside).Where(x => !LaneEntries.Has(x) || LaneEntries.Of(x).IsLane)).IsEmpty();
    }

    /// <summary>
    ///     Each lane's entry as daw.md §5 has it: where it plays, whose points a doubled note takes, where its points land, the
    ///     parts it is not for, and an adjustment and a domain about the kind's own nothing, a multiplicative lane's reach
    ///     reciprocal; a read-only entry with none of them, playing where it is off its default.
    /// </summary>
    [Test]
    public async Task EachLanesEntry_PlaysLandsAndFollows_AsThePlanHasIt()
    {
        var expected = new Dictionary<string, (LanePlays Plays, LaneLanding Landing, LaneFollows? Follows)>
        {
            ["tempo"] = (LanePlays.Always, LaneLanding.Song, null),
            ["swing"] = (LanePlays.SwingsPairs, LaneLanding.Song, null),
            ["fade"] = (LanePlays.Always, LaneLanding.Song, null),
            ["mixFilter"] = (LanePlays.Always, LaneLanding.Mix, null),
            ["velocity"] = (LanePlays.EveryNote, LaneLanding.Notes, LaneFollows.Line),
            ["timing"] = (LanePlays.EveryNote, LaneLanding.Notes, LaneFollows.Line),
            ["tone"] = (LanePlays.Always, LaneLanding.Notes, LaneFollows.Sound),
            ["pump"] = (LanePlays.Always, LaneLanding.Notes, LaneFollows.Sound),
            ["vibrato"] = (LanePlays.Always, LaneLanding.Notes, LaneFollows.Sound),
            ["tremolo"] = (LanePlays.Always, LaneLanding.Notes, LaneFollows.Sound),
            ["filterDepth"] = (LanePlays.OffDefault, LaneLanding.Notes, LaneFollows.Sound),
            ["autoPan"] = (LanePlays.Always, LaneLanding.Notes, LaneFollows.Sound),
            ["reverb"] = (LanePlays.Always, LaneLanding.Notes, LaneFollows.Sound),
            ["chorus"] = (LanePlays.Always, LaneLanding.Notes, LaneFollows.Sound)
        };
        var lanes = LaneEntries.All.Where(x => x.IsLane).ToArray();
        await Assert.That(lanes.Select(x => x.Name)).IsEquivalentTo(expected.Keys);
        foreach (var lane in lanes)
        {
            await Assert.That((lane.Plays, lane.Landing!.Value, lane.Follows)).IsEqualTo(expected[lane.Name]).Because(lane.Name);
            await Assert.That(lane.NotFor).IsEquivalentTo(lane.Follows == LaneFollows.Sound ? [TrackRole.Drum] : Array.Empty<TrackRole>()).Because(lane.Name);
            await Assert.That(lane.NotForDoubled).IsEqualTo(lane.Name == "autoPan");
            var (least, most, step) = lane.Adjustment!.Value;
            var nothing = lane.Kind.Aggregation == Aggregation.Multiplicative ? 1.0 : 0.0;
            await Assert.That(least < nothing && nothing < most && step > 0).IsTrue().Because(lane.Name);
            if (lane.Kind.Aggregation == Aggregation.Multiplicative)
                await Assert.That(least * most).IsEqualTo(1).Within(1e-9).Because(lane.Name);
            await Assert.That(lane.Domain!.Value.Lowest < lane.Domain.Value.Highest).IsTrue();
            await Assert.That(lane.Owner).IsEqualTo(lane.Landing is LaneLanding.Notes ? LaneOwner.Part : LaneOwner.Song).Because(lane.Name);
        }

        // a guitar's stroke the song's, set on its timeline alone, and a line's and a chord's pitches no drum's
        await Assert.That(LaneEntries.Of("stroke").Owner).IsEqualTo(LaneOwner.Song);
        await Assert.That(new[] { "voiceLeading", "register", "lift", "tension", "appoggiatura", "goal" }.All(x => LaneEntries.Of(x).NotFor.SequenceEqual([TrackRole.Drum]))).IsTrue();
        await Assert.That(new[] { "velocity", "timing", "length", "lengthPower" }.All(x => LaneEntries.Of(x).PerBar)).IsTrue();
        foreach (var entry in LaneEntries.All.Where(x => !x.IsLane))
            await Assert.That(entry is { Plays: LanePlays.OffDefault, Adjustment: null, Domain: null, Landing: null, Follows: null }).IsTrue().Because(entry.Name);
    }
}

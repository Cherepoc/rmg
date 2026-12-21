using System.Reflection;
using Rmg.Core.Composition;
using Rmg.Core.Events;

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
}

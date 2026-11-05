using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Rmg.Core.Events;

/// <summary>
///     States of different kinds, at most one of each and none with its kind's default value, ordered by their kinds'
///     keys (<see cref="IStateKind.Key" />). The order lets two maps be merged in one pass and a kind be found by binary
///     search, comparing numbers rather than names.
/// </summary>
public sealed class StateMap
{
    // aggregating states sorts them by kind, and a sort this small is quicker as an insertion sort, which is stable
    private const int InsertionSortMaxLength = 64;

    private readonly ImmutableArray<IState> _states;

    // computed when first asked for; 0 means not yet
    private int _hashCode;
    private ImmutableArray<IStateKind> _kinds;

    private StateMap(ImmutableArray<IState> states)
    {
        _states = states;
    }

    public static StateMap Default { get; } = new([]);

    public bool IsDefault => _states.IsEmpty;

    public ImmutableArray<IStateKind> Kinds
    {
        get
        {
            if (_kinds.IsDefault)
                _kinds = [.._states.Select(x => x.Kind)];
            return _kinds;
        }
    }

    public ImmutableArray<IState> States => _states;

    /// <summary>
    ///     The states, those of the same kind aggregated in the order they come in and those left at their kind's
    ///     default value dropped.
    /// </summary>
    public static StateMap FromStates(IEnumerable<IState> states)
    {
        var items = states.ToArray();
        if (items.Length == 0)
            return Default;

        SortByKind(items);

        var count = 0;
        var isUnchanged = true;
        for (var start = 0; start < items.Length;)
        {
            var kind = items[start].Kind;
            var end = start + 1;
            while (end < items.Length && ReferenceEquals(items[end].Kind, kind))
                end++;

            var state = items[start];
            if (end - start > 1 || !kind.CheckStateIsAggregated(state))
            {
                state = kind.AggregateStates(new ReadOnlySpan<IState>(items, start, end - start));
                isUnchanged = false;
            }

            if (state.IsDefault)
                isUnchanged = false;
            else
                items[count++] = state;

            start = end;
        }

        if (count == 0)
            return Default;

        // the array is this method's own, so it can become the map's without a copy
        return isUnchanged
            ? new StateMap(ImmutableCollectionsMarshal.AsImmutableArray(items))
            : new StateMap(ImmutableCollectionsMarshal.AsImmutableArray(items[..count]));
    }

    /// <summary>
    ///     The states, of different kinds already in the kinds' order, as a timeline map's are, those left at their kind's
    ///     default value dropped: <see cref="FromStates" /> without its sort.
    /// </summary>
    internal static StateMap FromOrderedStates(ReadOnlySpan<IState> states)
    {
        var items = new IState[states.Length];
        var count = 0;
        foreach (var state in states)
        {
            Debug.Assert(count == 0 || CompareKinds(items[count - 1].Kind, state.Kind) < 0, "The states are not in their kinds' order.");
            var aggregated = state.Kind.CheckStateIsAggregated(state) ? state : state.Kind.AggregateStates([state]);
            if (!aggregated.IsDefault)
                items[count++] = aggregated;
        }

        return count == 0 ? Default : new StateMap(ImmutableCollectionsMarshal.AsImmutableArray(count == items.Length ? items : items[..count]));
    }

    public T GetStateValue<T>(StateKind<T> kind)
        where T : notnull
    {
        var index = IndexOf(kind);
        return index >= 0 ? ((State<T>)_states[index]).Value : kind.DefaultValue;
    }

    public State<T> GetState<T>(StateKind<T> kind)
        where T : notnull
    {
        var index = IndexOf(kind);
        return index >= 0 ? (State<T>)_states[index] : kind.DefaultState;
    }

    public IState GetState(IStateKind kind)
    {
        var index = IndexOf(kind);
        return index >= 0 ? _states[index] : kind.DefaultState;
    }

    public StateTimelineMap ToStateTimelineMap(double duration)
    {
        var stateTimelines = _states.Select(x => x.Kind.CreateTimelineFromState(duration, x));
        return StateTimelineMap.Create(duration, stateTimelines);
    }

    /// <summary>The states of the scope, such as those that <c>Render</c> reads.</summary>
    public StateMap OfScope(StateScope scope)
    {
        return Filter(x => x.Kind.Scope == scope);
    }

    /// <summary>
    ///     This map, if none of its kinds is shared, and an exception naming them otherwise: a layer of a single track
    ///     cannot set what every track must see the same, such as the scale.
    /// </summary>
    public StateMap ThrowIfShared(string layer)
    {
        foreach (var state in _states)
            if (state.Kind.IsShared)
                throw new InvalidOperationException(
                    $"The {layer} layer sets '{state.Kind.Name}', which only the layers shared by all tracks may set."
                );

        return this;
    }

    /// <summary>
    ///     What every layer contributed to the kind's value, recorded while a <see cref="StateTrace" /> ran; empty
    ///     when none did or the kind has its default value.
    /// </summary>
    public ImmutableArray<StateContribution> Explain(IStateKind kind)
    {
        return GetState(kind).Contributions;
    }

    // the kinds asked for are a few, so they are looked through rather than hashed
    public StateMap Subset(IEnumerable<IStateKind> stateKinds)
    {
        var kinds = stateKinds as IStateKind[] ?? [..stateKinds];
        return Filter(x => Array.IndexOf(kinds, x.Kind) >= 0);
    }

    public StateMap Except(IEnumerable<IStateKind> stateKinds)
    {
        var kinds = stateKinds as IStateKind[] ?? [..stateKinds];
        return Filter(x => Array.IndexOf(kinds, x.Kind) < 0);
    }

    /// <summary>The map on another's chord shape (<see cref="StateKinds.ChordShape" />), in place of its own.</summary>
    public StateMap OnShapeOf(StateMap other) => Except(StateKinds.ChordShape).MergeWith(other.Subset(StateKinds.ChordShape));

    /// <summary>
    ///     The map with the kind's state set to the value, in place of any it had: as <see cref="FromStates" /> of the
    ///     one state merged into the map without the kind, in one pass, the map's array copied once.
    /// </summary>
    public StateMap With<T>(StateKind<T> kind, T value)
        where T : notnull
    {
        IStateKind of = kind;
        IState state = kind.CreateState(value);
        if (!of.CheckStateIsAggregated(state))
            state = of.AggregateStates([state]);
        var index = IndexOf(kind);
        // the map as it is where it has the state already, but while a trace explains, as a state set records its parts anew
        if (index >= 0 && !StateTrace.IsExplaining && _states[index].Equals(state))
            return this;
        if (state.IsDefault)
        {
            if (index < 0)
                return this;
            if (_states.Length == 1)
                return Default;
            var removed = new IState[_states.Length - 1];
            _states.AsSpan()[..index].CopyTo(removed);
            _states.AsSpan()[(index + 1)..].CopyTo(removed.AsSpan(index));
            return new StateMap(ImmutableCollectionsMarshal.AsImmutableArray(removed));
        }

        if (index >= 0)
        {
            var replaced = _states.ToArray();
            replaced[index] = state;
            return new StateMap(ImmutableCollectionsMarshal.AsImmutableArray(replaced));
        }

        var at = ~index;
        var inserted = new IState[_states.Length + 1];
        _states.AsSpan()[..at].CopyTo(inserted);
        inserted[at] = state;
        _states.AsSpan()[at..].CopyTo(inserted.AsSpan(at + 1));
        return new StateMap(ImmutableCollectionsMarshal.AsImmutableArray(inserted));
    }

    /// <summary>
    ///     The states of both maps, those of a kind in both aggregated, this map's first. The same as
    ///     <see cref="FromStates" /> of both maps' states, in one pass over the two ordered maps.
    /// </summary>
    public StateMap MergeWith(StateMap other)
    {
        if (other.IsDefault)
            return this;
        if (IsDefault)
            return other;

        var first = _states.AsSpan();
        var second = other._states.AsSpan();
        var result = new IState[first.Length + second.Length];
        var count = 0;
        int i = 0, j = 0;
        while (i < first.Length && j < second.Length)
        {
            var comparison = first[i].Key.CompareTo(second[j].Key);
            if (comparison < 0)
            {
                result[count++] = first[i++];
            }
            else if (comparison > 0)
            {
                result[count++] = second[j++];
            }
            else
            {
                var state = first[i].Kind.AggregateStates([first[i], second[j]]);
                if (!state.IsDefault)
                    result[count++] = state;
                i++;
                j++;
            }
        }

        while (i < first.Length)
            result[count++] = first[i++];
        while (j < second.Length)
            result[count++] = second[j++];

        if (count == 0)
            return Default;

        return new StateMap(
            ImmutableCollectionsMarshal.AsImmutableArray(count == result.Length ? result : result[..count])
        );
    }

    private bool Equals(StateMap other)
    {
        return _states.SequenceEqual(other._states);
    }

    public override bool Equals(object? obj)
    {
        return ReferenceEquals(this, obj) || obj is StateMap other && Equals(other);
    }

    public override int GetHashCode()
    {
        if (_hashCode == 0)
        {
            var hashCode = new HashCode();
            foreach (var state in _states)
                hashCode.Add(state.GetHashCode());
            // a single write, so that another thread sees either nothing or the whole of it
            _hashCode = hashCode.ToHashCode() is var value and not 0 ? value : 1;
        }

        return _hashCode;
    }

    public static bool operator ==(StateMap? left, StateMap? right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(StateMap? left, StateMap? right)
    {
        return !Equals(left, right);
    }

    public static StateMap Aggregate(IEnumerable<StateMap> stateMaps)
    {
        var maps = stateMaps.AsImmutableArray();
        return maps.Length switch
        {
            0 => Default,
            1 => maps[0],
            2 => maps[0].MergeWith(maps[1]),
            _ => FromStates(maps.SelectMany(x => x.States))
        };
    }

    /// <summary>Kinds in order of their keys, which are their own, so that the order is the same in every run.</summary>
    private static int CompareKinds(IStateKind first, IStateKind second)
    {
        return ReferenceEquals(first, second) ? 0 : first.Key.CompareTo(second.Key);
    }

    /// <summary>Sorts the states by kind, keeping those of the same kind in the order they come in.</summary>
    private static void SortByKind(IState[] items)
    {
        if (items.Length > InsertionSortMaxLength)
        {
            var sorted = items.OrderBy(x => x, Comparer<IState>.Create((x, y) => CompareKinds(x.Kind, y.Kind))).ToArray();
            sorted.CopyTo(items, 0);
            return;
        }

        for (var i = 1; i < items.Length; i++)
        {
            var item = items[i];
            var j = i - 1;
            while (j >= 0 && CompareKinds(items[j].Kind, item.Kind) > 0)
            {
                items[j + 1] = items[j];
                j--;
            }

            items[j + 1] = item;
        }
    }

    // the kind's index, or the bitwise complement of where it would go
    private int IndexOf(IStateKind kind)
    {
        var key = kind.Key;
        var low = 0;
        var high = _states.Length - 1;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            var comparison = _states[middle].Key.CompareTo(key);
            if (comparison == 0)
                return middle;
            if (comparison < 0)
                low = middle + 1;
            else
                high = middle - 1;
        }

        return ~low;
    }

    /// <summary>The states that pass, which are already ordered, aggregated and none of them default.</summary>
    private StateMap Filter(Func<IState, bool> predicate)
    {
        // counted first, so that the map's array is made once at its size
        var count = 0;
        foreach (var state in _states)
            if (predicate(state))
                count++;

        if (count == 0)
            return Default;
        if (count == _states.Length)
            return this;

        var result = new IState[count];
        var index = 0;
        foreach (var state in _states)
            if (predicate(state))
                result[index++] = state;
        return new StateMap(ImmutableCollectionsMarshal.AsImmutableArray(result));
    }
}

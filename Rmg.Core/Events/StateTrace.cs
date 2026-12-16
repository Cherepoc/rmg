namespace Rmg.Core.Events;

/// <summary>A layer's part in a state's value, such as the song's +1 to a drum's rhythm speed.</summary>
public sealed record StateContribution(string Layer, object Value)
{
    /// <summary>The layer given to state that no layer was named for, such as the state that changes by bar.</summary>
    public const string UnlabeledLayer = "(unlabeled)";

    internal static StateContribution Unlabeled(object value)
    {
        return new StateContribution(UnlabeledLayer, value);
    }
}

/// <summary>A point of the song's generation that a trace records, with the state it had there.</summary>
/// <param name="Point">What was decided there, such as a track's rhythm for a bar or the chord shape of a note.</param>
/// <param name="Bar">The bar of the section's pattern (<see cref="Composition.Meter.PatternBarCount" /> bars).</param>
/// <param name="Position">Where in the bar, in beats; 0 for what holds for the whole bar.</param>
/// <param name="Phrase">
///     The phrase scheme of the section's pattern, such as AABA, where it is known, or what was decided, in words.
/// </param>
/// <param name="Value">What was decided, as a value to read, such as a fill's span; none where the state says it.</param>
public sealed record StateTraceEntry(
    string Point,
    int Track,
    int Section,
    int Bar,
    double Position,
    StateMap StateMap,
    string? Phrase = null,
    object? Value = null
)
{
    /// <summary>
    ///     The appearance whose own variant of its section recorded the entry, by its place among the song's sections; none
    ///     for the section itself, as every appearance without edits of its own plays it, or for what is no section's.
    /// </summary>
    public int? Appearance { get; init; }
}

/// <summary>
///     Records the points of the song being generated in this flow of execution (the thread, or the async method and
///     what it awaits), and, where it explains, what every layer contributed to their state, to answer why a value came
///     out as it did. It costs nothing when no trace runs: states then keep no record of their layers.
/// </summary>
/// <example>
///     <code>
///     using var trace = StateTrace.Start();
///     SongGenerator.GenerateSong(seed);
///     foreach (var entry in trace.Entries)
///         Console.WriteLine(string.Join(", ", entry.StateMap.Explain(kind)));
///     </code>
/// </example>
public sealed class StateTrace : IDisposable
{
    // the trace of this flow of execution, which follows an async method from thread to thread
    private static readonly AsyncLocal<StateTrace?> Current = new();

    // how many traces run anywhere, so that where none does, a plain field is checked and not the flow's own
    private static int _runningCount;

    private bool _isDisposed;

    // whether states keep what every layer contributed, which costs most of what the trace does
    private readonly bool _explains;

    // how many pauses hold the trace here, which records nothing while one does
    private int _pauseCount;

    private readonly List<StateTraceEntry> _entries = [];

    // the entries an appearance's own variant of its section recorded, apart, as a section's entries are read by its id
    private readonly List<StateTraceEntry> _variantEntries = [];

    // the appearance whose own variant of its section is recorded here, its place among the song's sections; none for the
    // section itself
    private int? _appearance;

    private StateTrace(bool explains)
    {
        _explains = explains;
    }

    /// <summary>The entries recorded, the sections' own; an appearance's own variant's are <see cref="VariantEntries" />.</summary>
    public IReadOnlyList<StateTraceEntry> Entries => _entries;

    /// <summary>
    ///     The entries an appearance's own variant of its section recorded, each naming its appearance
    ///     (<see cref="StateTraceEntry.Appearance" />), kept apart from <see cref="Entries" />, whose sections' entries are
    ///     read by their ids.
    /// </summary>
    public IReadOnlyList<StateTraceEntry> VariantEntries => _variantEntries;

    internal static bool IsRunning => Volatile.Read(ref _runningCount) > 0 && Current.Value is { _isDisposed: false, _pauseCount: 0 };

    /// <summary>
    ///     Whether a trace runs here that keeps what every layer contributed to a state (<see cref="StateMap.Explain" />),
    ///     under a pause too, as the work done again ends up in the song.
    /// </summary>
    internal static bool IsExplaining => Volatile.Read(ref _runningCount) > 0 && Current.Value is { _isDisposed: false, _explains: true };

    /// <summary>
    ///     Stops recording in this flow of execution until the pause is disposed, for work done again that was recorded
    ///     the first time, such as a section's melody built afresh for a later appearance.
    /// </summary>
    internal static IDisposable Pause()
    {
        var trace = Current.Value is { _isDisposed: false } current ? current : null;
        if (trace is not null)
            trace._pauseCount++;
        return new Paused(trace);
    }

    /// <summary>
    ///     Records every entry, until the scope is disposed, as an appearance's own variant of its section's, by the
    ///     appearance's place among the song's sections (<see cref="StateTraceEntry.Appearance" />), among
    ///     <see cref="VariantEntries" />.
    /// </summary>
    internal static IDisposable Of(int appearance)
    {
        var trace = Current.Value is { _isDisposed: false } current ? current : null;
        var previous = trace?._appearance;
        if (trace is not null)
            trace._appearance = appearance;
        return new Scoped(trace, previous);
    }

    private sealed class Scoped(StateTrace? trace, int? previous) : IDisposable
    {
        private StateTrace? _trace = trace;

        public void Dispose()
        {
            if (_trace is not null)
                _trace._appearance = previous;
            _trace = null;
        }
    }

    private sealed class Paused(StateTrace? trace) : IDisposable
    {
        private StateTrace? _trace = trace;

        public void Dispose()
        {
            if (_trace is not null)
                _trace._pauseCount--;
            _trace = null;
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
        if (ReferenceEquals(Current.Value, this))
            Current.Value = null;
        Interlocked.Decrement(ref _runningCount);
    }

    /// <summary>Starts recording in this flow of execution until the trace is disposed.</summary>
    /// <param name="explains">
    ///     Whether states keep what every layer contributed to them, for <see cref="StateMap.Explain" />, which makes
    ///     generation several times slower; the entries and their values are recorded either way.
    /// </param>
    public static StateTrace Start(bool explains = true)
    {
        if (Current.Value is { _isDisposed: false })
            throw new InvalidOperationException("A state trace already runs here.");

        var trace = new StateTrace(explains);
        Current.Value = trace;
        Interlocked.Increment(ref _runningCount);
        return trace;
    }

    /// <summary>The track a decision of the whole song is recorded on, which no track or section has.</summary>
    public const int SongTrack = -3;

    /// <summary>Records a decision of the whole song, such as its form or its effects, on <see cref="SongTrack" />.</summary>
    internal static void RecordSong(string point, string description, object? value) => Record(point, SongTrack, 0, 0, StateMap.Default, 0, description, value);

    /// <summary>Records a section's decision, or one at a part's place in it, on a track, at no bar or state of its own.</summary>
    internal static void RecordSection(string point, int track, int section, string description, object? value) =>
        Record(point, track, section, 0, StateMap.Default, 0, description, value);

    internal static void Record(
        string point,
        int track,
        int section,
        int bar,
        StateMap stateMap,
        double position = 0,
        string? phrase = null,
        object? value = null
    ) => Recorded(point, track, section, bar, stateMap, position, phrase, value);

    /// <summary>Records a point as <see cref="Record" />, the entry returned, none where no trace records, so that it can be withdrawn (<see cref="Withdraw" />).</summary>
    internal static StateTraceEntry? Recorded(
        string point,
        int track,
        int section,
        int bar,
        StateMap stateMap,
        double position = 0,
        string? phrase = null,
        object? value = null
    )
    {
        if (!IsRunning)
            return null;
        var trace = Current.Value!;
        var entry = new StateTraceEntry(point, track, section, bar, position, stateMap, phrase, value) { Appearance = trace._appearance };
        (trace._appearance is null ? trace._entries : trace._variantEntries).Add(entry);
        return entry;
    }

    /// <summary>
    ///     Takes an entry recorded here out of the trace, as what it records was given up before it played, such as a hit
    ///     another took the place of; the entry itself, not another equal to it, sought from the latest back.
    /// </summary>
    internal static void Withdraw(StateTraceEntry entry)
    {
        if (Current.Value is not { _isDisposed: false } trace)
            return;
        var entries = entry.Appearance is null ? trace._entries : trace._variantEntries;
        for (var i = entries.Count - 1; i >= 0; i--)
            if (ReferenceEquals(entries[i], entry))
            {
                entries.RemoveAt(i);
                return;
            }
    }
}

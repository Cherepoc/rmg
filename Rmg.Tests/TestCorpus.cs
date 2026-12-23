using System.Collections.Concurrent;
using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests;

/// <summary>
///     The songs the tests look at, generated once per seed with the default settings and shared by every test, as they
///     are immutable: each with its rendering and the trace of its generation. A seed is the corpus's, its song the seed
///     moved by <see cref="Offset" />, so that the suite can run on other songs now and then.
/// </summary>
internal static class TestCorpus
{
    /// <summary>
    ///     How far the corpus's seeds are moved, from the setting RMG_CORPUS_OFFSET: none where it is not set, the songs
    ///     every calibration was measured on; another, other songs, which meet the rules with songs they never met. A seed
    ///     a test names is then the corpus's, its song made again with the same offset.
    /// </summary>
    public static ulong Offset { get; } = Environment.GetEnvironmentVariable("RMG_CORPUS_OFFSET") is { Length: > 0 } offset
        ? ulong.Parse(offset)
        : 0;

    /// <summary>
    ///     Whether every song is made edited, a form edit and a take of one appearance drawn on it from its seed
    ///     (<see cref="FormEdits.Edit" />), its sections keeping their passes, as the editor's songs are, so that the rules are
    ///     run on edited forms and a section's variant (<c>RMG_CORPUS_EDITED</c>).
    /// </summary>
    public static bool Edited { get; } = Environment.GetEnvironmentVariable("RMG_CORPUS_EDITED") is "1" or "true";

    private static readonly ConcurrentDictionary<int, Lazy<CorpusSong>> Songs = new();

    /// <summary>The song of the seed, kept and shared where its seed is below <see cref="PlainSeedsKept" />, made afresh past it.</summary>
    public static CorpusSong Get(int seed) =>
        seed < PlainSeedsKept ? Songs.GetOrAdd(seed, x => new Lazy<CorpusSong>(() => Generate(x))).Value : Generate(seed);

    /// <summary>
    ///     How many songs the corpus keeps, in what the run's heap may hold (the runtime's limit, a share of the memory cap
    ///     the run is given, or of the machine's memory without one, as test.sh gives it) beyond the tests' own work, a
    ///     kept song some 3.1 MB with its rendering (3.0 on 7 December 2026). The tests' work, four at a time, passed in 3 GB
    ///     with no song kept and not in 2 (31 October 2026, on 16 cores, the suite 12m 39s), and outgrew 2.75 beside the kept
    ///     songs by 7 December, three to five tests a run out of memory in 8 GB: kept songs save making them again, which
    ///     the cores do cheaply, and are given only memory to spare.
    /// </summary>
    private static readonly int SongsKept = (int)(Math.Max(0, GC.GetGCMemoryInfo().TotalAvailableMemoryBytes - TestsWorkBytes) / KeptSongBytes);

    private const long TestsWorkBytes = 3_250_000_000;

    private const double KeptSongBytes = 3.1e6;

    /// <summary>The largest plain corpus the tests measure (<see cref="Measure{T}" /> of 1024 songs).</summary>
    private const int LargestCorpus = 1024;

    /// <summary>
    ///     The plain corpus's seeds kept, first of the songs kept, as the tests ask a plain song some 11 times and a
    ///     preset's 3 (29 October 2026).
    /// </summary>
    private static readonly int PlainSeedsKept = Math.Min(SongsKept, LargestCorpus);

    /// <summary>The songs of seeds 0 to <paramref name="count" /> - 1, in order, those not yet made made in parallel.</summary>
    public static CorpusSong[] Range(int count) => InParallel(Enumerable.Range(0, count), Get);

    /// <summary>
    ///     The songs of seeds 0 to <paramref name="count" /> - 1, in order, as <see cref="Range" /> makes them, but handed over
    ///     a few at a time as they are read (<see cref="Streamed{T}" />), for a test that reads them once, so that it holds a
    ///     few songs rather than all of them, some 3 MB each, while the suite runs four tests at a time.
    /// </summary>
    public static IEnumerable<CorpusSong> Stream(int count) => Streamed(Enumerable.Range(0, count), Get);

    /// <summary>
    ///     A measure of every song of seeds 0 to <paramref name="count" /> - 1, in the seeds' order, each song made and
    ///     measured in parallel with the others, so that a report adds its measures up in the same order every run.
    /// </summary>
    public static T[] Measure<T>(int count, Func<CorpusSong, T> measure) => InParallel(Enumerable.Range(0, count), seed => measure(Get(seed)));

    /// <summary>
    ///     The work of every seed, in the seeds' order, done in parallel, each in a flow of execution of its own, so that
    ///     a trace it starts is its own, such as a test's that explains the states of songs it makes itself; on half the
    ///     cores, as the suite runs four tests at a time (test.sh), whose songs on every core each were twice the cores'
    ///     songs in the making at once, in memory, and no faster.
    /// </summary>
    public static T[] InParallel<T>(IEnumerable<int> seeds, Func<int, T> work) =>
        seeds.AsParallel().AsOrdered().WithDegreeOfParallelism(Parallelism).Select(seed => Isolated(() => work(seed))).ToArray();

    /// <summary>How many songs a test makes at once: half the cores (<see cref="InParallel{T}" />).</summary>
    private static readonly int Parallelism = Math.Max(1, Environment.ProcessorCount / 2);

    /// <summary>
    ///     The work of every seed, in the seeds' order, as <see cref="InParallel{T}" /> does it, but handed over a core's
    ///     worth at a time as it is read, so that a test reading songs made afresh once holds a few of them rather than all:
    ///     a song with its trace is some 3 MB, and the suite's tests run four at a time (test.sh).
    /// </summary>
    public static IEnumerable<T> Streamed<T>(IEnumerable<int> seeds, Func<int, T> work) =>
        seeds.Chunk(Parallelism).SelectMany(chunk => InParallel(chunk, work));

    /// <summary>The song of the seed with its bars in the meter given instead of its own, made afresh, as the suite asks each once.</summary>
    public static CorpusSong Get(int seed, Meter meter) => Generate(seed, new SongOverrides(Meter: meter));

    /// <summary>
    ///     The song of the seed with what the overrides set in place of its own draws: a preset's song, its genre and
    ///     nothing else given, kept and shared as the plain corpus's are, the first <see cref="PresetSongsKept" /> asked;
    ///     any other made afresh every time.
    /// </summary>
    public static CorpusSong Get(int seed, SongOverrides overrides)
    {
        if (overrides.Genre is not { } genre || overrides != new SongOverrides(Genre: genre) || GenrePresets.IdOf(genre) is not { } preset)
            return Generate(seed, overrides);
        if (PresetSongs.TryGetValue((seed, preset), out var kept))
            return kept.Value;
        // the cap spent only by the songs kept, not by the misses of two tests asking for one song at once
        if (PresetSongs.Count >= PresetSongsKept)
            return Generate(seed, overrides);
        return PresetSongs.GetOrAdd((seed, preset), x => new Lazy<CorpusSong>(() => Generate(x.Item1, overrides))).Value;
    }

    /// <summary>
    ///     How many of the presets' songs are kept, the first asked, once the plain corpus is: the tests ask 7,691 of their
    ///     10,075 again, and the first 800 kept save some 70% of the repeats' time, 1,600 hardly more (29 October 2026).
    /// </summary>
    private static readonly int PresetSongsKept = SongsKept - PlainSeedsKept;

    private static readonly ConcurrentDictionary<(int, string), Lazy<CorpusSong>> PresetSongs = new();

    /// <summary>Facets given a song, as <see cref="SongOverrides.Facets" /> takes them.</summary>
    public static ImmutableDictionary<Facet, double> FacetsOf(params (Facet Facet, double Value)[] facets) => facets.ToImmutableDictionary(x => x.Facet, x => x.Value);

    /// <summary>A genre naming one choice alone, its options given played always, at every end, the songs' own everywhere else.</summary>
    public static Genre Always(GenreChoice choice, params string[] options) =>
        GenrePresets.Checked(new(ImmutableDictionary<string, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty.Add(choice.Name,
            options.ToImmutableDictionary(x => x, _ => new Rmg.Core.Probabilities.ByConvention(1, 1, 1)))));

    /// <summary>A genre of every section's pattern so many phrases long, and nothing else, as a long pattern's test asks songs in.</summary>
    public static Genre PhrasesOnly(int phrases) => GenrePresets.Checked(new(ImmutableDictionary<string, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty
        .Add(GenreChoices.Phrases.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add(GenreChoices.PhrasesName(phrases), new(1, 1, 1)))));

    /// <summary>
    ///     The song with its lines' ornaments left off, as a test of a line's own notes renders it: an ornament's quick
    ///     notes are played over the line, not of it (<see cref="Ornaments" />).
    /// </summary>
    public static Song Unornamented(Song song) => new(song.Duration, song.Meter, song.TrackDefinitions, song.TrackEventStateTimelineMap, song.Map,
        song.Notes?.ToImmutableSortedDictionary(x => x.Key, x => EventTimeline.Create(x.Value.Duration,
            x.Value.Select(n => (n.Value with { State = n.Value.State.With(CompositionStateKinds.Ornament, []) }).ToTimelineItem(n.Position)))), song.Draws);

    // a flow of execution with nothing of the caller's, no trace among it, captured on a thread of its own
    private static readonly ExecutionContext CleanContext = CaptureClean();

    private static ExecutionContext CaptureClean()
    {
        // the caller's flow not passed to the thread, so that a trace it has started is not captured with it
        ExecutionContext? context = null;
        var thread = new Thread(() => context = ExecutionContext.Capture());
        using (ExecutionContext.SuppressFlow())
            thread.Start();
        thread.Join();
        return context!;
    }

    /// <summary>The work done here and now, in a flow of its own, apart from any trace the caller has started.</summary>
    private static T Isolated<T>(Func<T> work)
    {
        var result = default(T);
        ExecutionContext.Run(CleanContext, _ => result = work(), null);
        return result!;
    }

    private static CorpusSong Generate(int seed) => Generate(seed, SongOverrides.None);

    private static CorpusSong Generate(int seed, SongOverrides overrides) => Generate(seed, SongSeed(seed), overrides, Edited);

    /// <summary>
    ///     The song of the seed with what the overrides set, made afresh and never edited, where the corpus is
    ///     <see cref="Edited" /> too, for a test that gives a song a form itself and compares it with the song unedited.
    /// </summary>
    public static CorpusSong Unedited(int seed, SongOverrides overrides) => Generate(seed, SongSeed(seed), overrides, false);

    /// <summary>
    ///     The song made again without the takes it was made with, an edited corpus's take of one appearance among them
    ///     (<see cref="FormEdits.Edit" />), its form edit kept, for a test that compares a take of its own with the song as no
    ///     take has it; the song itself where it has none.
    /// </summary>
    /// <summary>
    ///     A pitched note's range as the realizer placed it (<see cref="Realizer.RangeAsPlayed" />), its appearance's form read
    ///     from the trace: a calm, heavy or plucked form holds the part where the note keeps a program other than the one its
    ///     section switches it to, the form's.
    /// </summary>
    public static (int Low, int High) RangeAsPlayed(CorpusSong song, int track, TimelineItem<RealizedNote> note)
    {
        var state = note.Value.State;
        var kept = state.GetStateValue(CompositionStateKinds.Program) - 1;
        var section = song.Map.PlayingAt(note.Position) is { } play ? song.Map.Sections[play.Index].SectionId : (int?)null;
        var formHolds = section is { } id && song.Trace.FirstOrDefault(x => x.Point == TracePoints.SectionForm && x.Section == id)?.Value is SectionFormKind kind and not SectionFormKind.Own
                        && state.GetStateValue(CompositionStateKinds.Instrument) is { IsSet: true, Value.Program: var on } && kept >= 0 && kept != on;
        return Realizer.RangeAsPlayed((PitchInstrumentTrack)song.Song.TrackDefinitions[track], state, formHolds);
    }

    public static CorpusSong Untaken(CorpusSong song) => song.Overrides.Takes is null ? song : Get(song.Seed, song.Overrides with { Takes = null });

    /// <summary>
    ///     The song made again without the values it was set, an edited corpus's set of a section among them
    ///     (<see cref="FormEdits.Edit" />), its form edit and takes kept, for a test of what the song draws itself, or that
    ///     compares a set of its own with the song as no set has it; the song itself where it has none.
    /// </summary>
    public static CorpusSong Unset(CorpusSong song) => song.Overrides.Sets is null ? song : Get(song.Seed, song.Overrides with { Sets = null });

    /// <summary>
    ///     The song made again without the lanes' point lists it was given, an edited corpus's drawn ones among them
    ///     (<see cref="FormEdits.DrawPoints" />), its form edit, takes and other sets kept, for a test of what a lane's kind plays
    ///     as the song draws it, the tempo, the fade, the mix filter or the pocket; the song itself where it has none.
    /// </summary>
    public static CorpusSong Unpointed(CorpusSong song) =>
        song.Overrides.Sets?.Any(x => SongSets.IsPoints(x.Choice)) == true ? Get(song.Seed, Unpointed(song.Overrides)) : song;

    /// <summary>
    ///     The song made again without the lists of choices it was given, an edited corpus's drawn ones among them
    ///     (<see cref="FormEdits.DrawChoices" />), every other set kept, for a test of the instruments the song draws its parts, which
    ///     a point plays otherwise as it is asked, over a form's, beside a part kept apart or under an effect that suits none of it;
    ///     the song itself where it has none.
    /// </summary>
    public static CorpusSong Unchosen(CorpusSong song)
    {
        static bool IsChoice(Set set) => LaneEntries.OfChoice(set.Choice)?.Entry.IsChoice == true;
        return song.Overrides.Sets is { } sets && sets.Any(IsChoice) ? Get(song.Seed, song.Overrides with { Sets = [..sets.Where(x => !IsChoice(x))] }) : song;
    }

    /// <summary>The overrides without the lanes' point lists among their sets (<see cref="Unpointed(CorpusSong)" />).</summary>
    public static SongOverrides Unpointed(SongOverrides overrides) =>
        overrides.Sets is { } sets && sets.Any(x => SongSets.IsPoints(x.Choice)) ? overrides with { Sets = [..sets.Where(x => !SongSets.IsPoints(x.Choice))] } : overrides;

    /// <summary>
    ///     The song made again without the parts' effects it was switched, an edited corpus's drawn ones among them
    ///     (<see cref="FormEdits.DrawEffects" />), nor the lanes' point lists (<see cref="Unpointed(CorpusSong)" />), its form
    ///     edit, takes and other sets kept, for a test of the effects the song draws, which a switch plays otherwise; the song
    ///     itself where it has neither.
    /// </summary>
    public static CorpusSong Unswitched(CorpusSong song) =>
        song.Overrides.Sets is { } sets && sets.Any(IsUnswitched) ? Get(song.Seed, song.Overrides with { Sets = [..sets.Where(x => !IsUnswitched(x))] }) : song;

    private static bool IsUnswitched(Set set) => SongSets.IsPoints(set.Choice) || SongSets.Effects.Values.Any(x => x.Name == set.Choice);

    /// <summary>The song of a corpus's seed with what the overrides set and the stages named left out, traced and made afresh, as a test of a stage asks it.</summary>
    public static CorpusSong Skipping(int seed, SongOverrides overrides, params string[] skipped) => Skipping(seed, SongSeed(seed), overrides, skipped);

    /// <summary>The song of its own seed, named by a corpus's, with the stages named left out, traced and made afresh.</summary>
    public static CorpusSong Skipping(int seed, ulong songSeed, SongOverrides overrides, params string[] skipped)
    {
        overrides = Overrides(songSeed, overrides);
        using var trace = StateTrace.Start(explains: false);
        var song = SongGenerator.GenerateSong(songSeed, overrides, skipped.ToHashSet(), CancellationToken.None);
        return new CorpusSong(seed, songSeed, song, [..trace.Entries], [..trace.VariantEntries], overrides);
    }

    /// <summary>
    ///     The overrides the corpus makes the song of its own seed with: those given, and where the corpus is
    ///     <see cref="Edited" />, the form edit drawn on the song they make, as <see cref="Get(int)" />'s songs are, so that a
    ///     test making a song of the corpus's itself, to compare with it, makes the same song.
    /// </summary>
    public static SongOverrides Overrides(ulong songSeed, SongOverrides overrides)
    {
        if (!Edited || overrides.Form is not null)
            return overrides;
        return Isolated(() =>
        {
            using var trace = StateTrace.Start(explains: false);
            SongGenerator.GenerateSong(songSeed, overrides, CancellationToken.None);
            return FormEdits.Edit(songSeed, overrides, [..trace.Entries]);
        });
    }

    /// <summary>The seed the song of a corpus's seed is made from, moved by the offset, for a test that makes the song itself.</summary>
    public static ulong SongSeed(int seed) => unchecked((ulong)seed + Offset);

    /// <summary>
    ///     The song of its own seed, as a file written of the corpus at another offset names it, made afresh: named by its
    ///     corpus seed where it is one at this offset, as a seed's distance from the offset may not fit one; never edited,
    ///     where the corpus is <see cref="Edited" /> too, as a song named by its seed is the song the seed makes.
    /// </summary>
    public static CorpusSong OfSongSeed(ulong songSeed, SongOverrides overrides) => Generate(unchecked((int)(songSeed - Offset)), songSeed, overrides, false);

    /// <param name="corpusSeed">The corpus's seed of the song, which a test names it by.</param>
    /// <param name="seed">The song's own seed, the corpus's moved by the offset.</param>
    private static CorpusSong Generate(int corpusSeed, ulong seed, SongOverrides overrides, bool edited)
    {
        // a genre a test built itself checked for the names it gives, as a request's is
        if (overrides.Genre is { } genre)
            GenrePresets.Checked(genre);
        return Isolated(() =>
            {
                // the entries and their values, not what every layer contributed, which would make the songs several
                // times slower to generate: a test that explains a state traces a song of its own
                using var trace = StateTrace.Start(explains: false);
                var song = SongGenerator.GenerateSong(seed, overrides, CancellationToken.None);
                return edited && overrides.Form is null
                    ? Generate(corpusSeed, seed, FormEdits.Edit(seed, overrides, [..trace.Entries]), false)
                    : new CorpusSong(corpusSeed, seed, song, [..trace.Entries], [..trace.VariantEntries], overrides);
            }
        );
    }
}

/// <summary>A song's tracks found by their parts, as the tests ask for them, never by their numbers.</summary>
internal static class SongRoles
{
    /// <summary>The track that plays the part in the song.</summary>
    public static int Track(this Song song, TrackRole role) => song.TrackDefinitions.Single(x => x.Value.Role == role).Key;

    /// <summary>Whether the track is one of the song's drums.</summary>
    public static bool IsDrum(this Song song, int track) => song.TrackDefinitions[track].Role == TrackRole.Drum;
}

/// <summary>A song of the corpus, its rendering, and what its generation's trace recorded.</summary>
/// <param name="Overrides">What the song was made with in place of its own draws, an edited corpus's form edit among them.</param>
internal sealed record CorpusSong(int Seed, ulong SongSeed, Song Song, ImmutableArray<StateTraceEntry> Trace, ImmutableArray<StateTraceEntry> VariantTrace, SongOverrides Overrides)
{
    /// <summary>
    ///     Its sections in the order they play, a last repeat and a fade left out: a form given's where it was applied, as
    ///     an edited corpus's is, or else the form drawn, which every rule about a place reads.
    /// </summary>
    public ImmutableArray<int> Order => Overrides.Form is { } given && Song.Edits!.NotApplied.All(x => x.Edit != "form")
        ? given.Played
        : ((SongStructure)Trace.Single(x => x.Point == TracePoints.SongForm).Value!).SectionIds;

    /// <summary>Its rendering, made when first read, as many tests read the song's state alone.</summary>
    public RenderedSong Rendered => field ??= Render.RenderSong(Song);

    public SongMap Map => Song.Map!;

    /// <summary>
    ///     The appearances that play a variant of their section of their own, by their places among the song's sections, an
    ///     edited song's (<see cref="TracePoints.Variants" />); none in a song without one-appearance edits.
    /// </summary>
    public ImmutableHashSet<int> Variants => field ??= [..(ImmutableArray<int>)Trace.Single(x => x.Point == TracePoints.Variants).Value!];

    /// <summary>
    ///     A section's entry at a point as an appearance plays it, by its place among the song's sections: its own variant's
    ///     (<see cref="VariantTrace" />), or else its section's; none where neither records the point on the track.
    /// </summary>
    public StateTraceEntry? EntryAt(string point, int index, int track = SectionGenerator.SectionTrace) => EntriesAt(point, index, track).SingleOrDefault();

    /// <summary>
    ///     A section's entries at a point as an appearance plays them, in the order recorded, by its place among the song's
    ///     sections: its own variant's (<see cref="VariantTrace" />), or else its section's.
    /// </summary>
    public IEnumerable<StateTraceEntry> EntriesAt(string point, int index, int track = SectionGenerator.SectionTrace) =>
        Variants.Contains(index)
            ? VariantTrace.Where(x => x.Point == point && x.Appearance == index && x.Track == track)
            : Trace.Where(x => x.Point == point && x.Section == Map.Sections[index].SectionId && x.Track == track);

    /// <summary>The figures an appearance plays, by its place among the song's sections, its own variant's or its section's (<see cref="TracePoints.Figures" />).</summary>
    public ImmutableDictionary<FigurePlayer, string> FiguresAt(int index) =>
        (ImmutableDictionary<FigurePlayer, string>)(EntryAt(TracePoints.Figures, index) ?? throw new InvalidOperationException($"No figures recorded for the appearance at {index}.")).Value!;

    /// <summary>The polymeter an appearance plays, by its place among the song's sections, its own variant's or its section's; none where it plays none.</summary>
    public Polymeter.Plan? PolymeterAt(int index) => Variants.Contains(index)
        ? ((ImmutableDictionary<int, Polymeter.Plan>)VariantTrace.Single(x => x.Point == TracePoints.Polymeter && x.Appearance == index).Value!).GetValueOrDefault(Map.Sections[index].SectionId)
        : PolymeterPlans.GetValueOrDefault(Map.Sections[index].SectionId);

    /// <summary>
    ///     The sections where the song plays them, and before them a hook intro, its chorus's first phrase quoted
    ///     (<see cref="IntroKind.Hook" />), or an intro of entries' window, each as the span its source would be there
    ///     (<see cref="SongMap.Plays" />), but the ending.
    /// </summary>
    public SectionSpan[] PlayedSpans => field ??= [..Map.Plays.Where(x => !x.IsEnding).Select(x => x.Span)];

    /// <summary>The span a position plays in as a section, a hook intro's and an intro of entries' window among them (<see cref="SongMap.Plays" />); none for an intro of another kind or the ending.</summary>
    public SectionSpan? SpanAt(double position) => Map.PlayingAt(position) is { IsEnding: false } play ? play.Span : null;

    /// <summary>The parts the song leaves out (<see cref="SongParts" />).</summary>
    public ImmutableHashSet<TrackRole> Absent => field ??= (ImmutableHashSet<TrackRole>)Trace.Single(x => x.Point == TracePoints.SongParts).Value!;

    /// <summary>Whether the song has drums, which a few songs leave out (<see cref="SongParts" />).</summary>
    public bool PlaysDrums => !Absent.Contains(TrackRole.Drum);

    /// <summary>
    ///     Each appearance's energy, by its place, its section's stepped by its place as the song plays it, a last chorus
    ///     louder than the first (<see cref="TracePoints.AppearanceEnergy" />).
    /// </summary>
    public ImmutableDictionary<int, double> AppearanceEnergies => field ??=
        Trace.Where(x => x.Point == TracePoints.AppearanceEnergy).Select(x => ((int Index, double Energy))x.Value!).ToImmutableDictionary(x => x.Index, x => x.Energy);

    /// <summary>
    ///     Whether a position is in stop time, the first phrase of a section the trace starts stop time on, or in a bar of
    ///     ensemble hits, where the band's rests are the stop's (<see cref="StopTime" />); an appearance's own variant's among
    ///     them, which record where it plays.
    /// </summary>
    public bool InStopTimeOrHits(double at)
    {
        var stops = _stops ??= [..Trace.Concat(VariantTrace).Where(x => x.Point == TracePoints.StopTime).SelectMany(x => (ImmutableArray<double>)x.Value!)];
        var hits = _hits ??= [..Trace.Concat(VariantTrace).Where(x => x.Point == TracePoints.EnsembleHits).SelectMany(x => (ImmutableArray<double>)x.Value!)];
        return Map.Sections.Any(s => stops.Any(x => Math.Abs(x - s.Start) < 1e-6) && at >= s.Start - 1e-9 && at < s.Start + s.Meter.PhraseDuration - 1e-9)
               || Map.Sections.Any(s => hits.Any(x => at >= x - 1e-9 && at < x + s.Meter.BarDuration - 1e-9 && s.IsWithin(x)));
    }

    private double[]? _stops, _hits;

    /// <summary>The sections' polymeters, by their ids (<see cref="Polymeter" />).</summary>
    public ImmutableDictionary<int, Polymeter.Plan> PolymeterPlans => (ImmutableDictionary<int, Polymeter.Plan>)Trace.Single(x => x.Point == TracePoints.Polymeter).Value!;

    /// <summary>Each soloist the song draws, by its part (<see cref="TracePoints.Soloist" />).</summary>
    public Dictionary<TrackRole, Soloist> Soloists => Trace.Where(x => x.Point == TracePoints.Soloist).Select(x => ((TrackRole Role, Soloist Soloist))x.Value!).ToDictionary(x => x.Role, x => x.Soloist);

    public void Deconstruct(out Song song, out double origin)
    {
        song = Song;
        origin = Origin;
    }

    /// <summary>How the song swings, which moves where a note decided at a place is rendered, read once, as tests ask it of every note.</summary>
    public Swing Swing => _swing ??= Render.GetSwing(Song);

    private Swing? _swing;

    /// <summary>Where the song's chords change, as its sections have them.</summary>
    public double[] ChordChanges => field ??= [..Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position)];

    /// <summary>
    ///     The bass where the song's chords change: its note struck at each change, its lowest pitch, the one before it, none
    ///     for its first, and the chord there, the song's, which every part changes with; a note the bass adds after its stored
    ///     ones, a figure's or a doubling's, read against the chord it lands on rather than its stored note's before.
    /// </summary>
    public (int Pitch, int? Before, ChordContext Chord)[] BassAtChanges => field ??= Arrivals();

    private (int Pitch, int? Before, ChordContext Chord)[] Arrivals()
    {
        var bass = Song.Notes!.GetValueOrDefault(Track(TrackRole.Bass))?.ToArray() ?? [];
        var common = Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
        return
        [
            ..ChordChanges.Select(change => (Change: change, Index: Array.FindIndex(bass, x => Math.Abs(x.Position - change) < 1e-6))).Where(x => x.Index >= 0)
                .Select(x => (bass[x.Index].Value.Pitches.Min(), x.Index > 0 ? bass[x.Index - 1].Value.Pitches.Min() : (int?)null, Realizer.GetChord(common.GetEffectiveStateMapAt(x.Change)).Chord))
        ];
    }

    /// <summary>The parts a section leaves out where the song plays it, by its span's place among the song's (<see cref="Arrangement" />).</summary>
    public ImmutableHashSet<TrackRole> Resting(SectionSpan span) => Arrangements[IndexOf(span)];

    /// <summary>A span's place among the song's sections, a played one's, a hook intro's, as the section it plays as.</summary>
    public int IndexOf(SectionSpan span) => Array.IndexOf(Spans, span) is >= 0 and var index ? index
        : Map.PlayingAt(span.Start)?.Index ?? throw new ArgumentException($"No section of the song plays at {span.Start}.", nameof(span));

    // the song's sections, and what the trace says of each, read once
    private SectionSpan[] Spans => field ??= [..Map.Sections];

    private ImmutableHashSet<TrackRole>[] Arrangements => field ??= [..Trace.Where(x => x.Point == TracePoints.Arrangement).Select(x => (ImmutableHashSet<TrackRole>)x.Value!)];

    private (int Index, TextureKind Kind, ImmutableArray<ImmutableHashSet<TrackRole>> PhraseSilent, ImmutableHashSet<TrackRole> Alone)[] Textures => field ??=
        [..Trace.Where(x => x.Point == TracePoints.Texture).Select(x => ((int, TextureKind, ImmutableArray<ImmutableHashSet<TrackRole>>, ImmutableHashSet<TrackRole>))x.Value!)];

    /// <summary>How a section brings its parts in where the song plays it (<see cref="Rmg.Core.Composition.Texture" />).</summary>
    public (int Index, TextureKind Kind, ImmutableArray<ImmutableHashSet<TrackRole>> PhraseSilent, ImmutableHashSet<TrackRole> Alone) Texture(SectionSpan span) => Textures[IndexOf(span)];

    /// <summary>The sections the song plays as solos, by their places among its sections.</summary>
    public ImmutableDictionary<int, SoloPlan> Solos => field ??=
        Trace.Where(x => x.Point == TracePoints.Solo).Select(x => ((int Index, SoloPlan Plan))x.Value!).ToImmutableDictionary(x => x.Index, x => x.Plan);

    /// <summary>Whether the song plays a section as a solo where it plays it.</summary>
    public bool IsSolo(SectionSpan span) => Solos.ContainsKey(IndexOf(span));

    /// <summary>Whether a section's drums play where the song plays it, rather than rest for a breakdown.</summary>
    public bool HasDrums(SectionSpan span) => !Resting(span).Contains(TrackRole.Drum);

    /// <summary>The phrase an appearance's drums come in at, a build bringing them in late, as its texture has it; 0 where they play from its start.</summary>
    public int DrumsFrom(int index) => Textures
        .Where(x => x.Index == index).Select(x => x.PhraseSilent.Select((parts, phrase) => parts.Contains(TrackRole.Drum) ? phrase + 1 : 0).DefaultIfEmpty(0).Max()).Single();

    /// <summary>
    ///     Where the drums mark a line, as the song puts them: at every phrase from the first section on, the first after
    ///     the intro only if it has one, and the last before the ending only if it has one; but for a line into a section
    ///     whose drums rest, or in one, where an intro's window into the first section ends on its own line, and within a
    ///     drum solo, which plays its own.
    /// </summary>
    public double[] FillLines()
    {
        // every phrase's start in its section's meter, the song's first only after an intro, and the ending's line where
        // it has a final chord
        var patterns = Map.Sections
            .SelectMany(span => span.Phrases.Select(p => p.Start))
            .Where(x => Map.Intro.Duration > 0 || x > Origin + 1e-9)
            .Concat(FormLayers.HasFinalChord(Map.Ending.Kind) ? [Map.Sections[^1].End] : []);
        var windowEnd = Map.Intro.Kind == IntroKind.Entries && !Map.Intro.Window.IsBefore ? Origin + Map.Intro.Window.Bars * Map.Meter.BarDuration : double.NaN;
        // the window's end a line of its own, a phrase in, though a longer pattern goes on past it; at the next section's
        // start only where its drums come in there, as no line leads into a section whose drums rest
        patterns = patterns.Concat(double.IsNaN(windowEnd) ? [] : [windowEnd]);
        var drumSolos = Solos.Where(x => x.Value.IsDrumSolo).Select(x => Map.Sections[x.Key]).ToArray();
        // a line at a phrase a build's drums have come in by, with the fill they come in on
        bool IsAfterDrumsComeIn(double line)
        {
            var index = Array.FindLastIndex(Spans, s => s.Start <= line + 1e-9);
            var span = Map.Sections[index];
            return (int)Math.Floor((line - span.Start) / span.Meter.PhraseDuration + 1e-9) >= DrumsFrom(index);
        }

        // none in a song without drums
        if (!PlaysDrums)
            return [];
        return
        [
            ..patterns
                .Where(x => x >= Map.Sections[^1].End - 1e-9
                            || HasDrums(Map.Sections.Last(s => s.Start <= x + 1e-9)) && IsAfterDrumsComeIn(x)
                            || Math.Abs(x - windowEnd) < 1e-9 && HasDrums(Map.Sections[0]) && windowEnd < Map.Sections[0].End - 1e-9)
                .Where(x => !drumSolos.Any(span => x > span.Start + 1e-9 && x < span.End - 1e-9))
                .Distinct()
                .Order()
        ];
    }

    /// <summary>The track that plays the part in the song.</summary>
    public int Track(TrackRole role) => Song.Track(role);

    /// <summary>
    ///     A pitched track's state where a note of it plays, as the realizer reads it, its stored note's at or before the place
    ///     merged with its track's, its definition's and the song's, the chord's shape among them, which a realized note's own
    ///     state does not carry; none where the track stores no note there.
    /// </summary>
    public StateMap? HeardAt(int track, double position)
    {
        var states = NoteStates.GetOrAdd(track, x => Song.TrackEventStateTimelineMap.TrackTimelineMap.TryGetValue(x, out var timeline)
            ? [..Realizer.GetNoteStates(timeline, Song.TrackDefinitions[x], Song.TrackEventStateTimelineMap.CommonStateTimelineMap)]
            : []);
        var (low, high) = (0, states.Length - 1);
        while (low <= high)
        {
            var middle = (low + high) / 2;
            if (states[middle].Position <= position + 1e-9)
                low = middle + 1;
            else
                high = middle - 1;
        }

        return high >= 0 ? states[high].Value : null;
    }

    private ConcurrentDictionary<int, TimelineItem<StateMap>[]> NoteStates => field ??= new();

    /// <summary>How unconventional the song is, by each facet, as it drew it.</summary>
    public Unconventionality Unconventionality => (Unconventionality)Trace.Single(t => t.Point == TracePoints.SongUnconventionality).Value!;

    /// <summary>Whether the track is one of the song's drums.</summary>
    public bool IsDrum(int track) => Song.IsDrum(track);

    /// <summary>The meter a section of the song is in, its phrases' bars with it.</summary>
    public Meter MeterOf(int section) => Map.Sections.First(x => x.SectionId == section).Meter;

    /// <summary>Where the first section starts, after any bars of an intro.</summary>
    public double Origin => Map.Origin;

    /// <summary>The rendered notes of a pitched track, its part's, in order.</summary>
    public TimelineItem<RenderedNote>[] Notes(int track)
    {
        var role = Song.TrackDefinitions[track].Role;
        return Rendered.Tracks
            .Where(x => !x.IsPercussionInstrument && !x.IsDouble && x.Role == role)
            .SelectMany(x => x.NoteTimeline)
            .OrderBy(x => x.Position)
            .ToArray();
    }

    /// <summary>The rendered notes of the drums, in order.</summary>
    public TimelineItem<RenderedNote>[] Drums =>
        Rendered.Tracks.Where(x => x.IsPercussionInstrument).SelectMany(x => x.NoteTimeline).OrderBy(x => x.Position).ToArray();
}

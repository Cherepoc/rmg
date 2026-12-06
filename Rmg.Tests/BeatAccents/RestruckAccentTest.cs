using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.BeatAccents;

/// <summary>
///     A note struck again at another beat plays that beat's accent, its source's taken out (<see cref="BeatAccent.Of" />):
///     its drawn velocity its source's, the accent counted from the rank of its own place, as the Realizer adds it.
/// </summary>
public sealed class RestruckAccentTest
{
    /// <summary>
    ///     Pop's four-on-the-floor kick: a strike where the groove's own kick does not play takes the drawn velocity and the
    ///     accent's scale of one of the bar's own notes, and plays the accent the groove's own kick plays at the same place
    ///     of the bar in the section, its rhythm's (<see cref="BeatAccent.RestrikeAt" />).
    /// </summary>
    [Test]
    public async Task AFiguresStrike_PlaysTheAccentItsOwnRhythmPlaysThere()
    {
        var kicks = DrumGroups.Kick.Drums.Select(DrumGroups.GetTrackNumber).ToHashSet();
        var overrides = new SongOverrides(Genre: GenrePresets.Genre("pop"));
        var results = TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
        {
            var song = TestCorpus.Get(seed, overrides);
            var own = TestCorpus.Skipping(seed, overrides, "Figures");
            var sections = song.Trace.Where(t => t.Point == TracePoints.Figures && ((ImmutableDictionary<FigurePlayer, string>)t.Value!).GetValueOrDefault(FigurePlayer.Ground) == "fourOnTheFloor")
                .Select(t => t.Section).Except(song.Trace.Where(t => t.Point == TracePoints.DrumSolo).Select(t => t.Section)).ToHashSet();
            return Restruck(song, own, kicks.Where(song.Song.TrackEventStateTimelineMap.TrackTimelineMap.ContainsKey).ToDictionary(x => x, _ => (IReadOnlySet<int>)sections));
        });

        Console.WriteLine($"{results.Sum(x => x.Struck)} strikes in {results.Count(x => x.Struck > 0)} of 64 songs, {results.Sum(x => x.Compared)} at a place the groove plays");
        await Assert.That(results.Sum(x => x.Compared)).IsGreaterThan(100);
        await Assert.That(results.SelectMany(x => x.Wrong).Take(5).ToArray()).IsEmpty();
    }

    /// <summary>
    ///     A walk's note into a change of section (<see cref="LineFills" />) takes the velocity of the note it walked from and
    ///     plays the weakest beat's accent, none, at that note's scale, the stages that replace a line's notes after it left
    ///     out.
    /// </summary>
    [Test]
    public async Task AWalksNote_PlaysTheWeakestBeatsAccent_ItsSourcesTakenOut()
    {
        // the stages after the walks that replace or move a line's notes left out, so that the note a walk is from is there
        var results = TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
        {
            var song = TestCorpus.Skipping(seed, SongOverrides.None, "Doubling", "Call and response", "Line chords", "Chugs", "Octave lines", "Pedal", "Solos", "Solo answers");
            var (walks, wrong) = (0, new List<string>());
            foreach (var (track, timeline) in song.Song.TrackEventStateTimelineMap.TrackTimelineMap)
            {
                var events = timeline.EventTimeline;
                for (var k = 0; k < events.Count; k++)
                {
                    if (events[k].Value.GetStateValue(CompositionStateKinds.Walk) == 0)
                        continue;
                    // the note it walked from, one of the notes before its walk that are no walk's, as a later stage may have
                    // taken the very one out; one as loud as drawn and of the same accent's scale
                    var first = k;
                    while (first > 0 && events[first - 1].Value.GetStateValue(CompositionStateKinds.Walk) == 1)
                        first--;
                    StateMap[] sources = [..events.Take(first).Where(x => x.Position > events[first].Position - 8 - 1e-9 && x.Value.GetStateValue(CompositionStateKinds.Walk) == 0).Select(x => x.Value)];
                    if (sources.Length == 0)
                        continue;
                    walks++;
                    var scale = events[k].Value.GetStateValue(CompositionStateKinds.AccentScale);
                    var top = events[k].Value.GetStateValue(CompositionStateKinds.AccentTop);
                    var from = sources.Where(x => x.GetStateValue(CompositionStateKinds.AccentScale) == scale).ToArray();
                    if (!scale.IsSet && from.Length == 0)
                        wrong.Add($"seed {song.Seed} track {track} at {events[k].Position}: no accent, its sources' {string.Join(", ", sources.Select(x => x.GetStateValue(CompositionStateKinds.AccentScale)))}");
                    else if (scale.IsSet && (!top.IsSet || Check(events[k].Value, from, top.Value, top.Value) is { } failure))
                        wrong.Add($"seed {song.Seed} track {track} at {events[k].Position}: {(top.IsSet ? Check(events[k].Value, from, top.Value, top.Value) : "no top rank")}");
                    else if (!scale.IsSet && from.All(x => Math.Abs(x.GetStateValue(StateKinds.Velocity) - events[k].Value.GetStateValue(StateKinds.Velocity)) > 1e-12))
                        wrong.Add($"seed {song.Seed} track {track} at {events[k].Position}: velocity {events[k].Value.GetStateValue(StateKinds.Velocity)} unlike its sources'");
                }
            }

            return (walks, wrong);
        });

        Console.WriteLine($"{results.Sum(x => x.walks)} walks' notes in {results.Count(x => x.walks > 0)} of 64 songs");
        await Assert.That(results.Sum(x => x.walks)).IsGreaterThan(100);
        await Assert.That(results.SelectMany(x => x.wrong).Take(5).ToArray()).IsEmpty();
    }

    /// <summary>
    ///     A chord struck again on the pulse of a broken pulse (<see cref="BrokenPulse" />) where the part's own chord does not
    ///     play takes the drawn velocity and the accent's scale of one of the bar's own notes, and plays the accent the part's
    ///     own chords play at the same place of the bar in the section, its rhythm's.
    /// </summary>
    [Test]
    public async Task ARestruckChord_PlaysTheAccentItsOwnRhythmPlaysThere()
    {
        var results = TestCorpus.InParallel(Enumerable.Range(0, 128), seed =>
        {
            var song = TestCorpus.Get(seed);
            var pulsed = song.Trace.Where(x => x.Point == TracePoints.BrokenPulse).ToArray();
            return pulsed.Length == 0
                ? (0, 0, [])
                : Restruck(song, TestCorpus.Skipping(seed, SongOverrides.None, "Broken pulse"),
                    pulsed.GroupBy(x => x.Track).ToDictionary(x => x.Key, x => (IReadOnlySet<int>)x.Select(t => t.Section).ToHashSet()));
        });

        Console.WriteLine($"{results.Sum(x => x.Struck)} chords struck again in {results.Count(x => x.Struck > 0)} of 128 songs, {results.Sum(x => x.Compared)} at a place the part's own chords play");
        // a floor against the mechanism breaking, over 128 songs as 64 gave 67 at 20789000000 (measured: 296 to 470 at offsets
        // 0, 20789000000 and 20792000000)
        await Assert.That(results.Sum(x => x.Compared)).IsGreaterThan(100);
        await Assert.That(results.SelectMany(x => x.Wrong).Take(5).ToArray()).IsEmpty();
    }

    /// <summary>
    ///     A mutating groove's hit moved or struck again elsewhere in its bar (<see cref="Mutations" />), a shift's, a double's,
    ///     a ratchet's, a swap's or a trade's, takes the drawn velocity and the accent's scale of one of the bar's own notes
    ///     and plays the accent the drum's own rhythm plays at its new place.
    /// </summary>
    [Test]
    public async Task AMutatedHit_PlaysTheAccentItsOwnRhythmPlaysAtItsNewPlace()
    {
        var overrides = new SongOverrides(Genre: GenrePresets.Genre("idm"));
        var results = TestCorpus.InParallel(Enumerable.Range(0, 128), seed =>
        {
            var song = TestCorpus.Get(seed, overrides);
            var mutated = song.Trace.Where(x => x.Point == TracePoints.Mutations && ((ValueTuple<int, int>)x.Value!).Item2 > 0).Select(x => x.Section)
                .Except(song.Trace.Where(t => t.Point == TracePoints.DrumSolo).Select(t => t.Section)).ToHashSet();
            if (mutated.Count == 0)
                return (0, 0, []);
            var drums = song.Song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Drum && song.Song.TrackEventStateTimelineMap.TrackTimelineMap.ContainsKey(x.Key)).Select(x => x.Key);
            return Restruck(song, TestCorpus.Skipping(seed, overrides, "Mutations"), drums.ToDictionary(x => x, _ => (IReadOnlySet<int>)mutated));
        });

        Console.WriteLine($"{results.Sum(x => x.Struck)} hits moved or struck again in {results.Count(x => x.Struck > 0)} of 128 songs, {results.Sum(x => x.Compared)} at a place the drum's own rhythm plays");
        // a floor against the mechanism breaking, over 128 songs as 64 gave 28 at 7800000000 (measured: 85 to 136 at offsets 0,
        // a million and 7800000000)
        await Assert.That(results.Sum(x => x.Compared)).IsGreaterThan(50);
        await Assert.That(results.SelectMany(x => x.Wrong).Take(5).ToArray()).IsEmpty();
    }

    /// <summary>
    ///     A pitched part's hit in stop time or in a bar of ensemble hits (<see cref="StopTime" />), struck where the part's own
    ///     notes do not start, as the note it sounds there or enters with just after, plays the accent its own rhythm plays at
    ///     the hit's place, as the drums' own notes there play theirs: the accent's share of the rank the part's own notes of
    ///     the same rhythm play at the same place of a bar in the section, as the song made without the stops decided them,
    ///     in a section that song runs a polymeter in where the song does (<see cref="Polymeter" />).
    /// </summary>
    [Test]
    public async Task AHit_PlaysTheAccentItsOwnRhythmPlaysAtTheHit()
    {
        // Funk's songs, which strike most where their parts' own notes do not start, Blues', Rock's, Soul's and Jazz Funk's
        // a few each in 64 songs
        var overrides = new SongOverrides(Genre: GenrePresets.Genre("funk"));
        var results = TestCorpus.InParallel(Enumerable.Range(0, 256), seed =>
        {
            var song = TestCorpus.Get(seed, overrides);
            // the struck bars: stop time's phrase but its last bar, where the band leads back in, and a bar of ensemble hits,
            // each with the appearance of its section that holds it, as the trace's are the section's across all of them
            (double From, double To, SectionSpan Span)[] struckBars =
            [
                ..song.Map.Sections.SelectMany(span => song.Trace.Where(x => x.Point is TracePoints.StopTime or TracePoints.EnsembleHits && x.Section == span.SectionId)
                    .SelectMany(x => ((ImmutableArray<double>)x.Value!).Where(span.IsWithin).Select(at => x.Point == TracePoints.StopTime
                        ? (From: at, To: Math.Min(span.End, at + span.Meter.PhraseDuration) - span.Meter.BarDuration, Span: span)
                        : (From: at, To: at + span.Meter.BarDuration, Span: span))))
            ];
            var (hits, compared, wrong) = (0, 0, new List<string>());
            if (struckBars.Length == 0)
                return (hits, compared, wrong);
            var own = TestCorpus.Skipping(seed, overrides, "Stop time");
            // but a section the song without the stops runs a polymeter in and the song does not, as the Polymeter stage leaves
            // a stopped section out, whose own rhythm there is another than the song's
            bool Alike(SectionSpan span) => song.PolymeterPlans.ContainsKey(span.SectionId) == own.PolymeterPlans.ContainsKey(span.SectionId);
            foreach (var (track, notes) in song.Song.Notes!.Where(x => !song.IsDrum(x.Key) && !song.Song.TrackDefinitions[x.Key].Role.Sings()))
            {
                var owned = Events(own, track);
                foreach (var (from, to, span) in struckBars.Where(x => Alike(x.Span)))
                foreach (var note in notes.Where(x => x.Position >= from - 1e-9 && x.Position < to - 1e-9 && owned.All(o => Math.Abs(o.Position - x.Position) > 1e-9)))
                {
                    var state = note.Value.State;
                    var scale = state.GetStateValue(CompositionStateKinds.AccentScale);
                    if (!scale.IsSet)
                        continue;
                    hits++;
                    var place = (note.Position - span.Start) % span.Meter.BarDuration;
                    var (top, period, phase) = (state.GetStateValue(CompositionStateKinds.AccentTop), state.GetStateValue(CompositionStateKinds.AccentPeriod), state.GetStateValue(CompositionStateKinds.AccentPhase));
                    var alike = owned.Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.End - 1e-9 && OfItsRhythm(x.Value)
                                                 && Math.Abs((x.Position - span.Start) % span.Meter.BarDuration - place) < 1e-9
                                                 && x.Value.GetStateValue(CompositionStateKinds.AccentTop) == top
                                                 && x.Value.GetStateValue(CompositionStateKinds.AccentPeriod) == period
                                                 && x.Value.GetStateValue(CompositionStateKinds.AccentPhase) == phase)
                        .Select(x => BeatAccent.GetAccent(x.Value.GetStateValue(CompositionStateKinds.BeatRank), top.Value)).Distinct().ToArray();
                    if (alike.Length == 0)
                        continue;
                    compared++;
                    var share = BeatAccent.GetAccent(state.GetStateValue(CompositionStateKinds.BeatRank), top.Value);
                    if (alike.All(x => Math.Abs(x - share) > 1e-12))
                        wrong.Add($"seed {seed} track {track} at {note.Position}: accent's share {share}, its own rhythm's there {string.Join(", ", alike)}");
                }
            }

            return (hits, compared, wrong);
        });

        Console.WriteLine($"{results.Sum(x => x.hits)} hits struck where the part's own notes do not start in {results.Count(x => x.hits > 0)} of 256 songs, {results.Sum(x => x.compared)} at a place its own rhythm plays");
        // a floor against the mechanism breaking, over 256 songs as 128 gave 47 at 20789000000 (measured: 122 to 148 at offsets
        // 0, 20789000000 and 20792000000)
        await Assert.That(results.Sum(x => x.compared)).IsGreaterThan(50);
        await Assert.That(results.SelectMany(x => x.wrong).Take(5).ToArray()).IsEmpty();
    }

    /// <summary>
    ///     The notes a stage struck again in the sections given, by their tracks, where the song made without it plays none:
    ///     each the drawn velocity and the accent's scale of one of its bar's own notes, and, where the part's own notes of the
    ///     same rhythm play at the same place of a bar in the section, the accent's share of the rank they play there; how
    ///     many, how many compared, and what is wrong.
    /// </summary>
    private static (int Struck, int Compared, List<string> Wrong) Restruck(CorpusSong song, CorpusSong own, IReadOnlyDictionary<int, IReadOnlySet<int>> sections)
    {
        var (struck, compared, wrong) = (0, 0, new List<string>());
        foreach (var (track, ids) in sections)
        {
            var owned = Events(own, track);
            foreach (var (span, bar, note) in Bars(song, track, ids))
            {
                var inBar = owned.Where(x => x.Position >= bar - 1e-9 && x.Position < bar + span.Meter.BarDuration - 1e-9).ToArray();
                if (inBar.Length == 0 || inBar.Any(x => Math.Abs(x.Position - note.Position) < 1e-9))
                    continue;
                struck++;
                var scale = note.Value.GetStateValue(CompositionStateKinds.AccentScale);
                if (!inBar.Any(x => x.Value.GetStateValue(CompositionStateKinds.AccentScale) == scale && Math.Abs(x.Value.GetStateValue(StateKinds.Velocity) - note.Value.GetStateValue(StateKinds.Velocity)) < 1e-12))
                {
                    wrong.Add($"seed {song.Seed} track {track} at {note.Position}: velocity {note.Value.GetStateValue(StateKinds.Velocity)} and scale {scale} none of its bar's own notes'");
                    continue;
                }
                if (!scale.IsSet)
                    continue;
                // the part's own notes of the same rhythm at the same place of a bar in the section
                var place = (note.Position - bar) % span.Meter.BarDuration;
                var (top, period, phase) = (note.Value.GetStateValue(CompositionStateKinds.AccentTop), note.Value.GetStateValue(CompositionStateKinds.AccentPeriod), note.Value.GetStateValue(CompositionStateKinds.AccentPhase));
                var alike = owned.Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.End - 1e-9 && OfItsRhythm(x.Value)
                                             && Math.Abs((x.Position - span.Start) % span.Meter.BarDuration - place) < 1e-9
                                             && x.Value.GetStateValue(CompositionStateKinds.AccentTop) == top && x.Value.GetStateValue(CompositionStateKinds.AccentPeriod) == period
                                             && x.Value.GetStateValue(CompositionStateKinds.AccentPhase) == phase)
                    .Select(x => BeatAccent.GetAccent(x.Value.GetStateValue(CompositionStateKinds.BeatRank), top.Value)).Distinct().ToArray();
                if (alike.Length == 0)
                    continue;
                compared++;
                var share = BeatAccent.Of(note.Value) / scale.Value;
                if (alike.All(x => Math.Abs(x - share) > 1e-12))
                    wrong.Add($"seed {song.Seed} track {track} at {note.Position}: accent's share {share}, its own rhythm's there {string.Join(", ", alike)}");
            }
        }

        return (struck, compared, wrong);
    }

    /// <summary>
    ///     Whether a note struck again plays its rank's accent at its own scale and the drawn velocity of one of the notes it
    ///     may be struck from, the accent of none of theirs in it; what is wrong where it does not.
    /// </summary>
    private static string? Check(StateMap note, IEnumerable<StateMap> sources, int rank, int top)
    {
        var scale = note.GetStateValue(CompositionStateKinds.AccentScale);
        if (!scale.IsSet)
            return "no accent's scale";
        if (note.GetStateValue(CompositionStateKinds.BeatRank) != rank || note.GetStateValue(CompositionStateKinds.AccentTop).Value != top)
            return $"rank {note.GetStateValue(CompositionStateKinds.BeatRank)} of {note.GetStateValue(CompositionStateKinds.AccentTop).Value}, its place's {rank} of {top}";
        if (Math.Abs(BeatAccent.Of(note) - scale.Value * BeatAccent.GetAccent(rank, top)) > 1e-12)
            return $"accent {BeatAccent.Of(note)}";
        var velocity = note.GetStateValue(StateKinds.Velocity);
        return sources.Any(x => Math.Abs(x.GetStateValue(StateKinds.Velocity) - velocity) < 1e-12)
            ? null
            : $"velocity {velocity}, its sources' {string.Join(", ", sources.Select(x => x.GetStateValue(StateKinds.Velocity)))}";
    }

    /// <summary>Whether a part's own note plays its rhythm's rank, not a lead-in's or a walk's, which play the weakest beat wherever they are.</summary>
    private static bool OfItsRhythm(StateMap note) =>
        note.GetStateValue(CompositionStateKinds.LinePickup) == 0 && note.GetStateValue(CompositionStateKinds.Walk) == 0;

    private static EventTimeline<StateMap> Events(CorpusSong song, int track) => song.Song.TrackEventStateTimelineMap.TrackTimelineMap[track].EventTimeline;

    /// <summary>
    ///     A track's notes in the sections given with the bar each is in, but a phrase's last bar and its first beat and the
    ///     bar before any line the drums mark, where a fill may take the parts or land.
    /// </summary>
    private static IEnumerable<(SectionSpan Span, double Bar, TimelineItem<StateMap> Note)> Bars(CorpusSong song, int track, IReadOnlySet<int> sections)
    {
        var lines = song.FillLines();
        bool OnLine(double position) => lines.Any(l => Math.Abs(l - position) < 1e-6);
        return song.Map.Sections.Where(x => sections.Contains(x.SectionId)).SelectMany(span => Events(song, track)
            .Where(x => x.Position > span.Start + 1e-9 && x.Position < span.End - 1e-9 && Math.Abs(Math.IEEERemainder(x.Position - span.Start, span.Meter.PhraseDuration)) > 1e-6)
            .Select(x => (span, Bar: span.Start + Math.Floor((x.Position - span.Start) / span.Meter.BarDuration + 1e-9) * span.Meter.BarDuration, Note: x))
            .Where(x => x.Bar + span.Meter.BarDuration <= span.End + 1e-9 && Math.Abs(Math.IEEERemainder(x.Bar + span.Meter.BarDuration - span.Start, span.Meter.PhraseDuration)) > 1e-6
                        && !OnLine(x.Bar + span.Meter.BarDuration)));
    }
}

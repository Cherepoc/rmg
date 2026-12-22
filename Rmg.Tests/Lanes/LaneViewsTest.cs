using System.Collections.Immutable;
using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.WebApi;
using Rmg.WebApi.Songs;

namespace Rmg.Tests.Lanes;

/// <summary>
///     A song's lanes as the editor is served them (<see cref="LaneViews" />): each the song's timeline or a part's notes as
///     they are played, the sends and the velocity as the MIDI written has them, and a lane only where its kind plays.
/// </summary>
public sealed class LaneViewsTest
{
    private const int Songs = 64;

    /// <summary>The orchestra kit's program, whose drums play on notes of their own (<c>Render.InOrchestra</c>), which a drum's note is not found by.</summary>
    private const int OrchestraKit = 48;

    private static (CorpusSong Song, List<double> Bars, ImmutableArray<LaneView> Lanes, Func<double, double> Seconds) Viewed(CorpusSong song)
    {
        var bars = SongViews.BarsOf(song.Map).Bars;
        return (song, bars, LaneViews.Of(song.Song, song.Rendered, bars), LaneViews.Clock(song.Song, song.Rendered));
    }

    /// <summary>The value a lane's steps give at a time, the last step's at or before it; none before its first.</summary>
    private static double? At(LaneView lane, double seconds) =>
        lane.Steps.LastOrDefault(x => x[0] <= seconds + 1e-9) is { IsDefault: false } step ? step[1] : null;

    /// <summary>Whether a lane gives the value expected at a time, within the tolerance given, and if not, why, for a test's message.</summary>
    private static string? Wrong(CorpusSong song, LaneView lane, double seconds, double expected, double within = 0) =>
        At(lane, seconds) is { } served && Math.Abs(served - expected) <= within + 1e-9 ? null : $"seed {song.Seed}, {lane.Part} {lane.Name} at {seconds}s: {At(lane, seconds)}, not {expected}";

    /// <summary>
    ///     The clock a lane's steps are placed by is the rendering's, at the swung place: the seconds its tempo map sums to there
    ///     (<see cref="RenderedSong.SecondsAt" />), to the millisecond.
    /// </summary>
    [Test]
    public async Task TheLanesClock_IsTheRenderings_AtTheSwungPlace()
    {
        var wrong = new List<string>();
        foreach (var (song, _, _, seconds) in TestCorpus.Stream(Songs).Select(Viewed))
        {
            var swing = Render.GetSwing(song.Song);
            foreach (var note in LaneViews.Parts(song.Song).SelectMany(x => x.Notes))
                if (Math.Abs(seconds(note.Position) - song.Rendered.SecondsAt(swing.Apply(note.Position))) > 0.0005 + 1e-9)
                    wrong.Add($"seed {song.Seed} at {note.Position}: {seconds(note.Position)}, not {song.Rendered.SecondsAt(swing.Apply(note.Position))}");
        }

        await Assert.That(wrong).IsEmpty().Because(string.Join("\n", wrong.Take(10)));
    }

    /// <summary>A song's lane's served steps are its common timeline's value at every note's onset, in the lane's unit, to its decimals.</summary>
    [Test]
    public async Task ATimelineLanesSteps_AreTheTimelinesValue_AtEachNotesOnset()
    {
        var (checkedNotes, wrong) = (0, new List<string>());
        foreach (var (song, _, lanes, seconds) in TestCorpus.Stream(Songs).Select(Viewed))
        {
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            var onsets = LaneViews.Parts(song.Song).SelectMany(x => x.Notes).Select(x => x.Position).Where(x => x >= 0 && x < song.Song.Duration).Distinct().ToArray();
            foreach (var lane in lanes.Where(x => x.Part is null))
            {
                var entry = LaneEntries.Of(lane.Name);
                var timeline = common.StateTimelines.FirstOrDefault(x => x.StateKind == entry.Kind);
                foreach (var onset in onsets)
                {
                    var value = LaneEntries.NumberOf((timeline?.GetEffectiveStateAt(onset) ?? entry.Kind.DefaultState).Value)!.Value;
                    if (Wrong(song, lane, seconds(onset), Math.Round(entry.Shown(value), entry.Decimals)) is { } why)
                        wrong.Add(why);
                    checkedNotes++;
                }
            }
        }

        await Assert.That(wrong).IsEmpty().Because(string.Join("\n", wrong.Take(10)));
        await Assert.That(checkedNotes).IsGreaterThan(0);
    }

    /// <summary>
    ///     A part's lane read off its notes is the state the render is given: at each onset, the median of the notes starting
    ///     there, within the millisecond a step's place is served to; a lane read each bar, the timing's and the length's, the
    ///     median of the bar's, the timing's in milliseconds at the tempo there; a lane that follows the line its part's own
    ///     notes, a doubled note left out: every part's lane but the velocity's, which is the MIDI's.
    /// </summary>
    [Test]
    public async Task ANotesLane_IsTheStateAtTheRendersInput()
    {
        var (wrong, doubled) = (new List<string>(), 0);
        foreach (var (song, starts, lanes, seconds) in TestCorpus.Stream(Songs).Select(Viewed))
        {
            var tempo = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo);
            foreach (var (role, all) in LaneViews.Parts(song.Song))
                foreach (var lane in lanes.Where(x => x.Part == role && x.Name != "velocity"))
                {
                    var entry = LaneEntries.Of(lane.Name);
                    var notes = all.Where(x => entry.Follows != LaneFollows.Line || x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0).ToArray();
                    doubled += all.Length - notes.Length;
                    var places = entry.PerBar
                        ? notes.GroupBy(x => seconds(starts[LaneViews.BarOf(starts, x.Position)]))
                        : notes.GroupBy(x => seconds(x.Position));
                    foreach (var place in places)
                        if (Wrong(song, lane, place.Key, Math.Round(LaneViews.Median(place.Select(x => LaneViews.Value(entry, x, tempo))), entry.Decimals)) is { } why)
                            wrong.Add(why);
                }
        }

        await Assert.That(wrong).IsEmpty().Because(string.Join("\n", wrong.Take(10)));
        await Assert.That(doubled).IsGreaterThan(0);
    }

    /// <summary>
    ///     A part's reverb and chorus lanes are the sends its first take writes, CC91 its reverb less 1 and CC93 its chorus, in
    ///     force where each note sent any starts, swung.
    /// </summary>
    [Test]
    public async Task TheReverbAndChorusLanes_AreTheSendsTheFirstTakeWrites()
    {
        var (sent, wrong) = (0, new List<string>());
        foreach (var (song, _, lanes, seconds) in TestCorpus.Stream(Songs).Select(Viewed))
        {
            var swing = Render.GetSwing(song.Song);
            foreach (var (role, notes) in LaneViews.Parts(song.Song).Where(x => x.Role != TrackRole.Drum))
            {
                var track = song.Rendered.Tracks.Single(x => x.Role == role && !x.IsDouble && !x.IsRiser);
                var (reverb, chorus) = (lanes.Single(x => x.Part == role && x.Name == "reverb"), lanes.Single(x => x.Part == role && x.Name == "chorus"));
                // each onset whose notes send alike, and send at all
                foreach (var onset in notes.GroupBy(x => x.Position))
                {
                    var states = onset.Select(x => (Reverb: x.Value.State.GetStateValue(CompositionStateKinds.Reverb), Chorus: x.Value.State.GetStateValue(CompositionStateKinds.Chorus))).Distinct().ToArray();
                    if (states is not [{ Reverb: > 0 }])
                        continue;
                    var at = swing.Apply(onset.Key);
                    int? InForce(int controller) => track.Controllers.LastOrDefault(x => x.Controller == controller && x.Position <= at + 1e-9) is { Controller: > 0 } x ? x.Value : null;
                    var when = seconds(onset.Key);
                    wrong.AddRange(new[] { Wrong(song, reverb, when, InForce(ExpressionRender.ReverbController) ?? -1), Wrong(song, chorus, when, InForce(ExpressionRender.ChorusController) ?? -1) }
                        .OfType<string>());
                    sent++;
                }
            }
        }

        await Assert.That(wrong).IsEmpty().Because(string.Join("\n", wrong.Take(10)));
        await Assert.That(sent).IsGreaterThan(0);
    }

    /// <summary>
    ///     A part's velocity lane is, each bar, the median MIDI velocity its first take writes its own notes at, a doubled note
    ///     left out, a chord's softened as the render softens it: each note found on its track's take, by its pitches where it
    ///     starts, swung, every one of them at the one velocity; a part played twice heard at its first take's level, its notes
    ///     played alone written louder by as much, within a step of rounding. A bar with a note not found so is left out: an
    ///     ornamented one or a run's, whose notes are spread, one sharing a pitch with another note of its part starting with
    ///     it, and a song on the orchestra kit.
    /// </summary>
    [Test]
    public async Task TheVelocityLane_IsEachBarsMedian_AsTheFirstTakeWritesIt()
    {
        var (bars, checkedBars, wrong) = (0, 0, new List<string>());
        foreach (var (song, starts, lanes, seconds) in TestCorpus.Stream(Songs).Select(Viewed))
        {
            if (song.Song.Draws?.Kit == OrchestraKit)
                continue;
            var swing = Render.GetSwing(song.Song);
            static long Key(double position) => (long)Math.Round(position * 1e6);
            foreach (var (role, all) in LaneViews.Parts(song.Song))
            {
                // the part's track's first take, the drums' shared channel for a drum
                var first = song.Rendered.Tracks.Single(x => x.Role == role && !x.IsDouble && !x.IsRiser);
                var second = song.Rendered.Tracks.SingleOrDefault(x => x.Role == role && x.IsDouble);
                static ILookup<long, RenderedNote> Index(RenderedTrack? track) =>
                    (track is null ? [] : track.NoteTimeline.ToArray()).ToLookup(x => Key(x.Position), x => x.Value);
                var (written, doubled) = (Index(first), Index(second));
                // every note of the part where it starts, its doubled ones among them, which are written too
                var starting = all.ToLookup(x => Key(swing.Apply(x.Position)));
                // none for a part every note of which doubles another's, its velocity its source's
                if (lanes.SingleOrDefault(x => x.Part == role && x.Name == "velocity") is not { } lane)
                    continue;

                foreach (var bar in all.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0).GroupBy(x => LaneViews.BarOf(starts, x.Position)))
                {
                    bars++;
                    var heard = new List<double>();
                    foreach (var note in bar)
                    {
                        var state = note.Value.State;
                        if (!state.GetStateValue(CompositionStateKinds.Ornament).IsDefaultOrEmpty || state.GetStateValue(CompositionStateKinds.EvenTo) > state.GetStateValue(CompositionStateKinds.EvenFrom))
                            break;
                        var key = Key(swing.Apply(note.Position));
                        if (starting[key].Any(x => !ReferenceEquals(x.Value, note.Value) && x.Value.Pitches.Intersect(note.Value.Pitches).Any()))
                            break;
                        var found = written[key].Where(x => note.Value.Pitches.Contains(x.Offset)).Select(x => x.Velocity).Distinct().ToArray();
                        if (found.Length == 0)
                            break;
                        if (found.Length > 1)
                            wrong.Add($"seed {song.Seed}, {role} at {note.Position}: its pitches written at {string.Join(", ", found)}");
                        var velocity = found[0];
                        // played alone, clean or muted, by a part played twice: written louder by the takes' level, a note at the most
                        // left out, as its loudness is lost
                        if (second is not null && !doubled[key].Any(x => note.Value.Pitches.Contains(x.Offset)))
                        {
                            if (velocity >= 1)
                                break;
                            velocity *= DoubleTracking.Level;
                        }

                        heard.Add(Midi.VelocityOf(velocity));
                    }

                    if (heard.Count < bar.Count())
                        continue;
                    checkedBars++;
                    if (Wrong(song, lane, seconds(starts[bar.Key]), Math.Round(LaneViews.Median(heard), 1), second is null ? 0 : 1) is { } why)
                        wrong.Add(why);
                }
            }
        }

        Console.WriteLine($"{checkedBars} of {bars} parts' bars checked");
        await Assert.That(wrong).IsEmpty().Because(string.Join("\n", wrong.Take(10)));
        await Assert.That(checkedBars).IsGreaterThan(bars * 3 / 4);
    }

    /// <summary>
    ///     A part's lane is served where its kind plays: one that plays always or on every note on every part that plays and it
    ///     is for, the drums never an expression lane nor a line's, a part played twice no auto-pan, a lane that follows the line
    ///     only where the part plays a note of its own; any other, a read-only kind's among them, only on a part whose notes
    ///     carry it off its default.
    /// </summary>
    [Test]
    public async Task APartsLane_IsServedOnlyWhereItsKindPlays()
    {
        var wrong = new List<string>();
        foreach (var (song, _, lanes, _) in TestCorpus.Stream(Songs).Select(Viewed))
        {
            var parts = LaneViews.Parts(song.Song);
            await Assert.That(lanes.Where(x => x.Part is { } part && parts.All(p => p.Role != part))).IsEmpty();
            foreach (var (role, all) in parts)
            {
                var doubled = song.Rendered.Tracks.Any(x => x.Role == role && x.IsDouble);
                foreach (var entry in LaneEntries.All.Where(x => x.Owner == LaneOwner.Part))
                {
                    var notes = all.Where(x => entry.Follows != LaneFollows.Line || x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0).ToArray();
                    var plays = !entry.NotFor.Contains(role) && !(entry.NotForDoubled && doubled) && notes.Length > 0
                                && (entry.Plays is LanePlays.Always or LanePlays.EveryNote || notes.Any(x => !x.Value.State.GetState(entry.Kind).IsDefault));
                    if (lanes.Count(x => x.Part == role && x.Name == entry.Name) != (plays ? 1 : 0))
                        wrong.Add($"seed {song.Seed}, {role} {entry.Name}: {(plays ? "not served" : "served")}");
                }

                if (role == TrackRole.Drum)
                    await Assert.That(lanes.Where(x => x.Part == role && LaneEntries.Of(x.Name).NotFor.Contains(TrackRole.Drum))).IsEmpty();
            }
        }

        await Assert.That(wrong).IsEmpty().Because(string.Join("\n", wrong.Take(10)));
    }

    /// <summary>
    ///     The riff's twin, whose line is the riff's, struck and placed as the riff's is, has its velocity and timing lanes
    ///     read-only, following the riff's, and its sound's its own; the riff's take points as any part's.
    /// </summary>
    [Test]
    public async Task TheRiffsTwin_HasItsVelocityAndTimingReadOnly()
    {
        var twins = Enumerable.Range(0, 400).Select(TestCorpus.Get).Where(x => x.Song.TrackDefinitions.Values.Any(t => t.Role == TrackRole.RiffTwin)
                                                                                && LaneViews.Parts(x.Song).Any(p => p.Role == TrackRole.RiffTwin)).Take(2).ToArray();
        await Assert.That(twins.Length).IsEqualTo(2).Because("two songs of the first 400 with a riff's twin");
        foreach (var (song, _, lanes, _) in twins.Select(Viewed))
        {
            foreach (var lane in lanes.Where(x => x.Part == TrackRole.RiffTwin))
                await Assert.That(lane.ReadOnly).IsEqualTo(lane.Name is "velocity" or "timing" ? "This lane follows the riff's." : null).Because($"seed {song.Seed}, {lane.Name}");
            await Assert.That(lanes.Where(x => x.Part == TrackRole.Riff).All(x => x.ReadOnly is null)).IsTrue();
        }
    }

    /// <summary>
    ///     Where a part's points change its lanes (<c>plans/track-editor/daw.md</c> §5, Served), each such lane is served as it would
    ///     play without them too, read off its notes before "Points": the lanes of the song made with none, as points draw nothing;
    ///     a lane they leave as it was, and every lane of a song given none, serve no such steps. Songs that open on a hook intro
    ///     are left out, as it quotes its chorus's notes as played.
    /// </summary>
    [Test]
    public async Task APartsPoints_ServeItsLanesAsTheyWouldPlayWithoutThem_TheSongsMadeWithNone()
    {
        var served = 0;
        foreach (var (song, index) in PointsTest.Middles(12).Where(x => x.Song.Map.Intro.Kind != IntroKind.Hook))
        {
            var span = song.Map.Sections[index];
            var bass = song.Song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Bass).Select(x => x.Key).ToArray();
            if (!bass.Any(x => song.Song.Notes!.TryGetValue(x, out var notes) && notes.Any(n => n.IsWithin(span.Start, span.End))))
                continue;
            var given = PointsTest.With(song, PointsTest.List(song, index, "velocity.bass", "1:1:-0.5"), PointsTest.List(song, index, "reverb.bass", "1:1:+20"));
            var (without, with) = (Viewed(song).Lanes, Viewed(given).Lanes);
            foreach (var name in new[] { "velocity", "reverb" })
            {
                var lane = with.Single(x => x.Name == name && x.Part == TrackRole.Bass);
                var unpointed = without.Single(x => x.Name == name && x.Part == TrackRole.Bass);
                // a list its part's notes take none of there, a bass doubling the riff's line, changes nothing, served as it plays
                if (given.Song.Edits!.NotApplied.Any(x => x.Choice == $"lane.{name}.bass"))
                {
                    await Assert.That(lane.Unadjusted).IsNull().Because($"seed {song.Seed}, {name} not applied");
                    continue;
                }

                await Assert.That(lane.Unadjusted).IsNotNull().Because($"seed {song.Seed}, {name}");
                await Assert.That(string.Join(" ", lane.Unadjusted!.Value.Select(x => string.Join(",", x)))).IsEqualTo(string.Join(" ", unpointed.Steps.Select(x => string.Join(",", x))))
                    .Because($"seed {song.Seed}, {name}");
            }

            await Assert.That(with.Where(x => x.Part != TrackRole.Bass || x.Name is not ("velocity" or "reverb")).All(x => x.Unadjusted is null)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(without.All(x => x.Unadjusted is null)).IsTrue().Because($"seed {song.Seed}");
            served += with.Count(x => x.Unadjusted is not null);
        }

        await Assert.That(served).IsGreaterThanOrEqualTo(6);
    }

    /// <summary>A riser's notes, which follow their carrier's note, are left out of its carrier's lanes: they are the lanes of the song with no risers.</summary>
    [Test]
    public async Task ARisersNotes_AreLeftOutOfItsCarriersLanes()
    {
        // trance's songs, which drop, a riser into every drop
        var risen = Enumerable.Range(0, 16).Select(x => TestCorpus.Get(x, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre("trance"))))
            .Where(x => x.Song.Notes!.Values.Any(n => n.Any(r => Risers.IsRiser(r.Value.State)))).Take(2).ToArray();
        await Assert.That(risen.Length).IsEqualTo(2).Because("two of trance's first 16 songs with a riser");
        foreach (var (song, bars, lanes, _) in risen.Select(Viewed))
        {
            var song2 = song.Song;
            var unrisen = new Song(song2.Duration, song2.Meter, song2.TrackDefinitions, song2.TrackEventStateTimelineMap, song2.Map,
                song2.Notes!.ToImmutableSortedDictionary(x => x.Key, x => EventTimeline.Create(x.Value.Duration, x.Value.Where(n => !Risers.IsRiser(n.Value.State)))), song2.Draws);
            static string Of(IEnumerable<LaneView> views) => string.Join("\n", views.Select(x => $"{x.Name} {x.Part} {x.ReadOnly}: {string.Join(" ", x.Steps.Select(s => string.Join(",", s)))}"));
            await Assert.That(Of(lanes)).IsEqualTo(Of(LaneViews.Of(unrisen, song.Rendered, bars))).Because($"seed {song.Seed}");
        }
    }

    /// <summary>The size of a song's view as JSON, its lanes' and the rest's, in bytes, and its lanes' steps.</summary>
    private static (int Lanes, int Others, int Steps) Size(CorpusSong song)
    {
        var view = SongViewResponse.Of(SongViews.Make(song.Song, song.Rendered, song.Trace, song.VariantTrace));
        var whole = JsonSerializer.SerializeToUtf8Bytes(view, AppJsonContext.Default.SongViewResponse).Length;
        var rest = JsonSerializer.SerializeToUtf8Bytes(view with { Lanes = [] }, AppJsonContext.Default.SongViewResponse).Length;
        return (whole - rest, rest, view.Lanes.Sum(x => x.Steps.Length));
    }

    /// <summary>
    ///     The lanes served with a song's view are kept to a size a page loads with the song: a calibration, its bound wide
    ///     against the mechanism breaking, the range seen beside it and in <c>plans/track-editor/daw.md</c> §5; the explicit
    ///     <see cref="SizeReport" /> prints what it measures.
    /// </summary>
    [Test]
    public async Task TheLanesServed_AreKeptToASize()
    {
        var sizes = TestCorpus.Measure(Songs, Size);
        var largest = sizes.Max(x => x.Lanes);
        Console.WriteLine($"lanes' JSON per song over {Songs} songs: {sizes.Min(x => x.Lanes) / 1024.0:F0} to {largest / 1024.0:F0} KB, the rest of the view {sizes.Average(x => x.Others) / 1024.0:F0} KB on average");
        // seen: 17 to 88 KB, the median 43, beside the rest of the view's 180 on average (21 December 2026)
        await Assert.That(largest).IsLessThan(1 << 20);
    }

    /// <summary>
    ///     How big the lanes served with a song's view are, over 64 songs: their JSON per song, the rest of the view's beside it,
    ///     their steps, and each lane's share, the largest first.
    /// </summary>
    [Test]
    [Explicit]
    public async Task SizeReport()
    {
        var songs = TestCorpus.Measure(Songs, song =>
        {
            var view = SongViewResponse.Of(SongViews.Make(song.Song, song.Rendered, song.Trace, song.VariantTrace));
            var lanes = view.Lanes.GroupBy(x => x.Name).ToDictionary(x => x.Key,
                x => (Bytes: x.Sum(l => JsonSerializer.SerializeToUtf8Bytes(l, AppJsonContext.Default.LaneResponse).Length), Steps: x.Sum(l => l.Steps.Length)));
            var midi = Convert.ToBase64String(MidiOf(song)).Length;
            // the lanes made once more, timed, the song's rendering and bars made already
            var bars = SongViews.BarsOf(song.Map).Bars;
            var started = Stopwatch.GetTimestamp();
            LaneViews.Of(song.Song, song.Rendered, bars);
            var made = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            return (Size: Size(song), Lanes: lanes, Midi: midi, Made: made,
                Gzipped: (Lanes: Gzipped(JsonSerializer.SerializeToUtf8Bytes(view.Lanes, AppJsonContext.Default.ImmutableArrayLaneResponse)),
                    Others: Gzipped(JsonSerializer.SerializeToUtf8Bytes(view with { Lanes = [] }, AppJsonContext.Default.SongViewResponse))));
        });

        static string Kb(double bytes) => $"{bytes / 1024.0:F1} KB";
        var lanes = songs.Select(x => x.Size.Lanes).Order().ToArray();
        Console.WriteLine($"{Songs} songs: lanes' JSON {Kb(lanes[0])} to {Kb(lanes[^1])}, median {Kb(lanes[lanes.Length / 2])}; the rest of the view {Kb(songs.Average(x => x.Size.Others))} on average,"
                          + $" the MIDI in base64 {Kb(songs.Average(x => x.Midi))}; steps per song {songs.Average(x => x.Size.Steps):F0} on average, {songs.Max(x => x.Size.Steps)} at the most");
        var gzipped = songs.Select(x => x.Gzipped.Lanes).Order().ToArray();
        Console.WriteLine($"gzipped: the lanes {Kb(gzipped[0])} to {Kb(gzipped[^1])}, median {Kb(gzipped[gzipped.Length / 2])}; the rest of the view {Kb(songs.Average(x => x.Gzipped.Others))} on average");
        var made = songs.Select(x => x.Made).Order().ToArray();
        Console.WriteLine($"LaneViews.Of per song, 64 songs made at once: {made[0]:F1} to {made[^1]:F1} ms, median {made[made.Length / 2]:F1} ms");
        // and what a lane is served as, the first song's tempo and its first part's velocity, their first steps
        var first = SongViewResponse.Of(SongViews.Make(TestCorpus.Get(0).Song, TestCorpus.Get(0).Rendered, TestCorpus.Get(0).Trace, TestCorpus.Get(0).VariantTrace)).Lanes;
        foreach (var lane in new[] { first.First(x => x.Name == "tempo"), first.First(x => x.Name == "velocity") })
            Console.WriteLine(JsonSerializer.Serialize(lane with { Steps = [..lane.Steps.Take(4)] }, AppJsonContext.Default.LaneResponse));
        Console.WriteLine();
        Console.WriteLine("lane | songs served | KB per song served, on average | steps per song served, on average");
        foreach (var name in songs.SelectMany(x => x.Lanes.Keys).Distinct().OrderByDescending(x => songs.Sum(s => s.Lanes.GetValueOrDefault(x).Bytes)))
        {
            var served = songs.Where(x => x.Lanes.ContainsKey(name)).ToArray();
            Console.WriteLine($"{name} | {served.Length} | {served.Average(x => x.Lanes[name].Bytes) / 1024.0:F1} | {served.Average(x => x.Lanes[name].Steps):F0}");
        }

        await Task.CompletedTask;
    }

    private static int Gzipped(byte[] bytes)
    {
        using var stream = new MemoryStream();
        using (var gzip = new GZipStream(stream, CompressionLevel.Optimal, leaveOpen: true))
            gzip.Write(bytes);
        return (int)stream.Length;
    }

    private static byte[] MidiOf(CorpusSong song)
    {
        using var stream = new MemoryStream();
        song.Rendered.Write(stream, "");
        return stream.ToArray();
    }
}

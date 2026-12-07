using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Drums;

/// <summary>The kick taken out before a line, the bass leaving with it, the low end out together into the downbeat.</summary>
public sealed class KickOutTest
{
    [Test]
    public async Task AKickOut_TakesTheBassOutWithTheKick_UntilItsLine()
    {
        var spans = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.With("techno", GenreChoices.KickOut, ("lines", 1))))))
        {
            var kickOuts = (ImmutableArray<(double From, double To)>)song.Trace.Single(x => x.Point == TracePoints.KickOuts).Value!;
            // but a riser into a drop, which a song without a pad or chords plays on the bass's track
            var bass = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key].Role == TrackRole.Bass).SelectMany(x => x.Value).Where(x => !Risers.IsRiser(x.Value.State)).ToArray();
            // but in a solo the bass plays, whose line goes on
            var soloing = song.Solos.Where(x => x.Value.Soloists.Contains(TrackRole.Bass)).Select(x => song.Map.Sections[x.Key]).ToArray();
            foreach (var (from, to) in kickOuts.Where(x => !soloing.Any(s => s.Start < x.To - 1e-9 && s.End > x.From + 1e-9)))
            {
                spans++;
                // nothing of the bass struck in it, nor sounding into it
                await Assert.That(bass.Any(x => x.Position < to - 1e-9 && x.Position + x.Value.Duration > from + 1e-9)).IsFalse().Because($"seed {song.Seed} at {from}-{to}");
            }
        }

        Console.WriteLine($"{spans} kick-outs");
        await Assert.That(spans).IsGreaterThan(20);
    }

    /// <summary>
    ///     The kick out over a kick-out, but in its last beat, where the drums may land early, a rule, and the rest of the
    ///     groove playing on into the downbeat, a calibration: a timekeeper or a snare striking in nearly every span
    ///     (measured over 32: 100%).
    /// </summary>
    [Test]
    public async Task AKickOut_LeavesTheKickOut_TheRestOfTheGroovePlayingOn()
    {
        var (kicks, others) = (DrumGroups.Kick.Tracks.ToHashSet(), DrumGroups.Timekeepers.Tracks.Concat(DrumGroups.Snare.Tracks).ToHashSet());
        var (spans, playing) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.With("techno", GenreChoices.KickOut, ("lines", 1))))))
        foreach (var (from, to) in (ImmutableArray<(double From, double To)>)song.Trace.Single(x => x.Point == TracePoints.KickOuts).Value!)
        {
            spans++;
            await Assert.That(song.Song.Notes!.Where(x => kicks.Contains(x.Key)).SelectMany(x => x.Value).Any(x => x.IsWithin(from, to - 1))).IsFalse().Because($"seed {song.Seed} at {from}-{to}");
            playing += song.Song.Notes!.Where(x => others.Contains(x.Key)).SelectMany(x => x.Value).Any(x => x.IsWithin(from, to)) ? 1 : 0;
        }

        Console.WriteLine($"{spans} kick-outs, the groove playing on in {playing}");
        // seen 293 of 293 and 295 of 295 over 64 at offsets 0 and a million
        await Assert.That(playing / (double)spans).IsGreaterThan(0.8);
    }

    /// <summary>A line's fill traced as a kick-out only where its kick was taken out: as many kick-outs decided as played, each at its span.</summary>
    [Test]
    public async Task AKickOutTraced_IsAKickOutPlayed()
    {
        var spans = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.With("techno", GenreChoices.KickOut, ("lines", 1))))))
        {
            var kickOuts = (ImmutableArray<(double From, double To)>)song.Trace.Single(x => x.Point == TracePoints.KickOuts).Value!;
            var traced = song.Trace.Count(x => x.Point == TracePoints.FillDecision && ((FillDecision)x.Value!).Treatment == GrooveTreatment.KickOut);
            spans += kickOuts.Length;
            await Assert.That(traced).IsEqualTo(kickOuts.Length).Because($"seed {song.Seed}");
        }

        await Assert.That(spans).IsGreaterThan(20);
    }

    /// <summary>A bass soloing plays its line on through a kick-out, the groove's low end dropping under it, not its solo.</summary>
    [Test]
    public async Task AKickOut_LeavesABassSolo_AsItIs()
    {
        var genre = GenrePresets.With("techno", GenreChoices.KickOut, ("lines", 1));
        genre = genre with
        {
            Choices = genre.Choices.SetItem(GenreChoices.Soloists.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add(GenreChoices.Name(nameof(TrackRole.Bass)), new(1, 1, 1)))
                .SetItem(GenreChoices.Solos.Name, genre.Choices[GenreChoices.Solos.Name].SetItem("sections", new(0.5, 0.5, 0.5)))
        };
        var (spans, sounding) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 128), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var kickOuts = (ImmutableArray<(double From, double To)>)song.Trace.Single(x => x.Point == TracePoints.KickOuts).Value!;
            var solo = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key].Role == TrackRole.Bass).SelectMany(x => x.Value)
                .Where(x => x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 1).ToArray();
            foreach (var (index, plan) in song.Solos.Where(x => x.Value.Soloists.Contains(TrackRole.Bass)))
            foreach (var (from, to) in kickOuts.Where(x => song.Map.Sections[index].Start < x.To - 1e-9 && song.Map.Sections[index].End > x.From + 1e-9))
            {
                spans++;
                sounding += solo.Any(x => x.Position < to - 1e-9 && x.Position + x.Value.Duration > from + 1e-9) ? 1 : 0;
            }
        }

        Console.WriteLine($"{spans} kick-outs in a bass solo, the solo sounding in {sounding}");
        await Assert.That(spans).IsGreaterThan(3);
        // a solo breathing at its phrase's end where a kick-out falls (seen 60% to 66% of 128 songs at offsets 0, a million
        // and two of December 2026's; 48% of 64 at one of them)
        await Assert.That(sounding).IsGreaterThan(spans / 2);
    }

    /// <summary>
    ///     A drop's kick-out spans its build (<see cref="FormLayers.BuildOf" />), the bar before the drop with it: no kick nor
    ///     bass struck in it, the roll and the risers over no low end, and the drop's downbeat bringing the kick back, in
    ///     drawn songs and at the plain end.
    /// </summary>
    [Test]
    public async Task ADropsKickOut_TakesTheKickAndTheBassOutOverItsBuild_UntilTheDropsDownbeat()
    {
        var genre = GenrePresets.With("trance", GenreChoices.KickOut, ("drops", 1));
        var (drops, builds) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed / 2, new SongOverrides(Genre: genre, Base: seed % 2 == 0 ? null : 0))))
        {
            var kickOuts = (ImmutableArray<(double From, double To)>)song.Trace.Single(x => x.Point == TracePoints.KickOuts).Value!;
            var kicks = song.Song.Notes!.Where(x => DrumGroups.Kick.Tracks.Contains(x.Key)).SelectMany(x => x.Value).ToArray();
            // but a riser, which a song without a pad or chords plays on the bass's track, and a bass solo, whose line goes on
            var soloing = song.Solos.Where(x => x.Value.Soloists.Contains(TrackRole.Bass)).Select(x => song.Map.Sections[x.Key]).ToArray();
            var bass = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key].Role == TrackRole.Bass).SelectMany(x => x.Value).Where(x => !Risers.IsRiser(x.Value.State)).ToArray();
            foreach (var drop in song.Trace.Where(x => x.Point is TracePoints.Drop or TracePoints.FilteredDrop).Select(x => (double)x.Value!))
            {
                drops++;
                if (kickOuts.Where(x => Math.Abs(x.To - drop) < 1e-6).ToArray() is not [var (from, to)])
                    continue;
                builds++;
                var because = $"seed {song.Seed}, the drop at {drop}, kicked out from {from}";
                var (build, _) = FormLayers.BuildOf(song.Map, drop, song.Map.Sections.First(x => Math.Abs(x.End - drop) < 1e-6).Meter.BarDuration);
                await Assert.That(from).IsEqualTo(build).Within(1e-6).Because(because);
                await Assert.That(kicks.Any(x => x.IsWithin(from, to))).IsFalse().Because(because);
                if (!soloing.Any(s => s.Start < to - 1e-9 && s.End > from + 1e-9))
                    await Assert.That(bass.Any(x => x.Position < to - 1e-9 && x.Position + x.Value.Duration > from + 1e-9)).IsFalse().Because(because);
                await Assert.That(kicks.Any(x => Math.Abs(x.Position - drop) < 1e-6)).IsTrue().Because(because);
            }
        }

        // every drop whose build the kick plays, a breakdown's build without the drums left as it is (seen 116 of 137)
        Console.WriteLine($"{builds} of {drops} drops kicked out over their builds");
        await Assert.That(builds).IsGreaterThan(drops / 2);
    }

    /// <summary>
    ///     Each drop's build as the kick plays it: whether the kick struck in its bars before the last, whether its last bar,
    ///     the roll's 32nds, has none, and whether the drop's downbeat strikes it.
    /// </summary>
    private static IEnumerable<(double Drop, bool Kicked, bool LastBarOut, bool Downbeat)> Builds(CorpusSong song)
    {
        var kicks = song.Song.Notes!.Where(x => DrumGroups.Kick.Tracks.Contains(x.Key)).SelectMany(x => x.Value).ToArray();
        foreach (var drop in song.Trace.Where(x => x.Point is TracePoints.Drop or TracePoints.FilteredDrop).Select(x => (double)x.Value!))
        {
            var bars = FormLayers.RollBars(song.Map, drop - song.Map.BarBefore(drop));
            if (bars.IsEmpty)
                continue;
            yield return (drop, kicks.Any(x => x.IsWithin(bars[0].Start, bars[^1].Start)), !kicks.Any(x => x.IsWithin(bars[^1].Start, bars[^1].End)),
                kicks.Any(x => Math.Abs(x.Position - drop) < 1e-6));
        }
    }

    /// <summary>The share of drops whose last build bar has no kick, of a dance genre's, drawn and at the plain end.</summary>
    [Test]
    [Explicit]
    public async Task ReportBuildsWithoutTheKick()
    {
        foreach (var genre in new[] { "trance", "psytrance", "electronic", "techno", "dnb", "trap" })
        foreach (var plain in new[] { false, true })
        {
            var builds = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Builds(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre), Base: plain ? 0 : null))).ToArray())
                .SelectMany(x => x).ToArray();
            var kicked = builds.Where(x => x.Kicked).ToArray();
            Console.WriteLine($"{genre}{(plain ? " at the plain end" : "")}: {builds.Length} drops, the last build bar without the kick in {builds.Count(x => x.LastBarOut)} "
                              + $"({builds.Count(x => x.LastBarOut) / (double)Math.Max(1, builds.Length):P0}); of {kicked.Length} whose kick played the build's earlier bars, {kicked.Count(x => x.LastBarOut)} without it in its last; "
                              + $"the drop's downbeat on the kick in {builds.Count(x => x.Downbeat)}");
        }

        await Task.CompletedTask;
    }
}

using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Events;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

public sealed class SoloTest
{
    /// <summary>
    ///     The chord's own notes at a solo's note, as the chords part plays its shape there, a sus or power chord's without
    ///     the third; the triad's of the note's chord where the band carries no shape.
    /// </summary>
    private static HashSet<int> ChordTones(CorpusSong song, double position, Rmg.Core.Events.StateMap state)
    {
        var band = song.Song.Notes!.GetValueOrDefault(song.Track(TrackRole.Chords))?.LastOrDefault(x => x.Position <= position + 1e-9);
        if (band is { Value: { } chordNote } && !chordNote.State.GetStateValue(Rmg.Core.Events.StateKinds.ChordNotePitchOffsets).IsDefaultOrEmpty
            && chordNote.State.GetStateValue(Rmg.Core.Events.StateKinds.ChordChange) == state.GetStateValue(Rmg.Core.Events.StateKinds.ChordChange))
            return [..Realizer.GetChordNotes(chordNote.State).Classes];
        var (_, _, chord) = Realizer.GetChord(state);
        return [..new[] { 0, 2, 4 }.Select(x => chord.GetPitch(x).Mod(12))];
    }

    private static readonly TrackRole[] Band = [TrackRole.Melody, TrackRole.Chords, TrackRole.Bass, TrackRole.Riff, TrackRole.Drum];

    [Test]
    public async Task ThePlainestSongs_HaveNoSolo_AndTheWildestOneAsLikelyAsNot()
    {
        var context = new GenerationContext(1);
        var plain = Unconventionality.Generate(0, _ => context);
        var wild = Unconventionality.Generate(1, _ => context);

        await Assert.That(Enumerable.Range(0, 1000).All(_ => Solos.DrawWhole(context, 1, SectionRole.Free, plain, Band, Genre.None).Solo is null)).IsTrue();
        var solos = Enumerable.Range(0, 4000).Count(_ => Solos.DrawWhole(context, 1, SectionRole.Free, wild, Band, Genre.None).Solo is not null) / 4000.0;
        await Assert.That(solos).IsEqualTo(0.5).Within(0.03);
        // and never the song's first section
        await Assert.That(Enumerable.Range(0, 1000).All(_ => Solos.DrawWhole(context, 0, SectionRole.Free, wild, Band, Genre.None).Solo is null)).IsTrue();
    }

    /// <summary>A pitched solo never trading with the drums at the melody facet's plain end, as often as Trade has it at the wild; the songs' own never twinned.</summary>
    [Test]
    public async Task APitchedSolo_TradesOnlyAwayFromThePlainEnd_AndTheSongsNeverTwin()
    {
        var context = new GenerationContext(3);
        var solo = new SoloPlan([TrackRole.Solo], SoloMode.Trading, 0, true, 0, false);
        TrackRole[] parts = [..Band, TrackRole.Solo, TrackRole.Riff];
        await Assert.That(Enumerable.Range(0, 1000).All(_ => Solos.Traded(solo, Solos.DrawTrade(context, 0, Genre.None), parts) == solo)).IsTrue();
        await Assert.That(Enumerable.Range(0, 1000).All(_ => Solos.DrawTwin(context, 0, Genre.None) is (false, _) && Solos.DrawTwin(context, 1, Genre.None) is (false, _))).IsTrue();
        var trades = Enumerable.Range(0, 4000).Count(_ => Solos.Traded(solo, Solos.DrawTrade(context, 1, Genre.None), parts)!.TradesWithDrums) / 4000.0;
        await Assert.That(trades).IsEqualTo(Solos.Trade.Wild).Within(0.03);
    }

    [Test]
    public async Task ABridge_SolosTheOftenest_AndAPreChorus_TheLeast()
    {
        var context = new GenerationContext(2);
        var middling = Unconventionality.Generate(0.5, _ => context);
        double Rate(SectionRole role) => Enumerable.Range(0, 8000).Count(_ => Solos.DrawWhole(context, 1, role, middling, Band, Genre.None).Solo is not null) / 8000.0;

        var (bridge, verse, chorus, preChorus) = (Rate(SectionRole.Bridge), Rate(SectionRole.Verse), Rate(SectionRole.Chorus), Rate(SectionRole.PreChorus));
        await Assert.That(bridge).IsGreaterThan(verse);
        await Assert.That(verse).IsGreaterThan(chorus);
        await Assert.That(chorus).IsGreaterThan(preChorus);
    }

    [Test]
    public async Task ASolo_IsPlayedByItsSoloists_TheMelodyResting_AndADrumSolo_ByTheDrumsAlone()
    {
        var (checkedSolos, drumSolos) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Form, 1))))))
        foreach (var (index, solo) in song.Solos)
        {
            // a melody with no notes there leaves nothing to solo on
            if (song.Trace.Any(x => x.Point == TracePoints.SoloLine && ((int Index, int Notes))x.Value! is { } line && line.Index == index && line.Notes == 0))
                continue;

            var span = song.Map.Sections[index];
            int Notes(TrackRole role) => song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key].Role == role)
                .Sum(x => x.Value.Count(n => n.Position >= span.Start - 1e-9 && n.Position < span.LastBar));
            if (solo.IsDrumSolo)
            {
                // the band resting, or striking its hits alone, its lines resting (DrumSoloTest)
                foreach (var part in Enum.GetValues<TrackRole>().Where(x => x != TrackRole.Drum && (solo.HitEvery == 0 || x.Sings())))
                    await Assert.That(Notes(part)).IsEqualTo(0).Because($"seed {song.Seed}, {part} in a drum solo");
                drumSolos++;
            }
            else
            {
                if (!solo.Soloists.Contains(TrackRole.Melody))
                    await Assert.That(Notes(TrackRole.Melody)).IsEqualTo(0).Because($"seed {song.Seed}, the melody in a solo");
                await Assert.That(solo.Soloists.Sum(Notes)).IsGreaterThan(0).Because($"seed {song.Seed}, the soloists");
            }

            checkedSolos++;
        }

        await Assert.That(checkedSolos).IsGreaterThan(10);
        await Assert.That(drumSolos).IsGreaterThan(0);
    }

    private static SongOverrides Facets(double form, double melody) =>
        new(Facets: TestCorpus.FacetsOf((Facet.Form, form), (Facet.Melody, melody)));

    /// <summary>Every pitched solo's segments, as the trace records them: whether it is its own, and each segment's start, end, intensity and gesture.</summary>
    private static (int Index, bool IsOwn, (double Start, double End, double Intensity, SoloGesture Gesture)[] Segments)[] Gestures(CorpusSong song) =>
    [
        ..Plans(song).Select(x => (x.Index, x.IsOwn, x.Plan.Select(g => (g.Start, g.End, g.Intensity, g.Gesture)).ToArray()))
    ];

    /// <summary>
    ///     A ghosting soloist's ghosts, its muted notes, only in its licks, over 32 Funk songs, whose soloists ghost: the
    ///     test prints how many ghosts it met, and asserts some.
    /// </summary>
    [Test]
    public async Task ASoloistsGhosts_AreInItsLicksAlone()
    {
        var ghosts = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre("funk")))))
        foreach (var (index, _, plan) in Plans(song))
        {
            var solo = song.Solos[index];
            if (solo.Soloists.Length > 1 || solo.Soloists[0] == TrackRole.Drum)
                continue;
            var span = song.Map.Sections[index];
            var notes = song.Song.Notes![song.Track(solo.Soloists[0])].Where(x => x.IsWithin(span.Start, span.End) && x.Value.State.GetStateValue(CompositionStateKinds.PalmMute) > 0
                                                                                  && (solo.Soloists[0] == TrackRole.Solo || x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) != 0));
            foreach (var note in notes)
            {
                ghosts++;
                await Assert.That(plan.Any(x => x.Gesture == SoloGesture.Lick && note.Position >= x.Start - 1e-9 && note.Position < x.End - 1e-9)).IsTrue().Because($"seed {song.Seed} at {note.Position}");
            }
        }

        Console.WriteLine($"{ghosts} ghosts");
        await Assert.That(ghosts).IsGreaterThan(0);
    }

    /// <summary>Every pitched solo's plan, as the trace records it, and whether it is its own.</summary>
    private static (int Index, bool IsOwn, SoloLines.Segment[] Plan)[] Plans(CorpusSong song) =>
        [..song.Trace.Where(x => x.Point == TracePoints.SoloGestures).Select(x => ((int, bool, SoloLines.Segment[]))x.Value!)];

    /// <summary>
    ///     A solo's phrases, each its first segment, and whether it comes in on a pickup, before its bar, where a late
    ///     phrase's first is the rest before it, on its bar.
    /// </summary>
    private static (SoloLines.Segment First, SoloLines.Segment? Before, bool Picks)[] Openings(CorpusSong song) =>
    [
        ..Plans(song).SelectMany(x =>
        {
            var (span, plan) = (song.Map.Sections[x.Index], x.Plan);
            return plan.Select((s, i) => (s, i)).Where(y => y.i == 0 || y.s.Phrase != plan[y.i - 1].Phrase)
                .Select(y => (y.s, y.i > 0 ? plan[y.i - 1] : null, Math.Abs(Math.IEEERemainder(y.s.Start - span.Start, span.Meter.BarDuration)) > 1e-6));
        })
    ];

    /// <summary>
    ///     A phrase coming in on a pickup comes out of the rest the phrase before leaves, half a beat of it left at least, or
    ///     out of its release, cut short to a beat at least, so that it never sounds over the last phrase's notes; and the
    ///     Blues' phrases come in on one oftener than with none, the same songs (seen 21% of 64 songs' phrases against none).
    /// </summary>
    [Test]
    public async Task APickup_ComesOutOfTheRestBefore_AndTheBluesPlaysMore()
    {
        double Share(Genre genre)
        {
            var openings = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Openings(TestCorpus.Get(seed, new SongOverrides(Genre: genre)))).SelectMany(x => x).ToArray();
            return openings.Count(x => x.Picks) / (double)Math.Max(1, openings.Length);
        }

        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("blues")))))
        foreach (var (first, before, _) in Openings(song).Where(x => x.Picks))
            await Assert.That(before is { } last && Math.Abs(last.End - first.Start) < 1e-9
                              && (last.Gesture == SoloGesture.Pause && last.End - last.Start >= 0.5 - 1e-9 || last.IsRelease && last.End - last.Start >= 1 - 1e-9)).IsTrue()
                .Because($"seed {song.Seed} at {first.Start}");

        var (blues, none) = (Share(GenrePresets.Genre("blues")), Share(GenrePresets.With("blues", GenreChoices.SoloStyle, ("pickups", 0))));
        Console.WriteLine($"  the Blues' phrases on a pickup: {blues:P0}, {none:P0} with none");
        await Assert.That(none).IsEqualTo(0);
        await Assert.That(blues).IsGreaterThan(0.05);
    }

    /// <summary>Blues songs whose soloists all leave space, or none does.</summary>
    private static Genre Spaced(double space) => GenrePresets.With("blues", GenreChoices.SoloStyle, ("pickups", 0.5), ("space", space));

    /// <summary>
    ///     A solo's notes, its first soloist's, whose plan the trace records, in each of its solos of its own, with the
    ///     solo's place and span, the soloist's vocabulary played; in a trade the first's turns alone, as the others play
    ///     lines of their own plans; a solo on the melody plays the tune whole instead.
    /// </summary>
    private static IEnumerable<(int Index, SectionSpan Span, TimelineItem<RealizedNote>[] Notes, SoloLines.Segment[] Plan)> SolosNotes(CorpusSong song) =>
        Plans(song).Where(x => x.IsOwn).Select(x => (x.Index, Span: song.Map.Sections[x.Index], Solo: song.Solos[x.Index], x.Plan))
            .Select(x => (x.Index, x.Span, song.Song.Notes!.GetValueOrDefault(song.Song.Track(x.Solo.Soloists[0]))?
                .Where(n => n.Position >= x.Span.Start - 1e-9 && n.Position < x.Span.End - 1e-9 && (x.Solo.Mode != SoloMode.Trading || x.Solo.TurnAt(x.Span, n.Position) == 0)).ToArray() ?? [], x.Plan));

    /// <summary>
    ///     A spacious soloist rests each line's last bar, the band's, but for a pickup into the next line, and plays no run
    ///     longer than a beat but a pickup.
    /// </summary>
    [Test]
    public async Task ASpaciousSoloist_RestsEachLinesLastBar_AndRunsABeatAtMost()
    {
        var lines = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Spaced(1)))))
        foreach (var (_, span, notes, plan) in SolosNotes(song).Where(x => x.Span.Meter.PhraseBars % 4 == 0 && x.Span.Cut == 0))
        {
            var bar = span.Meter.BarDuration;
            for (var line = span.Start; line + 4 * bar <= span.End + 1e-9; line += 4 * bar)
            {
                lines++;
                var rest = notes.Where(x => x.Position >= line + 3 * bar - 1e-9 && x.Position < line + 4 * bar - 1.5 - 1e-9).ToArray();
                await Assert.That(rest).IsEmpty().Because($"seed {song.Seed}, the line at {line}");
            }

            foreach (var run in plan.Where(x => x.Gesture == SoloGesture.Run && x.End - x.Start > 1 + 1e-9))
                await Assert.That(Math.Abs(Math.IEEERemainder(run.End - span.Start, bar)) < 1e-6 && run.End - run.Start <= 1.5 + 1e-9).IsTrue().Because($"seed {song.Seed}, a run at {run.Start}");
        }

        await Assert.That(lines).IsGreaterThan(20);
    }

    /// <summary>
    ///     How a spacious soloist plays against one that is not, the same Blues songs: the share of its solos' time silent,
    ///     its notes a bar, how long they last, and the share of its runs a beat or shorter.
    /// </summary>
    [Test]
    [Explicit]
    public async Task SoloSpaceReport()
    {
        foreach (var space in new[] { 0.0, 1.0 })
        {
            var solos = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => SolosNotes(TestCorpus.Get(seed, new SongOverrides(Genre: Spaced(space)))).ToArray()).SelectMany(x => x).ToArray();
            double Silent((int Index, SectionSpan Span, TimelineItem<RealizedNote>[] Notes, SoloLines.Segment[] Plan) solo)
            {
                var sounding = 0.0;
                var reach = solo.Span.Start;
                foreach (var note in solo.Notes.OrderBy(x => x.Position))
                {
                    var (from, to) = (Math.Max(reach, note.Position), Math.Min(solo.Span.End, note.Position + note.Value.Duration));
                    sounding += Math.Max(0, to - from);
                    reach = Math.Max(reach, to);
                }

                return 1 - sounding / solo.Span.Duration;
            }

            var runs = solos.SelectMany(x => x.Plan).Where(x => x.Gesture == SoloGesture.Run).ToArray();
            Console.WriteLine($"  {(space > 0 ? "spacious" : "not spacious")}: {solos.Length} solos, silent {solos.Average(Silent):P0}, notes a bar {solos.Sum(x => x.Notes.Length) / solos.Sum(x => x.Span.Duration / x.Span.Meter.BarDuration):F1}, " +
                              $"a note {solos.SelectMany(x => x.Notes).Average(x => x.Value.Duration):F2} beats, runs a beat or shorter {runs.Count(x => x.End - x.Start <= 1 + 1e-9) / (double)Math.Max(1, runs.Length):P0}");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     A restated motif plays displaced now and then, later by an 8th or a beat, the solo silent before it there but for a
    ///     grace a moment before its first note (<see cref="Ornaments" />); and some
    ///     restatements are displaced, not every one (seen 113 of 369, of 64 wild songs).
    /// </summary>
    [Test]
    public async Task ARestatedMotif_IsDisplacedNowAndThen_SilentBeforeIt()
    {
        var (restated, displaced) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, Facets(1, 1))))
        {
            foreach (var (start, shift) in song.Trace.Where(x => x.Point == TracePoints.SoloMotif).Select(x => ((double Start, double Shift))x.Value!))
            {
                restated++;
                if (shift <= 0)
                    continue;
                displaced++;
                // the first soloist's notes of the solo, whose line the trace is of
                var (index, solo) = song.Solos.First(x => song.Map.Sections[x.Key].IsWithin(start));
                var notes = song.Song.Notes!.GetValueOrDefault(song.Track(solo.Soloists[0]))?
                    .Where(x => song.Map.Sections[index].IsWithin(x.Position) && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) != 0).ToArray() ?? [];
                await Assert.That(shift is 0.5 or 1).IsTrue();
                await Assert.That(notes.Any(x => x.Position >= start - 1e-9 && x.Position < start + shift - 0.25 - 1e-9)).IsFalse().Because($"seed {song.Seed} at {start}");
            }
        }

        Console.WriteLine($"  of {restated} motifs restated, {displaced} displaced");
        await Assert.That(displaced).IsGreaterThan(0);
        await Assert.That(displaced).IsLessThan(restated);
    }

    /// <summary>
    ///     A solo of two choruses or more, its pattern's repeats of eight bars or longer, by chorus: the intensity at each
    ///     chorus's start, its first quarter, and its highest; and the same of the whole.
    /// </summary>
    private static (double Start, double Peak)[][] Choruses(IEnumerable<CorpusSong> songs) =>
    [
        ..songs.SelectMany(song => Plans(song).Select(x => (Span: song.Map.Sections[x.Index], x.Plan)))
            .Where(x => x.Span.Meter.PatternBarCount >= 8 && x.Span.Duration >= 2 * x.Span.Meter.PatternDuration - 1e-9)
            .Select(x => Enumerable.Range(0, (int)(x.Span.Duration / x.Span.Meter.PatternDuration + 1e-9)).Select(k =>
            {
                var (from, length) = (x.Span.Start + k * x.Span.Meter.PatternDuration, x.Span.Meter.PatternDuration);
                var chorus = x.Plan.Where(s => s.Start >= from - 1e-9 && s.Start < from + length - 1e-9 && s.Gesture != SoloGesture.Pause).ToArray();
                return (chorus.Where(s => s.Start < from + length / 4).Select(s => s.Intensity).DefaultIfEmpty().Average(), chorus.Select(s => s.Intensity).DefaultIfEmpty().Max());
            }).ToArray())
    ];

    /// <summary>
    ///     A solo of two choruses builds in each: its second starts back down, well under where its first peaked, and peaks
    ///     at least as high (seen in Jazz: starting at 0.32 against a first peak of 0.84, peaking at 0.87).
    /// </summary>
    [Test]
    public async Task ASoloOfTwoChoruses_BuildsInEach()
    {
        var solos = Choruses(TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("jazz"))))).Where(x => x.Length >= 2).ToArray();
        var (start, firstPeak, secondPeak) = (solos.Average(x => x[1].Start), solos.Average(x => x[0].Peak), solos.Average(x => x[1].Peak));
        Console.WriteLine($"{solos.Length} solos of two choruses: the second starting at {start:F2}, the first peaking at {firstPeak:F2}, the second at {secondPeak:F2}");
        await Assert.That(solos.Length).IsGreaterThan(20);
        await Assert.That(start).IsLessThan(firstPeak - 0.2);
        // against the mechanism breaking, the second's peak a little lower or higher with the songs
        await Assert.That(secondPeak).IsGreaterThan(firstPeak - 0.1);
    }

    /// <summary>How a long solo's intensity goes chorus by chorus, Jazz's, whose solos play two choruses the oftenest.</summary>
    [Test]
    [Explicit]
    public async Task WaveReport()
    {
        var solos = Choruses(TestCorpus.InParallel(Enumerable.Range(0, 128), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("jazz")))));
        foreach (var k in Enumerable.Range(0, 3))
        {
            var at = solos.Where(x => x.Length > k).Select(x => x[k]).ToArray();
            Console.WriteLine($"  chorus {k + 1} of {at.Length} solos: starting at {at.Average(x => x.Start):F2}, peaking at {at.Average(x => x.Peak):F2}");
        }

        await Task.CompletedTask;
    }

    /// <summary>Funk songs whose soloists riff on the band's rhythm, or never.</summary>
    private static Genre Riffing(double rhythm) => GenrePresets.With("funk", GenreChoices.SoloStyle, ("pickups", 0.3), ("space", 0.1), ("rhythm", rhythm));

    /// <summary>
    ///     A soloist riffing on the band's rhythm strikes its notes on the band's own onsets there, the rhythm part's or the chords', short, a
    ///     moment either way as the parts' timing has them; and a Funk solo's notes fall on the band's onsets oftener than
    ///     with none riffing, the same songs (seen 54% against 44% of 64 songs).
    /// </summary>
    [Test]
    public async Task ARiff_StrikesTheBandsOnsets()
    {
        var offTheBand = new List<string>();
        double Share(Genre genre, bool rule)
        {
            var (notes, on) = (0, 0);
            foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
            {
                foreach (var (index, span, solo, plan) in SolosNotes(song))
                {
                    // the band's onsets in the solo, as the solo reads them: the rhythm part's where it plays there, the chords'
                    // where it does not, a part among the soloists none of the band's, its comping in another's turn neither
                    var soloists = song.Solos[index].Soloists;
                    double[] Onsets(TrackRole role) => soloists.Contains(role) ? [] : song.Song.Notes!.GetValueOrDefault(song.Track(role))?
                        .Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.End - 1e-9 && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0)
                        .Select(x => x.Position).ToArray() ?? [];
                    var rhythm = Onsets(TrackRole.Rhythm);
                    var chords = rhythm.Length > 0 ? rhythm : Onsets(TrackRole.Chords);
                    foreach (var note in solo)
                    {
                        notes++;
                        var struck = chords.Any(x => Math.Abs(x - note.Position) < 0.05);
                        on += struck ? 1 : 0;
                        if (rule && !struck && plan.Any(x => x.Gesture == SoloGesture.Rhythm && note.Position >= x.Start - 1e-9 && note.Position < x.End - 1e-9) && chords.Length > 0)
                            offTheBand.Add($"seed {song.Seed} at {note.Position}");
                    }
                }
            }

            return on / (double)Math.Max(1, notes);
        }

        var (riffing, none) = (Share(Riffing(1), true), Share(Riffing(0), false));
        Console.WriteLine($"  Funk's solo notes on the band's onsets: {riffing:P0} riffing, {none:P0} not");
        await Assert.That(offTheBand).IsEmpty();
        await Assert.That(riffing).IsGreaterThan(none);
    }

    /// <summary>
    ///     How a solo's climax is played, Rock's, Metal's and the Blues': of the phrase holding its highest note, the share
    ///     of its gestures each, whether that note is the phrase's release, and whether it is bent and shakes a vibrato.
    /// </summary>
    [Test]
    [Explicit]
    public async Task ClimaxDevicesReport()
    {
        foreach (var genre in new[] { "rock", "metal", "blues" })
        {
            var (solos, released, bent, shaken) = (0, 0, 0, 0);
            var gestures = new Dictionary<SoloGesture, double>();
            foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre)))))
            foreach (var (_, _, notes, plan) in SolosNotes(song).Where(x => x.Notes.Length > 0))
            {
                var top = notes.MaxBy(x => x.Value.Pitches.Max());
                var at = plan.FirstOrDefault(x => top.Position >= x.Start - 1e-9 && top.Position < x.End - 1e-9);
                if (at is null)
                    continue;
                solos++;
                foreach (var segment in plan.Where(x => x.Phrase == at.Phrase))
                    gestures[segment.Gesture] = gestures.GetValueOrDefault(segment.Gesture) + (segment.End - segment.Start);
                released += at.IsRelease ? 1 : 0;
                bent += top.Value.State.GetStateValue(CompositionStateKinds.Bend) != 0 ? 1 : 0;
                shaken += top.Value.State.GetStateValue(CompositionStateKinds.Vibrato) > 0 || top.Value.State.GetStateValue(CompositionStateKinds.WideVibrato) > 0 ? 1 : 0;
            }

            var total = gestures.Values.Sum();
            Console.WriteLine($"  {genre}: {solos} solos; the climax's phrase {string.Join(", ", gestures.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / total:P0}"))}; " +
                              $"its top note the release {released / (double)Math.Max(1, solos):P0}, bent {bent / (double)Math.Max(1, solos):P0}, shaken {shaken / (double)Math.Max(1, solos):P0}");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     A solo's chromatic note, its scale's step altered, approaches the next on the beat a semitone from it, in whatever
    ///     octave the line's register puts that note, played off its bar's pulses itself; Jazz's solos play them and Celtic's, which
    ///     keep to their mode, never (seen 2.1% and 1.9% of Jazz's solo notes at offsets 0 and a million).
    /// </summary>
    [Test]
    public async Task AChromaticNote_ApproachesTheNextOnTheBeat_JazzsAndNeverCeltics()
    {
        (int Notes, double Share) Share(string genre, bool rule)
        {
            var (notes, chromatic) = (0, 0);
            foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre)))))
            foreach (var (_, span, solo, _) in SolosNotes(song))
            for (var i = 0; i < solo.Length; i++)
            {
                notes++;
                if (solo[i].Value.State.GetStateValue(StateKinds.Alteration) == 0 || solo[i].Value.State.GetStateValue(CompositionStateKinds.SoloIntensity) == 0)
                    continue;
                chromatic++;
                bool OnPulse(double at) => span.Meter.Pulses.Any(x => Math.Abs((at - span.Start).Mod(span.Meter.BarDuration) - x) < 1e-6);
                if (rule && (i + 1 >= solo.Length || (solo[i + 1].Value.Pitches[0] - solo[i].Value.Pitches[0]).Mod(12) is not (1 or 11) || OnPulse(solo[i].Position) || !OnPulse(solo[i + 1].Position)))
                    throw new InvalidOperationException($"{genre} seed {song.Seed} at {solo[i].Position}: a chromatic note approaching nothing on the beat");
            }

            return (notes, chromatic / (double)Math.Max(1, notes));
        }

        var (jazz, celtic) = (Share("jazz", true), Share("celtic", false));
        Console.WriteLine($"  chromatic notes of the solos: Jazz's {jazz.Share:P1} of {jazz.Notes}, Celtic's {celtic.Share:P1} of {celtic.Notes}");
        // seen 2.1% and 1.9% at offsets 0 and a million
        await Assert.That(jazz.Share).IsGreaterThan(0.005);
        // Celtic's own solos met, so that its none is of notes played
        await Assert.That(celtic.Notes).IsGreaterThan(0);
        await Assert.That(celtic.Share).IsEqualTo(0);
    }

    /// <summary>
    ///     A guitar solo leads high in the guitar's range whichever part plays it, a riff's tuned down raised by octaves
    ///     into it, as a guitarist solos up the neck, and never past the instrument's top by more than a solo reaches
    ///     (<see cref="Soloist.TopExtension" />), its top frets (measured: the riff part's solo notes'
    ///     median 47-52 before, about 71-75 since, the solo part's 64-65 before, about 70-71 since).
    /// </summary>
    [Test]
    [Arguments("metal")]
    [Arguments("thrash")]
    public async Task AGuitarSolo_LeadsHighInItsRange_WhicheverPartPlaysIt(string preset)
    {
        var pitches = new List<int>();
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre(preset)))))
        foreach (var (index, solo) in song.Solos.Where(x => !x.Value.IsDrumSolo))
        foreach (var role in solo.Soloists.Where(x => x != TrackRole.Drum))
        {
            var track = song.Track(role);
            var own = ((PitchInstrumentTrack)song.Song.TrackDefinitions[track]).InstrumentCode;
            var span = song.Map.Sections[index];
            foreach (var note in song.Song.Notes![track].Where(x => x.IsWithin(span.Start, span.End) && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) != 0))
            {
                var program = InstrumentsOverTime.ProgramOf(note.Value.State, own);
                if (!InstrumentTraits.IsGuitar(program))
                    continue;
                // the line's note, an accent's octave above it apart
                var pitch = note.Value.State.GetStateValue(CompositionStateKinds.Octave) > 0 ? note.Value.Pitches.Min() : note.Value.Pitches.Max();
                pitches.Add(pitch);
                await Assert.That(pitch).IsLessThanOrEqualTo(InstrumentRanges.Of(program).High + Soloist.TopExtension).Because($"seed {song.Seed}, {role} at {note.Position}");
            }
        }

        pitches.Sort();
        var median = pitches[pitches.Count / 2];
        Console.WriteLine($"  {preset}: {pitches.Count} guitar solo notes, median {median}");
        await Assert.That(pitches.Count).IsGreaterThan(500);
        await Assert.That(median).IsGreaterThanOrEqualTo(64);
    }

    /// <summary>Soloists trading take whole phrases in turn: no phrase of the line runs over a turn's end.</summary>
    [Test]
    public async Task TradingSoloists_TakeWholePhrases_NoneRunningOverItsTurn()
    {
        var trading = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, Facets(1, 1))))
        foreach (var (index, _, plan) in Plans(song))
        {
            if (song.Solos[index] is not { Mode: SoloMode.Trading, Soloists.Length: > 1 })
                continue;
            trading++;
            var span = song.Map.Sections[index];
            var turn = SoloPlan.TurnOf(span);
            int TurnOf(double position) => (int)Math.Floor((position - span.Start) / turn + 1e-9);
            foreach (var phrase in plan.GroupBy(x => x.Phrase))
                await Assert.That(TurnOf(phrase.Max(x => x.End) - 1e-6)).IsEqualTo(TurnOf(phrase.Min(x => x.Start))).Because($"seed {song.Seed}, phrase {phrase.Key}");
        }

        Console.WriteLine($"{trading} solos trading");
        await Assert.That(trading).IsGreaterThan(0);
    }

    /// <summary>A plain solo on the melody where an appearance before it sang the melody, and its own where none did; a wild one its own.</summary>
    [Test]
    public async Task APlainSolo_IsOnTheMelodySungBefore_AndAWildOne_ItsOwn()
    {
        var plain = TestCorpus.InParallel(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, Facets(1, 0)) is var song ? Gestures(song).Select(x => (x.IsOwn, Sung: Sung(song, x.Index))) : []).SelectMany(x => x).ToArray();
        var wild = TestCorpus.InParallel(Enumerable.Range(0, 32), seed => Gestures(TestCorpus.Get(seed, Facets(1, 1)))).SelectMany(x => x).ToArray();

        await Assert.That(plain.Count(x => x.Sung)).IsGreaterThan(0);
        await Assert.That(plain.All(x => x.IsOwn != x.Sung)).IsTrue();
        await Assert.That(wild.Length).IsGreaterThan(0);
        await Assert.That(wild.All(x => x.IsOwn)).IsTrue();
    }

    /// <summary>Whether an appearance before a song's appearance at a place sang its section's melody, playing no solo.</summary>
    private static bool Sung(CorpusSong song, int index) => SungBefore(song, index) is not null;

    /// <summary>The first appearance before a song's appearance at a place that sang its section's melody, playing no solo; none where none did.</summary>
    private static SectionSpan? SungBefore(CorpusSong song, int index) =>
        song.Map.Sections.Take(index).Where((x, j) => x.SectionId == song.Map.Sections[index].SectionId && !song.Solos.ContainsKey(j)
                                                      && song.Song.Notes!.GetValueOrDefault(song.Track(TrackRole.Melody))?.Any(n => n.IsWithin(x.Start, x.End)) == true).FirstOrDefault();

    /// <summary>
    ///     A break on the melody plays the tune whole: a lone soloist sounds every note of the melody it takes, at the note's
    ///     start, in the pitch it plays it at, louder than its fill between them; and the tune it takes is the one the
    ///     section's first appearance sang, its notes there at their places in the solo in their pitch classes, each moved with
    ///     the key from its place there to its place in the solo, a key changing at any pattern's start among them. Measured
    ///     over 64 Bluegrass songs: 61% of a break's notes the tune's; the tune at 0.78 as heard, the fill at 0.68; every
    ///     note sung first in the tune; with a key change at every pattern's start, 2,773 of its 4,939 notes moved by another
    ///     step than the sections' starts', 36 with the songs' own.
    /// </summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ABreakOnTheMelody_PlaysTheTuneWhole_OverItsFill(bool keyChangesInside)
    {
        var genre = keyChangesInside ? GenrePresets.With("bluegrass", GenreChoices.KeyChanges, ("patterns", 1)) : GenrePresets.Genre("bluegrass");
        var (moved, changed) = (0, 0);
        var (tuneVelocities, fillVelocities) = (new List<double>(), new List<double>());
        var (sungNotes, inTune) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var tunes = song.Trace.Where(x => x.Point == TracePoints.SoloTune).Select(x => ((double Position, int Pitch, double Held)[])x.Value!).ToArray();
            foreach (var (index, _, _) in Plans(song).Where(x => !x.IsOwn && song.Solos[x.Index].Soloists.Length == 1))
            {
                var span = song.Map.Sections[index];
                var tune = tunes.Single(x => x.Length > 0 && x[0].Position >= span.Start - 1e-9 && x[0].Position < span.End - 1e-9);
                var solo = song.Song.Notes![song.Track(song.Solos[index].Soloists[0])].Where(n => n.IsWithin(span.Start, span.End)).ToArray();
                foreach (var (position, pitch, _) in tune)
                    await Assert.That(solo.Any(n => Math.Abs(n.Position - position) < 1e-6 && n.Value.Pitches.Any(p => (p - pitch).Mod(12) == 0))).IsTrue().Because($"seed {song.Seed} at {position}");
                foreach (var note in solo)
                    (tune.Any(x => Math.Abs(x.Position - note.Position) < 1e-6) ? tuneVelocities : fillVelocities).Add(Rmg.Core.Rendering.Render.ToMidiVelocity(note.Value.Velocity));
                var sung = SungBefore(song, index)!;
                // moved with the key from its place where it was sung to its place in the break
                int Key(double at) => song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetEffectiveStateMapAt(at).GetStateValue(StateKinds.KeyOffset);
                foreach (var note in song.Song.Notes![song.Track(TrackRole.Melody)].Where(n => n.IsWithin(sung.Start, sung.End) && n.Position - sung.Start < span.Duration - 1e-9))
                {
                    var shift = Key(span.Start + note.Position - sung.Start) - Key(note.Position);
                    sungNotes++;
                    moved += shift != Key(span.Start) - Key(sung.Start) ? 1 : 0;
                    changed += shift != 0 ? 1 : 0;
                    inTune += tune.Any(x => Math.Abs(x.Position - span.Start - (note.Position - sung.Start)) < 1e-6 && (x.Pitch - note.Value.Pitches[0] - shift).Mod(12) == 0) ? 1 : 0;
                }
            }
        }

        Console.WriteLine($"  {tuneVelocities.Count} of {tuneVelocities.Count + fillVelocities.Count} notes of the breaks on the melody the tune's ({tuneVelocities.Count / (double)Math.Max(1, tuneVelocities.Count + fillVelocities.Count):P0}); " +
                          $"the tune at {tuneVelocities.DefaultIfEmpty().Average():F2}, the fill at {fillVelocities.DefaultIfEmpty().Average():F2}; {inTune} of {sungNotes} notes sung first in the tune ({inTune / (double)Math.Max(1, sungNotes):P0}); " +
                          $"{changed} in another key, {moved} by another step than the sections' starts'");
        await Assert.That(sungNotes).IsGreaterThan(0);
        if (keyChangesInside)
            await Assert.That(moved).IsGreaterThan(0);
        await Assert.That(inTune).IsEqualTo(sungNotes);
        await Assert.That(tuneVelocities.Count).IsGreaterThan(0);
        await Assert.That(fillVelocities.Count).IsGreaterThan(0);
        await Assert.That(tuneVelocities.Average()).IsGreaterThan(fillVelocities.Average());
    }

    /// <summary>
    ///     A solo on the melody that does not roll, every genre's but a bluegrass break's, plays the tune as it was sung: a
    ///     note at every one of the tune's places and none between them, its rests left to the band; Bluegrass's breaks roll.
    /// </summary>
    [Test]
    public async Task ASoloOnTheMelody_PlaysTheTuneAsSung_ButABluegrassBreakRolls()
    {
        int Solos(string genre, bool rolls)
        {
            var solos = 0;
            foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre)))))
            {
                var tunes = song.Trace.Where(x => x.Point == TracePoints.SoloTune).Select(x => ((double Position, int Pitch, double Held)[])x.Value!).ToArray();
                foreach (var (index, _, _) in Plans(song).Where(x => !x.IsOwn && song.Solos[x.Index].Soloists.Length == 1))
                {
                    var span = song.Map.Sections[index];
                    var tune = tunes.Single(x => x.Length > 0 && x[0].Position >= span.Start - 1e-9 && x[0].Position < span.End - 1e-9);
                    var solo = song.Song.Notes![song.Track(song.Solos[index].Soloists[0])].Where(n => n.IsWithin(span.Start, span.End)).ToArray();
                    if (song.Solos[index].Rolls != rolls)
                        throw new InvalidOperationException($"{genre} seed {song.Seed}, section {index}: a break rolling {song.Solos[index].Rolls}");
                    solos++;
                    if (!rolls)
                        foreach (var note in solo)
                            if (!tune.Any(x => Math.Abs(x.Position - note.Position) < 1e-6))
                                throw new InvalidOperationException($"{genre} seed {song.Seed} at {note.Position}: a note between the tune's");
                }
            }

            return solos;
        }

        var (rock, bluegrass) = (Solos("rock", false), Solos("bluegrass", true));
        Console.WriteLine($"  solos on the melody: Rock's {rock} as sung, Bluegrass's {bluegrass} rolling");
        await Assert.That(rock).IsGreaterThan(0);
        await Assert.That(bluegrass).IsGreaterThan(0);
    }

    [Test]
    public async Task ASolo_RunsWhereItIsIntense_AndAWildSoloistSwingsMore()
    {
        var plain = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Gestures(TestCorpus.Get(seed, Facets(1, 0)))).SelectMany(x => x).ToArray();
        var wild = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Gestures(TestCorpus.Get(seed, Facets(1, 1)))).SelectMany(x => x).ToArray();
        var segments = plain.Concat(wild).SelectMany(x => x.Segments).ToArray();
        double Runs(IEnumerable<(double, double, double, SoloGesture Gesture)> some) => some.Count(x => x.Gesture == SoloGesture.Run) / (double)Math.Max(1, some.Count());
        static double Swing((int, bool, (double, double, double Intensity, SoloGesture)[] Segments)[] solos) =>
            solos.SelectMany(x => x.Segments.Zip(x.Segments.Skip(1), (a, b) => Math.Abs(b.Intensity - a.Intensity))).Average();
        var (intense, calm) = (Runs(segments.Where(x => x.Intensity > 0.66)), Runs(segments.Where(x => x.Intensity < 0.33)));
        Console.WriteLine($"runs {intense:P0} of the intense segments, {calm:P0} of the calm; the intensity's swing {Swing(wild):F3} wild, {Swing(plain):F3} plain");

        // against the mechanism breaking (measured: runs 50% of the intense segments against 7% to 8% of the calm, the swing 0.239 to 0.244 wild against 0.139 to 0.140 plain, at offsets 0 and a million)
        await Assert.That(intense).IsGreaterThan(calm * 2);
        await Assert.That(Swing(wild)).IsGreaterThan(Swing(plain) * 1.5);
    }

    /// <summary>
    ///     Soloists trading, as a duel's do, each playing its own line in its own range: no soloist's run breaks by an
    ///     octave in its middle, stepping by a scale step the same way before and after a leap of ten semitones or more over a
    ///     step or two of its scale, as a line planned in another part's range and folded note by note into its own would.
    /// </summary>
    [Test]
    [Arguments("thrash")]
    [Arguments("metal")]
    public async Task TradingSoloists_PlayTheirOwnLines_NoRunBrokenByAnOctave(string preset)
    {
        var turns = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 256), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre(preset)))))
        foreach (var (index, solo) in song.Solos.Where(x => x.Value is { Mode: SoloMode.Trading, Soloists.Length: > 1, IsDrumSolo: false }))
        {
            var span = song.Map.Sections[index];
            foreach (var (soloist, place) in solo.Soloists.Select((x, i) => (x, i)).Where(x => x.x != TrackRole.Drum))
            {
                var notes = song.Song.Notes![song.Track(soloist)]
                    .Where(x => x.IsWithin(span.Start, span.End) && solo.TurnAt(span, x.Position) == place && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) != 0).ToArray();
                turns += notes.Length > 0 && place > 0 ? 1 : 0;
                // four quick notes in a row, a 16th apart or closer, over one chord
                for (var i = 0; i + 3 < notes.Length; i++)
                {
                    var run = notes[i..(i + 4)];
                    if (run[3].Position - run[0].Position > 0.75 + 1e-9 || run.Select(x => x.Value.State.GetStateValue(StateKinds.ChordChange)).Distinct().Count() > 1)
                        continue;
                    var steps = run.Zip(run.Skip(1), (a, b) => b.Value.Pitches[0] - a.Value.Pitches[0]).ToArray();
                    // a leap the line was not planned with, a step or two of its scale, as a figure played again from its
                    // anchor leaps back where its cell spans a seventh, as planned
                    int Planned(TimelineItem<RealizedNote> note) => note.Value.State.GetStateValue(StateKinds.ScaleStep) + Rmg.Core.Composition.Scales.StepCount * note.Value.State.GetStateValue(CompositionStateKinds.LineRaise);
                    var broken = Math.Abs(steps[0]) is 1 or 2 && Math.Abs(steps[2]) is 1 or 2 && Math.Sign(steps[0]) == Math.Sign(steps[2]) && Math.Abs(steps[1]) >= 10
                                 && Math.Abs(Planned(run[2]) - Planned(run[1])) <= 2;
                    await Assert.That(broken).IsFalse().Because($"seed {song.Seed}, {soloist} at {run[2].Position}");
                }
            }
        }

        // (7 to 41 later soloists' turns at offsets 0, a million and 958 million, Metal's the fewest)
        Console.WriteLine($"{preset}: {turns} later soloists' turns");
        await Assert.That(turns).IsGreaterThan(3);
    }

    [Test]
    public async Task ASolosScaleRun_StepsByTheScale_AndItsHeldNotes_AreTheChords()
    {
        int held = 0, onChord = 0, scaleRuns = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, Facets(1, 1))))
        foreach (var (index, _, segments) in Gestures(song))
        {
            // a solo of one soloist, all of whose line is its
            var solo = song.Solos[index];
            if (solo.Soloists.Length > 1)
                continue;

            var notes = song.Song.Notes!.Single(x => song.Song.TrackDefinitions[x.Key].Role == solo.Soloists[0]).Value;
            var cells = song.Trace.Where(x => x.Point == TracePoints.SoloCells).Select(x => ((double Start, SoloShape Shape, int[] Sizes, int Lead))x.Value!).ToDictionary(x => Math.Round(x.Start, 6));
            foreach (var (start, end, _, gesture) in segments)
            {
                var played = notes.Where(x => x.Position >= start - 1e-9 && x.Position < end - 1e-9).ToArray();
                // a run up or down the scale, a step of it at most three semitones, harmonic minor's augmented second, the
                // others leaping by their figures, or, where a walk longer than a burst plays its cells anchored, back against
                // its way by less than an octave as a cell starts again (SoloLines.WalkCells); but across a change of chord,
                // whose scale the run takes up from there, and into a chromatic approach, a note off the scale a semitone from
                // the next
                if (gesture == SoloGesture.Run && cells.TryGetValue(Math.Round(start, 6), out var run) && run.Shape == SoloShape.Scale && scaleRuns++ >= 0)
                {
                    // where each of the run's cells starts, among its notes, after the rest of a cell a run going on from the
                    // gesture before plays
                    var starts = run.Sizes.Select((_, k) => run.Lead + run.Sizes.Take(k).Sum()).ToHashSet();
                    for (var i = 1; i < played.Length; i++)
                    {
                        var (a, b) = (played[i - 1], played[i]);
                        // and not the note a run holds once its figure has played out (SoloLines.RepeatsAt)
                        if (a.Value.State.GetStateValue(StateKinds.ChordChange) != b.Value.State.GetStateValue(StateKinds.ChordChange) || b.Value.State.GetStateValue(StateKinds.Alteration) != 0
                            || b.Value.State.GetStateValue(StateKinds.HeldDuration) > 0)
                            continue;
                        var move = b.Value.Pitches[0] - a.Value.Pitches[0];
                        // the way the run goes into the move, from the last note before it of another pitch, the note
                        // before the segment where it goes on from one
                        var before = notes.LastOrDefault(x => x.Position < a.Position - 1e-9 && x.Value.Pitches[0] != a.Value.Pitches[0] && x.Position >= start - 2 - 1e-9);
                        var way = before.Value is { } previous ? Math.Sign(a.Value.Pitches[0] - previous.Pitches[0]) : 0;
                        // or a cell started again at the run's edge, its highest or lowest note, and turning back from it,
                        // as a run that fits no way plays in place, turned round at the range's end (SoloLines.Cells)
                        var turns = starts.Contains(i) && i + 1 < played.Length && Math.Sign(played[i + 1].Value.Pitches[0] - b.Value.Pitches[0]) == -Math.Sign(move)
                                    && b.Value.Pitches[0] == (move > 0 ? played.Max(x => x.Value.Pitches[0]) : played.Min(x => x.Value.Pitches[0]));
                        var restarts = (way != 0 && Math.Sign(move) == -way || turns) && Math.Abs(move) < 12;
                        // or into a note on a pulse over a chord that leaves out its third, a note the run is landed on from its
                        // third, the rest of the run moved with it (SoloLines.Land)
                        var landed = b.Value.State.GetStateValue(CompositionStateKinds.BeatRank) == 0 && BandSteps(song, b.Position) is { } band && LeavesOutItsThird(song, b.Position)
                                     && band.Contains(b.Value.State.GetStateValue(StateKinds.ScaleStep).Mod(Rmg.Core.Composition.Scales.StepCount));
                        // or a cell starting on its anchor, moved on to the chord's next note, as a figure of the scale anchored on
                        // the chord's moves (SoloLines.Cells), past a step of the scale where the chord leaves its third out
                        // (seed 39 at offset 20806000000, a run down cells of three over a chord of a root and a fifth)
                        var tones = ChordTones(song, b.Position, b.Value.State);
                        var (low, high) = (Math.Min(a.Value.Pitches[0], b.Value.Pitches[0]), Math.Max(a.Value.Pitches[0], b.Value.Pitches[0]));
                        var anchored = starts.Contains(i) && tones.Contains(b.Value.Pitches[0].Mod(12)) && !Enumerable.Range(low + 1, Math.Max(0, high - low - 1)).Any(x => tones.Contains(x.Mod(12)));
                        await Assert.That(Math.Abs(move) <= 3 || restarts || landed || anchored).IsTrue().Because($"seed {song.Seed} at {b.Position}");
                    }
                }
                if (gesture == SoloGesture.Held && played.Length > 0)
                {
                    held++;
                    var tones = ChordTones(song, played[0].Position, played[0].Value.State);
                    if (tones.Contains(played[0].Value.Pitches[0].Mod(12)))
                        onChord++;
                }
            }
        }

        // against the mechanism breaking (measured: 97% of 1275 to 1435 held gestures, at offsets 0 and a million)
        Console.WriteLine($"{scaleRuns} scale runs; {onChord} of {held} held gestures on a chord's note");
        await Assert.That(held).IsGreaterThan(0);
        await Assert.That(scaleRuns).IsGreaterThan(0);
        await Assert.That(onChord / (double)held).IsGreaterThan(0.9);
    }

    /// <summary>
    ///     The band's chord at a place, as the chords part strikes it there, a held chord through its inner line's steps
    ///     (<see cref="Realizer.BandAt" />): its root and its notes' pitch classes above it, and its steps above its root in an
    ///     octave; none where it strikes none.
    /// </summary>
    private static (int Root, HashSet<int> Above, HashSet<int> Steps)? BandChord(CorpusSong song, double position)
    {
        var stateMaps = song.Song.TrackEventStateTimelineMap;
        var chordsTrack = song.Track(TrackRole.Chords);
        if (Realizer.BandAt(stateMaps.TrackTimelineMap[chordsTrack], song.Song.TrackDefinitions[chordsTrack], stateMaps.CommonStateTimelineMap, song.Song.PlaceOf)(position) is not { } band)
            return null;
        var (chord, steps, classes) = Realizer.GetChordNotes(band);
        return (chord.Root, classes.Select(x => (x - chord.Root).Mod(12)).ToHashSet(), steps.Select(x => x.Mod(Rmg.Core.Composition.Scales.StepCount)).ToHashSet());
    }

    /// <summary>The band's chord's steps above its root in an octave at a place (<see cref="BandChord" />); none where it strikes none.</summary>
    private static HashSet<int>? BandSteps(CorpusSong song, double position) => BandChord(song, position)?.Steps;

    /// <summary>
    ///     Whether the band's chord at a place (<see cref="BandChord" />) leaves out its third and sounds its fourth or its second in
    ///     its place, a sus chord or a suspended one, not a power chord; not where it strikes none.
    /// </summary>
    internal static bool LeavesOutItsThird(CorpusSong song, double position) =>
        BandChord(song, position) is { Above: var above } && !above.Overlaps([3, 4]) && above.Overlaps([2, 5]);

    /// <summary>
    ///     A solo's run or lick never strikes on a pulse the third its band's chord leaves out, a sus chord's or one an inner
    ///     line suspends, but the note the chord sounds in its place (<see cref="LinePlacement.OffMissingThird" />); a power
    ///     chord's third, an ordinary rock choice, it may. Over Rock and Power ballad songs, whose chords take sus shapes,
    ///     as drawn and with every section suspending, their facets as drawn and near the plain end of the melody, whose
    ///     solos are their own now and then: each note of a lone soloist's own solo on a pulse, of the scale and not held,
    ///     nor a stacked one, judged over the chord the band strikes there (<see cref="Realizer.BandAt" />), as the solo is
    ///     played over it.
    /// </summary>
    [Test]
    public async Task ARunsNoteOnAPulse_NeverStrikesTheThirdItsBandsSusChordLeavesOut()
    {
        Genre[] genres = [Rmg.Tests.Genres.GenrePresets.Genre("rock"), Rmg.Tests.Genres.GenrePresets.Genre("ballad"), Rmg.Tests.Chords.SuspensionTest.Suspends("rock", 1), Rmg.Tests.Chords.SuspensionTest.Suspends("ballad", 1)];
        var (judged, overSus, plainOverSus) = (0, 0, 0);
        var songs = TestCorpus.Streamed(Enumerable.Range(0, 96), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genres[seed % genres.Length],
            Facets: seed < 64 ? null : TestCorpus.FacetsOf((Facet.Form, 1), (Facet.Melody, 0.2)))));
        foreach (var song in songs)
        {
            foreach (var (index, isOwn, plan) in Gestures(song))
            {
                var solo = song.Solos[index];
                if (!isOwn || solo.Soloists.Length > 1)
                    continue;
                var span = song.Map.Sections[index];
                var notes = song.Song.Notes![song.Track(solo.Soloists[0])].Where(x => x.IsWithin(span.Start, span.End)
                                                                                      && (solo.Soloists[0] == TrackRole.Solo || x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) != 0));
                foreach (var note in notes)
                {
                    var state = note.Value.State;
                    if (state.GetStateValue(CompositionStateKinds.BeatRank) != 0 || state.GetStateValue(StateKinds.HeldDuration) > 0 || state.GetStateValue(StateKinds.Alteration) != 0
                        || state.GetStateValue(CompositionStateKinds.LineVoices) > 1
                        || !plan.Any(x => x.Gesture is SoloGesture.Run or SoloGesture.Lick && note.Position >= x.Start - 1e-9 && note.Position < x.End - 1e-9))
                        continue;
                    judged++;
                    if (!LeavesOutItsThird(song, note.Position))
                        continue;
                    overSus++;
                    plainOverSus += song.Seed >= 64 ? 1 : 0;
                    // the line's own note, as its scale step above the chord's root has it, whatever a line in power chords sounds over it
                    await Assert.That(state.GetStateValue(StateKinds.ScaleStep).Mod(Rmg.Core.Composition.Scales.StepCount)).IsNotEqualTo(2)
                        .Because($"seed {song.Seed} at {note.Position}: pitches {string.Join(",", note.Value.Pitches)}");
                }
            }
        }

        // against the mechanism breaking (measured: 314 to 439 notes over a sus chord, 123 to 235 near the plain end, at offsets 0, 1000000, 20786000000 and 20787000000)
        Console.WriteLine($"{overSus} of {judged} run and lick notes on a pulse over a sus chord, {plainOverSus} of them near the plain end");
        await Assert.That(overSus).IsGreaterThan(20);
        await Assert.That(plainOverSus).IsGreaterThan(0);
    }

    /// <summary>
    ///     Every run and lick of a song's solos, with its soloist's vocabulary: its start and end, its shape, the sizes of its
    ///     cells and the notes its first soloist plays in it.
    /// </summary>
    private static (Soloist Soloist, double Start, double End, SoloShape Shape, int[] Cells, TimelineItem<RealizedNote>[] Notes)[] Runs(CorpusSong song)
    {
        var soloists = song.Soloists;
        var cells = song.Trace.Where(x => x.Point == TracePoints.SoloCells).Select(x => ((double Start, SoloShape Shape, int[] Cells, int))x.Value!).ToDictionary(x => Math.Round(x.Start, 6));
        return
        [
            ..Gestures(song).Where(x => song.Solos[x.Index].Soloists.Length == 1).SelectMany(solo =>
            {
                var role = song.Solos[solo.Index].Soloists[0];
                var notes = song.Song.Notes!.Single(x => song.Song.TrackDefinitions[x.Key].Role == role).Value;
                return solo.Segments.Where(x => cells.ContainsKey(Math.Round(x.Start, 6))).Select(x =>
                {
                    var run = cells[Math.Round(x.Start, 6)];
                    return (soloists[role], x.Start, x.End, run.Shape, run.Cells, notes.Where(n => n.Position >= x.Start - 1e-9 && n.Position < x.End - 1e-9).ToArray());
                });
            })
        ];
    }

    [Test]
    public async Task ARun_IsMadeOfItsSoloistsCells_AccentedAsTheyStart_NoFasterThanItPlays()
    {
        var plain = TestCorpus.InParallel(Enumerable.Range(0, 32), seed => Runs(TestCorpus.Get(seed, Facets(1, 0)))).SelectMany(x => x).ToArray();
        var wild = TestCorpus.InParallel(Enumerable.Range(0, 32), seed => (Song: TestCorpus.Get(seed, Facets(1, 1)), Seed: seed)).Select(x => (x.Song, Runs: Runs(x.Song))).ToArray();
        var runs = plain.Concat(wild.SelectMany(x => x.Runs)).ToArray();

        foreach (var run in runs)
        {
            await Assert.That(run.Soloist.Shapes).Contains(run.Shape);
            // every cell of the soloist's sizes, as it was started, however the run's end cut it short
            await Assert.That(run.Cells.All(run.Soloist.CellSizes.Contains)).IsTrue();
        }

        await Assert.That(plain.SelectMany(x => x.Cells).All(x => x is 3 or 4)).IsTrue();
        await Assert.That(runs.Where(x => x.Soloist.Groups && x.Cells.Length > 1).All(x => x.Cells.Distinct().Count() > 1)).IsTrue();

        // the first note of a cell the louder
        var (first, rest) = (new List<double>(), new List<double>());
        foreach (var run in runs.Where(x => x.Notes.Length == x.Cells.Sum()))
        {
            var starts = run.Cells.Select((_, i) => run.Cells.Take(i).Sum()).ToHashSet();
            foreach (var (note, i) in run.Notes.Select((x, i) => (x, i)))
                (starts.Contains(i) ? first : rest).Add(note.Value.Velocity);
        }

        await Assert.That(first.Average()).IsGreaterThan(rest.Average());

        // and no faster than the soloist plays at the song's tempo there
        foreach (var (song, songRuns) in wild)
        foreach (var run in songRuns.Where(x => x.Notes.Length > 1))
        {
            var beatsASecond = Meter.BeatsPerSecond(song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetEffectiveStateMapAt(run.Start).GetStateValue(StateKinds.Tempo));
            var shortest = run.Notes.Zip(run.Notes.Skip(1), (a, b) => b.Position - a.Position).Min();
            await Assert.That(beatsASecond / shortest).IsLessThanOrEqualTo(Math.Max(run.Soloist.MaxNotesASecond, run.Soloist.Speeds[0] * beatsASecond) + 1e-6);
        }
    }

    /// <summary>
    ///     A genre's solos on its melody: the share of pitched solos on the melody's line rather than their own, the folk
    ///     genres', against the same songs at the songs' own chance.
    /// </summary>
    [Test]
    [Explicit]
    public async Task OwnReport()
    {
        foreach (var genre in new[] { "bluegrass", "celtic", "folk", "rock" })
        {
            double OnTheMelody(Genre given) => TestCorpus.InParallel(Enumerable.Range(0, 128), seed => TestCorpus.Get(seed, new SongOverrides(Genre: given)))
                .SelectMany(x => x.Solos.Values.Where(s => !s.IsDrumSolo)).ToArray() is var solos && solos.Length > 0 ? solos.Count(x => !x.IsOwn) / (double)solos.Length : 0;
            var preset = GenrePresets.Genre(genre);
            var songs = preset with { Choices = preset.Choices.SetItem(GenreChoices.Solos.Name, preset.Choices[GenreChoices.Solos.Name].SetItem("own", Solos.OwnChance)) };
            Console.WriteLine($"  {genre}: solos on the melody {OnTheMelody(preset):P0}, {OnTheMelody(songs):P0} at the songs' own chance");
        }

        await Task.CompletedTask;
    }

    /// <summary>The solos' runs, by fifth of the melody facet: the sizes of their cells, their shapes, and the share grouping cells of several sizes.</summary>
    [Test]
    [Explicit]
    public async Task CellReport()
    {
        static double MelodyOf(CorpusSong song) => song.Unconventionality[Facet.Melody];
        var runs = TestCorpus.Measure(512, song => Runs(song).Select(x => (Fifth: Math.Clamp((int)(MelodyOf(song) * 5), 0, 4), Run: x)).ToArray()).SelectMany(x => x).ToArray();
        foreach (var band in runs.GroupBy(x => x.Fifth).OrderBy(x => x.Key))
        {
            var cells = band.SelectMany(x => x.Run.Cells).ToArray();
            string Shares<T>(IEnumerable<T> values, int total) => string.Join(" ", values.GroupBy(x => x).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count() / (double)total:P0}"));
            Console.WriteLine($"  melody {band.Key}/5, {band.Count()} runs and licks: cells {Shares(cells, cells.Length)}; shapes {Shares(band.Select(x => x.Run.Shape), band.Count())}; " +
                              $"cells of several sizes in {band.Count(x => x.Run.Cells.Distinct().Count() > 1) / (double)band.Count():P0}, by {band.Select(x => x.Run.Soloist).Distinct().Count(x => x.Groups)} grouping soloists");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     A plain soloist's runs land on a change of chord: its first notes over the new chord are the chord's far more often
    ///     than its run notes are their chord's in the same songs, about half (seen 78% against 50% in 64 songs).
    /// </summary>
    [Test]
    public async Task APlainRun_LandsOnTheChange()
    {
        var counts = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Landings(TestCorpus.Get(seed, Facets(1, 0.2)))).ToArray();
        var (landed, onChord) = (counts.Sum(x => x.Landed) / (double)counts.Sum(x => x.Changes), counts.Sum(x => x.OnChord) / (double)counts.Sum(x => x.Notes));
        Console.WriteLine($"  {landed:P0} of {counts.Sum(x => x.Changes)} run notes over a new chord its, {onChord:P0} of {counts.Sum(x => x.Notes)} run notes their chord's");
        await Assert.That(counts.Sum(x => x.Changes)).IsGreaterThan(50);
        await Assert.That(landed).IsGreaterThan(onChord + 0.1);
    }

    /// <summary>
    ///     The solos' runs over a change of chord, by fifth of the melody facet: how many of their first notes over the new
    ///     chord are its notes, against how many of all their notes are their chord's.
    /// </summary>
    [Test]
    [Explicit]
    public async Task LandingReport()
    {
        var counts = TestCorpus.Measure(512, song => (Fifth: Math.Clamp((int)(song.Unconventionality[Facet.Melody] * 5), 0, 4), Counts: Landings(song)));
        foreach (var band in counts.GroupBy(x => x.Fifth).OrderBy(x => x.Key))
            Console.WriteLine($"  melody {band.Key}/5: {band.Sum(x => x.Counts.Landed) / (double)Math.Max(1, band.Sum(x => x.Counts.Changes)):P0} of {band.Sum(x => x.Counts.Changes)} notes over a new chord its, " +
                              $"{band.Sum(x => x.Counts.OnChord) / (double)Math.Max(1, band.Sum(x => x.Counts.Notes)):P0} of {band.Sum(x => x.Counts.Notes)} run notes their chord's");

        await Task.CompletedTask;
    }

    /// <summary>
    ///     An own solo of a soloist short of the wild end saves its highest note for its climax: it falls in the solo's
    ///     first fifth seldom, its range opening with the arc, and in its third or fourth, about the climax, most (seen 9%
    ///     and 68% in 64 songs; 36% and 35% in 512 songs of every melody before the range opened with it).
    /// </summary>
    [Test]
    public async Task AnOwnSolo_SavesItsHighestNote_ForItsClimax()
    {
        var solos = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Climbs(TestCorpus.Get(seed, Facets(1, 0.6)))).SelectMany(x => x).ToArray();
        var (first, climax) = (solos.Count(x => x.Peak == 0) / (double)solos.Length, solos.Count(x => x.Peak is 2 or 3) / (double)solos.Length);
        Console.WriteLine($"  {solos.Length} solos, the highest note in the first fifth {first:P0}, about the climax {climax:P0}");
        await Assert.That(solos.Length).IsGreaterThan(20);
        await Assert.That(first).IsLessThan(0.25);
        await Assert.That(climax).IsGreaterThan(first + 0.25);
    }

    /// <summary>
    ///     A single soloist's own solos, how they climb: in which fifth of the solo its highest note falls, and how high in its
    ///     range, from its lowest note to its highest, its first fifth and its fourth, which holds the climax, play on average.
    /// </summary>
    [Test]
    [Explicit]
    public async Task ClimaxReport()
    {
        var solos = TestCorpus.Measure(512, Climbs).SelectMany(x => x).ToArray();
        Console.WriteLine($"  {solos.Length} solos, the highest note in fifth " + string.Join(" ", Enumerable.Range(0, 5).Select(f => $"{f + 1}: {solos.Count(x => x.Peak == f) / (double)solos.Length:P0}")) +
                          $"; the first fifth at {solos.Average(x => x.First):P0} of the range, the fourth at {solos.Average(x => x.Fourth):P0}");

        await Task.CompletedTask;
    }

    /// <summary>
    ///     A song's own solos of a single soloist: the fifth its highest note falls in, and its first fifth's and its fourth's
    ///     notes' average height in the solo's range.
    /// </summary>
    private static (int Peak, double First, double Fourth)[] Climbs(CorpusSong song) =>
    [
        ..Gestures(song).Where(x => x.IsOwn && song.Solos[x.Index].Soloists.Length == 1 && x.Segments.Length > 0).Select(solo =>
        {
            var (start, end) = (solo.Segments[0].Start, solo.Segments[^1].End);
            var notes = song.Song.Notes!.Single(x => song.Song.TrackDefinitions[x.Key].Role == song.Solos[solo.Index].Soloists[0]).Value
                .Where(x => x.Position >= start - 1e-9 && x.Position < end - 1e-9).Select(x => (Place: (x.Position - start) / (end - start), Pitch: x.Value.Pitches[0])).ToArray();
            if (notes.Length == 0)
                return ((int, double, double)?)null;
            var (low, high) = (notes.Min(x => x.Pitch), notes.Max(x => x.Pitch));
            int FifthOf(double place) => Math.Clamp((int)(place * 5), 0, 4);
            double Height(int fifth) => notes.Where(x => FifthOf(x.Place) == fifth).Select(x => (x.Pitch - low) / (double)Math.Max(1, high - low)).DefaultIfEmpty(0.5).Average();
            return (FifthOf(notes.MaxBy(x => x.Pitch).Place), Height(0), Height(3));
        }).OfType<(int, double, double)>()
    ];

    /// <summary>
    ///     A song's solos' runs, a single soloist's: how many of their notes are the first over a new chord, how many of
    ///     those are its notes, how many notes they have and how many are their chord's.
    /// </summary>
    private static (int Changes, int Landed, int Notes, int OnChord) Landings(CorpusSong song)
    {
        var (changes, landed, notes, onChord) = (0, 0, 0, 0);
        foreach (var (index, _, segments) in Gestures(song).Where(x => song.Solos[x.Index].Soloists.Length == 1))
        {
            var track = song.Song.Notes!.Single(x => song.Song.TrackDefinitions[x.Key].Role == song.Solos[index].Soloists[0]).Value.ToArray();
            bool OnChord(TimelineItem<RealizedNote> note) => ChordTones(song, note.Position, note.Value.State).Contains(note.Value.Pitches[0].Mod(12));
            int ChangeOf(TimelineItem<RealizedNote> note) => note.Value.State.GetStateValue(StateKinds.ChordChange);
            foreach (var (start, end, _, _) in segments.Where(x => x.Gesture == SoloGesture.Run))
            {
                var played = Enumerable.Range(0, track.Length).Where(i => track[i].Position >= start - 1e-9 && track[i].Position < end - 1e-9).ToArray();
                notes += played.Length;
                onChord += played.Count(i => OnChord(track[i]));
                // the first note over a new chord, the segment's own first among them where the note before it is of another
                foreach (var i in played.Where(i => i > 0 && ChangeOf(track[i - 1]) != ChangeOf(track[i])))
                {
                    changes++;
                    landed += OnChord(track[i]) ? 1 : 0;
                }
            }
        }

        return (changes, landed, notes, onChord);
    }

    /// <summary>A song of solos played as wild as can be, its form, its melody and its sound.</summary>
    private static SongOverrides Wild => new(Facets: TestCorpus.FacetsOf((Facet.Form, 1), (Facet.Melody, 1), (Facet.Sound, 1)));

    /// <summary>Every note of a song's solos, by the intensity there, from 0 to 1.</summary>
    private static (double Intensity, RealizedNote Note)[] SoloNotes(CorpusSong song) =>
    [
        ..song.Song.Notes!.Values.SelectMany(x => x)
            .Where(x => x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 1)
            .Select(x => (x.Value.State.GetStateValue(CompositionStateKinds.SoloIntensity) / 100.0, x.Value))
    ];

    [Test]
    public async Task AnIntenseMomentOfASolo_BendsOftener_AndFurther()
    {
        // of the notes of an 8th or longer, a run's going by straight, by thirds of the intensity
        static ((double, RealizedNote Note)[] Calm, (double, RealizedNote Note)[] Intense) Thirds(SongOverrides overrides)
        {
            var notes = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => SoloNotes(TestCorpus.Get(seed, overrides)))
                .SelectMany(x => x).Where(x => x.Note.Duration >= 0.5).OrderBy(x => x.Intensity).ToArray();
            return ([..notes.Take(notes.Length / 3)], [..notes.TakeLast(notes.Length / 3)]);
        }

        static bool Bent(RealizedNote note) => (BendKind)note.State.GetStateValue(CompositionStateKinds.Bend) is not (BendKind.None or BendKind.Slide);
        static double Depth(IEnumerable<(double, RealizedNote Note)> some) => some.Where(x => Bent(x.Note)).Select(x => Math.Abs(x.Note.State.GetStateValue(CompositionStateKinds.BendDepth))).DefaultIfEmpty().Average();

        // oftener where the song's sound leaves its notes room to bend more, as the wildest bend every one they can
        var middling = Thirds(Wild with { Facets = Wild.Facets!.SetItem(Facet.Sound, 0.5) });
        await Assert.That(middling.Intense.Count(x => Bent(x.Note))).IsGreaterThan(middling.Calm.Count(x => Bent(x.Note)));

        var wild = Thirds(Wild);
        await Assert.That(Depth(wild.Intense)).IsGreaterThan(Depth(wild.Calm));
    }

    [Test]
    public async Task ASolo_PlaysOverItsBand_WhateverPartSolos()
    {
        var (above, solos) = (0, 0);
        foreach (var song in TestCorpus.Stream(256))
        {
            var band = song.Rendered.Tracks.Where(t => t.Role is TrackRole.Chords or TrackRole.Drum or TrackRole.Bass).ToArray();
            foreach (var (index, solo) in song.Solos.Where(x => !x.Value.IsDrumSolo))
            {
                var span = song.Map.Sections[index];
                bool InSolo(double p) => p >= span.Start - 1e-9 && p < span.End - 1e-9;
                var soloing = song.Rendered.Tracks.Where(t => solo.Soloists.Contains(t.Role)).SelectMany(t => t.NoteTimeline.Where(x => InSolo(x.Position))).ToArray();
                var backing = band.Where(t => !solo.Soloists.Contains(t.Role)).SelectMany(t => t.NoteTimeline.Where(x => InSolo(x.Position))).ToArray();
                if (soloing.Length == 0 || backing.Length == 0)
                    continue;

                solos++;
                if (soloing.Average(x => x.Value.Velocity) > backing.Average(x => x.Value.Velocity))
                    above++;
            }
        }

        // against the mechanism breaking (measured: 91% to 92% of 176 to 236 solos, at offsets 0 and a million)
        Console.WriteLine($"{above} of {solos} solos louder than their band");
        await Assert.That(solos).IsGreaterThan(50);
        await Assert.That(above / (double)solos).IsGreaterThan(0.85);
    }

    /// <summary>
    ///     Every solo of one soloist in the songs: its soloist's average velocity there as rendered, and the loudest other
    ///     pitched part's, the melody resting; a note of several pitches as loud as one, as its pitches are rendered the
    ///     softer to sound so. But a solo over a section with no melody, which leaves nothing to solo on, the parts playing
    ///     as they would (<see cref="TracePoints.SoloLine" />).
    /// </summary>
    private static (int Seed, TrackRole Soloist, double Solo, double Band)[] Loudness(IEnumerable<CorpusSong> songs) =>
    [
        ..songs.SelectMany(song => song.Solos.Where(x => !x.Value.IsDrumSolo && x.Value.Soloists.Length == 1
                                                         && song.Trace.Any(t => t.Point == TracePoints.SoloLine && t.Value is (int index, int notes) && index == x.Key && notes > 0)).Select(x =>
        {
            var span = song.Map.Sections[x.Key];
            var parts = song.Song.Notes!.Where(n => song.Song.TrackDefinitions[n.Key] is PitchInstrumentTrack)
                .Select(n => (song.Song.TrackDefinitions[n.Key].Role, Loudness: n.Value.Where(v => v.Position >= span.Start - 1e-9 && v.Position < span.End - 1e-9)
                    .Select(v => Rmg.Core.Rendering.Render.ToMidiVelocity(v.Value.Velocity)).DefaultIfEmpty(double.NaN).Average()))
                .Where(n => !double.IsNaN(n.Loudness))
                .ToArray();
            var solo = parts.Where(n => n.Role == x.Value.Soloists[0]).Select(n => n.Loudness).DefaultIfEmpty(double.NaN).First();
            var band = parts.Where(n => n.Role != x.Value.Soloists[0]).Select(n => n.Loudness).DefaultIfEmpty(0).Max();
            return (song.Seed, x.Value.Soloists[0], solo, band);
        }).Where(x => !double.IsNaN(x.solo)))
    ];

    [Test]
    public async Task ALoneSoloist_PlaysAtLeastAsLoudAsTheLoudestOfItsBand()
    {
        var solos = Loudness(TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Unpointed(TestCorpus.Get(seed, Facets(1, 0.5)))));

        await Assert.That(solos.Length).IsGreaterThan(20);
        foreach (var (seed, soloist, solo, band) in solos)
            await Assert.That(solo).IsGreaterThanOrEqualTo(band).Because($"seed {seed}, {soloist}");
    }

    /// <summary>How loud a lone soloist plays over the loudest part of its band, as rendered, over the corpus.</summary>
    [Test]
    [Explicit]
    public async Task LoudnessReport()
    {
        var solos = Loudness(TestCorpus.Range(1024));
        Console.WriteLine($"{solos.Length} solos of one soloist: the soloist {solos.Average(x => x.Solo):F3}, the band's loudest part {solos.Average(x => x.Band):F3}, " +
                          $"the soloist the quieter {solos.Count(x => x.Solo < x.Band) / (double)solos.Length:P0}, by 0.05 or more {solos.Count(x => x.Solo < x.Band - 0.05) / (double)solos.Length:P0}, " +
                          $"the most {solos.Max(x => x.Band - x.Solo):+0.000;-0.000}");
        foreach (var g in solos.GroupBy(x => x.Soloist).OrderByDescending(g => g.Count()))
            Console.WriteLine($"  {g.Key}: {g.Count()}, {g.Average(x => x.Solo - x.Band):+0.000;-0.000} over the band");
        await Task.CompletedTask;
    }

    /// <summary>The counter-melody and the pad resting through a pitched solo they do not play, but the part backing its later passes, which rests through its first (<see cref="Solos.Backgrounds" />).</summary>
    [Test]
    public async Task TheCounterMelodyAndThePad_MakeRoomForASolo()
    {
        var checkedSolos = new Dictionary<TrackRole, int> { [TrackRole.CounterMelody] = 0, [TrackRole.Pad] = 0 };
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, Facets(1, 0.5))))
        foreach (var (index, solo) in song.Solos.Where(x => !x.Value.IsDrumSolo))
        {
            var span = song.Map.Sections[index];
            int NotesOf(TrackRole role, Func<double, bool> where) => song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key].Role == role).Sum(x => x.Value.Count(n => where(n.Position)));
            // a part backing the solo's later passes resting through its first alone (Solos.Backgrounds)
            var backs = song.Trace.Where(x => x.Point == TracePoints.SoloBackground).Select(x => ((int Index, TrackRole Part, SoloBackground))x.Value!).Where(x => x.Index == index).Select(x => x.Part).ToHashSet();
            bool In(double position) => position >= span.Start - 1e-9 && position < span.End - 1e-9;
            bool InFirst(double position) => position >= span.Start - 1e-9 && position < Math.Min(span.End, span.Start + span.Meter.PatternDuration) - 1e-9;
            // a part the song plays elsewhere, which rests in the solo
            foreach (var role in checkedSolos.Keys.ToArray().Where(x => !solo.Soloists.Contains(x) && NotesOf(x, p => !In(p)) > 0))
            {
                await Assert.That(NotesOf(role, backs.Contains(role) ? InFirst : In)).IsEqualTo(0).Because($"seed {song.Seed}, {role} in a solo");
                checkedSolos[role]++;
            }
        }

        Console.WriteLine($"solos checked: {string.Join(", ", checkedSolos.Select(x => $"{x.Key} {x.Value}"))}");
        await Assert.That(checkedSolos.Values.All(x => x > 5)).IsTrue();
    }

    /// <summary>How a solo's notes are played by its intensity, in thirds: how many bend, how far, how many sing a wide vibrato, and how many slide.</summary>
    [Test]
    [Explicit]
    public async Task ExpressionReport()
    {
        var notes = TestCorpus.InParallel(Enumerable.Range(0, 128), seed => SoloNotes(TestCorpus.Get(seed, Wild)))
            .SelectMany(x => x).Where(x => x.Note.Duration >= 0.5).OrderBy(x => x.Intensity).ToArray();
        foreach (var (name, third) in new[] { ("calmest", 0), ("middle", 1), ("most intense", 2) })
        {
            var some = notes.Skip(third * notes.Length / 3).Take(notes.Length / 3).Select(x => x.Note).ToArray();
            var bent = some.Where(x => (BendKind)x.State.GetStateValue(CompositionStateKinds.Bend) is not (BendKind.None or BendKind.Slide)).ToArray();
            Console.WriteLine($"  sound 1 given, the {name} third of the solos' notes of an 8th or longer: {bent.Length / (double)some.Length:P0} bend, by {bent.Select(x => Math.Abs(x.State.GetStateValue(CompositionStateKinds.BendDepth))).DefaultIfEmpty().Average():F1} semitones; " +
                              $"{some.Count(x => x.State.GetStateValue(CompositionStateKinds.WideVibrato) > 0) / (double)some.Length:P1} a wide vibrato; {some.Count(x => (BendKind)x.State.GetStateValue(CompositionStateKinds.Bend) == BendKind.Slide) / (double)some.Length:P1} slide");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     How many pitched solos of 8 bars or more bend at all or sing a vibrato, by fifth of the sound facet and by the
    ///     family of the first soloist's instrument: guitars and synth leads, the other instruments that bend, and the rest.
    /// </summary>
    [Test]
    [Explicit]
    public async Task PitchReport()
    {
        static double SoundOf(CorpusSong song) => song.Unconventionality[Facet.Sound];
        static string Family(int program) => program is >= 24 and <= 31 or >= 80 and <= 87 ? "guitar or lead" : Expression.Bends(program) ? "other bending" : "not bending";
        var solos = TestCorpus.Measure(1024, song => Gestures(song).Select(g =>
        {
            var span = song.Map.Sections[g.Index];
            var track = song.Song.TrackDefinitions.First(t => t.Value.Role == song.Solos[g.Index].Soloists[0]);
            var notes = song.Song.Notes!.GetValueOrDefault(track.Key)?.Where(n => n.Position >= span.Start - 1e-9 && n.Position < span.End - 1e-9 && n.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 1).Select(n => n.Value.State).ToArray() ?? [];
            return (Fifth: Math.Clamp((int)(SoundOf(song) * 5), 0, 4), Family: Family(((PitchInstrumentTrack)track.Value).InstrumentCode), Bars: span.Duration / span.Meter.BarDuration,
                Bends: notes.Any(n => (BendKind)n.GetStateValue(CompositionStateKinds.Bend) is not (BendKind.None or BendKind.Slide)),
                Vibrato: notes.Any(n => n.GetStateValue(CompositionStateKinds.Vibrato) > 0 || n.GetStateValue(CompositionStateKinds.WideVibrato) > 0));
        }).Where(x => x.Bars >= 8).ToArray()).SelectMany(x => x).ToArray();
        foreach (var band in solos.GroupBy(x => x.Fifth).OrderBy(x => x.Key))
            Console.WriteLine($"  sound {band.Key}/5, {band.Count()} solos: bend {band.Count(x => x.Bends) / (double)band.Count():P0}, a vibrato {band.Count(x => x.Vibrato) / (double)band.Count():P0}");
        foreach (var family in solos.GroupBy(x => x.Family).OrderBy(x => x.Key))
            Console.WriteLine($"  {family.Key}, {family.Count()} solos: bend {family.Count(x => x.Bends) / (double)family.Count():P0}, a vibrato {family.Count(x => x.Vibrato) / (double)family.Count():P0}");
        await Task.CompletedTask;
    }

    [Test]
    public async Task ARun_KeepsToItsSoloistsStamina_AtEverySpeed_AndToItsCap()
    {
        var checkedRuns = 0;
        // wild soloists, and plain ones, whose cap a fast tempo meets, a pickup's run among their runs
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 128), seed => TestCorpus.Get(seed / 2, Facets(1, seed % 2))))
        {
            var soloists = song.Soloists;
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            foreach (var (index, _, plan) in Plans(song))
            {
                var soloist = soloists[song.Solos[index].Soloists[0]];
                var played = new Dictionary<int, double>();
                foreach (var segment in plan)
                {
                    if (!segment.GoesOn)
                        played.Clear();
                    if (segment.Gesture != SoloGesture.Run)
                        continue;

                    checkedRuns++;
                    played[segment.Speed] = played.GetValueOrDefault(segment.Speed) + segment.End - segment.Start;
                    var beatsASecond = Meter.BeatsPerSecond(common.GetEffectiveStateMapAt(segment.Start).GetStateValue(Rmg.Core.Events.StateKinds.Tempo));
                    // where a soloist has nothing slower to play at, its slowest
                    if (segment.Speed == soloist.Speeds[0])
                        continue;
                    await Assert.That(played[segment.Speed]).IsLessThanOrEqualTo(soloist.BeatsAt(segment.Speed) + 1e-9).Because($"seed {song.Seed} at {segment.Start}");
                    // faster than a burst's speed only at a burst's intensity
                    await Assert.That(segment.Speed <= SoloLines.BurstSpeed || segment.Intensity >= SoloLines.BurstIntensity - 1e-9).IsTrue().Because($"seed {song.Seed} at {segment.Start}");
                    await Assert.That(segment.Speed * beatsASecond).IsLessThanOrEqualTo(soloist.MaxNotesASecond + 1e-9);
                }
            }
        }

        await Assert.That(checkedRuns).IsGreaterThan(50);
    }

    [Test]
    public async Task EveryPhraseOfASolo_EndsOnARelease_AChordsNoteHeldFromAStrongBeat()
    {
        var (releases, onChord) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, Facets(1, 0.5))))
        foreach (var (index, _, plan) in Plans(song))
        {
            var span = song.Map.Sections[index];
            // a bar's strong beats, its groups' starts at every length of bar
            double[] strong = [..span.Meter.Levels[1].Select(x => x.Start / 4.0)];
            foreach (var phrase in plan.GroupBy(x => x.Phrase))
            {
                var release = phrase.Last(x => x.Gesture != SoloGesture.Pause);
                await Assert.That(release.IsRelease).IsTrue().Because($"seed {song.Seed} at {release.Start}");
                var beat = (release.Start - span.Start).Mod(span.Meter.BarDuration);
                await Assert.That(strong.Any(x => Math.Abs(x - beat) < 1e-6 || Math.Abs(x + span.Meter.BarDuration - beat) < 1e-6)).IsTrue().Because($"seed {song.Seed} at {release.Start}");
                await Assert.That(release.End - release.Start).IsGreaterThanOrEqualTo(1 - 1e-9);
            }

            // its note the chord's, marked as a release, on the first soloist's part
            var soloist = song.Track(song.Solos[index].Soloists[0]);
            foreach (var note in song.Song.Notes![soloist].Where(x => x.Value.State.GetStateValue(CompositionStateKinds.SoloRelease) == 1 && x.Position >= span.Start && x.Position < span.End))
            {
                releases++;
                if (ChordTones(song, note.Position, note.Value.State).Contains(note.Value.Pitches[0].Mod(12)))
                    onChord++;
            }
        }

        // against the mechanism breaking (measured over 32: 97% to 98% of 992 to 1028 releases, at offsets 0 and a million;
        // over 64, 97.4% and 96.2% of 1,756 to 1,946)
        Console.WriteLine($"{onChord} of {releases} releases on a chord's note");
        await Assert.That(releases).IsGreaterThan(20);
        await Assert.That(onChord / (double)releases).IsGreaterThan(0.9);
    }

    [Test]
    public async Task ARelease_SingsItsSoloistsVibrato_BendsOnlyIntoIt_TheMoreIntenseTheOftener_AndNeverSlides()
    {
        var releases = new List<(double Intensity, BendKind Bend, bool Vibrato)>();
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, Wild)))
        {
            var soloists = song.Soloists;
            foreach (var (track, notes) in song.Song.Notes!)
            {
                var role = song.Song.TrackDefinitions[track].Role;
                // a soloist that sings one, on an instrument that bends, playing a line, but where it echoes
                var echoes = notes.Any(x => x.Value.State.GetStateValue(CompositionStateKinds.Echo) != 0);
                foreach (var note in notes.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.SoloRelease) == 1))
                {
                    var state = note.Value.State;
                    var program = InstrumentsOverTime.ProgramOf(state, ((PitchInstrumentTrack)song.Song.TrackDefinitions[track]).InstrumentCode);
                    var bend = (BendKind)state.GetStateValue(CompositionStateKinds.Bend);
                    await Assert.That(bend is BendKind.None or BendKind.Scoop or BendKind.PrebendRelease).IsTrue().Because($"seed {song.Seed} at {note.Position}");
                    // nor a stacked one, a chord rather than a line, nor one too short for the slowest vibrato after its bend,
                    // let wait the longest
                    var seconds = Meter.SecondsPerBeat(song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetEffectiveStateMapAt(note.Position).GetStateValue(StateKinds.Tempo));
                    var holds = Expression.HoldsVibrato(bend, state.GetStateValue(CompositionStateKinds.BendRise) / 1000.0, note.Value.Duration * seconds, 0.5 * seconds,
                        Expression.Vibratos.Min(x => x.Width.Rate), false);
                    if (!soloists.TryGetValue(role, out var soloist) || !soloist.Vibrates || echoes || !Expression.Bends(program) || !holds || note.Value.Pitches.Length > 1)
                        continue;
                    releases.Add((state.GetStateValue(CompositionStateKinds.SoloIntensity) / 100.0, bend,
                        state.GetStateValue(CompositionStateKinds.Vibrato) > 0 || state.GetStateValue(CompositionStateKinds.WideVibrato) > 0));
                }
            }
        }

        await Assert.That(releases.Count).IsGreaterThan(20);
        await Assert.That(releases.All(x => x.Vibrato)).IsTrue();
        var ordered = releases.OrderBy(x => x.Intensity).ToArray();
        int Bent(IEnumerable<(double, BendKind Bend, bool)> some) => some.Count(x => x.Bend != BendKind.None);
        await Assert.That(Bent(ordered.TakeLast(ordered.Length / 3))).IsGreaterThan(Bent(ordered.Take(ordered.Length / 3)));
    }

    [Test]
    public async Task APlainSolosPhrases_StartOnTheBar_AWildOnesNowAndThenOff_AndASoloBuildsToItsClimax()
    {
        static bool IsLate(SoloLines.Segment[] plan, int phrase) => plan.First(x => x.Phrase == phrase) is { Gesture: SoloGesture.Pause, IsRelease: false };
        var plain = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Plans(TestCorpus.Get(seed, Facets(1, 0)))).SelectMany(x => x).ToArray();
        var wild = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Plans(TestCorpus.Get(seed, Facets(1, 1)))).SelectMany(x => x).ToArray();

        Console.WriteLine($"{plain.Length} plain solos, {wild.Length} wild");
        // seen 488 and 502 plain solos at offsets 0 and a million
        await Assert.That(plain.Length).IsGreaterThan(10);
        await Assert.That(plain.All(x => x.Plan.Select(s => s.Phrase).Distinct().All(p => !IsLate(x.Plan, p)))).IsTrue();
        await Assert.That(wild.Count(x => x.Plan.Select(s => s.Phrase).Distinct().Any(p => IsLate(x.Plan, p)))).IsGreaterThan(0);

        // the intensity of a solo's first fifth against that about its climax, the fourth
        double Around(IEnumerable<(int, bool, SoloLines.Segment[] Plan)> solos, double from, double to) => solos
            .SelectMany(x => x.Plan.Where(s => s.Gesture != SoloGesture.Pause)
                .Select(s => (Place: (s.Start - x.Plan[0].Start) / (x.Plan[^1].End - x.Plan[0].Start), s.Intensity)))
            .Where(x => x.Place >= from && x.Place < to).Select(x => x.Intensity).DefaultIfEmpty().Average();
        var all = plain.Concat(wild).ToArray();
        await Assert.That(Around(all, 0.6, 0.8)).IsGreaterThan(Around(all, 0, 0.2) + 0.15);
    }

    /// <summary>
    ///     The solos' phrases, by fifth of the melody facet: how long, how many come in late, how many breathe after their
    ///     release, the share of runs that go on over a bar line, and the intensity by fifth of the way through a solo.
    /// </summary>
    [Test]
    [Explicit]
    public async Task PhraseReport()
    {
        static double MelodyOf(CorpusSong song) => song.Unconventionality[Facet.Melody];
        var solos = TestCorpus.Measure(512, song => Plans(song).Select(x => (Fifth: Math.Clamp((int)(MelodyOf(song) * 5), 0, 4), Bar: song.Map.Sections[x.Index].Meter.BarDuration, x.Plan)).ToArray()).SelectMany(x => x).ToArray();
        foreach (var band in solos.GroupBy(x => x.Fifth).OrderBy(x => x.Key))
        {
            var phrases = band.SelectMany(x => x.Plan.GroupBy(s => s.Phrase).Select(p => (x.Bar, Segments: p.ToArray()))).ToArray();
            var lengths = phrases.GroupBy(p => Math.Round((p.Segments[^1].End - p.Segments[0].Start) / p.Bar)).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count() / (double)phrases.Length:P0}");
            var late = phrases.Count(p => p.Segments[0] is { Gesture: SoloGesture.Pause, IsRelease: false });
            var breathe = phrases.Count(p => p.Segments[^1] is { Gesture: SoloGesture.Pause });
            // a run's chain of segments, going on over a bar line
            var chains = band.SelectMany(x => x.Plan.Select((s, i) => (s, i, x.Bar, x.Plan)).Where(c => c.s.Gesture == SoloGesture.Run && !c.s.GoesOn)
                .Select(c => (Start: c.s.Start, End: c.Plan.Skip(c.i).TakeWhile((s, k) => k == 0 || s.GoesOn).Last().End, Origin: x.Plan[0].Start, c.Bar))).ToArray();
            var crossing = chains.Count(c => Math.Floor((c.Start - c.Origin) / c.Bar + 1e-9) != Math.Floor((c.End - c.Origin) / c.Bar - 1e-9));
            var arc = Enumerable.Range(0, 5).Select(f => band.SelectMany(x => x.Plan.Where(s => s.Gesture != SoloGesture.Pause)
                    .Select(s => (Place: (s.Start - x.Plan[0].Start) / (x.Plan[^1].End - x.Plan[0].Start), s.Intensity)))
                .Where(x => x.Place >= f / 5.0 && x.Place < (f + 1) / 5.0).Select(x => x.Intensity).DefaultIfEmpty().Average());
            Console.WriteLine($"  melody {band.Key}/5, {phrases.Length} phrases: {string.Join(", ", lengths)} bars; late {late / (double)phrases.Length:P0}, breathe {breathe / (double)phrases.Length:P0}; " +
                              $"runs over a bar line {crossing / (double)Math.Max(1, chains.Length):P0} of {chains.Length}; intensity by fifth {string.Join(" ", arc.Select(x => $"{x:F2}"))}");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     What a solo can do and does, at its form, melody and sound facets given together, from fairly plain to the wildest:
    ///     how many songs solo, the soloists' vocabularies, how dense the solos play, how much of them is runs and how fast,
    ///     their gestures, and how their long notes, an 8th or longer, are bent and sung.
    /// </summary>
    [Test]
    [Explicit]
    public async Task CapabilityReport()
    {
        foreach (var value in new[] { 0.25, 0.5, 0.75, 1.0 })
        {
            var overrides = new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Form, value), (Facet.Melody, value), (Facet.Sound, value)));
            var songs = TestCorpus.InParallel(Enumerable.Range(0, 128), seed => TestCorpus.Get(seed, overrides));
            var soloists = songs.SelectMany(s => s.Soloists.Values).ToArray();
            var plans = songs.SelectMany(Plans).ToArray();
            var segments = plans.SelectMany(x => x.Plan).ToArray();
            var runs = segments.Where(x => x.Gesture == SoloGesture.Run).ToArray();
            var notes = songs.SelectMany(s => s.Song.Notes!.Values.SelectMany(n => n).Where(n => n.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 1)).Select(n => n.Value).ToArray();
            var longNotes = notes.Where(n => n.Duration >= 0.5).ToArray();
            var beats = plans.Sum(x => x.Plan[^1].End - x.Plan[0].Start);
            string Share(double part, double whole) => $"{part / Math.Max(1, whole):P0}";
            string Has(Func<Soloist, bool> has) => Share(soloists.Count(has), soloists.Length);
            Console.WriteLine($"  facets {value}: songs with a pitched solo {Share(songs.Count(s => s.Solos.Values.Any(x => !x.IsDrumSolo)), songs.Length)}, " +
                              $"solos a song {plans.Length / (double)songs.Length:F2}, own {Share(plans.Count(x => x.IsOwn), plans.Length)}");
            Console.WriteLine($"    vocabulary of {soloists.Length}: speeds {string.Join(" ", new[] { 3, 6, 8, 12, 16 }.Select(x => $"{x}:{Has(s => s.Speeds.Contains(x))}"))}; " +
                              $"cells of 5 or more {Has(s => s.CellSizes.Any(c => c >= 5))}, grouped {Has(s => s.Groups)}; stamina {soloists.Average(x => x.Stamina):F1} beats, " +
                              $"cap {soloists.Average(x => x.MaxNotesASecond):F1} a second; volatility {soloists.Average(x => x.Volatility):F2}; bends {Has(s => s.Bends)}, vibrato {Has(s => s.Vibrates)}");
            Console.WriteLine($"    played: {notes.Length / Math.Max(1, beats):F2} notes a beat, runs {Share(runs.Sum(x => x.End - x.Start), beats)} of the time, " +
                              $"at {string.Join(" ", runs.GroupBy(x => x.Speed).OrderBy(x => x.Key).Select(x => $"{x.Key}:{Share(x.Count(), runs.Length)}"))} a beat; " +
                              $"gestures {string.Join(" ", segments.GroupBy(x => x.Gesture).OrderBy(x => x.Key).Select(x => $"{x.Key}:{Share(x.Count(), segments.Length)}"))}");
            Console.WriteLine($"    {longNotes.Length} long notes: bent {Share(longNotes.Count(n => (BendKind)n.State.GetStateValue(CompositionStateKinds.Bend) is not (BendKind.None or BendKind.Slide)), longNotes.Length)}, " +
                              $"slid {Share(longNotes.Count(n => (BendKind)n.State.GetStateValue(CompositionStateKinds.Bend) == BendKind.Slide), longNotes.Length)}, " +
                              $"a vibrato {Share(longNotes.Count(n => n.State.GetStateValue(CompositionStateKinds.Vibrato) > 0 || n.State.GetStateValue(CompositionStateKinds.WideVibrato) > 0), longNotes.Length)}, " +
                              $"a wide one {Share(longNotes.Count(n => n.State.GetStateValue(CompositionStateKinds.WideVibrato) > 0), longNotes.Length)}");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     The share of a song's solos' phrases opening on the phrase before's first cell moved by a step: their first
    ///     run's or lick's first cell of the same contour, its intervals each within a semitone, a step's move on the scale.
    /// </summary>
    private static (int Answering, int Phrases) Motifs(CorpusSong song)
    {
        var (answering, phrases) = (0, 0);
        var cells = song.Trace.Where(x => x.Point == TracePoints.SoloCells).Select(x => ((double Start, SoloShape, int[] Cells, int))x.Value!).ToDictionary(x => Math.Round(x.Start, 6), x => x.Cells);
        foreach (var (index, _, plan) in Plans(song).Where(x => song.Solos[x.Index].Soloists.Length == 1))
        {
            var notes = song.Song.Notes!.Single(x => song.Song.TrackDefinitions[x.Key].Role == song.Solos[index].Soloists[0]).Value;
            int[]? before = null;
            foreach (var opening in plan.Where(x => x.Gesture is SoloGesture.Run or SoloGesture.Lick).GroupBy(x => x.Phrase).Select(x => x.First()))
            {
                if (!cells.TryGetValue(Math.Round(opening.Start, 6), out var sizes) || sizes.Length == 0)
                    continue;

                var pitches = notes.Where(x => x.Position >= opening.Start - 1e-9 && x.Position < opening.End - 1e-9).Take(sizes[0]).Select(x => x.Value.Pitches[0]).ToArray();
                int[] intervals = [..pitches.Zip(pitches.Skip(1), (a, b) => b - a)];
                if (before is not null && intervals.Length > 0 && intervals.Length == before.Length)
                {
                    phrases++;
                    // moved a step, its intervals about the same, or inverted, about the same mirrored
                    if (intervals.Zip(before).All(x => Math.Sign(x.First) == Math.Sign(x.Second) && Math.Abs(x.First - x.Second) <= 1)
                        || intervals.Zip(before).All(x => Math.Sign(x.First) == -Math.Sign(x.Second) && Math.Abs(x.First + x.Second) <= 1))
                        answering++;
                }

                before = intervals;
            }
        }

        return (answering, phrases);
    }

    [Test]
    public async Task ASolosPhrase_OpensOnThePhraseBeforesMotif_MovedAStepOrInverted_NowAndThen()
    {
        var motifs = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Motifs(TestCorpus.Get(seed, Facets(1, 0.5))));
        var (answering, phrases) = (motifs.Sum(x => x.Answering), motifs.Sum(x => x.Phrases));

        await Assert.That(phrases).IsGreaterThan(50);
        // a calibration, its bound against the answers gone: 38% where no phrase answers, a run of one shape after
        // another's alike by itself, about 0.47 with them (October 2026)
        Console.WriteLine($"phrases opening on the motif before: {answering / (double)phrases:P0} of {phrases}");
        await Assert.That(answering / (double)phrases).IsGreaterThan(0.42);
    }

    [Test]
    public async Task ASoloInOctaves_IsItsSoloistsChoice_ItsRunsAlone()
    {
        // the solos of one soloist, whose line is its own, each note with its soloist and the gesture it plays in
        var notes = TestCorpus.InParallel(Enumerable.Range(0, 128), seed =>
        {
            var song = TestCorpus.Get(seed, Facets(1, 1));
            var soloists = song.Soloists;
            return Plans(song).Where(x => song.Solos[x.Index].Soloists.Length == 1).SelectMany(plan =>
            {
                var role = song.Solos[plan.Index].Soloists[0];
                return song.Song.Notes!.Single(x => song.Song.TrackDefinitions[x.Key].Role == role).Value
                    .Where(n => n.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 1 && n.Position >= plan.Plan[0].Start - 1e-9 && n.Position < plan.Plan[^1].End - 1e-9)
                    .Select(n => (Soloist: soloists[role], plan.Plan.Last(g => g.Start <= n.Position + 1e-9).Gesture, Note: n.Value));
            }).ToArray();
        }).SelectMany(x => x).ToArray();
        var octaves = notes.Where(x => x.Note.State.GetStateValue(CompositionStateKinds.Octave) > 0).ToArray();

        await Assert.That(octaves.Length).IsGreaterThan(0);
        // a run's notes alone, the note it holds once its figure has played out a held note's (SoloLines.RepeatsAt)
        await Assert.That(octaves.All(x => x.Gesture != SoloGesture.Run || x.Note.State.GetStateValue(StateKinds.HeldDuration) > 0)).IsTrue();
        await Assert.That(octaves.All(x => x.Soloist.Octaves)).IsTrue();
    }

    /// <summary>Where the solos fall, by the role of the section they play: the share of the solos, and of the role's later appearances that solo.</summary>
    [Test]
    [Explicit]
    public async Task RoleReport()
    {
        var appearances = TestCorpus.Measure(1024, song =>
        {
            var structure = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
            return song.Map.Sections.Select((span, index) => (Role: structure.Roles.GetValueOrDefault(span.SectionId, SectionRole.Free), Index: index, Solo: song.Solos.ContainsKey(index))).Skip(1).ToArray();
        }).SelectMany(x => x).ToArray();
        var solos = appearances.Where(x => x.Solo).ToArray();
        Console.WriteLine($"  {solos.Length} solos: {string.Join(", ", appearances.GroupBy(x => x.Role).OrderBy(x => x.Key).Select(g => $"{g.Key} {g.Count(x => x.Solo) / (double)solos.Length:P0} of them, {g.Count(x => x.Solo) / (double)g.Count():P1} of its appearances"))}");
        await Task.CompletedTask;
    }

    /// <summary>
    ///     Every note of a song's pitched solos, with its soloist and the gesture it plays in, which is known only of the
    ///     first soloist's notes, whose plan the trace records, in a trade its turns alone, and none of the others'.
    /// </summary>
    private static (Soloist Soloist, SoloGesture? Gesture, RealizedNote Note)[] SoloistNotes(CorpusSong song)
    {
        var soloists = song.Soloists;
        return
        [
            ..Plans(song).SelectMany(plan =>
            {
                var (span, solo) = (song.Map.Sections[plan.Index], song.Solos[plan.Index]);
                return song.Song.Notes!
                    .Where(x => solo.Soloists.Contains(song.Song.TrackDefinitions[x.Key].Role))
                    .SelectMany(x => x.Value
                        .Where(n => n.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 1 && n.Position >= plan.Plan[0].Start - 1e-9 && n.Position < plan.Plan[^1].End - 1e-9)
                        .Select(n => (soloists[song.Song.TrackDefinitions[x.Key].Role],
                            song.Song.TrackDefinitions[x.Key].Role == solo.Soloists[0] && (solo.Mode != SoloMode.Trading || solo.TurnAt(span, n.Position) == 0)
                                ? plan.Plan.Last(g => g.Start <= n.Position + 1e-9).Gesture
                                : (SoloGesture?)null,
                            n.Value)));
            })
        ];
    }

    // a note in power chords plays the power chord, its own note at the bottom, wherever its line stacks it (Realizer)
    private static bool IsStacked(RealizedNote note) => note.Pitches.Length > 1 && note.State.GetStateValue(CompositionStateKinds.LineVoices) > 1
                                                        && note.State.GetStateValue(CompositionStateKinds.PowerChord) == 0;

    [Test]
    public async Task ASoloistOnAnInstrumentThatPlaysChords_StacksItsHeldNotesMoreThanItsRuns_TheBandsChordUnderItsOwnNote()
    {
        var notes = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => SoloistNotes(TestCorpus.Get(seed, Facets(1, 0.5)))).SelectMany(x => x).ToArray();
        var plain = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => SoloistNotes(TestCorpus.Get(seed, Facets(1, 0)))).SelectMany(x => x).ToArray();

        // only a soloist on an instrument that plays chords stacks, and a plain one never planes
        await Assert.That(notes.Concat(plain).Where(x => IsStacked(x.Note)).All(x => x.Soloist.ChordRate > 0)).IsTrue().Because("chord instruments");
        Console.WriteLine($"{plain.Length} plain soloists' notes");
        // seen 18,791 and 17,745 plain soloists' notes at offsets 0 and a million
        await Assert.That(plain.Length).IsGreaterThan(500);
        await Assert.That(plain.All(x => !x.Soloist.Planes)).IsTrue().Because("plain planes");
        var chordal = notes.Where(x => x.Soloist.ChordRate > 0).ToArray();
        double Stacked(SoloGesture gesture) => chordal.Count(x => x.Gesture == gesture && IsStacked(x.Note)) / (double)Math.Max(1, chordal.Count(x => x.Gesture == gesture));
        // against the mechanism breaking (measured: held 41% to 42%, runs 2% to 3%, at offsets 0 and a million)
        Console.WriteLine($"chord soloists' notes stacked: held {Stacked(SoloGesture.Held):P0}, runs {Stacked(SoloGesture.Run):P0}");
        await Assert.That(Stacked(SoloGesture.Held)).IsGreaterThan(Stacked(SoloGesture.Run) * 2);

        var (following, planing) = (0, 0);
        foreach (var (_, _, note) in notes.Concat(plain).Where(x => IsStacked(x.Note)))
        {
            // its own note on top, no more notes than its voices, the line's soloist's, who may not be the one playing it
            await Assert.That(note.Pitches.Skip(1).All(x => x < note.Pitches[0])).IsTrue().Because($"top {string.Join(",", note.Pitches)}");
            await Assert.That(note.Pitches.Length).IsLessThanOrEqualTo(note.State.GetStateValue(CompositionStateKinds.LineVoices));
            if (note.State.GetStateValue(CompositionStateKinds.LinePlanes) > 0)
            {
                planing++;
                continue;
            }

            // the band's chord, its note the chord's, the others a minor third or more under it: in whatever key a key
            // change moved it to, its notes as far from its top as the chord's are from one of them
            following++;
            var (_, _, classes) = Realizer.GetChordNotes(note.State);
            await Assert.That(classes.Any(top => note.Pitches.All(x => classes.Contains((x - note.Pitches[0] + top).Mod(12))))).IsTrue().Because($"chord {string.Join(",", note.Pitches)} of {string.Join(",", classes)}");
            await Assert.That(note.Pitches.Skip(1).All(x => note.Pitches[0] - x >= 3)).IsTrue().Because($"gap {string.Join(",", note.Pitches)}");
        }

        await Assert.That(following).IsGreaterThan(50);
        await Assert.That(planing).IsGreaterThan(0);
    }

    [Test]
    public async Task AChordSoloistsApproach_IsAPlanedStackedNote_NeverAPlainSoloists()
    {
        var notes = TestCorpus.InParallel(Enumerable.Range(0, 128), seed => SoloistNotes(TestCorpus.Get(seed, Facets(1, 0.5)))).SelectMany(x => x).ToArray();
        var plain = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => SoloistNotes(TestCorpus.Get(seed, Facets(1, 0)))).SelectMany(x => x).ToArray();

        // a plain soloist neither approaches nor planes; a middling one that does not plane planes its approaches alone (a
        // note's line may be another soloist's, so the notes are counted, not their players)
        Console.WriteLine($"{plain.Length} plain soloists' notes");
        // seen 18,791 and 17,745 plain soloists' notes at offsets 0 and a million
        await Assert.That(plain.Length).IsGreaterThan(500);
        await Assert.That(plain.All(x => !x.Soloist.Approaches && x.Note.State.GetStateValue(CompositionStateKinds.LinePlanes) == 0)).IsTrue();
        var approaches = notes.Where(x => !x.Soloist.Planes && IsStacked(x.Note) && x.Note.State.GetStateValue(CompositionStateKinds.LinePlanes) > 0).ToArray();
        // a floor against the mechanism breaking, which a few songs move (31 to 54 over 128 songs at offsets 0, 924000000 and 942000000)
        Console.WriteLine($"{approaches.Length} approaches planed by soloists that do not plane");
        await Assert.That(approaches.Length).IsGreaterThan(4);
    }

    /// <summary>How a solo stacks its notes, by its facets: the soloists that can and that plane, and the share of their notes stacked by gesture and by voices.</summary>
    [Test]
    [Explicit]
    public async Task ChordReport()
    {
        foreach (var value in new[] { 0.0, 0.25, 0.5, 0.75, 1.0 })
        {
            var notes = TestCorpus.InParallel(Enumerable.Range(0, 128), seed => SoloistNotes(TestCorpus.Get(seed, Facets(1, value)))).SelectMany(x => x).ToArray();
            var soloists = notes.Select(x => x.Soloist).Distinct().ToArray();
            var chordal = notes.Where(x => x.Soloist.ChordRate > 0).ToArray();
            var stacked = chordal.Where(x => IsStacked(x.Note)).ToArray();
            string Share(double part, double whole) => $"{part / Math.Max(1, whole):P0}";
            Console.WriteLine($"  melody {value}: {soloists.Length} soloists, {Share(soloists.Count(x => x.ChordRate > 0), soloists.Length)} on chords, of those planing {Share(soloists.Count(x => x.ChordRate > 0 && x.Planes), soloists.Count(x => x.ChordRate > 0))}; " +
                              $"their notes stacked {Share(stacked.Length, chordal.Length)}, by gesture {string.Join(" ", chordal.Where(x => x.Gesture is not null).GroupBy(x => x.Gesture).OrderBy(x => x.Key).Select(g => $"{g.Key}:{Share(g.Count(x => IsStacked(x.Note)), g.Count())}"))}; " +
                              $"of {stacked.Length} stacked {string.Join(" ", stacked.GroupBy(x => x.Note.Pitches.Length).OrderBy(x => x.Key).Select(g => $"{g.Key} notes:{Share(g.Count(), stacked.Length)}"))}, " +
                              $"planed by a soloist that does not plane, an approach, {Share(stacked.Count(x => !x.Soloist.Planes && x.Note.State.GetStateValue(CompositionStateKinds.LinePlanes) > 0), stacked.Length)}");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     How fast the solos' runs go, by fifth of the melody facet: the share of their notes at each speed, and the longest
    ///     any run keeps up a speed of 32nds or faster, in beats.
    /// </summary>
    [Test]
    [Explicit]
    public async Task SpeedReport()
    {
        static double MelodyOf(CorpusSong song) => song.Unconventionality[Facet.Melody];
        var drawn = TestCorpus.Measure(512, song => Plans(song).Select(x => (Fifth: Math.Clamp((int)(MelodyOf(song) * 5), 0, 4), x.Plan)).ToArray()).SelectMany(x => x)
            .Concat(TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Plans(TestCorpus.Get(seed, Facets(1, 1))).Select(x => (Fifth: 5, x.Plan)).ToArray()).SelectMany(x => x))
            .ToArray();
        foreach (var band in drawn.GroupBy(x => x.Fifth).OrderBy(x => x.Key))
        {
            var runs = band.SelectMany(x => x.Plan).Where(x => x.Gesture == SoloGesture.Run).ToArray();
            var notes = runs.Sum(x => (x.End - x.Start) * x.Speed);
            var shares = runs.GroupBy(x => x.Speed).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Sum(r => (r.End - r.Start) * r.Speed) / notes:P0}");
            // the longest stretch a run keeps to one fast speed, segment after segment
            var longest = band.Select(x => x.Plan).SelectMany(plan => plan.Select((s, i) => (s, i)).Where(x => x.s.Gesture == SoloGesture.Run && x.s.Speed >= 8)
                .Select(x => plan.Skip(x.i).TakeWhile((s, k) => s.Gesture == SoloGesture.Run && s.Speed == x.s.Speed && (k == 0 || s.GoesOn)).Sum(s => s.End - s.Start))).DefaultIfEmpty().Max();
            Console.WriteLine($"  {(band.Key == 5 ? "melody 1 given" : $"melody {band.Key}/5")}, {runs.Length} run segments: notes at {string.Join(", ", shares)} a beat; longest at 32nds or faster {longest:F1} beats");
        }

        await Task.CompletedTask;
    }

    /// <summary>The solos' gestures, by fifth of the melody facet: each gesture's share, the notes a beat, how far the intensity swings, and the share of solos of their own.</summary>
    [Test]
    [Explicit]
    public async Task GestureReport()
    {
        static double MelodyOf(CorpusSong song) => song.Unconventionality[Facet.Melody];
        var solos = TestCorpus.Measure(512, song => Gestures(song).Select(x => (Fifth: Math.Clamp((int)(MelodyOf(song) * 5), 0, 4), Solo: x)).ToArray()).SelectMany(x => x).ToArray();
        foreach (var band in solos.GroupBy(x => x.Fifth).OrderBy(x => x.Key))
        {
            var segments = band.SelectMany(x => x.Solo.Segments).ToArray();
            var shares = segments.GroupBy(x => x.Gesture).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count() / (double)segments.Length:P0}");
            var swing = band.SelectMany(x => x.Solo.Segments.Zip(x.Solo.Segments.Skip(1), (a, b) => Math.Abs(b.Intensity - a.Intensity))).DefaultIfEmpty().Average();
            Console.WriteLine($"  melody {band.Key}/5, {band.Count()} solos, own {band.Count(x => x.Solo.IsOwn) / (double)band.Count():P0}: {string.Join(", ", shares)}; intensity swings {swing:F2} a segment");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     Soloists together in unison double the first's line whole, its quick notes too, where a harmony leaves some out
    ///     (<see cref="Solos.LeftOutChance" />): a calibration over Metal's solos given two soloists together, as a stage after
    ///     may edit a note.
    /// </summary>
    [Test]
    public async Task SoloistsInUnison_DoubleTheLineWhole()
    {
        var metal = GenrePresets.With("metal", GenreChoices.SoloShare, ("together", 1));
        var genre = metal with { Choices = metal.Choices.SetItem(GenreChoices.SoloCount.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("two", new ByConvention(1, 1, 1))) };
        var (unison, doubled, harmony, harmonised) = (0, 0, 0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 128), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        foreach (var (index, plan) in song.Solos.Where(x => x.Value is { Mode: SoloMode.Together, Soloists.Length: 2 } && !x.Value.Soloists.Contains(TrackRole.Drum)))
        {
            var span = song.Map.Sections[index];
            double[] At(TrackRole part) => [..song.Song.Notes!.GetValueOrDefault(song.Song.Track(part))?.Where(x => span.IsWithin(x.Position) && x.Position < span.End - 1e-9).Select(x => Math.Round(x.Position, 4)).Distinct() ?? []];
            var (first, second) = (At(plan.Soloists[0]), At(plan.Soloists[1]).ToHashSet());
            if (plan.Step == 0)
                (unison, doubled) = (unison + first.Length, doubled + first.Count(second.Contains));
            else
                (harmony, harmonised) = (harmony + first.Length, harmonised + first.Count(second.Contains));
        }

        Console.WriteLine($"in unison {doubled} of {unison} of the first's notes doubled, in harmony {harmonised} of {harmony}");
        // measured 100% in unison (420 notes), 31% in harmony, October 2026
        await Assert.That(unison).IsGreaterThan(100);
        await Assert.That(doubled / (double)unison).IsGreaterThan(0.9);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var songs = TestCorpus.Range(512);
        foreach (var band in songs.GroupBy(x => Math.Clamp((int)(x.Unconventionality[Facet.Form] * 5), 0, 4)).OrderBy(x => x.Key))
            Console.WriteLine($"  form {band.Key}/5, {band.Count()} songs: with a solo {band.Count(x => !x.Solos.IsEmpty) / (double)band.Count():P0}, solos a song {band.Average(x => x.Solos.Count):F2}");
        foreach (var band in songs.GroupBy(x => Math.Clamp((int)(x.Unconventionality[Facet.Melody] * 5), 0, 4)).OrderBy(x => x.Key))
        {
            var soloists = band.SelectMany(x => x.Solos.Values).SelectMany(x => x.Soloists).ToArray();
            Console.WriteLine($"  melody {band.Key}/5, {soloists.Length} soloists: {string.Join(", ", soloists.GroupBy(x => x).OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {x.Count() / (double)soloists.Length:P0}"))}");
        }

        var solos = songs.SelectMany(x => x.Solos.Values).ToArray();
        Console.WriteLine($"soloists: {string.Join(", ", solos.SelectMany(x => x.Soloists).GroupBy(x => x).OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {x.Count()}"))}; " +
                          $"several {solos.Count(x => x.Soloists.Length > 1)}, together {solos.Count(x => x.Soloists.Length > 1 && x.Mode == SoloMode.Together)}");
        await Task.CompletedTask;
    }

    /// <summary>
    ///     A song ending on a pitched solo the melody rests in ends on its soloist: the ending, which plays as the last
    ///     section, its final note and a cadenza's run the first soloist's, the melody silent in it.
    /// </summary>
    [Test]
    public async Task ASongEndingOnASolo_EndsOnItsSoloist()
    {
        var songs = TestCorpus.Stream(256).Concat(TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre("jazz")))));
        var ending = 0;
        foreach (var song in songs)
        {
            var last = song.Map.Sections.Length - 1;
            if (song.Map.Ending.Duration <= 1e-9 || !song.Solos.TryGetValue(last, out var solo) || solo.IsDrumSolo || solo.Soloists.Contains(TrackRole.Melody)
                || song.Song.TrackDefinitions.Values.All(x => x.Role != TrackRole.Melody))
                continue;
            var (start, end) = (song.Map.Ending.Start, song.Map.Ending.Start + song.Map.Ending.Duration);
            int In(TrackRole role) => song.Song.Notes!.GetValueOrDefault(song.Track(role))?.Count(x => x.Position >= start - 1e-9 && x.Position < end - 1e-9) ?? 0;
            if (song.Trace.All(x => x.Point != TracePoints.SoloLine || x.Value is not (int index, int notes) || index != last || notes == 0))
                continue;
            ending++;
            await Assert.That(In(TrackRole.Melody)).IsEqualTo(0).Because($"seed {song.Seed}, {song.Map.Ending.Kind}");
            await Assert.That(In(solo.Soloists[0])).IsGreaterThan(0).Because($"seed {song.Seed}, {song.Map.Ending.Kind}, {solo.Soloists[0]}");
            // raised as the solo's last note before it was, so that the song's last note sounds where the solo played
            var notes = song.Song.Notes![song.Track(solo.Soloists[0])];
            if (notes.LastOrDefault(x => x.Position < start - 1e-9 && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 1).Value is { } before)
                foreach (var note in notes.Where(x => x.Position >= start - 1e-9 && x.Position < end - 1e-9))
                    await Assert.That(note.Value.State.GetStateValue(CompositionStateKinds.LineRaise)).IsEqualTo(before.State.GetStateValue(CompositionStateKinds.LineRaise))
                        .Because($"seed {song.Seed} at {note.Position}");
        }

        Console.WriteLine($"{ending} songs ending on a pitched solo");
        await Assert.That(ending).IsGreaterThan(3);
    }

    /// <summary>A rule: a genre's solo margin from none at <c>dynamics.solo</c>'s least to twice the songs' at its most, the songs' own in no genre (<see cref="Solos.MarginOf" />).</summary>
    [Test]
    public async Task AGenresSoloMargin_IsNoneAtItsLeast_TwiceTheSongsAtItsMost()
    {
        Genre Solo(double value) => Genre.Read(new Dictionary<string, IReadOnlyDictionary<string, ByConvention>>
            { [GenreChoices.Dynamics.Name] = new Dictionary<string, ByConvention> { ["solo"] = new(value, value, value) } }, out _)!;

        await Assert.That(Solos.MarginOf(Genre.None)).IsEqualTo(Solos.Margin);
        await Assert.That(Solos.MarginOf(Solo(0))).IsEqualTo(0).Within(1e-12);
        await Assert.That(Solos.MarginOf(Solo(0.5))).IsEqualTo(Solos.Margin).Within(1e-12);
        await Assert.That(Solos.MarginOf(Solo(1))).IsEqualTo(2 * Solos.Margin).Within(1e-12);
    }

    /// <summary>
    ///     A calibration: a pitched soloist that settles pauses right after a run less often than one that does not, the same
    ///     songs' solos, of their runs followed by another gesture in their phrase (<see cref="SoloLines.PauseAfterRunOdds" />).
    /// </summary>
    [Test]
    public async Task ASettlingSoloist_PausesAfterItsRunsLessOften()
    {
        Genre Settles(double chance) => Genre.Read(new Dictionary<string, IReadOnlyDictionary<string, ByConvention>>
            { [GenreChoices.SoloPatterns.Name] = new Dictionary<string, ByConvention> { ["settles"] = new(chance, chance, chance) } }, out _)!;
        (int Paused, int Runs) Measure(Genre genre) => TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
            {
                var song = TestCorpus.Get(seed, new SongOverrides(Genre: genre, Facets: TestCorpus.FacetsOf((Facet.Form, 1))));
                var (paused, runs) = (0, 0);
                foreach (var (_, _, plan) in song.Trace.Where(x => x.Point == TracePoints.SoloGestures).Select(x => ((int Index, bool IsOwn, SoloLines.Segment[] Plan))x.Value!))
                foreach (var (run, next) in plan.Zip(plan.Skip(1)).Where(x => x.First.Gesture == SoloGesture.Run && x.Second.Phrase == x.First.Phrase))
                    (paused, runs) = (paused + (next.Gesture == SoloGesture.Pause ? 1 : 0), runs + 1);
                return (paused, runs);
            })
            .Aggregate((0, 0), (sum, x) => (sum.Item1 + x.paused, sum.Item2 + x.runs));
        var (settling, restless) = (Measure(Settles(1)), Measure(Settles(0)));
        var (settled, unsettled) = (settling.Paused / (double)Math.Max(1, settling.Runs), restless.Paused / (double)Math.Max(1, restless.Runs));
        Console.WriteLine($"runs followed by a pause in their phrase: settling {settling.Paused} of {settling.Runs} ({settled:P1}), not {restless.Paused} of {restless.Runs} ({unsettled:P1})");
        await Assert.That(settling.Runs).IsGreaterThan(100);
        await Assert.That(restless.Runs).IsGreaterThan(100);
        // seen 3.6% against 9.8% and 3.7% against 10.5% at offsets 0 and a million
        await Assert.That(settled).IsLessThan(unsettled * 0.6);
    }
}

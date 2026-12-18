using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Arrangements;

public sealed class PolymeterTest
{
    /// <summary>Songs of a genre playing a polymeter in every section it may, for the rules that look at polymeters alone.</summary>
    private static CorpusSong[] Polymetric() =>
        TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: TestCorpus.Always(GenreChoices.Polymeter, "sections"))));

    [Test]
    public async Task AGenreNamingOnlyCellsItsBarDivides_PlaysTheSongsCells()
    {
        // 3/4's twelve 16ths, which a cell of three or six divides
        var choices = ImmutableDictionary<string, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty
            .Add(GenreChoices.Polymeter.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add("sections", new(1, 1, 1)))
            .Add(GenreChoices.PolymeterCell.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty
                .Add(Polymeter.NameOf(3), new(1, 1, 1)).Add(Polymeter.NameOf(6), new(1, 1, 1)))
            .Add(GenreChoices.Meter.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add("3/4", new(1, 1, 1)));
        // the meter the genre gives, an edited song's set left out
        var songs = TestCorpus.InParallel(Enumerable.Range(0, 16), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: new Genre(choices)))));
        var plans = songs.SelectMany(song => song.Map.Sections.Where(x => song.PolymeterPlans.ContainsKey(x.SectionId)).Select(x => (song.PolymeterPlans[x.SectionId], Bar: x.Meter.Groups.Sum()))).ToArray();
        // a cycle drifting against the bar, the songs' cells', never one of the genre's dividing ones alone nor a composite of
        // them only
        foreach (var (plan, bar) in plans)
        {
            await Assert.That(bar % plan.Sixteenths != 0 && plan.Sixteenths % bar != 0).IsTrue();
            await Assert.That(plan.Cells.All(x => x is 3 or 6)).IsFalse().Because(string.Join("+", plan.Cells));
        }

        await Assert.That(plans.Length).IsGreaterThan(0);
    }

    [Test]
    public async Task APolymetricPart_PlaysItsCycleCellByCellAcrossTheBars_FromEveryFramesStart_EachCellItsFirstsMotifCut()
    {
        var (checkedSections, composite, frames) = (0, 0, 0);
        foreach (var song in TestCorpus.Stream(256))
            foreach (var (span, plan) in RiffCycles(song))
            {
                // a cycle that drifts against the bar, neither dividing it nor a whole number of them
                var bar = span.Meter.Groups.Sum();
                await Assert.That(bar % plan.Sixteenths != 0 && plan.Sixteenths % bar != 0).IsTrue().Because($"seed {song.Seed}, {string.Join("+", plan.Cells)} in {bar}");
                frames += await AssertPlaysItsCycle(song, span, plan);
                checkedSections++;
                if (plan.Cells.Length > 1)
                    composite++;
            }

        await Assert.That(checkedSections).IsGreaterThan(3);
        await Assert.That(frames).IsGreaterThan(3);
        await Assert.That(composite).IsGreaterThan(0);
    }

    /// <summary>
    ///     A genre's cycle closing on the bar fills the fewest bars dividing its pattern's that hold its cell twice, the cell
    ///     played as often as they hold and the rest a closing cell of a dotted 8th or more, its snare keeping its own beats,
    ///     and its riff plays it cell by cell as a drifting one's does.
    /// </summary>
    [Test]
    public async Task AGenresCycleClosingOnTheBar_FillsWholeBars_ItsCellAgainAndTheRestClosing_PlayedCellByCell()
    {
        var songs = TestCorpus.InParallel(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: TestCorpus.Always(GenreChoices.Polymeter, "sections", "closes"))));
        var (checkedSections, frames) = (0, 0);
        Console.WriteLine(string.Join(", ", songs.SelectMany(song => song.Map.Sections.Where(x => song.PolymeterPlans.ContainsKey(x.SectionId)).DistinctBy(x => x.SectionId)
                .Select(x => $"{string.Join("+", song.PolymeterPlans[x.SectionId].Cells)} in {x.Meter.Groups.Sum()}"))
            .GroupBy(x => x).OrderByDescending(x => x.Count()).Take(16).Select(x => $"{x.Key} {x.Count()}")));
        foreach (var song in songs)
        {
            foreach (var (span, plan) in Cycles(song))
            {
                var bar = span.Meter.Groups.Sum();
                var because = $"seed {song.Seed}, {string.Join("+", plan.Cells)} in {bar}";
                // a cell its pattern's bars hold nowhere twice, 23 in four bars of 3/4, drifting as drawn
                if (Polymeter.Closing(plan.Cells[0], bar, span.Meter.PatternBarCount) is null)
                {
                    await Assert.That(plan.Sixteenths % bar).IsNotEqualTo(0).Because(because);
                    continue;
                }

                await Assert.That(plan.Sixteenths % bar).IsEqualTo(0).Because(because);
                await Assert.That(plan.Cells.Length).IsGreaterThan(2).Because(because);
                await Assert.That(plan.Cells[..^1].All(x => x == plan.Cells[0]) && plan.Cells[^1] >= 3 && plan.Cells[^1] < plan.Cells[0] + 3 && !plan.Grows && !plan.Snare).IsTrue().Because(because);
                // every frame holding it whole, its pattern's bars a whole number of the cycle's
                await Assert.That(span.Meter.PatternBarCount % (plan.Sixteenths / bar)).IsEqualTo(0).Because(because);
            }

            foreach (var (span, plan) in RiffCycles(song))
            {
                frames += await AssertPlaysItsCycle(song, span, plan);
                checkedSections++;
            }
        }

        await Assert.That(checkedSections).IsGreaterThan(3);
        await Assert.That(frames).IsGreaterThan(3);
    }

    /// <summary>The appearances that play a cycle, with it, each as it plays it, its own variant's or its section's.</summary>
    private static IEnumerable<(SectionSpan Span, Polymeter.Plan Plan)> Cycles(CorpusSong song) =>
        song.Map.Sections.Select((span, index) => (span, Plan: song.PolymeterAt(index))).Where(x => x.Plan is not null).Select(x => (x.span, x.Plan!));

    /// <summary>The appearances whose riff plays a cycle, with it, but a solo's.</summary>
    private static IEnumerable<(SectionSpan Span, Polymeter.Plan Plan)> RiffCycles(CorpusSong song) =>
        Cycles(song).Where(x => x.Plan.Parts.Contains(TrackRole.Riff) && !song.IsSolo(x.Span));

    /// <summary>Asserts the riff plays its section's cycle cell by cell from every frame's start, each cell its first's motif cut; the frames checked.</summary>
    private static async Task<int> AssertPlaysItsCycle(CorpusSong song, SectionSpan span, Polymeter.Plan plan)
    {
        var frames = 0;
        var frame = (plan.Patterns == Polymeter.Plan.Section ? span.Duration : span.Meter.PatternDuration * plan.Patterns);
        for (var start = span.Start; start < span.End - 1e-9; start += frame)
        {
            var length = Math.Min(frame, span.End - start);
            // a riff resting through the song has none
            var onsets = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Riff), EventTimeline.Create<RealizedNote>(0)).Select(x => Math.Round(x.Position - start, 6)).Where(x => x >= -1e-6 && x < length - 1e-6).ToArray();
            // the cells in turn from the frame's start, and the motif as the longest plays it whole where it first does
            var cells = new List<(double At, double Length)>();
            for (var (cell, at) = (0, 0.0); at < length - 1e-9; at += cells[^1].Length)
                cells.Add((at, plan.CellAt(cell++) * 0.25));
            // the fullest that plays, the first of those, as a part resting through the frame's start, a texture's, comes in on a
            // later cell, and one cut within a cell, a response in the gaps of a call, plays only part of it there
            int Sounding((double At, double Length) cell) => onsets.Count(x => x >= cell.At - 1e-6 && x < cell.At + cell.Length - 1e-6);
            var whole = cells.Where(x => x.Length.Equals(plan.Longest * 0.25) && x.At + x.Length <= length + 1e-9).ToArray();
            var longest = whole.Length > 0 && whole.Max(Sounding) > 0 ? whole.First(x => Sounding(x) == whole.Max(Sounding)) : whole.FirstOrDefault();
            // where the longest fits in no whole cell, the first's motif cut to the frame, as the generator takes it,
            // where the first is the longest; no motif to check otherwise
            if (longest == default)
            {
                if (cells[0].Length < plan.Longest * 0.25)
                    continue;
                longest = (0, Math.Min(cells[0].Length, length));
            }

            var motif = onsets.Where(x => x >= longest.At - 1e-6 && x < longest.At + longest.Length - 1e-6).Select(x => Math.Round(x - longest.At, 6)).ToHashSet();
            // a part silent there, coming in later in the frame, its first note on every cell's start
            if (motif.Count == 0)
                motif = [0];
            // every cell's notes the motif's, cut to its length
            foreach (var (at, cellLength) in cells)
                await Assert.That(onsets.Where(x => x >= at - 1e-6 && x < at + cellLength - 1e-6).All(x => motif.Contains(Math.Round(x - at, 6))))
                    .IsTrue().Because($"seed {song.Seed} at {start + at}");
            frames++;
        }

        return frames;
    }

    [Test]
    public async Task ThePolymetersChords_JoinItsCycle_ByTheirRhythm_TheLongerItsCellsTheOftener()
    {
        var (joined, plans, longJoined, longPlans, checkedFrames) = (0, 0, 0, 0, 0);
        foreach (var song in Polymetric())
        foreach (var (span, plan) in Cycles(song))
        {
            if (song.IsSolo(span))
                continue;

            plans++;
            var isLong = plan.Cells.Average() >= 6;
            longPlans += isLong ? 1 : 0;
            if (!plan.Parts.Contains(TrackRole.Chords))
                continue;

            joined++;
            longJoined += isLong ? 1 : 0;
            // the chords' events, as decided, every one in a frame the first cell's again from where its cell starts
            var events = song.Song.TrackEventStateTimelineMap.TrackTimelineMap.GetValueOrDefault(song.Track(TrackRole.Chords))?.EventTimeline.Select(x => x.Position).ToArray() ?? [];
            var frame = (plan.Patterns == Polymeter.Plan.Section ? span.Duration : span.Meter.PatternDuration * plan.Patterns);
            for (var start = span.Start; start < span.End - 1e-9; start += frame)
            {
                var end = Math.Min(start + frame, span.End);
                var cells = new List<(double At, double Length)>();
                for (var (cell, at) = (0, start); at < end - 1e-9; at += cells[^1].Length)
                    cells.Add((at, plan.CellAt(cell++) * 0.25));
                // the motif as the longest cell plays it whole where it first does, and the first cell its start, as every
                // cell plays it cut to its length; a frame whose either cell reaches into a bar the part sits out, which
                // misses what falls there, left unchecked
                var longest = cells.FirstOrDefault(x => x.Length.Equals(plan.Longest * 0.25) && x.At + x.Length <= end + 1e-9);
                if (longest == default)
                    continue;
                bool Rests((double At, double Length) c) => Enumerable.Range(span.BarOf(c.At), span.BarOf(c.At + c.Length - 1e-6) - span.BarOf(c.At) + 1)
                    .Any(bar => !events.Any(x => span.BarOf(x) == bar && x >= span.Start - 1e-9 && x < span.End - 1e-9));
                if (Rests(longest) || Rests(cells[0]))
                    continue;
                HashSet<double> Offsets((double At, double Length) c) => events.Where(x => x >= c.At - 1e-9 && x < c.At + c.Length - 1e-9).Select(x => Math.Round(x - c.At, 6)).ToHashSet();
                var motif = Offsets(longest).Union(Offsets(cells[0])).ToHashSet();
                if (motif.Count == 0)
                    motif = [0];
                checkedFrames++;
                foreach (var onset in events.Where(x => x >= start - 1e-9 && x < end - 1e-9))
                {
                    var cell = cells.FindLastIndex(x => x.At <= onset + 1e-9);
                    await Assert.That(motif.Contains(Math.Round(onset - cells[cell].At, 6))).IsTrue().Because($"seed {song.Seed} at {onset}");
                }
            }
        }

        var (longShare, shortShare) = (longJoined / (double)Math.Max(1, longPlans), (joined - longJoined) / (double)Math.Max(1, plans - longPlans));
        Console.WriteLine($"chords joining: {longJoined} of {longPlans} long-celled plans ({longShare:P0}), {joined - longJoined} of {plans - longPlans} short-celled ({shortShare:P0}), {checkedFrames} frames checked");
        await Assert.That(joined).IsGreaterThan(5);
        await Assert.That(checkedFrames).IsGreaterThan(5);
        // seen 36% against 28% and 46% against 34% of 298 to 345 long-celled and 215 to 243 short-celled plans, at offsets 0 and a million
        await Assert.That(longShare).IsGreaterThan(shortShare);
    }

    [Test]
    public async Task ASnareOnTheCycle_StrikesOnlyItsCellsStarts()
    {
        var (checkedSections, struck) = (0, 0);
        // and its group's other drums, but one bound to the kick, a clap doubling it, which plays the kick's cycle (seed 60 at 0,
        // a beat after the cells), judged where the kick strikes; and one bound to another drum outside the group, which
        // plays as its lead does, judged where its lead strikes (seed 44 at 514 at offset 20805000000, a clap doubling a drum
        // the cycle leaves as it is)
        var snares = DrumGroups.Snare.Drums.Select(DrumGroups.GetTrackNumber).ToHashSet();
        var heads = DrumGroups.SnareHeads.ToHashSet();
        var kicks = DrumGroups.Kick.Drums.Select(DrumGroups.GetTrackNumber).ToHashSet();
        foreach (var song in Polymetric())
        foreach (var (span, plan) in Cycles(song))
        {
            var leads = song.EntryAt(TracePoints.Doubles, Array.IndexOf([..song.Map.Sections], span))?.Value is ImmutableDictionary<int, Doubling> doubles
                ? doubles.Where(x => snares.Contains(x.Key) && !heads.Contains(x.Key)).Select(x => x.Value.Lead).Where(x => !snares.Contains(x)).ToHashSet()
                : [];
            if (!plan.Snare || song.IsSolo(span))
                continue;

            var frame = (plan.Patterns == Polymeter.Plan.Section ? span.Duration : span.Meter.PatternDuration * plan.Patterns);
            var starts = new HashSet<double>();
            for (var start = span.Start; start < span.End - 1e-9; start += frame)
            for (var (cell, at) = (0, start); at < Math.Min(start + frame, span.End) - 1e-9; at += plan.CellAt(cell++) * 0.25)
                starts.Add(Math.Round(at, 6));
            // but in the bar before a line, a phrase's end, which the fill takes, and on a phrase's first beat, where it lands
            bool Landing(double position) => Math.Abs(Math.IEEERemainder(position - span.Start, span.Meter.PhraseDuration)) < 1e-6 && position > span.Start + 1e-9;
            var kicked = song.Song.Notes!.Where(x => kicks.Contains(x.Key) || leads.Contains(x.Key)).SelectMany(x => x.Value).Select(x => Math.Round(x.Position, 6)).ToHashSet();
            var notes = song.Song.Notes!.Where(x => snares.Contains(x.Key)).SelectMany(x => x.Value.Where(n => heads.Contains(x.Key) || !kicked.Contains(Math.Round(n.Position, 6))))
                .Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.LastBar - 1e-9 && (x.Position - span.Start) % span.Meter.PhraseDuration < (span.Meter.PhraseBars - 1) * span.Meter.BarDuration
                            && !Landing(x.Position)).ToArray();
            await Assert.That(notes.All(x => starts.Contains(Math.Round(x.Position, 6)))).IsTrue().Because($"seed {song.Seed} at {span.Start}");
            checkedSections++;
            struck += notes.Length;
        }

        Console.WriteLine($"{checkedSections} sections of a snare on the cycle, {struck} strokes");
        await Assert.That(checkedSections).IsGreaterThan(3);
        // seen 5,222 and 4,222 strokes in 232 and 228 sections at offsets 0 and a million
        await Assert.That(struck).IsGreaterThan(checkedSections);
    }

    [Test]
    public async Task AGenrePlayingAPolymeter_PlaysItInItsPlainestSongs_ThePlainestCells_TheKickAndTheBassWithIt()
    {
        var genre = new Genre(ImmutableDictionary<string, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty
            .Add(GenreChoices.Polymeter.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add("sections", new(1, 1, 1))));
        // as the plainest songs draw them, an edited song's set left out
        var songs = TestCorpus.InParallel(Enumerable.Range(0, 16), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Base: 0, Genre: genre))));
        // every plainest song playing one
        await Assert.That(songs.All(x => !x.PolymeterPlans.IsEmpty)).IsTrue();
        foreach (var (plan, drums, bass) in songs.SelectMany(x => x.PolymeterPlans.Values.Select(plan => (plan, x.PlaysDrums, !x.Absent.Contains(TrackRole.Bass)))))
        {
            // the bass in the riff's cycle, where the song has a bass
            await Assert.That(plan.Parts.Contains(TrackRole.Bass) || !bass).IsTrue().Because(string.Join(", ", plan.Parts));
            await Assert.That(plan.Cells.All(x => x is 3 or 6)).IsTrue().Because(string.Join("+", plan.Cells));
            // the kick with the riff, where the song has drums
            await Assert.That(plan.Kick || !plan.Parts.Contains(TrackRole.Riff) || !drums).IsTrue();
            await Assert.That(plan.Grows || plan.Snare).IsFalse();
        }
    }

    /// <summary>
    ///     Djent's cycles in the cells it names, its long odd ones, 13 and 17, among them, which the songs' own reach rarely
    ///     or never (measured over 64: 28% of its cells).
    /// </summary>
    [Test]
    public async Task DjentsPolymeters_PlayItsCells_ItsLongOddOnesAmongThem()
    {
        var plans = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre("djent"))))
            .SelectMany(x => x.PolymeterPlans.Values).ToArray();
        var cells = plans.SelectMany(x => x.Cells).ToArray();
        Console.WriteLine($"{plans.Length} polymeters, cells {string.Join(", ", cells.GroupBy(x => x).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count()}"))}, 13 or 17 {cells.Count(x => x is 13 or 17) / (double)cells.Length:P0}");
        await Assert.That(cells.All(x => x != 10)).IsTrue();
        await Assert.That(cells.Count(x => x is 13 or 17)).IsGreaterThan(cells.Length / 10);
    }

    [Test]
    public async Task ThePlainestSongs_PlayNoPolymeter()
    {
        foreach (var seed in Enumerable.Range(0, 8))
            await Assert.That(TestCorpus.Get(seed, new SongOverrides(Base: 0)).PolymeterPlans).IsEmpty();
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var sections = TestCorpus.Measure(1024, song =>
        {
            var plans = song.PolymeterPlans;
            return song.Trace.Where(x => x.Point == TracePoints.SectionUnconventionality).DistinctBy(x => x.Section)
                .Select(x => (Band: Math.Clamp((int)(((Unconventionality)x.Value!)[Facet.Feel] * 5), 0, 4), Plan: plans.GetValueOrDefault(x.Section),
                    Bar: song.Map.Sections.First(s => s.SectionId == x.Section).Meter.Groups.Sum()))
                .ToArray();
        }).SelectMany(x => x).ToArray();

        foreach (var band in sections.GroupBy(x => x.Band).OrderBy(x => x.Key))
            Console.WriteLine($"  feel {band.Key}/5, {band.Count()} sections: polymeter {band.Count(x => x.Plan is not null) / (double)band.Count():P1}");
        var plans = sections.Select(x => x.Plan).OfType<Polymeter.Plan>().ToArray();
        Console.WriteLine($"  lengths {string.Join(", ", plans.GroupBy(x => x.Sixteenths).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count()}"))}; " +
                          $"parts {string.Join(", ", plans.GroupBy(x => string.Join("+", x.Parts) + (x.Kick ? "+kick" : "")).OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {x.Count()}"))}");
        Console.WriteLine($"  the chords with them {plans.Count(x => x.Parts.Contains(TrackRole.Chords)) / (double)plans.Length:P0}, of cells of 6 or more {plans.Count(x => x.Cells.Average() >= 6 && x.Parts.Contains(TrackRole.Chords)) / (double)Math.Max(1, plans.Count(x => x.Cells.Average() >= 6)):P0}, shorter {plans.Count(x => x.Cells.Average() < 6 && x.Parts.Contains(TrackRole.Chords)) / (double)Math.Max(1, plans.Count(x => x.Cells.Average() < 6)):P0}");
        Console.WriteLine($"  {plans.Length} polymeters: the bass with the riff {plans.Count(x => x.Parts.Contains(TrackRole.Riff) && x.Parts.Contains(TrackRole.Bass)) / (double)Math.Max(1, plans.Count(x => x.Parts.Contains(TrackRole.Riff))):P0}, the snare {plans.Count(x => x.Snare) / (double)plans.Length:P0}, the kick with them {plans.Count(x => x.Kick) / (double)plans.Length:P0}, frames {string.Join(", ", plans.Where(x => x.Patterns != Polymeter.Plan.Section).GroupBy(x => x.Patterns).OrderBy(x => x.Key).Select(x => $"{x.Key} patterns {x.Count() / (double)plans.Length:P0}"))}, " +
                          $"running on {plans.Count(x => x.Patterns == Polymeter.Plan.Section) / (double)plans.Length:P0}, growing {plans.Count(x => x.Grows) / (double)plans.Length:P0}, composite {plans.Count(x => x.Cells.Length > 1) / (double)plans.Length:P0}, closing on the bar {sections.Count(x => x.Plan is { } p && p.Sixteenths % x.Bar == 0) / (double)plans.Length:P0}: {string.Join(", ", plans.Where(x => x.Cells.Length > 1).Select(x => string.Join("+", x.Cells)).GroupBy(x => x).OrderByDescending(x => x.Count()).Take(12).Select(x => $"{x.Key} {x.Count()}"))}");
        await Task.CompletedTask;
    }

    /// <summary>The genres of driven riffs, whose polymeters the rule below plays.</summary>
    private static readonly string[] DrivenGenres = ["rock", "metal", "djent", "nuMetal", "punk"];

    /// <summary>A part playing a polymeter in a section plays in it wherever it plays there without the cycle.</summary>
    [Test]
    public async Task APartPlayingAPolymeter_PlaysInEverySectionItPlaysOtherwise()
    {
        var sections = 0;
        foreach (var genre in DrivenGenres)
            foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre(genre)))))
            {
                var plans = song.PolymeterPlans;
                var spans = song.Map.Sections.Where(x => plans.ContainsKey(x.SectionId)).ToArray();
                if (spans.Length == 0)
                    continue;

                // the song with its sections in their bars, where every part plays what it plays without the cycle
                var unrolled = SongGenerator.GenerateSong(TestCorpus.SongSeed(song.Seed), TestCorpus.Overrides(TestCorpus.SongSeed(song.Seed), new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre(genre))),
                    new HashSet<string> { "Polymeter" }, (_, _) => { }, CancellationToken.None);
                foreach (var span in spans)
                foreach (var part in plans[span.SectionId].Parts.Where(x => unrolled.Notes!.GetValueOrDefault(unrolled.Track(x))?.Any(n => n.Position >= span.Start && n.Position < span.End) ?? false))
                {
                    sections++;
                    await Assert.That(song.Song.Notes!.GetValueOrDefault(song.Track(part))?.Any(x => x.Position < span.End - 1e-9 && x.Position + x.Value.Duration > span.Start + 1e-6) ?? false).IsTrue().Because($"{genre} seed {song.Seed}, {part} in the section at {span.Start}");
                }
            }

        await Assert.That(sections).IsGreaterThan(10);
    }
}

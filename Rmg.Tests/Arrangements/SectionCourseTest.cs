using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>
///     A section's course and its first reader, the loop's gate (<see cref="SectionCourses" />): the rule that a coursed
///     section's looping parts play their notes as long as its course has them in each phrase, and how much more a Techno
///     section's note lengths move along it than the same songs' without it.
/// </summary>
public sealed class SectionCourseTest
{
    private const int SongCount = 64;

    /// <summary>The genre that names it.</summary>
    private const string Named = "techno";

    /// <summary>The parts whose notes loop, which the gate cuts: the riff, its twin and the bass, and a chord part breaking its chords.</summary>
    private static bool Loops(TrackRole role) => role is TrackRole.Riff or TrackRole.RiffTwin or TrackRole.Bass or TrackRole.Chords or TrackRole.Rhythm;

    /// <summary>Techno with every section on one course, at every end.</summary>
    private static Genre On(SectionCourse course) =>
        GenrePresets.With(Named, GenreChoices.Course, (GenreChoices.Name(course.ToString()), 1));

    /// <summary>A song's sections' courses, by their ids (<see cref="TracePoints.Course" />).</summary>
    private static Dictionary<int, SectionCourse> Courses(CorpusSong song) =>
        song.Trace.Where(x => x.Point == TracePoints.Course).ToDictionary(x => x.Section, x => (SectionCourse)x.Value!);

    /// <summary>
    ///     In a section on a course, every note a looping part plays that its gate cuts sounds the share its course has in the
    ///     note's phrase, or the whole way in a drop's build, and the songs gate notes; none with the courses flat; in middling
    ///     songs and the plainest, given the course at every end, and none at the plainest as Techno has it, flat there.
    /// </summary>
    [Test]
    public async Task ACoursedSection_GatesItsLoopsByPhrase()
    {
        var (gated, plainGated, offGated, plainTechno) = (0, 0, 0, 0);
        var wrong = new List<string>();
        foreach (var (slice, baseValue) in new[] { ("middling", (double?)null), ("plainest", 0.0) })
        foreach (var course in new[] { SectionCourse.Rising, SectionCourse.Falling, SectionCourse.RisingFalling })
        // what the songs draw themselves, an edited corpus's set left out: a push set on moves a phrase's first chord into the
        // phrase before it, its gate the phrase's it leads (seed 1 at offset 0, edited, 19 December)
        foreach (var (on, off, own) in TestCorpus.Streamed(Enumerable.Range(0, baseValue is null ? 8 : 4), seed => (
                     TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Base: baseValue, Genre: On(course)))),
                     TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Base: baseValue, Genre: On(SectionCourse.Flat)))),
                     baseValue is null ? null : TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Base: baseValue, Genre: GenrePresets.Genre(Named)))))))
        {
            offGated += GatedNotes(off).Count();
            plainTechno += own is null ? 0 : Courses(own).Count(x => x.Value != SectionCourse.Flat) + GatedNotes(own).Count();
            var courses = Courses(on);
            var because = $"{slice} {course} seed {on.Seed}";
            foreach (var (span, role, note) in GatedNotes(on))
            {
                gated++;
                plainGated += baseValue == 0 ? 1 : 0;
                var phrases = span.Phrases.Count();
                var share = SectionCourses.Level(courses[span.SectionId], span.PhraseOf(note.Position), phrases) is { } level ? SectionCourses.Share(level) : double.NaN;
                if (note.Value.State.GetStateValue(CompositionStateKinds.GateLength) is var stated && Math.Abs(stated - share) > 1e-9 && Math.Abs(stated - 1) > 1e-9)
                    wrong.Add($"{because}: {role}'s note at {note.Position} in phrase {span.PhraseOf(note.Position) + 1} of {phrases} of section {span.SectionId} ({courses[span.SectionId]}) gated at {stated:F3}, not {share:F3}");
            }
        }

        Console.WriteLine($"{gated} notes gated, {plainGated} of them in the plainest songs; {offGated} with the courses flat, {plainTechno} in Techno's own plainest; {wrong.Count} wrong");
        Console.WriteLine(string.Join("\n", wrong.Take(20)));
        await Assert.That(wrong).IsEmpty();
        await Assert.That(offGated).IsEqualTo(0);
        await Assert.That(plainTechno).IsEqualTo(0);
        await Assert.That(gated).IsGreaterThan(1000);
        await Assert.That(plainGated).IsGreaterThan(0);
    }

    /// <summary>Every note of a looping part in a section's own appearance that its gate cuts, with the appearance and the part.</summary>
    private static IEnumerable<(SectionSpan Span, TrackRole Role, TimelineItem<RealizedNote> Note)> GatedNotes(CorpusSong song)
    {
        var spans = song.Map.Plays.Where(x => x is { IsOwn: true, IsEnding: false }).Select(x => x.Span).ToArray();
        foreach (var (track, notes) in song.Song.Notes!)
            if (song.Song.TrackDefinitions[track].Role is var role && Loops(role))
                foreach (var note in notes.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.GateLength) > 0))
                    if (spans.FirstOrDefault(x => x.IsWithin(note.Position)) is { } span)
                        yield return (span, role, note);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        Measure(Named, GenrePresets.Genre(Named));
        Measure($"{Named} without it", GenrePresets.Without(Named, GenreChoices.Course.Name));
        Measure($"{Named} rising", On(SectionCourse.Rising));
        Example(GenrePresets.Genre(Named));
        await Task.CompletedTask;
    }

    /// <summary>A song's first appearance on a course, its looping parts' notes' mean share of the way to their next note in each phrase.</summary>
    private static void Example(Genre genre)
    {
        foreach (var seed in Enumerable.Range(0, SongCount))
        {
            var song = TestCorpus.Get(seed, new SongOverrides(Genre: genre));
            var courses = Courses(song);
            if (song.Map.Plays.FirstOrDefault(x => x is { IsOwn: true, IsEnding: false } && courses.GetValueOrDefault(x.Span.SectionId) != SectionCourse.Flat && x.Span.Phrases.Count() >= 4) is not { Span: { } span })
                continue;
            Console.WriteLine($"{Named} seed {seed}: section {span.SectionId} from beat {span.Start:0.##}, {span.BarCount} bars, {courses[span.SectionId]}");
            foreach (var (track, notes) in song.Song.Notes!)
            {
                if (!Loops(song.Song.TrackDefinitions[track].Role))
                    continue;
                var items = notes.ToArray();
                var phrases = span.Phrases.Select(phrase => items.Select((x, i) => (Note: x, Next: i + 1 < items.Length ? items[i + 1].Position : double.PositiveInfinity))
                    .Where(x => x.Note.Position >= phrase.Start - 1e-9 && x.Note.Position < phrase.End - 1e-9 && x.Next > x.Note.Position + 1e-9)
                    .Select(x => Math.Min(1, x.Note.Value.Duration / Math.Min(x.Next - x.Note.Position, span.Meter.BarDuration))).DefaultIfEmpty(double.NaN).Average());
                Console.WriteLine($"  {song.Song.TrackDefinitions[track].Role}: {string.Join(" ", phrases.Select(x => $"{x:F2}"))}");
            }

            return;
        }
    }

    /// <summary>How far a bar's notes may differ in their share of the way to their next note from its appearance's first bar's and count as the same.</summary>
    private const double Alike = 0.1;

    /// <summary>
    ///     Of a genre's sections' own appearances of two phrases or more, those on a course, and their bars whose looping parts'
    ///     notes sound a share of the way to their next note, on the average, other than the appearance's first bar's (by more
    ///     than <see cref="Alike" />), each part's bars counted apart.
    /// </summary>
    private static double Measure(string label, Genre genre)
    {
        var (appearances, coursed, bars, differing) = (0, 0, 0, 0);
        foreach (var (a, c, b, d) in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed =>
                 {
                     var song = TestCorpus.Get(seed, new SongOverrides(Genre: genre));
                     var courses = Courses(song);
                     var spans = song.Map.Plays.Where(x => x is { IsOwn: true, IsEnding: false } && x.Span.Phrases.Count() >= 2).Select(x => x.Span).ToArray();
                     var (b, d) = (0, 0);
                     foreach (var (track, notes) in song.Song.Notes!)
                     {
                         if (!Loops(song.Song.TrackDefinitions[track].Role))
                             continue;
                         var items = notes.ToArray();
                         foreach (var span in spans)
                         {
                             // every bar's notes' mean share of the way to their next, a bar of none left out
                             var shares = span.Bars.Select(bar => items.Select((x, i) => (Note: x, Next: i + 1 < items.Length ? items[i + 1].Position : double.PositiveInfinity))
                                     .Where(x => x.Note.Position >= bar.Start - 1e-9 && x.Note.Position < bar.End - 1e-9 && x.Next > x.Note.Position + 1e-9)
                                     .Select(x => Math.Min(1, x.Note.Value.Duration / Math.Min(x.Next - x.Note.Position, span.Meter.BarDuration)))
                                     .DefaultIfEmpty(double.NaN).Average())
                                 .Where(x => !double.IsNaN(x)).ToArray();
                             if (shares.Length < 2)
                                 continue;
                             b += shares.Length - 1;
                             d += shares.Skip(1).Count(x => Math.Abs(x - shares[0]) > Alike);
                         }
                     }

                     return (spans.Length, spans.Count(x => courses.GetValueOrDefault(x.SectionId) != SectionCourse.Flat), b, d);
                 }))
        {
            appearances += a;
            coursed += c;
            bars += b;
            differing += d;
        }

        var share = differing / (double)Math.Max(1, bars);
        Console.WriteLine($"{label}: {appearances} appearances of two phrases or more, {coursed / (double)Math.Max(1, appearances):P1} on a course; of their looping parts' {bars} later bars {share:P1} differ from the first bar's in their notes' length");
        return share;
    }

    /// <summary>
    ///     A calibration: Techno's looping parts' note lengths move along their sections more than the same songs' without
    ///     its courses (the targets in <see cref="Report" />).
    /// </summary>
    [Test]
    public async Task TechnosLoops_MoveAlongTheirSections()
    {
        var with = Measure(Named, GenrePresets.Genre(Named));
        var without = Measure($"{Named} without it", GenrePresets.Without(Named, GenreChoices.Course.Name));
        // seen 41.6% of Techno's later bars differing from their appearance's first at offset 0, 20.9% without its courses, the
        // bars' own lengths' draws; 63.4% with every section rising (30 November 2026)
        await Assert.That(with).IsGreaterThan(without + 0.05);
    }

    /// <summary>The bars a song's courses turn, their starts and their steps (<see cref="TracePoints.FeelTurns" />).</summary>
    private static System.Collections.Immutable.ImmutableArray<(double Start, int Step)> Turns(CorpusSong song) =>
        (System.Collections.Immutable.ImmutableArray<(double Start, int Step)>)song.Trace.Single(x => x.Point == TracePoints.FeelTurns).Value!;

    /// <summary>Post-rock with every section on one course, departing from the song's time in every song.</summary>
    private static Genre PostRock(SectionCourse course) =>
        GenrePresets.With("postRock", (GenreChoices.Course, [(GenreChoices.Name(course.ToString()), 1)]), (GenreChoices.TimeChanges, [("songs", 1)]));

    /// <summary>
    ///     The course's second reader, the time feel: a section departing from the song's time turns its drums a step slower
    ///     in the phrases of an appearance its course is in the lowest third of and a step quicker in its highest, over the
    ///     appearance, so that a rising section's steps never come back down, every turned bar of a phrase alike; a bar turned slower
    ///     plays the kick its first half played, stretched over it, as the same song without the turns has it; and Post-rock's
    ///     courses, which play the feel alone, gate no note.
    /// </summary>
    [Test]
    public async Task ADepartingSectionsFeel_TurnsAStepWithItsCourse_OverItsAppearance()
    {
        var (turned, stretched, kept, gated) = (0, 0, 0, 0);
        var wrong = new List<string>();
        foreach (var course in new[] { SectionCourse.Rising, SectionCourse.Falling, SectionCourse.RisingFalling })
        foreach (var (song, flat) in TestCorpus.Streamed(Enumerable.Range(0, 24), seed => (TestCorpus.Get(seed, new SongOverrides(Genre: PostRock(course))),
                     TestCorpus.Skipping(seed, new SongOverrides(Genre: PostRock(course)), "Feel turns"))))
        {
            gated += GatedNotes(song).Count();
            var turns = Turns(song).ToDictionary(x => Math.Round(x.Start, 6), x => x.Step);
            turned += turns.Count;
            foreach (var play in song.Map.Plays.Where(x => x is { IsOwn: true, IsEnding: false }))
            {
                // each phrase's step, its turned bars' alike, a bar the form wrote into or an odd one left as it is; a rising one's
                // never back down, a falling one's never back up, and one rising and falling quicker to its middle and back
                int[] steps = [..play.Span.Phrases.Select(phrase => play.Span.Bars.Where(x => x.Start >= phrase.Start - 1e-9 && x.Start < phrase.End - 1e-9)
                    .Select(x => turns.GetValueOrDefault(Math.Round(x.Start, 6))).Where(x => x != 0).Distinct().ToArray() switch { [] => 0, [var one] => one, _ => int.MinValue })];
                var because = $"{course} seed {song.Seed}, section {play.Span.SectionId} at {play.Span.Start}: steps {string.Join(" ", steps)}";
                if (steps.Contains(int.MinValue))
                    wrong.Add($"{because}: a phrase's bars turned unlike");
                var peak = steps.Length == 0 ? 0 : Array.IndexOf(steps, steps.Min());
                if (course == SectionCourse.Rising && steps.Zip(steps.Skip(1), (a, b) => b > a).Any(x => x) || course == SectionCourse.Falling && steps.Zip(steps.Skip(1), (a, b) => b < a).Any(x => x)
                    || course == SectionCourse.RisingFalling && (steps.Take(peak + 1).Zip(steps.Skip(1).Take(peak), (a, b) => b > a).Any(x => x) || steps.Skip(peak).Zip(steps.Skip(peak + 1), (a, b) => b < a).Any(x => x)))
                    wrong.Add($"{because}: back the other way");
            }

            // a bar turned slower, but a phrase's last, which a fill may take, its kick its first half's stretched
            var kicks = DrumGroups.Kick.Tracks.ToHashSet();
            double[] Kicks(CorpusSong x, double from, double to) =>
                [..x.Song.Notes!.Where(n => kicks.Contains(n.Key)).SelectMany(n => n.Value).Select(n => n.Position).Where(p => p >= from - 1e-9 && p < to - 1e-9).Distinct().Order()];
            foreach (var (start, step) in turns.Where(x => x.Value > 0))
            {
                var span = song.Map.Plays.First(x => x.Span.IsWithin(start)).Span;
                var bar = span.BarOf(start);
                if ((bar + 1) % span.Meter.PhraseBars == 0)
                    continue;
                var length = span.Bar(bar).End - start;
                double[] expected = [..Kicks(flat, start, start + length / 2).Select(x => start + 2 * (x - start))];
                stretched++;
                kept += expected.SequenceEqual(Kicks(song, start, start + length), new Tolerant()) ? 1 : 0;
            }
        }

        Console.WriteLine($"{turned} bars turned, {kept} of {stretched} turned slower playing their first half's kick stretched, {gated} notes gated; {wrong.Count} wrong");
        Console.WriteLine(string.Join("\n", wrong.Take(20)));
        await Assert.That(wrong).IsEmpty();
        await Assert.That(turned).IsGreaterThan(0);
        await Assert.That(gated).IsEqualTo(0);
        // a calibration: a push or a later stage moving a kick in the bar; seen 94.6% over 72 songs at offset 0
        await Assert.That(kept / (double)Math.Max(1, stretched)).IsGreaterThan(0.8);
    }

    /// <summary>Positions alike within a hair.</summary>
    private sealed class Tolerant : IEqualityComparer<double>
    {
        public bool Equals(double a, double b) => Math.Abs(a - b) < 1e-6;
        public int GetHashCode(double x) => 0;
    }

    /// <summary>Of a genre's sections' own appearances' bars, the share its courses turn (<see cref="TracePoints.FeelTurns" />).</summary>
    private static double Turned(string label, Genre genre)
    {
        var (bars, turned) = (0, 0);
        foreach (var (b, t) in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed =>
                 {
                     var song = TestCorpus.Get(seed, new SongOverrides(Genre: genre));
                     return (song.Map.Plays.Where(x => x is { IsOwn: true, IsEnding: false }).Sum(x => x.Span.BarCount), Turns(song).Length);
                 }))
            (bars, turned) = (bars + b, turned + t);
        var share = turned / (double)Math.Max(1, bars);
        Console.WriteLine($"{label}: {share:P1} of {bars} bars of the sections' own appearances turned");
        return share;
    }

    [Test]
    [Explicit]
    public async Task FeelReport()
    {
        foreach (var genre in new[] { "postRock", Named })
        {
            Turned(genre, GenrePresets.Genre(genre));
            Turned($"{genre} without the feel", GenrePresets.With(genre, GenreChoices.CourseReaders, ("gate", genre == Named ? 1 : 0), ("feel", 0)));
        }

        await Task.CompletedTask;
    }
}

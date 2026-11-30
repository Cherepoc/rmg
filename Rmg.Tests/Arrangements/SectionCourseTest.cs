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
        foreach (var (on, off, own) in TestCorpus.Streamed(Enumerable.Range(0, baseValue is null ? 8 : 4), seed => (
                     TestCorpus.Get(seed, new SongOverrides(Base: baseValue, Genre: On(course))),
                     TestCorpus.Get(seed, new SongOverrides(Base: baseValue, Genre: On(SectionCourse.Flat))),
                     baseValue is null ? null : TestCorpus.Get(seed, new SongOverrides(Base: baseValue, Genre: GenrePresets.Genre(Named))))))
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
}

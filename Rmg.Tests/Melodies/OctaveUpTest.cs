using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Melodies;

/// <summary>
///     The last chorus up the octave (<see cref="OctaveUp" />, <see cref="SectionForm.RaisesMelody" />): a section's last
///     louder return singing its melody an octave up, whole, never its first time, only where the melody has room; the rule
///     that a raised return sounds every note of the same song's melody an octave over it and nothing out of range, and how
///     often the genres that name it raise their last chorus.
/// </summary>
public sealed class OctaveUpTest
{
    private const int SongCount = 64;

    /// <summary>The genres that name it.</summary>
    private static readonly string[] Named = ["ballad", "pop", "soul", "country", "symphonic", "synthwave", "rock"];

    /// <summary>A preset with its sections' melody raised always or never, the rest of its louder forms as they are.</summary>
    private static Genre Raising(string id, double chance)
    {
        var genre = GenrePresets.Adding(id, GenreChoices.LouderForms, "melody");
        return GenrePresets.Checked(genre with
        {
            Choices = genre.Choices.SetItem(GenreChoices.LouderForms.Name, genre.Choices[GenreChoices.LouderForms.Name].SetItem("melody", new ByConvention(chance, chance, chance)))
        });
    }

    /// <summary>A song's appearances raised, by their places among its sections (<see cref="TracePoints.OctaveUp" />).</summary>
    private static int[] Raised(CorpusSong song) =>
        [..song.Trace.Where(x => x.Point == TracePoints.OctaveUp).Select(x => ((int Index, bool Raised))x.Value!).Where(x => x.Raised).Select(x => x.Index)];

    /// <summary>
    ///     Every raised appearance is a section heard before, and its melody, the ending playing on from it with it, sounds every
    ///     note an octave over the same song's with the device off, every other note as it was, none past a fifth over the
    ///     part's range nor its instrument's top; in middling songs of the genres that name it and the plainest.
    /// </summary>
    [Test]
    public async Task ARaisedReturn_SingsItsWholeMelodyAnOctaveUp_NoNoteOutOfRange()
    {
        var (raised, plainRaised, notes) = (0, 0, 0);
        var wrong = new List<string>();
        foreach (var (slice, baseValue) in new[] { ("middling", (double?)null), ("plainest", 0.0) })
        foreach (var genre in Named)
        foreach (var (on, off) in TestCorpus.Streamed(Enumerable.Range(0, baseValue is null ? 8 : 4),
                     seed => (TestCorpus.Get(seed, new SongOverrides(Base: baseValue, Genre: Raising(genre, 1))), TestCorpus.Get(seed, new SongOverrides(Base: baseValue, Genre: Raising(genre, 0))))))
        {
            var indices = Raised(on);
            if (indices.Length == 0)
                continue;
            var because = $"{slice} {genre} seed {on.Seed}";
            raised += indices.Length;
            plainRaised += baseValue == 0 ? indices.Length : 0;
            var sections = on.Map.Sections;
            foreach (var index in indices.Where(x => !sections.Take(x).Any(s => s.SectionId == sections[x].SectionId)))
                wrong.Add($"{because}: appearance {index} raised the first time its section is heard");
            var spans = on.Map.Plays.Where(x => indices.Contains(x.Index)).Select(x => x.Span).ToArray();
            var track = on.Song.Track(TrackRole.Melody);
            var part = (PitchInstrumentTrack)on.Song.TrackDefinitions[track];
            var top = Math.Min(Realizer.GetRange(part).High + OctaveUp.Headroom, InstrumentRanges.Of(part.InstrumentCode).High + Rmg.Core.Composition.Registers.TuningOn(part, part.InstrumentCode));
            var sung = on.Song.Notes![track].ToDictionary(x => Math.Round(x.Position, 6), x => x.Value);
            foreach (var note in off.Song.Notes![track])
            {
                var within = spans.Any(x => x.IsWithin(note.Position));
                if (!sung.TryGetValue(Math.Round(note.Position, 6), out var up))
                {
                    wrong.Add($"{because}: the note at {note.Position} gone");
                    continue;
                }

                notes += within ? 1 : 0;
                if (up.Pitches[0] != note.Value.Pitches[0] + (within ? 12 : 0))
                    wrong.Add($"{because}: the note at {note.Position} {up.Pitches[0]} against {note.Value.Pitches[0]}{(within ? " raised" : "")}");
                if (within && up.Pitches.Max() > top)
                    wrong.Add($"{because}: the note at {note.Position} {up.Pitches.Max()} over {top}");
            }
        }

        Console.WriteLine($"{raised} appearances raised, {plainRaised} of them in the plainest songs, {notes} notes; {wrong.Count} wrong");
        Console.WriteLine(string.Join("\n", wrong.Take(20)));
        await Assert.That(wrong).IsEmpty();
        await Assert.That(raised).IsGreaterThan(10);
        await Assert.That(plainRaised).IsGreaterThan(0);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var genre in Named)
        {
            Measure(genre, GenrePresets.Genre(genre));
            Measure($"{genre} without it", GenrePresets.Without(genre, GenreChoices.LouderForms.Name));
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     A genre's songs with a chorus whose last chorus is raised, and the returns drawn to be raised that were not, for want of
    ///     room or of the melody's own instrument, and how many of those raised are choruses.
    /// </summary>
    private static double Measure(string label, Genre genre)
    {
        var (songs, lastRaised, drawn, refused, raised, choruses) = (0, 0, 0, 0, 0, 0);
        foreach (var (hasChorus, last, entries, chorusEntries) in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed =>
                 {
                     var song = TestCorpus.Get(seed, new SongOverrides(Genre: genre));
                     var structure = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
                     var sections = song.Map.Sections;
                     var lastChorus = Enumerable.Range(0, sections.Length).LastOrDefault(x => structure.Roles[sections[x].SectionId] == SectionRole.Chorus, -1);
                     var entries = song.Trace.Where(x => x.Point == TracePoints.OctaveUp).Select(x => ((int Index, bool Raised))x.Value!).ToArray();
                     if (entries.FirstOrDefault(x => x.Raised) is (var index, true))
                         Console.WriteLine($"{label} seed {seed}: appearance {index}, a {structure.Roles[sections[index].SectionId]}, raised from beat {sections[index].Start:0.##}");
                     return (lastChorus >= 0, lastChorus >= 0 && entries.Contains((lastChorus, true)), entries,
                         entries.Count(x => x.Raised && structure.Roles[sections[x.Index].SectionId] == SectionRole.Chorus));
                 }))
        {
            songs += hasChorus ? 1 : 0;
            lastRaised += last ? 1 : 0;
            drawn += entries.Length;
            refused += entries.Count(x => !x.Raised);
            raised += entries.Count(x => x.Raised);
            choruses += chorusEntries;
        }

        var share = lastRaised / (double)Math.Max(1, songs);
        Console.WriteLine($"{label}: {songs} songs with a chorus, {share:P1} of their last choruses raised; {drawn} returns drawn, {refused} without room, {raised} raised, {choruses} of them choruses");
        return share;
    }

    /// <summary>
    ///     A calibration: the Power ballad, which names it the most, raises some of its last choruses, more than the same songs
    ///     at the songs' own amounts, which never do (the targets in <see cref="Report" />).
    /// </summary>
    [Test]
    public async Task TheLastChorus_GoesUpInThePowerBallad()
    {
        const string genre = "ballad";
        var with = Measure(genre, GenrePresets.Genre(genre));
        var without = Measure($"{genre} without it", GenrePresets.Without(genre, GenreChoices.LouderForms.Name));
        // seen 16.4% of the Power ballad's last choruses at offsets 0 and a million, none without it; the rest of the genres
        // 0-5%, their melodies high in their instruments' ranges leaving them no room (30 November 2026)
        await Assert.That(with).IsGreaterThan(0.03).Because(genre);
        await Assert.That(with).IsGreaterThan(without).Because(genre);
    }
}

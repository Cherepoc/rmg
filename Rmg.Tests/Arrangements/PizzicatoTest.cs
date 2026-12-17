using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>
///     A quieter section plucked (<see cref="SectionFormKind.Plucked" />): its strings on the chords pizzicato, broken,
///     and a cello or contrabass on the bass plucked, only in a section quieter than the song; the rule that a plucked part's
///     notes there sound on its plucked program, and how often the genres that name it pluck their quieter sections.
/// </summary>
public sealed class PizzicatoTest
{
    private const int SongCount = 64;

    /// <summary>The genres that name it.</summary>
    private static readonly string[] Named = ["orchestral", "filmPiano", "chamber"];

    /// <summary>A preset with its quieter sections plucked always or never, the rest of its louder forms as they are.</summary>
    private static Genre Plucking(string id, double chance)
    {
        var genre = GenrePresets.Adding(id, GenreChoices.LouderForms, "pizzicato");
        return GenrePresets.Checked(genre with
        {
            Choices = genre.Choices.SetItem(GenreChoices.LouderForms.Name, genre.Choices[GenreChoices.LouderForms.Name].SetItem("pizzicato", new ByConvention(chance, chance, chance)))
        });
    }

    /// <summary>A song's plucked sections, by their ids (<see cref="TracePoints.SectionForm" />).</summary>
    private static HashSet<int> Plucked(CorpusSong song) =>
        [..song.Trace.Where(x => x.Point == TracePoints.SectionForm && (SectionFormKind)x.Value! == SectionFormKind.Plucked).Select(x => x.Section)];

    /// <summary>The song's sections quieter than the song, by their ids, as they play, drawn or set (<see cref="TracePoints.SectionValue" />).</summary>
    private static HashSet<int> Quieter(CorpusSong song) =>
    [
        ..song.Trace.Where(x => x.Point == TracePoints.SectionValue && x.Value is SectionValueTrace { Choice: var choice, Used.Value: < -1e-9 } && choice == SongSets.Energy.Name)
            .Select(x => x.Section)
    ];

    /// <summary>
    ///     Every plucked section is quieter than the song, and in each of its appearances every note of a part it plucks, the
    ///     chords' string ensembles and the bass's cello or contrabass, sounds on its plucked program, the chords' broken into
    ///     single notes, but a soloist's or another part's line it plays; none plucked with the device off; in middling songs of the genres that name it and
    ///     the plainest.
    /// </summary>
    [Test]
    public async Task APluckedSection_IsQuieter_AndPlucksItsStrings()
    {
        var (sections, plainSections, notes, offPlucked) = (0, 0, 0, 0);
        var wrong = new List<string>();
        foreach (var (slice, baseValue) in new[] { ("middling", (double?)null), ("plainest", 0.0) })
        foreach (var genre in Named)
        foreach (var (on, off) in TestCorpus.Streamed(Enumerable.Range(0, baseValue is null ? 12 : 6),
                     seed => (TestCorpus.Get(seed, new SongOverrides(Base: baseValue, Genre: Plucking(genre, 1))), TestCorpus.Get(seed, new SongOverrides(Base: baseValue, Genre: Plucking(genre, 0))))))
        {
            offPlucked += Plucked(off).Count;
            var plucked = Plucked(on);
            if (plucked.Count == 0)
                continue;
            var because = $"{slice} {genre} seed {on.Seed}";
            sections += plucked.Count;
            plainSections += baseValue == 0 ? plucked.Count : 0;
            var quieter = Quieter(on);
            foreach (var id in plucked.Where(x => !quieter.Contains(x)))
                wrong.Add($"{because}: section {id} plucked, no quieter than the song");
            var spans = on.Map.Sections.Where(x => plucked.Contains(x.SectionId)).ToArray();
            foreach (var (track, definition) in on.Song.TrackDefinitions.Where(x => x.Value is PitchInstrumentTrack && on.Song.Notes!.ContainsKey(x.Key)))
            {
                var own = ((PitchInstrumentTrack)definition).InstrumentCode;
                if (!SectionForm.Plucks.TryGetValue((definition.Role, own), out var program))
                    continue;
                foreach (var note in on.Song.Notes![track].Where(n => spans.Any(s => s.IsWithin(n.Position))
                                                                       && n.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0 && !Realizer.PlaysAnothersLine(n.Value.State)))
                {
                    notes++;
                    if (InstrumentsOverTime.ProgramOf(note.Value.State, own) is var played && played != program)
                        wrong.Add($"{because}: {definition.Role}'s note at {note.Position} on {played}, not {program}");
                    if (definition.Role == TrackRole.Chords && note.Value.Pitches.Length > 1)
                        wrong.Add($"{because}: the chords' note at {note.Position} struck whole, not broken");
                }
            }
        }

        Console.WriteLine($"{sections} sections plucked, {plainSections} of them in the plainest songs, {notes} notes plucked; {offPlucked} plucked without it; {wrong.Count} wrong");
        Console.WriteLine(string.Join("\n", wrong.Take(20)));
        await Assert.That(wrong).IsEmpty();
        await Assert.That(offPlucked).IsEqualTo(0);
        await Assert.That(sections).IsGreaterThan(10);
        await Assert.That(plainSections).IsGreaterThan(0);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var genre in Named)
        {
            Measure(genre, GenrePresets.Genre(genre));
            Measure($"{genre} without it", Plucking(genre, 0));
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     A genre's quieter sections plucked, and of the chords' strings' notes there those broken, single notes.
    /// </summary>
    private static double Measure(string label, Genre genre)
    {
        var (quieter, plucked, chords, broken) = (0, 0, 0, 0);
        foreach (var (q, p, c, b) in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed =>
                 {
                     var song = TestCorpus.Get(seed, new SongOverrides(Genre: genre));
                     var ids = Plucked(song);
                     var spans = song.Map.Sections.Where(x => ids.Contains(x.SectionId)).ToArray();
                     var track = song.Song.TrackDefinitions.Where(x => x.Value is PitchInstrumentTrack { Role: TrackRole.Chords, InstrumentCode: 48 or 49 } && song.Song.Notes!.ContainsKey(x.Key))
                         .Select(x => (int?)x.Key).FirstOrDefault();
                     var notes = track is { } t ? song.Song.Notes![t].Where(n => spans.Any(s => s.IsWithin(n.Position)) && !Realizer.PlaysAnothersLine(n.Value.State)).ToArray() : [];
                     if (ids.Count > 0)
                         Console.WriteLine($"{label} seed {seed}: sections {string.Join(", ", ids.Order())} plucked, first from beat {spans[0].Start:0.##}");
                     return (Quieter(song).Count, ids.Count, notes.Length, notes.Count(n => n.Value.Pitches.Length == 1));
                 }))
        {
            quieter += q;
            plucked += p;
            chords += c;
            broken += b;
        }

        var share = plucked / (double)Math.Max(1, quieter);
        Console.WriteLine($"{label}: {quieter} quieter sections, {share:P1} plucked; the chords' strings' {chords} notes there, {broken / (double)Math.Max(1, chords):P1} broken");
        return share;
    }

    /// <summary>
    ///     A calibration: Orchestral plucks some of its quieter sections, more than the same songs without it, which never do
    ///     (the targets in <see cref="Report" />).
    /// </summary>
    [Test]
    public async Task QuieterSections_ArePluckedInOrchestral()
    {
        const string genre = "orchestral";
        var with = Measure(genre, GenrePresets.Genre(genre));
        var without = Measure($"{genre} without it", Plucking(genre, 0));
        // seen 27.2% of Orchestral's quieter sections plucked at offset 0, none without it; Cinematic piano 13.5% and Chamber
        // 29.6%, whose only strings to pluck are the bass's (30 November 2026)
        await Assert.That(with).IsGreaterThan(0.05).Because(genre);
        await Assert.That(with).IsGreaterThan(without).Because(genre);
    }
}

using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>
///     Backgrounds behind a solo (<see cref="Solos.Backgrounds" />): a pitched solo of two passes or more bringing the riff, or
///     the counter-melody where no riff comes in, in behind its later passes, holding its chords' guide tones at the plain end
///     and playing its own line, quieter, at the wild; the rule that it never plays on a soloist's track nor in the solo's
///     first pass, and every held note is in its chord, and how often Jazz, Soul and Ska back their solos.
/// </summary>
public sealed class SoloBackgroundTest
{
    private const int SongCount = 64;

    /// <summary>The genres that name it.</summary>
    private static readonly string[] Named = ["jazz", "soul", "ska"];

    /// <summary>How far a held background's note moves at most from the one before as its guide tones lead, in semitones: a major third, as a third moves to the next chord's seventh or a triad's fifth.</summary>
    private const int NearMove = 4;

    /// <summary>A song's backgrounds: the solo's span, its plan, the part backing it and how.</summary>
    private static (SectionSpan Span, SoloPlan Solo, TrackRole Part, SoloBackground Kind)[] Backgrounds(CorpusSong song)
    {
        var solos = song.Trace.Where(x => x.Point == TracePoints.Solo).Select(x => ((int Index, SoloPlan Plan))x.Value!).ToDictionary(x => x.Index, x => x.Plan);
        return
        [
            ..song.Trace.Where(x => x.Point == TracePoints.SoloBackground).Select(x => ((int Index, TrackRole Part, SoloBackground Kind))x.Value!)
                .Select(x => (song.Map.Sections[x.Index], solos[x.Index], x.Part, x.Kind))
        ];
    }

    /// <summary>
    ///     Every background on a part that does not solo, in a solo of two passes or more, silent through its first pass, and
    ///     every held background's note in the chord it sounds over, as the song plays it; and nearly all of them moving to the
    ///     next by a major third at most, a calibration, as a range's edge may turn the line; in songs of the genres that name it, middling and the plainest, which hold their backgrounds.
    /// </summary>
    [Test]
    public async Task EveryBackground_IsOffTheSoloistsTrack_AfterTheFirstPass_ItsHeldNotesInTheirChords()
    {
        var (backgrounds, plain, held, notes, steps, leaps) = (0, 0, 0, 0, 0, 0);
        var wrong = new List<string>();
        foreach (var (slice, baseValue) in new[] { ("middling", (double?)null), ("plainest", 0.0) })
        foreach (var genre in Named)
        foreach (var (line, problems, counts) in TestCorpus.Streamed(Enumerable.Range(0, SongCount / 2), seed =>
                 {
                     var song = TestCorpus.Get(seed, new SongOverrides(Base: baseValue, Genre: GenrePresets.Genre(genre)));
                     var found = new List<string>();
                     var (n, s, l, h) = (0, 0, 0, 0);
                     var all = Backgrounds(song);
                     foreach (var (span, solo, part, kind) in all)
                     {
                         var because = $"{slice} {genre} seed {seed}, the {kind} background on the {part} at {span.Start}";
                         var pass = span.Meter.PatternDuration;
                         if (solo.Soloists.Contains(part) || solo.IsDrumSolo)
                             found.Add($"{because}: on a soloist's part");
                         if (span.Duration + span.Cut < 2 * pass - 1e-6)
                             found.Add($"{because}: in a solo of one pass");
                         if (baseValue == 0 && kind != SoloBackground.Held)
                             found.Add($"{because}: its line in the plainest song");
                         var played = song.Song.Notes!.GetValueOrDefault(song.Song.Track(part))?.Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.End - 1e-9).ToArray() ?? [];
                         if (played.Any(x => x.Position < span.Start + pass - 1e-9))
                             found.Add($"{because}: a note in the first pass");
                         if (kind != SoloBackground.Held)
                             continue;
                         h++;
                         int? before = null;
                         // its held notes as stored, not a stroke a later stage strikes again from one, as a build's into a drop,
                         // whose chord sounds no shape there
                         foreach (var note in played.Where(x => x.Value.State.GetStateValue(StateKinds.HeldDuration) > 0))
                         {
                             n++;
                             var classes = Realizer.GetChordNotes(note.Value.State).Classes;
                             if (note.Value.Pitches.Any(p => !classes.Contains(p.Mod(12))))
                                 found.Add($"{because}: {string.Join(" ", note.Value.Pitches)} at {note.Position} off its chord, {string.Join(" ", classes)}");
                             // its own note, the lowest, under an octave its line may be doubled in
                             var pitch = note.Value.Pitches.Min();
                             if (before is { } last)
                                 (s, l) = Math.Abs(pitch - last) <= NearMove ? (s + 1, l) : (s, l + 1);
                             before = pitch;
                         }
                     }

                     return (found.Count == 0 ? null : string.Join("\n", found.Take(3)), found.Count, (all.Length, h, n, s, l));
                 }))
        {
            if (line is not null)
                wrong.Add(line);
            backgrounds += counts.Item1;
            plain += baseValue == 0 ? counts.Item1 : 0;
            held += counts.h;
            notes += counts.n;
            steps += counts.s;
            leaps += counts.l;
        }

        Console.WriteLine($"{backgrounds} backgrounds, {plain} in the plainest songs, {held} held, {notes} held notes, {steps} moves of a major third or less and {leaps} more; {wrong.Count} songs wrong");
        Console.WriteLine(string.Join("\n", wrong.Take(20)));
        await Assert.That(wrong).IsEmpty();
        await Assert.That(backgrounds).IsGreaterThan(Named.Length);
        await Assert.That(plain).IsGreaterThan(0);
        await Assert.That(notes).IsGreaterThan(held);
        // seen 5 of 275 moves at offset 0 and 23 of 289 at a million (30 November 2026)
        await Assert.That(leaps).IsLessThanOrEqualTo((steps + leaps) / 5);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var genre in Named)
        {
            Measure(genre, GenrePresets.Genre(genre));
            Measure($"{genre} without it", Without(genre));
        }

        Measure("the songs", null);
        await Task.CompletedTask;
    }

    /// <summary>
    ///     The share of later passes of pitched solos of two passes or more with a background, and how its held notes and its
    ///     line sit: their mean pitch under the soloist's, and their loudness under the soloist's, as rendered.
    /// </summary>
    private static double Measure(string label, Genre? genre)
    {
        var (passes, backed, held, below, above, louder, quieter) = (0, 0, 0, 0, 0, 0, 0);
        foreach (var m in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed =>
                 {
                     var song = TestCorpus.Get(seed, genre is null ? SongOverrides.None : new SongOverrides(Genre: genre));
                     var solos = song.Trace.Where(x => x.Point == TracePoints.Solo).Select(x => ((int Index, SoloPlan Plan))x.Value!).Where(x => !x.Plan.IsDrumSolo).ToArray();
                     var later = solos.Select(x => song.Map.Sections[x.Index]).Sum(x => Math.Max(0, (int)Math.Round((x.Duration + x.Cut) / x.Meter.PatternDuration) - 1));
                     var all = Backgrounds(song);
                     var (laterBacked, h, b, a, lo, q) = (0, 0, 0, 0, 0, 0);
                     foreach (var (span, solo, part, kind) in all)
                     {
                         laterBacked += Math.Max(0, (int)Math.Round((span.Duration + span.Cut) / span.Meter.PatternDuration) - 1);
                         h += kind == SoloBackground.Held ? 1 : 0;
                         bool IsIn(TimelineItem<RealizedNote> x) => x.Position >= span.Start + span.Meter.PatternDuration - 1e-9 && x.Position < span.End - 1e-9;
                         var backing = song.Song.Notes!.GetValueOrDefault(song.Song.Track(part))?.Where(IsIn).ToArray() ?? [];
                         var soloing = song.Song.Notes!.GetValueOrDefault(song.Song.Track(solo.Soloists[0]))?.Where(IsIn).ToArray() ?? [];
                         if (backing.Length == 0 || soloing.Length == 0)
                             continue;
                         (b, a) = backing.Average(x => x.Value.Pitches.Average()) < soloing.Average(x => x.Value.Pitches.Average()) ? (b + 1, a) : (b, a + 1);
                         (lo, q) = backing.Average(x => (double)x.Value.Velocity) < soloing.Average(x => (double)x.Value.Velocity) ? (lo, q + 1) : (lo + 1, q);
                     }

                     return (later, laterBacked, h, b, a, lo, q);
                 }))
        {
            passes += m.later;
            backed += m.laterBacked;
            held += m.h;
            below += m.b;
            above += m.a;
            louder += m.lo;
            quieter += m.q;
        }

        var share = backed / (double)Math.Max(1, passes);
        Console.WriteLine($"{label}: {passes} later passes of pitched solos, {share:P1} backed, {held} backgrounds held; under the soloist {below}, over it {above}; quieter {quieter}, as loud or louder {louder}");
        return share;
    }

    /// <summary>The genre without its own chance of a background, the songs' own: the same songs backed as rarely as theirs.</summary>
    private static Genre Without(string id)
    {
        var on = GenrePresets.Genre(id);
        return on with { Choices = on.Choices.SetItem(GenreChoices.Solos.Name, on.Choices[GenreChoices.Solos.Name].Remove("backgrounds")) };
    }

    /// <summary>
    ///     A calibration: Jazz's, Soul's and Ska's solos are backed in some of their later passes, more often than the same songs
    ///     with the songs' own chance (the targets in <see cref="Report" />).
    /// </summary>
    [Test]
    [Arguments("jazz")]
    [Arguments("soul")]
    [Arguments("ska")]
    public async Task Backgrounds_PlayInTheirGenres(string genre)
    {
        var with = Measure(genre, GenrePresets.Genre(genre));
        var without = Measure($"{genre} without it", Without(genre));
        // seen 11.6% and 10.8% of Jazz's later passes, 6.1% and 23.4% of Soul's, 15.3% and 15.8% of Ska's, at offsets 0 and a
        // million, against none without (30 November 2026)
        await Assert.That(with).IsGreaterThan(0.02).Because(genre);
        await Assert.That(with).IsGreaterThan(without).Because(genre);
    }
}

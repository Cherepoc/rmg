using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Bass;

/// <summary>
///     The bass's walk-up (<see cref="LineFills.WalkUps" />, <see cref="ChordApproach.Walk" />): the bar's last pulses before a
///     change within a section walking by the scale's steps, or by semitones in a wilder song, from the note before into the new
///     root a third or a fourth away, a chromatic walk's a whole step too; the rule that every walk note is on a pulse and in its chord's scale but a chromatic
///     walk's, and how often the genres that name it walk.
/// </summary>
public sealed class WalkUpTest
{
    private const int SongCount = 64;

    /// <summary>The genres that name it.</summary>
    private static readonly string[] Named = ["country", "bluegrass", "folk", "blues", "soul", "ska", "rock"];

    /// <summary>
    ///     Every walk-up's notes on the bar's pulses before the change they walk into, within a section, three at most, each
    ///     as the song plays it in its chord's scale, but a chromatic walk's, which the plainest songs never play; in middling
    ///     songs of the genres that name it and the plainest, the band without drums among them. Its notes as played, where no
    ///     later stage took them, a pedal held over them or a stop.
    /// </summary>
    [Test]
    public async Task EveryWalkUpNote_IsOnAPulse_InItsChordsScale_ButAChromaticWalks()
    {
        var (walks, plainWalks, chromatic, notes, heardWalks, steps) = (0, 0, 0, 0, 0, 0);
        var wrong = new List<string>();
        foreach (var (slice, baseValue) in new[] { ("middling", (double?)null), ("plainest", 0.0) })
        foreach (var genre in Named)
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, baseValue is null ? SongCount / 2 : SongCount / 4),
                     seed => TestCorpus.Get(seed, new SongOverrides(Base: baseValue, Genre: GenrePresets.Genre(genre)))))
        {
            var bass = song.Song.Track(TrackRole.Bass);
            var played = song.Song.Notes!.GetValueOrDefault(bass);
            foreach (var (line, positions) in song.Trace.Where(x => x.Point == TracePoints.WalkUp).Select(x => ((double Line, double[] Positions))x.Value!))
            {
                walks++;
                plainWalks += baseValue == 0 ? 1 : 0;
                var because = $"{slice} {genre} seed {song.Seed}, the walk into {line} on {string.Join(", ", positions)}";
                var span = song.PlayedSpans.FirstOrDefault(x => x.IsWithin(line));
                if (span is null || line < span.Start + 1e-9 || positions.Length is 0 or > 3 || positions.Any(x => x < span.Start - 1e-9 || x >= line - 1e-9))
                    wrong.Add($"{because}: not within a section, or too long");
                // the line as played from the note it walks from through the walk into the root, each step on the way to it, none held, three
                // semitones at most, harmonic minor's augmented second, where every walk note is as it placed them and no pedal holds any
                // the note it walks from the last before its first as played, however near it, a short note just before the walk
                // among them, which a margin would pass over for the note before
                if (played is not null
                    && positions.Select(p => WalkNoteAt(played, p)).ToArray() is var walked && walked.All(x => x.Value is not null)
                    && played.LastOrDefault(x => x.Position < walked[0].Position - 1e-9) is { Value: { } from }
                    && played.FirstOrDefault(x => Math.Abs(x.Position - line) < 0.1) is { Value: { } into }
                    && new[] { from }.Concat(walked.Select(x => x.Value)).Append(into).All(x => x.State.GetStateValue(CompositionStateKinds.Pedal) == 0))
                {
                    heardWalks++;
                    int[] heard = [from.Pitches.Min(), ..walked.Select(x => x.Value.Pitches.Min()), into.Pitches.Min()];
                    var direction = Math.Sign(heard[^1] - heard[0]);
                    steps += Math.Abs(heard[^1] - heard[0]) == 2 ? 1 : 0;
                    if (direction == 0 || heard.Zip(heard.Skip(1), (a, b) => (b - a) * direction).Any(x => x is < 1 or > 3))
                        wrong.Add($"{because}: the line {string.Join(" ", heard)} no walk");
                }

                foreach (var position in positions)
                {
                if (!song.Map.PlaceOf(position).OnPulse)
                        wrong.Add($"{because}: {position} off the pulse");
                    // the walk's note as played, but where a pedal or a soloist took it
                    if (played is null || WalkNoteAt(played, position) is not { Value: { } note }
                        || note.State.GetStateValue(CompositionStateKinds.Pedal) > 0 || note.State.GetStateValue(CompositionStateKinds.LineSolo) > 0)
                        continue;
                    notes++;
                    // a chromatic walk's, its note altered off the scale where it walks a semitone the scale has no note for, as a
                    // walk's note keeps the approach of the note it walks from
                    var isChromatic = (ChordApproach)note.State.GetStateValue(CompositionStateKinds.LineApproach) == ChordApproach.ChromaticWalk
                                      || note.State.GetStateValue(StateKinds.Alteration) != 0;
                    chromatic += isChromatic ? 1 : 0;
                    if (isChromatic && baseValue == 0)
                        wrong.Add($"{because}: a chromatic walk in the plainest song");
                    var chord = Realizer.GetChord(note.State).Chord;
                    var scale = Enumerable.Range(0, 7).Select(x => chord.GetPitch(x).Mod(12)).ToHashSet();
                    if (!isChromatic && !scale.Contains(note.Pitches.Min().Mod(12)))
                        wrong.Add($"{because}: {note.Pitches.Min()} at {position} off its chord's scale");
                }
            }
        }

        Console.WriteLine($"{walks} walk-ups, {plainWalks} of them in the plainest songs, {notes} of their notes played, {chromatic} of them chromatic, {heardWalks} heard whole, {steps} of those a whole step; {wrong.Count} wrong");
        Console.WriteLine(string.Join("\n", wrong.Take(20)));
        await Assert.That(wrong).IsEmpty();
        await Assert.That(walks).IsGreaterThan(SongCount);
        await Assert.That(plainWalks).IsGreaterThan(0);
        await Assert.That(heardWalks).IsGreaterThan(walks / 2);
        await Assert.That(steps).IsGreaterThan(0);
    }

    /// <summary>The walk's note nearest a place it walks on, none where it has none, as a bar of an odd grid may play another note near it.</summary>
    private static TimelineItem<RealizedNote> WalkNoteAt(EventTimeline<RealizedNote> played, double at) =>
        played.Where(x => Math.Abs(x.Position - at) < 0.1 && x.Value.State.GetStateValue(CompositionStateKinds.Walk) > 0).MinBy(x => Math.Abs(x.Position - at));

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var genre in Named)
        {
            Measure(genre, GenrePresets.Genre(genre));
            Measure($"{genre} without it", Without(genre));
        }

        await Task.CompletedTask;
    }

    /// <summary>A genre's changes of chord the bass walks into, of those it plays a note on, and how many of those walks are chromatic.</summary>
    private static double Measure(string label, Genre genre)
    {
        var (changes, walks, chromatic) = (0, 0, 0);
        foreach (var (count, walked, chromaticWalks) in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed =>
                 {
                     var song = TestCorpus.Get(seed, new SongOverrides(Genre: genre));
                     var entries = song.Trace.Where(x => x.Point == TracePoints.WalkUp).Select(x => ((double Line, double[] Positions))x.Value!).ToArray();
                     var bass = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Bass));
                     var chromaticWalks = entries.Count(x => bass?.Any(n => Math.Abs(n.Position - x.Positions[0]) < 0.1 && n.Value.State.GetStateValue(CompositionStateKinds.Walk) > 0
                                                                            && (ChordApproach)n.Value.State.GetStateValue(CompositionStateKinds.LineApproach) == ChordApproach.ChromaticWalk) == true);
                     return (song.BassAtChanges.Length, entries.Length, chromaticWalks);
                 }))
        {
            changes += count;
            walks += walked;
            chromatic += chromaticWalks;
        }

        var share = walks / (double)Math.Max(1, changes);
        Console.WriteLine($"{label}: {changes} changes the bass plays on, {share:P1} walked into, {chromatic} of {walks} walks chromatic");
        return share;
    }

    /// <summary>The genre without its own approaches, the songs' own: the same songs with the walk-up as rare as theirs.</summary>
    private static Genre Without(string id)
    {
        var on = GenrePresets.Genre(id);
        return on with { Choices = on.Choices.Remove(GenreChoices.BassApproach.Name) };
    }

    /// <summary>
    ///     No walk-up leads into a change the band pushes, which lands an eighth before the beat the walk leads to, the walk's
    ///     last note cut short under it (Country's seeds I and P in round 27); and every walk's root sounds where it walks
    ///     into it. In Country songs whose every section pushes, which still walk elsewhere.
    /// </summary>
    [Test]
    public async Task NoWalkUp_LeadsIntoAPushedChange_AndEveryWalkLandsOnItsBeat()
    {
        var genre = GenrePresets.With("country", GenreChoices.Push, ("sections", 1));
        var (walks, pushed) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var bass = song.Song.Track(TrackRole.Bass);
            var pushes = song.Trace.Where(x => x.Point == TracePoints.PushedChanges && x.Track == bass).SelectMany(x => (System.Collections.Immutable.ImmutableArray<double>)x.Value!).ToHashSet();
            pushed += pushes.Count;
            var played = song.Song.Notes!.GetValueOrDefault(bass)?.ToArray() ?? [];
            foreach (var (line, positions) in song.Trace.Where(x => x.Point == TracePoints.WalkUp).Select(x => ((double Line, double[] Positions))x.Value!))
            {
                walks++;
                var because = $"seed {song.Seed}, the walk into {line} on {string.Join(", ", positions)}";
                await Assert.That(pushes.Any(x => Math.Abs(x - line) < 1e-6)).IsFalse().Because($"{because}: a pushed change");
                await Assert.That(played.Any(x => Math.Abs(x.Position - line) < 1e-6)).IsTrue().Because($"{because}: no root on its beat");
            }
        }

        Console.WriteLine($"{walks} walks, {pushed} changes the bass pushes");
        await Assert.That(walks).IsGreaterThan(SongCount / 4);
        await Assert.That(pushed).IsGreaterThan(SongCount);
    }

    /// <summary>
    ///     A calibration: the basses of the genres that name the walk walk into some of their changes, more often than the same songs with
    ///     the songs' own approaches (the targets in <see cref="Report" />).
    /// </summary>
    [Test]
    [Arguments("country")]
    [Arguments("bluegrass")]
    [Arguments("folk")]
    [Arguments("blues")]
    [Arguments("soul")]
    [Arguments("ska")]
    public async Task TheWalkUp_PlaysInItsGenres(string genre)
    {
        var with = Measure(genre, GenrePresets.Genre(genre));
        var without = Measure($"{genre} without it", Without(genre));
        // seen 2.8% and 2.0% of Country's changes, 4.7% and 4.1% of Bluegrass's, at offsets 0 and a million, against 0.1-0.6% without
        // (30 November 2026); 1.0% of Folk's, 0.9% of Soul's, 2.8% of Blues's and 2.1% of Ska's at offset 0 (7 December 2026)
        await Assert.That(with).IsGreaterThan(0.005).Because(genre);
        await Assert.That(with).IsGreaterThan(without).Because(genre);
    }
}

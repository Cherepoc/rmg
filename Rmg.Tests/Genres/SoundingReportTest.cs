using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Genres;

/// <summary>
///     How every preset's parts sound together, beside the songs with no genre, which a rule of one note against its own
///     chord never sees: a part's note held into its own next on an instrument that does not ring on, a part a semitone or
///     a major seventh from another sounding with it on a strong beat, but where both are its chord's, its own notes and those a doubling copied apart, and
///     a strong note off its chord, a chord's missing third among them, so that the review reads what clashes as a number.
/// </summary>
public sealed class SoundingReportTest
{
    private const int Count = 64;

    /// <summary>The pitched parts a strong note's chord's missing third is split by, so that a part sounding it can be told.</summary>
    private static readonly TrackRole[] Parts =
        [TrackRole.Melody, TrackRole.CounterMelody, TrackRole.Solo, TrackRole.Chords, TrackRole.Pad, TrackRole.Riff, TrackRole.RiffTwin, TrackRole.Rhythm, TrackRole.Bass];

    /// <summary>
    ///     The shapes of a thirdless chord as a part hears it, a strong note's chord's missing third is split by, so that a
    ///     power chord's can be told from a suspended one's: a sus4's fourth and fifth without the second, a sus2's second and
    ///     fifth without the fourth, a power chord's root and fifth alone, any other, a quartal one's say, and none, a note
    ///     that carries no shape heard over its root alone.
    /// </summary>
    private static readonly string[] Shapes = ["sus4", "sus2", "power", "other thirdless", "no shape"];

    /// <summary>The measure of a chord's missing third of one part's strong notes, and of those over one shape of chord.</summary>
    private static string MissingThirdOf(TrackRole part, string? shape = null) => $"strong notes on a chord's missing third: {part}{(shape is null ? "" : $", {shape}")}";

    /// <summary>A thirdless chord's shape (<see cref="Shapes" />), by its heights and its notes' classes in semitones above its root.</summary>
    private static string ShapeOf(ImmutableArray<double> heights, IReadOnlySet<int> above) =>
        heights.IsDefaultOrEmpty ? "no shape"
        : above.SetEquals([0, 7]) ? "power"
        : above.IsSupersetOf([0, 5, 7]) && !above.Contains(2) ? "sus4"
        : above.IsSupersetOf([0, 2, 7]) && !above.Contains(5) ? "sus2"
        : "other thirdless";

    /// <summary>A song's count of each way of sounding, by its name, of the notes it is counted among.</summary>
    internal static Dictionary<string, (int Count, int Of)> Measure(CorpusSong song)
    {
        // every part's notes, their starts in order, and its longest note, as far back as one still held may have started
        // each note's chord as the realizer reads it, its stored note's merged with its track's state, which holds the shape;
        // but a note struck where none of its track's stored notes starts, moved or added after the notes, a push into the
        // next chord or a chord restruck at a change, its own state, not the stored note's before it, the chord before; and the
        // soloist's, whose track stores no notes of its own and whose notes carry no shape, over the band's chord, the chords
        // part's as it strikes it there, which its solo is played over (Solos.Band), its own state where the chords strike none
        var stateMaps = song.Song.TrackEventStateTimelineMap;
        var stored = stateMaps.TrackTimelineMap.ToDictionary(x => x.Key, x => x.Value.EventTimeline.Select(n => n.Position).Order().ToArray());
        bool IsStored(int track, double position) =>
            stored.TryGetValue(track, out var starts) && Array.BinarySearch(starts, position - 1e-6) is var found
                                                      && (found >= 0 ? found : ~found) is var at && at < starts.Length && starts[at] < position + 1e-6;
        var chordsTrack = song.Track(TrackRole.Chords);
        var bandAt = stateMaps.TrackTimelineMap.TryGetValue(chordsTrack, out var chords)
            ? Realizer.BandAt(chords, song.Song.TrackDefinitions[chordsTrack], stateMaps.CommonStateTimelineMap, song.Song.PlaceOf)
            : null;
        StateMap? BandAt(double position) => bandAt?.Invoke(position);
        StateMap HeardOf(int track, TimelineItem<RealizedNote> note) =>
            song.Song.TrackDefinitions[track].Role == TrackRole.Solo ? BandAt(note.Position) ?? note.Value.State
            : IsStored(track, note.Position) ? song.HeardAt(track, note.Position) ?? note.Value.State
            : note.Value.State;
        var parts = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack && x.Value.Count > 0)
            .Select(x => (Definition: (PitchInstrumentTrack)song.Song.TrackDefinitions[x.Key], Notes: x.Value.ToArray(), Track: x.Key))
            .Select(x => (x.Definition, Notes: x.Notes.Select(n => (n, Heard: HeardOf(x.Track, n))).ToArray()))
            .Select(x => (x.Definition, Notes: x.Notes.Select(n => n.n).ToArray(), Heard: x.Notes.Select(n => n.Heard).ToArray()))
            .Select(x => (x.Definition, x.Notes, Starts: x.Notes.Select(n => n.Position).ToArray(), Longest: x.Notes.Max(n => n.Value.Duration), x.Heard))
            .ToArray();
        static int Class(int pitch) => (pitch % 12 + 12) % 12;

        // a note held past its part's next, on an instrument that stops its note at the next, not one ringing on, a pitch of
        // it the next does not strike again, as a restruck key stops the held one in the file (Midi.TrimOverlaps)
        var (stopping, overlapping) = (0, 0);
        foreach (var (definition, notes, _, _, _) in parts)
            for (var i = 0; i + 1 < notes.Length; i++)
            {
                if (InstrumentTraits.Rings(InstrumentsOverTime.ProgramOf(notes[i].Value.State, definition.InstrumentCode)) || notes[i + 1].Position - notes[i].Position < 1e-9)
                    continue;
                stopping++;
                overlapping += notes[i].Position + notes[i].Value.Duration > notes[i + 1].Position + 1e-6 && notes[i].Value.Pitches.Except(notes[i + 1].Value.Pitches).Any() ? 1 : 0;
            }

        // every strong note against the other parts' notes sounding at its start, and against its own chord
        var (own, ownClashing, doubled, doubledClashing, strong, offChord, overThirdless, onMissingThird) = (0, 0, 0, 0, 0, 0, 0, 0);
        var missingThirds = Parts.SelectMany(x => Shapes.Select(shape => (string?)shape).Prepend(null).Select(shape => MissingThirdOf(x, shape))).ToDictionary(x => x, _ => (Count: 0, Of: 0));
        foreach (var (definition, notes, _, _, heard) in parts)
        foreach (var (note, state) in notes.Zip(heard).Where(x => x.First.Value.State.GetStateValue(CompositionStateKinds.BeatRank) == 0))
        {
            var sounding = parts.Where(x => x.Definition != definition).SelectMany(x =>
            {
                // every note started at or before it and still held there, a ringing arpeggio's earlier notes among them, walked
                // back from the last as far as the part's longest note reaches, the starts in order
                var found = Array.BinarySearch(x.Starts, note.Position + 1e-9);
                var at = (found >= 0 ? found : ~found) - 1;
                while (at + 1 < x.Starts.Length && x.Starts[at + 1] <= note.Position + 1e-9)
                    at++;
                var held = new List<int>();
                for (var k = at; k >= 0 && x.Starts[k] > note.Position - x.Longest - 1e-6; k--)
                    if (x.Notes[k].Position + x.Notes[k].Value.Duration > note.Position + 1e-6)
                        held.AddRange(x.Notes[k].Value.Pitches);
                return held;
            }).ToArray();
            // a semitone apart, but a chord's own notes, a major seventh's from its root, the chord as the realizer reads it,
            // its shape its track's state's
            var (chord, _, classes) = Realizer.GetChordNotes(state);
            var clashes = note.Value.Pitches.Any(p => sounding.Any(q => Class(p - q) is 1 or 11 && !(classes.Contains(Class(p)) && classes.Contains(Class(q)))));
            if (note.Value.State.GetStateValue(CompositionStateKinds.Doubled) > 0)
                (doubled, doubledClashing) = (doubled + 1, doubledClashing + (clashes ? 1 : 0));
            else
                (own, ownClashing) = (own + 1, ownClashing + (clashes ? 1 : 0));

            var root = Class(chord.Root);
            strong++;
            offChord += note.Value.Pitches.Any(p => !classes.Contains(Class(p))) ? 1 : 0;
            if (classes.Any(x => Class(x - root) is 3 or 4))
                continue;
            overThirdless++;
            var onIt = note.Value.Pitches.Any(p => Class(p - root) is 3 or 4) ? 1 : 0;
            onMissingThird += onIt;
            if (!Parts.Contains(definition.Role))
                continue;
            foreach (var key in new[] { MissingThirdOf(definition.Role), MissingThirdOf(definition.Role, ShapeOf(state.GetStateValue(StateKinds.ChordNotePitchOffsets), classes.Select(x => Class(x - root)).ToHashSet())) })
                missingThirds[key] = (missingThirds[key].Count + onIt, missingThirds[key].Of + 1);
        }

        return new Dictionary<string, (int, int)>
        {
            ["notes held into their part's next"] = (overlapping, stopping),
            ["strong notes a semitone from another part"] = (ownClashing, own),
            ["doubled strong notes a semitone from another"] = (doubledClashing, doubled),
            ["strong notes off their chord"] = (offChord, strong),
            ["strong notes on a chord's missing third"] = (onMissingThird, overThirdless)
        }.Concat(missingThirds).ToDictionary();
    }

    /// <summary>The report measures a song of every preset and of none, each with every measure.</summary>
    [Test]
    public async Task TheReport_MeasuresASongOfEveryPreset()
    {
        Genre?[] genres = [null, ..GenrePresets.All.Select(GenrePresets.Genre)];
        var measures = TestCorpus.InParallel(Enumerable.Range(0, genres.Length), i => Measure(TestCorpus.Get(0, new SongOverrides(Genre: genres[i])))).ToArray();
        await Assert.That(measures.All(x => x.Keys.ToHashSet().SetEquals(measures[0].Keys))).IsTrue();
        await Assert.That(measures.Any(x => x.Values.Any(v => v.Of > 0))).IsTrue();
        // each a count of the notes it is among
        await Assert.That(measures.SelectMany(x => x.Values).All(x => x.Count >= 0 && x.Count <= x.Of)).IsTrue();
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var columns = new List<(string Name, Dictionary<string, (int Count, int Of)>[] Songs)>
        {
            ("none", TestCorpus.InParallel(Enumerable.Range(0, Count), seed => Measure(TestCorpus.Get(seed))))
        };
        columns.AddRange(GenrePresets.All.Select(preset =>
            (preset.Name, TestCorpus.InParallel(Enumerable.Range(0, Count), seed => Measure(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(preset))))))));

        // a preset a row, as the presets outnumber the measures, each share pooled over its songs' notes and printed with
        // the notes it is of, so that a share of a few notes reads as one
        var measures = columns[0].Songs[0].Keys.Where(x => !Parts.Any(p => x.StartsWith(MissingThirdOf(p)))).ToArray();
        Console.WriteLine($"{"",-20}" + string.Join("", measures.Select((_, i) => $"{"m" + (i + 1),16}")));
        foreach (var (name, songs) in columns)
            Console.WriteLine($"{name,-20}" + string.Join("", measures.Select(m => (Count: songs.Sum(x => x[m].Count), Of: songs.Sum(x => x[m].Of)) is var (count, of)
                ? $"{(of > 0 ? count / (double)of : double.NaN),8:P1} {$"of {of}",7}"
                : "")));
        foreach (var (measure, i) in measures.Select((x, i) => (x, i)))
            Console.WriteLine($"m{i + 1}: {measure}");

        // and m5 by the part sounding the strong note, so that a part on a thirdless chord's missing third can be told, then
        // by the chord's shape as the part hears it, a table a shape
        foreach (var shape in Shapes.Select(x => (string?)x).Prepend(null))
        {
            Console.WriteLine();
            Console.WriteLine($"{(shape is null ? "m5 by part" : $"m5, {shape}"),-20}" + string.Join("", Parts.Select(x => $"{x,16}")));
            foreach (var (name, songs) in columns)
                Console.WriteLine($"{name,-20}" + string.Join("", Parts.Select(p => (Count: songs.Sum(x => x[MissingThirdOf(p, shape)].Count), Of: songs.Sum(x => x[MissingThirdOf(p, shape)].Of)) is var (count, of)
                    ? $"{(of > 0 ? count / (double)of : double.NaN),8:P1} {$"of {of}",7}"
                    : "")));
        }

        await Task.CompletedTask;
    }
}

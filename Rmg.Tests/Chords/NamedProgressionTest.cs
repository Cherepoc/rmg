using Rmg.Core;
using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Chords;

/// <summary>
///     How often a genre's sections play its named progressions (<see cref="Core.Composition.Progressions.Templates" />): of each genre's
///     sections, how many play each of its templates as named, and how many play the template's roots anywhere, drawn or
///     named, by the roots the trace records (<see cref="TracePoints.Progression" />), and by the section's scale; and the
///     rule that a template plays only where its section's scale makes it.
/// </summary>
public sealed class NamedProgressionTest
{
    private const int SongCount = 64;

    /// <summary>The genres that name a template, and the templates each names.</summary>
    private static readonly (string Genre, string[] Templates)[] Named =
    [
        ("rock", ["rockLoop", "modalShuttle"]), ("pop", ["axis", "minorAxis", "fifties"]), ("ballad", ["axis", "minorAxis", "aeolianClimb", "fifties"]), ("punk", ["axis", "fifties"]),
        ("trance", ["minorAxis", "aeolianClimb"]), ("synthwave", ["minorAxis"]), ("surf", ["andalusian", "fifties"]), ("latin", ["andalusian"]),
        ("metal", ["andalusian", "aeolianClimb", "modalShuttle"]), ("dungeon", ["andalusian", "modalShuttle"]), ("symphonic", ["aeolianClimb", "modalShuttle"]), ("trap", ["minorTwo", "phrygianTwo"]),
        ("jazz", ["circle"]), ("soul", ["fifties", "circle"]), ("country", ["fifties"]), ("ska", ["fifties"]),
        ("celtic", ["modalShuttle"]), ("medieval", ["modalShuttle"]), ("doom", ["modalShuttle"]), ("blackMetal", ["modalShuttle"]), ("nuMetal", ["modalShuttle"])
    ];

    /// <summary>
    ///     A named progression plays only where the section's scale makes its chords, and plays its roots where it is named, so
    ///     that a section whose chords plane is not named: asked of every section, each template's
    ///     roots their semitones above home, every chord major or minor as its scale makes it, a major fifth's raised so in
    ///     every chord on it; and each played in some of them.
    /// </summary>
    [Test]
    [MethodDataSource(nameof(TemplateNames))]
    public async Task ANamedProgression_PlaysOnlyWhereItsScaleMakesIt(string name)
    {
        var template = Core.Composition.Progressions.Templates.Single(x => x.Name == name);
        var played = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed => TestCorpus.Get(seed, new SongOverrides(Genre: TestCorpus.Always(GenreChoices.Progression, name)))))
        {
            var scales = song.Trace.Where(x => x.Point == TracePoints.SectionScale).ToDictionary(x => x.Section, x => (Scale)x.Value!);
            var homes = song.Trace.Where(x => x.Point == TracePoints.SectionHome).ToDictionary(x => x.Section, x => (int)x.Value!);
            var progressions = song.Trace.Where(x => x.Point == TracePoints.Progression).ToDictionary(x => x.Section, x => (ImmutableArray<int>)x.Value!);
            var chordScales = song.Trace.Where(x => x.Point == TracePoints.ChordScales).ToDictionary(x => x.Section, x => (ImmutableArray<ChordScale>)x.Value!);
            foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.NamedProgression && (string?)x.Value == name))
            {
                played++;
                var (offsets, home) = (scales[entry.Section].Offsets, homes[entry.Section]);
                // a home below the tonic as many steps down, -3 to 3
                int Step(int step) => ((home + step) % 7 + 7) % 7;
                int Above(int from, int step) => ((offsets[Step(step)] - offsets[Step(from)]) % 12 + 12) % 12;
                var because = $"seed {song.Seed}, section {entry.Section} in {scales[entry.Section].Name} from step {home}";
                // its roots the template's, as its chords start, its passing chords aside and a turnaround moving only the last bar's
                var rhythm = song.Trace.Single(x => x.Point == TracePoints.HarmonicRhythm && x.Section == entry.Section).Value as HarmonicRhythm ?? throw new InvalidOperationException();
                var roots = progressions[entry.Section].Where((_, i) => !rhythm.Passing.Any(p => Math.Abs(p - rhythm.Changes[i]) < 1e-9)).Select(x => (x % 7 + 7) % 7);
                var (_, turned) = ((bool Turns, bool Changes))song.Trace.Single(x => x.Point == TracePoints.Turnaround && x.Section == entry.Section).Value!;
                var compared = template.Steps.Length - (turned ? 1 : 0);
                await Assert.That(roots.Take(compared).ToArray()).IsEquivalentTo(template.Steps.Take(compared).Select(x => (x % 7 + 7) % 7).ToArray(), CollectionOrdering.Matching)
                    .Because($"{because}: {string.Join(" ", progressions[entry.Section])}");
                await Assert.That(template.Steps.Select(x => Above(0, x)).ToArray()).IsEquivalentTo(template.Semitones.ToArray()).Because(because);
                foreach (var step in template.Steps.Where(x => !(template.MajorFifth && x == 4)))
                    await Assert.That((Above(step, step + 2), Above(step, step + 4))).IsIn((4, 7), (3, 7)).Because($"{because}, its chord on {step}");
                if (template.MajorFifth)
                {
                    // major as the scale makes it, or raised, or a passing chord's dominant, major as well
                    var fifths = progressions[entry.Section].Select((root, i) => (root, i)).Where(x => (x.root % 7 + 7) % 7 == 4).ToArray();
                    await Assert.That(Above(4, 6) == 4 || fifths.All(x => chordScales[entry.Section][x.i].Kind is ChordScaleKind.Cadence or ChordScaleKind.Applied)).IsTrue().Because($"{because}, its fifths raised");
                }
            }
        }

        await Assert.That(played).IsGreaterThan(SongCount / 4).Because(name);
    }

    public static IEnumerable<string> TemplateNames() => Core.Composition.Progressions.Templates.Select(x => x.Name);

    /// <summary>
    ///     The modal shuttle's ♭VII a whole step below home, as the chords play it: over every chord of a section named
    ///     the shuttle on its seventh, as the chords' own notes have it, the root 10 semitones above home, the chord major
    ///     or minor, its notes of its own scale, and that scale never the major scale's leading tone, a semitone below home.
    /// </summary>
    [Test]
    public async Task TheModalShuttlesFlatSeventh_PlaysNoLeadingTone()
    {
        var chords = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed => TestCorpus.Get(seed, new SongOverrides(Genre: TestCorpus.Always(GenreChoices.Progression, "modalShuttle")))))
        {
            var shuttles = song.Trace.Where(x => x.Point == TracePoints.NamedProgression && (string?)x.Value == "modalShuttle").Select(x => x.Section).ToHashSet();
            var homes = song.Trace.Where(x => x.Point == TracePoints.SectionHome).ToDictionary(x => x.Section, x => (int)x.Value!);
            var rhythms = song.Trace.Where(x => x.Point == TracePoints.HarmonicRhythm).ToDictionary(x => x.Section, x => (HarmonicRhythm)x.Value!);
            // the pattern leading into a key change, whose chords lead into the new key (KeyChange)
            var keyChanges = ((ImmutableArray<KeyChange>)song.Trace.Single(x => x.Point == TracePoints.KeyChange).Value!).Select(x => x.Position).ToArray();
            foreach (var note in song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Chords))?.ToArray() ?? [])
            {
                if (song.Map.PlayingAt(note.Position) is not { } play || !shuttles.Contains(play.Span.SectionId)
                    || keyChanges.Any(k => k > note.Position + 1e-9 && k <= play.Span.End + 1e-9 && k - note.Position <= play.Span.Meter.PatternDuration + 1e-9))
                    continue;
                // a chromatic passing chord between the shuttle's aside (PassingChords)
                var rhythm = rhythms[play.Span.SectionId];
                if (rhythm.Passing.Contains(rhythm.Changes[rhythm.IndexAt(note.Position - play.Span.Start)]))
                    continue;
                var (scaleOffsets, rootIndex, chord) = Realizer.GetChord(note.Value.State);
                var home = homes[play.Span.SectionId];
                if ((rootIndex - home).Mod(7) != 6)
                    continue;
                chords++;
                // home as the section's scale makes it, the chord's own scale altering its steps around its root
                var keyed = note.Value.State.GetStateValue(StateKinds.ScaleOffsets);
                int Pitch(int step) => note.Value.State.GetStateValue(StateKinds.KeyOffset) + note.Value.State.GetStateValue(StateKinds.ChordShift) + keyed[step.Mod(7)] + 12 * (int)Math.Floor(step / 7.0);
                var because = $"seed {song.Seed}, section {play.Span.SectionId} at {note.Position}, scale {string.Join(" ", keyed)}, the chord's {string.Join(" ", scaleOffsets)}, root step {rootIndex}, home {home}";
                var scale = Enumerable.Range(0, 7).Select(x => chord.GetPitch(x).Mod(12)).ToHashSet();
                await Assert.That((chord.Root - Pitch(home)).Mod(12)).IsEqualTo(10).Because(because);
                await Assert.That(((chord.GetPitch(2) - chord.Root).Mod(12), (chord.GetPitch(4) - chord.Root).Mod(12))).IsIn((4, 7), (3, 7)).Because(because);
                await Assert.That(scale).DoesNotContain((chord.Root + 1).Mod(12)).Because(because);
                var (_, _, classes) = Realizer.GetChordNotes(note.Value.State);
                await Assert.That(classes.All(scale.Contains)).IsTrue().Because($"{because}: {string.Join(" ", classes)}");
            }
        }

        Console.WriteLine($"the shuttle's ♭VII under {chords} of the chords' notes");
        await Assert.That(chords).IsGreaterThan(SongCount);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var (genre, names) in Named)
        {
            Measure(genre, names, GenrePresets.Genre(genre));
            // the same songs with the shuttle out of the genre's pool, its roots as the motions alone reach them
            if (names.Contains("modalShuttle"))
                Measure($"{genre} without the shuttle", ["modalShuttle"], WithoutTheShuttle(genre));
        }

        await Task.CompletedTask;
    }

    private static (double Named, double Heard) Measure(string label, string[] names, Genre genre)
    {
        var sections = 0;
        var named = names.ToDictionary(x => x, _ => 0);
        var heard = names.ToDictionary(x => x, _ => 0);
        var byScale = new Dictionary<string, (int Sections, int Named)>();
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var scales = song.Trace.Where(x => x.Point == TracePoints.SectionScale).ToDictionary(x => x.Section, x => ((Scale)x.Value!).Name);
            var plays = song.Trace.Where(x => x.Point == TracePoints.NamedProgression).ToDictionary(x => x.Section, x => (string?)x.Value);
            foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.Progression))
            {
                int[] roots = [..((ImmutableArray<int>)entry.Value!).Select(x => (x % 7 + 7) % 7)];
                sections++;
                var playing = plays.GetValueOrDefault(entry.Section);
                foreach (var name in names)
                {
                    var steps = Core.Composition.Progressions.Templates.Single(x => x.Name == name).Steps.Distinct().ToArray();
                    named[name] += playing == name ? 1 : 0;
                    // its distinct roots in its order, from anywhere in the section's, round the end
                    heard[name] += Enumerable.Range(0, roots.Length).Any(i => steps.Select((s, k) => roots[(i + k) % roots.Length] == s).All(x => x)) ? 1 : 0;
                }

                var scale = scales[entry.Section];
                var s = byScale.GetValueOrDefault(scale);
                byScale[scale] = (s.Sections + 1, s.Named + (playing is not null ? 1 : 0));
            }
        }

        Console.WriteLine($"{label}: {sections} sections; " + string.Join("; ", names.Select(x => $"{x} as named {named[x] / (double)sections:P0}, its roots heard {heard[x] / (double)sections:P0}")));
        foreach (var (scale, s) in byScale.OrderByDescending(x => x.Value.Sections))
            Console.WriteLine($"  {scale}: {s.Sections} sections, named {s.Named / (double)s.Sections:P0}");
        return (named[names[0]] / (double)sections, heard[names[0]] / (double)sections);
    }

    /// <summary>The genre's pool without the modal shuttle, its other progressions as they are: the same songs with the shuttle out.</summary>
    private static Genre WithoutTheShuttle(string id)
    {
        var on = GenrePresets.Genre(id);
        return on with { Choices = on.Choices.SetItem(GenreChoices.Progression.Name, on.Choices[GenreChoices.Progression.Name].Remove("modalShuttle")) };
    }

    /// <summary>
    ///     A calibration: Celtic's and Medieval's sections play the modal shuttle as named in some of their sections, where
    ///     their scale is modal, and its I–♭VII is heard in more of them than in the same songs with the shuttle out of the
    ///     pool (seen 17% and 12% as named, its roots heard in 29% against 14% and 27% against 20%, 64 songs each, 22 November 2026; the
    ///     targets in <see cref="Report" />).
    /// </summary>
    [Test]
    [Arguments("celtic")]
    [Arguments("medieval")]
    public async Task TheModalShuttle_PlaysInItsGenres(string genre)
    {
        var (named, heard) = Measure(genre, ["modalShuttle"], GenrePresets.Genre(genre));
        var (_, without) = Measure($"{genre} without the shuttle", ["modalShuttle"], WithoutTheShuttle(genre));
        await Assert.That(named).IsGreaterThan(0.04).Because(genre);
        await Assert.That(heard).IsGreaterThan(without).Because(genre);
    }
}

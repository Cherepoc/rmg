using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Chords;

/// <summary>
///     A suspension inside a held chord (<see cref="InnerLines.Apply" />): the chord's third lifted to its fourth or lowered to
///     its second and back to the third within the chord, each step a change of chord of the same root, as the song's state.
/// </summary>
public sealed class SuspensionTest
{
    /// <summary>The genres that name the suspension.</summary>
    internal static readonly string[] Suspending = ["rock", "pop", "ballad", "folk", "country", "celtic", "soul"];

    /// <summary>A preset with its sections suspending at a chance at every end, its other devices of harmony as they are.</summary>
    internal static Genre Suspends(string id, double chance)
    {
        var genre = GenrePresets.Genre(id);
        var devices = genre.Choices.GetValueOrDefault(GenreChoices.HarmonyDevices.Name, ImmutableDictionary<string, ByConvention>.Empty);
        return genre with { Choices = genre.Choices.SetItem(GenreChoices.HarmonyDevices.Name, devices.SetItem("suspension", new ByConvention(chance, chance, chance))) };
    }

    /// <summary>A suspended chord: where its steps are and what each moves the third to, its resolution's 0 last, and where the chord ends.</summary>
    internal sealed record Figure(ImmutableArray<(double At, int Target)> Steps, double End);

    /// <summary>
    ///     A song's suspended chords, from its state: each run of suspended steps up to the third it resolves to, and the
    ///     chord's end, the next change of chord that is no inner line's step, or the end of the song.
    /// </summary>
    internal static Figure[] Figures(Song song)
    {
        var common = song.TrackEventStateTimelineMap.CommonStateTimelineMap;
        var items = common.GetStateTimeline(CompositionStateKinds.Suspension).ToArray();
        var changes = common.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position)
            .Where(x => common.GetEffectiveStateMapAt(x).GetStateValue(CompositionStateKinds.InnerStep) == 0).ToArray();
        var figures = new List<Figure>();
        for (var i = 0; i < items.Length; i++)
        {
            if (items[i].Value == 0 || i > 0 && items[i - 1].Value != 0 && items[i - 1].Position < items[i].Position)
                continue;
            var steps = new List<(double, int)>();
            var j = i;
            for (; j < items.Length && items[j].Value != 0; j++)
                steps.Add((items[j].Position, items[j].Value));
            if (j < items.Length)
                steps.Add((items[j].Position, 0));
            figures.Add(new Figure([..steps], changes.FirstOrDefault(x => x > items[i].Position + 1e-9, common.Duration)));
        }

        return [..figures];
    }

    /// <summary>Songs of the suspending genres, a genre a seed in turn, every section suspending, their facets as drawn or as given.</summary>
    private static IEnumerable<CorpusSong> Songs(int count, ImmutableDictionary<Facet, double>? facets = null) =>
        TestCorpus.Streamed(Enumerable.Range(0, count), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Suspends(Suspending[seed % Suspending.Length], 1), Facets: facets)));

    [Test]
    public async Task ASuspension_ResolvesToItsThird_WithinItsChord_ItsNotesInTheChordAndItsScale()
    {
        var (figures, notes) = (0, 0);
        foreach (var song in Songs(70))
        {
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            int Root(double at) => common.GetEffectiveStateMapAt(at).GetStateValue(StateKinds.ChordRoot);
            var steps = Figures(song.Song).SelectMany(x => x.Steps).Select(x => Math.Round(x.At, 6)).ToHashSet();
            foreach (var figure in Figures(song.Song))
            {
                figures++;
                var (first, last) = (figure.Steps[0], figure.Steps[^1]);
                // ending on its third, before the chord ends, each step after the one before and of the chord's root
                await Assert.That(figure.Steps.Length >= 2 && last.Target == 0 && last.At < figure.End - 1e-9).IsTrue()
                    .Because($"seed {song.Seed} at {first.At}: steps {string.Join(", ", figure.Steps)}, the chord to {figure.End}");
                await Assert.That(figure.Steps.Take(figure.Steps.Length - 1).All(x => x.Target is 2 or 5)).IsTrue().Because($"seed {song.Seed} at {first.At}");
                await Assert.That(figure.Steps.All(x => Root(x.At) == Root(first.At))).IsTrue().Because($"seed {song.Seed} at {first.At}: a root moved");
            }

            // every shaped note of a part playing chords over a suspended step, whatever its state, sounding the note moved to and
            // not the third, its pitches the chord's or a broken chord's colour, and every pitched note over it in its chord's
            // scale, but a note altered off it on purpose or a line's in a scale of its own, and a power chord's fifth
            foreach (var (track, definition) in song.Song.TrackDefinitions.Where(x => x.Value.Role != TrackRole.Drum))
            foreach (var note in (song.Song.Notes!.GetValueOrDefault(track)?.ToArray() ?? []).Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Suspension) != 0))
            {
                notes++;
                var state = note.Value.State;
                var (offsets, _, chord) = Realizer.GetChord(state);
                var target = state.GetStateValue(CompositionStateKinds.Suspension);
                if (definition.Role.PlaysChords() && state.GetStateValue(StateKinds.ChordNotePitchOffsets) is { IsEmpty: false })
                {
                    var classes = Realizer.GetChordNotes(state).Classes;
                    await Assert.That(classes.Contains((chord.Root + target).Mod(12)) && !classes.Contains((chord.Root + 3).Mod(12)) && !classes.Contains((chord.Root + 4).Mod(12))).IsTrue()
                        .Because($"seed {song.Seed} at {note.Position}: root {chord.Root.Mod(12)}, to {target}, classes {string.Join(",", classes)}");
                    var colour = (ChordColour)state.GetStateValue(CompositionStateKinds.Colour).Value;
                    var coloured = Arpeggios.Coloured([note.Value.Pitches[0]], state, chord.Root, colour).Select(x => x.Mod(12));
                    await Assert.That(note.Value.Pitches.All(x => classes.Contains(x.Mod(12)) || coloured.Contains(x.Mod(12)))).IsTrue()
                        .Because($"seed {song.Seed} at {note.Position}: pitches {string.Join(",", note.Value.Pitches)}, classes {string.Join(",", classes)}");
                }

                // the bass landing on a suspended step never on the third it suspends, an approach into the next chord passing it,
                // a pedal holding it and another part's line it doubles aside
                if (definition.Role == TrackRole.Bass && state.GetStateValue(StateKinds.ChordApproach) == 0 && state.GetStateValue(CompositionStateKinds.Pedal) == 0
                    && !Realizer.PlaysAnothersLine(state) && steps.Contains(Math.Round(note.Position, 6)))
                    await Assert.That(note.Value.Pitches.All(x => (x - chord.GetPitch(2)).Mod(12) != 0)).IsTrue()
                        .Because($"seed {song.Seed} bass at {note.Position}: pitches {string.Join(",", note.Value.Pitches)}, the third {chord.GetPitch(2).Mod(12)}");
                // a line's passing notes in a line scale of its own aside (LineScales)
                if (state.GetStateValue(StateKinds.Alteration) != 0 || state.GetStateValue(CompositionStateKinds.LineScale) != 0 || definition.Role.PlaysChords())
                    continue;
                var key = state.GetStateValue(StateKinds.KeyOffset) + state.GetStateValue(StateKinds.ChordShift);
                // a power chord's line note alone, its fifth perfect whatever the scale, as a power chord is never diminished, and a
                // planed stack's, its shape moved in parallel under the note whatever the scale (Realizer)
                int[] judged = state.GetStateValue(CompositionStateKinds.PowerChord) > 0 || state.GetStateValue(CompositionStateKinds.LinePlanes) > 0
                    ? [note.Value.Pitches[0]] : [..note.Value.Pitches];
                await Assert.That(judged.All(x => offsets.Contains((x - key).Mod(12)))).IsTrue()
                    .Because($"seed {song.Seed} {definition.Role} at {note.Position}: pitches {string.Join(",", note.Value.Pitches)}, scale {string.Join(",", offsets)}");
            }

            // and every shaped note of a part playing chords struck in a resolution sounding the third, of its chord, not the next
            // chord's pushed into it
            var resolutions = Figures(song.Song).Select(x => (From: x.Steps[^1].At, To: x.End)).ToArray();
            int ChangeAt(double at) => common.GetEffectiveStateMapAt(at).GetStateValue(StateKinds.ChordChange);
            foreach (var (track, _) in song.Song.TrackDefinitions.Where(x => x.Value.Role.PlaysChords()))
            foreach (var note in (song.Song.Notes!.GetValueOrDefault(track)?.ToArray() ?? []).Where(x => resolutions.Any(r => x.Position >= r.From - 1e-6 && x.Position < r.To - 1e-6
                                                                                                                            && x.Value.State.GetStateValue(StateKinds.ChordChange) == ChangeAt(r.From))
                                                                                                    && x.Value.State.GetStateValue(StateKinds.ChordNotePitchOffsets) is { IsEmpty: false }))
            {
                var (chord, _, classes) = Realizer.GetChordNotes(note.Value.State);
                await Assert.That(classes.Contains(chord.GetPitch(2).Mod(12))).IsTrue()
                    .Because($"seed {song.Seed} at {note.Position}: the third {chord.GetPitch(2).Mod(12)}, classes {string.Join(",", classes)}");
            }
        }

        Console.WriteLine($"{figures} suspended chords, {notes} notes over them");
        // a floor against the mechanism breaking (843 to 1198 at offsets 0, 924000000 and 942000000)
        await Assert.That(figures).IsGreaterThan(20);
    }

    [Test]
    public async Task ASuspensionsFirstStep_IsSoundedByTheChords()
    {
        var figures = 0;
        foreach (var song in Songs(70))
        {
            var chords = song.Song.TrackDefinitions.Where(x => x.Value.Role.PlaysChords()).SelectMany(x => song.Song.Notes!.GetValueOrDefault(x.Key)?.ToArray() ?? []).ToArray();
            foreach (var figure in Figures(song.Song))
            {
                figures++;
                var (first, next) = (figure.Steps[0], figure.Steps[1].At);
                // a note of the chords struck in it or ringing into it, the chord suspended in it
                var sounding = chords.Where(x => x.Position < next - 1e-6 && x.Position + x.Value.Duration > first.At + 1e-6).ToArray();
                await Assert.That(sounding.Any(x => Realizer.GetChordNotes(x.Value.State) is var (chord, _, classes) && classes.Contains((chord.Root + first.Target).Mod(12)))).IsTrue()
                    .Because($"seed {song.Seed} at {first.At} to {next}: {string.Join(" ", sounding.Select(x => $"{x.Position}+{x.Value.Duration:F2}"))}");
            }
        }

        Console.WriteLine($"{figures} suspended chords");
        // a floor against the mechanism breaking (843 to 1198 at offsets 0, 924000000 and 942000000)
        await Assert.That(figures).IsGreaterThan(20);
    }

    [Test]
    public async Task APlainSong_SuspendsItsCadencesChordAlone_ItsFourthThenItsThird()
    {
        var figures = 0;
        foreach (var song in Songs(35, TestCorpus.FacetsOf((Facet.Chords, 0))))
        foreach (var figure in Figures(song.Song))
        {
            figures++;
            await Assert.That(figure.Steps.Select(x => x.Target).SequenceEqual([5, 0])).IsTrue().Because($"seed {song.Seed} at {figure.Steps[0].At}: {string.Join(", ", figure.Steps)}");
            // the chord held over its phrase's last bar
            var span = song.SpanAt(figure.Steps[0].At)!;
            var bar = span.BarOf(figure.End - 1e-6);
            await Assert.That(span.EndsPhrase(bar) && Math.Abs(span.Bar(bar).End - figure.End) < 1e-9).IsTrue().Because($"seed {song.Seed} at {figure.Steps[0].At}, to {figure.End}");
        }

        Console.WriteLine($"{figures} suspended chords");
        // a floor against the mechanism breaking (404 to 453 at offsets 0, 924000000 and 942000000)
        await Assert.That(figures).IsGreaterThan(5);
    }

    [Test]
    public async Task AWildSong_SuspendsItsSecondThenItsFourth_ThenItsThird()
    {
        var figures = 0;
        foreach (var song in Songs(35, TestCorpus.FacetsOf((Facet.Chords, 1))))
        foreach (var figure in Figures(song.Song))
        {
            figures++;
            await Assert.That(figure.Steps.Select(x => x.Target).SequenceEqual([2, 5, 0])).IsTrue().Because($"seed {song.Seed} at {figure.Steps[0].At}: {string.Join(", ", figure.Steps)}");
        }

        Console.WriteLine($"{figures} suspended chords");
        // a floor against the mechanism breaking (189 to 431 at offsets 0, 924000000 and 942000000)
        await Assert.That(figures).IsGreaterThan(5);
    }

    [Test]
    public async Task ASongOfNoGenreNamingIt_SuspendsNoChord()
    {
        static bool Suspended(CorpusSong song) => song.Song.Notes!.Values.SelectMany(x => x).Any(x => x.Value.State.GetStateValue(CompositionStateKinds.Suspension) != 0);
        // the songs' own, and a song of every genre that does not name it
        foreach (var song in TestCorpus.Stream(32))
            await Assert.That(Suspended(song)).IsFalse().Because($"seed {song.Seed}");
        foreach (var preset in GenrePresets.All.Where(x => !Suspending.Contains(x.Id)))
            await Assert.That(Suspended(TestCorpus.Get(1, new SongOverrides(Genre: GenrePresets.Genre(preset))))).IsFalse().Because(preset.Id);
    }

    /// <summary>
    ///     How a suspension is heard: of its steps, the resolution's among them, the share the chords part strikes on the step,
    ///     carrying the note it moves to, and the share it strikes within the step at all; and the melody's notes on a beat a
    ///     semitone from the chords' notes over a suspended step, the same songs suspending and not.
    /// </summary>
    internal static (int Steps, int Struck, int Heard, (int Clashes, int Notes) On, (int Clashes, int Notes) Off) Heard(int seed, string id)
    {
        var (on, off) = (TestCorpus.Get(seed, new SongOverrides(Genre: Suspends(id, 1))), TestCorpus.Get(seed, new SongOverrides(Genre: Suspends(id, 0))));
        if (on.Absent.Contains(TrackRole.Chords))
            return (0, 0, 0, (0, 0), (0, 0));
        var chords = on.Song.Notes![on.Track(TrackRole.Chords)].ToArray();
        var steps = Figures(on.Song).SelectMany(f => f.Steps.Select((x, i) => (x.At, To: i + 1 < f.Steps.Length ? f.Steps[i + 1].At : f.End))).ToArray();
        (int, int) Clashes(CorpusSong song)
        {
            var (clashes, count) = (0, 0);
            var played = song.Song.Notes![song.Track(TrackRole.Chords)].ToArray();
            foreach (var note in song.Song.Notes![song.Track(TrackRole.Melody)].Where(x => steps.Any(s => x.Position >= s.At - 1e-6 && x.Position < s.To - 1e-6)
                                                                                         && song.Map.PlaceOf(x.Position) is var at && at.Meter.Pulses.Any(p => Math.Abs(at.Beat - p) < 1e-6)))
            {
                var held = played.Where(x => x.Position <= note.Position + 1e-6 && x.Position + x.Value.Duration > note.Position + 1e-6).ToArray();
                if (held.Length == 0)
                    continue;
                count++;
                clashes += held.Any(x => x.Value.Pitches.Any(p => note.Value.Pitches.Any(m => (p - m).Mod(12) is 1 or 11))) ? 1 : 0;
            }

            return (clashes, count);
        }

        return (steps.Length, steps.Count(s => chords.Any(n => Math.Abs(n.Position - s.At) < 1e-6)),
            steps.Count(s => chords.Any(n => n.Position > s.At - 1e-6 && n.Position < s.To - 1e-6)), Clashes(on), Clashes(off));
    }

    [Test]
    public async Task ASuspensionsSteps_AreStruck_AndTheMelodyFitsThem()
    {
        var measured = TestCorpus.InParallel(Enumerable.Range(0, 70), seed => Heard(seed, Suspending[seed % Suspending.Length]));
        var (steps, struck) = (measured.Sum(x => x.Steps), measured.Sum(x => x.Struck));
        var (on, onNotes, off, offNotes) = (measured.Sum(x => x.On.Clashes), measured.Sum(x => x.On.Notes), measured.Sum(x => x.Off.Clashes), measured.Sum(x => x.Off.Notes));
        Console.WriteLine($"{steps} steps, struck {struck / (double)steps:P1}, heard {measured.Sum(x => x.Heard) / (double)steps:P1}; "
                          + $"melody notes on a beat a semitone from the chords {on / (double)Math.Max(1, onNotes):P1} of {onNotes} suspending, {off / (double)Math.Max(1, offNotes):P1} of {offNotes} not");
        // bounds against the mechanism breaking: the steps struck mostly, the melody fitting them no worse than the chord
        // it suspends by much (struck 90.5% to 94.5%, the clashes 2.7% to 3.5% suspending and 2.3% to 4.6% not, at offsets 0, 924000000
        // and 942000000)
        await Assert.That(struck / (double)steps).IsGreaterThan(0.5);
        await Assert.That(on / (double)Math.Max(1, onNotes)).IsLessThan(off / (double)Math.Max(1, offNotes) + 0.08);
    }

    /// <summary>
    ///     A line's walk into a section never strikes on a pulse the third its band's chord leaves out, a sus chord's or a
    ///     suspended one's, but passes over it (<see cref="LineFills" />): every walk's note of a line, its copies and a pedal held
    ///     over it aside (seed 41 at 20801000000, a dominant pedal over a walk into its section), on a
    ///     pulse of its bar, judged over the chord the band strikes there (<see cref="Rmg.Tests.Arrangements.SoloTest.LeavesOutItsThird" />),
    ///     over Rock and Power ballad songs, whose chords take sus shapes, and the suspending genres with every section
    ///     suspending.
    /// </summary>
    [Test]
    public async Task AWalksNoteOnAPulse_NeverStrikesTheThirdItsBandsSusChordLeavesOut()
    {
        Genre[] genres = [GenrePresets.Genre("rock"), GenrePresets.Genre("ballad"), ..Suspending.Select(x => Suspends(x, 1))];
        var (walked, overSus) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 72), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genres[seed % genres.Length]))))
        foreach (var (track, notes) in song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack))
        foreach (var note in notes.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Walk) > 0 && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0
                                              && x.Value.State.GetStateValue(CompositionStateKinds.Pedal) == 0 && song.Song.Map!.PlaceOf(x.Position).OnPulse))
        {
            walked++;
            if (!Rmg.Tests.Arrangements.SoloTest.LeavesOutItsThird(song, note.Position))
                continue;
            overSus++;
            await Assert.That(note.Value.State.GetStateValue(StateKinds.ScaleStep).Mod(Rmg.Core.Composition.Scales.StepCount)).IsNotEqualTo(2)
                .Because($"seed {song.Seed} {song.Song.TrackDefinitions[track].Role} at {note.Position}: pitches {string.Join(",", note.Value.Pitches)}");
        }

        // against the mechanism breaking (measured: 52 to 103 notes over a sus chord, of 366 to 442 on a pulse, at offsets 0 and 1000000)
        Console.WriteLine($"{overSus} of {walked} walks' notes on a pulse over a sus chord");
        await Assert.That(overSus).IsGreaterThan(5);
    }
}

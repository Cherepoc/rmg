using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Chords;

/// <summary>A part's slots of a figure it breaks its chords in, the same over every chord of the song (<see cref="ArpeggioSlots" />).</summary>
public sealed class ArpeggioSlotsTest
{
    private static int[] Play(ArpeggioPattern pattern, ImmutableArray<int> chord, int notes, int? slots, (int Low, int High)? room = null) =>
        [..Enumerable.Range(0, notes).Select(place => Arpeggios.Pick(pattern, chord, place, place * 0.5, place % 2 == 0, place / 2, chord[0], 0, Meter.FourFour, place * 0.5 % 4, slots, room))];

    [Test]
    public async Task ATriadInFourSlots_PlaysOnUpItsOctave_ASeventhChordInThreeLeavesItsFifthOut()
    {
        ImmutableArray<int> triad = [60, 64, 67], seventh = [60, 64, 67, 70];

        // 8 notes up 4+4 over the triad as over the seventh chord, the triad's 1-3-5-8
        await Assert.That(Play(ArpeggioPattern.Up, triad, 8, 4)).IsEquivalentTo(new[] { 60, 64, 67, 72, 60, 64, 67, 72 }, CollectionOrdering.Matching);
        await Assert.That(Play(ArpeggioPattern.Up, seventh, 8, 4)).IsEquivalentTo(new[] { 60, 64, 67, 70, 60, 64, 67, 70 }, CollectionOrdering.Matching);
        // the pedal 1-3-1-5-1-8
        await Assert.That(Play(ArpeggioPattern.Pedal, triad, 6, 4)).IsEquivalentTo(new[] { 60, 64, 60, 67, 60, 72 }, CollectionOrdering.Matching);
        // a ninth chord in four slots its fifth left out, as a pianist leaves it, not its top
        await Assert.That(Arpeggios.Ladder([60, 64, 67, 70, 74], 4, null, 60)).IsEquivalentTo(new[] { 60, 64, 70, 74 }, CollectionOrdering.Matching);
        // a voicing spread over more than an octave on up the chord's next pitches, none twice
        await Assert.That(Arpeggios.Ladder([64, 73, 76, 80], 5)).IsEquivalentTo(new[] { 64, 73, 76, 80, 85 }, CollectionOrdering.Matching);
        // a triad with no room above for its octave its fifth below, 5-1-3-5, and room enough leaving it as it is
        await Assert.That(Arpeggios.Ladder([60, 64, 67], 4, (40, 70))).IsEquivalentTo(new[] { 55, 60, 64, 67 }, CollectionOrdering.Matching);
        await Assert.That(Arpeggios.Ladder([60, 64, 67], 4, (40, 90))).IsEquivalentTo(new[] { 60, 64, 67, 72 }, CollectionOrdering.Matching);
        // up two octaves of the slots, the ladder twice their length, no octave struck twice running
        await Assert.That(Play(ArpeggioPattern.UpTwoOctaves, triad, 8, 4)).IsEquivalentTo(new[] { 60, 64, 67, 72, 76, 79, 84, 88 }, CollectionOrdering.Matching);
        // and one octave of them where two would pass the part's top, its foot at the part's bottom
        await Assert.That(Play(ArpeggioPattern.UpTwoOctaves, triad, 8, 4, (60, 80))).IsEquivalentTo(new[] { 60, 64, 67, 72, 60, 64, 67, 72 }, CollectionOrdering.Matching);
        // a chord of more notes than the slots its fifth left out, and an Alberti's as it was, the same over every chord already
        await Assert.That(Play(ArpeggioPattern.Up, seventh, 3, 3)).IsEquivalentTo(new[] { 60, 64, 70 }, CollectionOrdering.Matching);
        await Assert.That(Play(ArpeggioPattern.Alberti, triad, 4, 4)).IsEquivalentTo(Play(ArpeggioPattern.Alberti, triad, 4, null), CollectionOrdering.Matching);
    }

    /// <summary>The patterns whose every pass strikes each of its slots, and how many notes a pass of them strikes over the slots.</summary>
    private static int? Distinct(ArpeggioPattern pattern, int slots) => pattern switch
    {
        ArpeggioPattern.Up or ArpeggioPattern.Down or ArpeggioPattern.UpDown or ArpeggioPattern.DownUp or ArpeggioPattern.Pedal or ArpeggioPattern.PedalAbove
            or ArpeggioPattern.Converge or ArpeggioPattern.Diverge => slots,
        ArpeggioPattern.UpTwoOctaves => 2 * slots,
        _ => null
    };

    /// <summary>
    ///     Each chord of a section a part breaks in a pattern whose passes strike every slot, playing a pass in its first
    ///     bar before its last 8th: the section's slots as the trace has them, and the distinct pitches its first pass
    ///     strikes, as an inner line moves a note of a chord held into the next bar and a push gives its last 8th to the
    ///     next chord.
    /// </summary>
    private static IEnumerable<(int Slots, int Struck, int Seed, double At, string Notes)> Chords(CorpusSong song)
    {
        var patterns = song.Trace.Where(x => x.Point == TracePoints.Arpeggio).ToDictionary(x => (x.Track, x.Section), x => (ArpeggioPattern)x.Value!);
        var slots = song.Trace.Where(x => x.Point == TracePoints.ArpeggioSlots).ToDictionary(x => (x.Track, x.Section), x => (int)x.Value!);
        foreach (var (track, all) in song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key].Role.PlaysChords()))
        foreach (var (span, index) in song.Map.Sections.Select((x, i) => (x, i)))
        {
            // a solo's part plays its solo instead
            if (song.Solos.ContainsKey(index) || !patterns.TryGetValue((track, span.SectionId), out var pattern) || !slots.TryGetValue((track, span.SectionId), out var count)
                || Distinct(pattern, count) is not { } distinct)
                continue;
            double[] bounds = [span.Start, ..song.ChordChanges.Where(x => x > span.Start + 1e-6 && x < span.End - 1e-6), span.End];
            foreach (var (from, to) in bounds.Zip(bounds.Skip(1)))
            {
                // in its first bar, as an inner line moves a note of the chord in the next, and its last 8th left out, where a
                // push plays the next chord early (Pushes)
                var end = Math.Min(to - Pushes.Early, from + span.Meter.BarDuration);
                // a note struck again at once, a tremolo's, once
                var struck = all.Where(x => x.Position >= from - 1e-6 && x.Position < end - 1e-6 && x.Value.Pitches.Length == 1).Select(x => x.Value.Pitches[0]).ToArray();
                int[] notes = [..struck.Where((x, i) => i == 0 || struck[i - 1] != x)];
                // up two octaves one octave of them where two would pass the part's top (Arpeggios.Pick)
                var range = Realizer.GetRange((PitchInstrumentTrack)song.Song.TrackDefinitions[track]);
                var once = notes.Distinct().Order().ToArray();
                var expected = pattern == ArpeggioPattern.UpTwoOctaves && once.Length == count && Arpeggios.Ladder(once, 2 * count, range)[^1] > range.High ? count : distinct;
                if (notes.Length >= Arpeggios.Cycle(pattern, count))
                    yield return (expected, notes.Take(Arpeggios.Cycle(pattern, count)).Distinct().Count(), song.Seed, from, $"{pattern} t{track}: {string.Join(" ", all.Where(x => x.Position >= from - 1e-6 && x.Position < to - 1e-6).Select(x => $"{x.Position - from:0.##}:{string.Join("/", x.Value.Pitches)}{(x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) != 0 ? "s" : "")}{(x.Value.State.GetStateValue(CompositionStateKinds.Arpeggio).Value == 0 ? "w" : "")}"))}");
            }
        }
    }

    /// <summary>
    ///     A rule: every chord a part breaks strikes as many distinct notes as its figure's slots, through every section the
    ///     part plays the figure in, whatever the chord's own size, where it plays a pass of a pattern that strikes every slot;
    ///     up two octaves twice as many, or as many where two octaves would pass the part's top.
    /// </summary>
    [Test]
    public async Task EveryChordOfAFigure_BreaksIntoItsSlots()
    {
        var songs = TestCorpus.Stream(128).Concat(TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("lyrical")))));
        var chords = songs.SelectMany(Chords).ToArray();
        foreach (var (slots, struck, seed, at, notes) in chords)
            await Assert.That(struck).IsEqualTo(slots).Because($"seed {seed} at {at}: {notes}");

        Console.WriteLine($"{chords.Length} chords broken into their figures' slots");
        await Assert.That(chords.Length).IsGreaterThan(200);
    }

    /// <summary>A song of a corpus's seed, traced, in a genre, with the stages named left out.</summary>
    private static CorpusSong Song(int seed, string genre, params string[] skipped)
    {
        using var trace = StateTrace.Start(explains: false);
        var song = SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), new SongOverrides(Genre: GenrePresets.Genre(genre)), skipped.ToHashSet(), CancellationToken.None);
        return new CorpusSong(seed, TestCorpus.SongSeed(seed), song, [..trace.Entries]);
    }

    /// <summary>
    ///     The sections whose broken chords break into different numbers of notes, by each chord's first 8, the same songs
    ///     with the slots and without them.
    /// </summary>
    [Test, Explicit]
    public async Task Report()
    {
        static (int Sections, int Mixed) Mixed(IEnumerable<CorpusSong> songs)
        {
            var (sections, mixed) = (0, 0);
            foreach (var song in songs)
            {
                var patterns = song.Trace.Where(x => x.Point == TracePoints.Arpeggio).ToDictionary(x => (x.Track, x.Section), x => (ArpeggioPattern)x.Value!);
                foreach (var (track, all) in song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key].Role.PlaysChords()))
                foreach (var span in song.Map.Sections.DistinctBy(x => x.SectionId))
                {
                    if (!patterns.TryGetValue((track, span.SectionId), out var pattern) || Distinct(pattern, 1) is null)
                        continue;
                    double[] bounds = [span.Start, ..song.ChordChanges.Where(x => x > span.Start + 1e-6 && x < span.End - 1e-6), span.End];
                    var sizes = bounds.Zip(bounds.Skip(1)).Select(b => all.Where(x => x.Position >= b.First - 1e-6 && x.Position < b.Second - Pushes.Early - 1e-6 && x.Value.Pitches.Length == 1).Select(x => x.Value.Pitches[0]).ToArray())
                        .Where(x => x.Length >= 8).Select(x => x.Take(8).Distinct().Count()).ToArray();
                    if (sizes.Length < 2)
                        continue;
                    sections++;
                    mixed += sizes.Distinct().Count() > 1 ? 1 : 0;
                }
            }

            return (sections, mixed);
        }

        foreach (var genre in new[] { "lyrical", "ballad", "pop", "synthwave" })
        {
            var on = Mixed(TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Song(seed, genre)));
            var off = Mixed(TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Song(seed, genre, "Arpeggio slots")));
            Console.WriteLine($"{genre,-10} sections broken into chords of different sizes: {off.Mixed / (double)Math.Max(1, off.Sections):P0} of {off.Sections} without the slots, {on.Mixed / (double)Math.Max(1, on.Sections):P0} of {on.Sections} with them");
        }

        await Task.CompletedTask;
    }
}

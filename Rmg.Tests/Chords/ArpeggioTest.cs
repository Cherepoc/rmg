using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using System.Collections.Immutable;

namespace Rmg.Tests.Chords;

public sealed class ArpeggioTest
{
    private static readonly System.Collections.Immutable.ImmutableArray<int> Chord = [60, 64, 67, 72];

    private static int[] Play(ArpeggioPattern pattern, int notes, System.Collections.Immutable.ImmutableArray<int>? chord = null) =>
        [..Enumerable.Range(0, notes).Select(place => Arpeggios.Pick(pattern, chord ?? Chord, place, place * 0.5, place % 2 == 0, place / 2, 60, 0, Meter.FourFour, place * 0.5 % 4, null))];

    [Test]
    public async Task APattern_PlaysTheChordsNotes_InItsOrder()
    {
        await Assert.That(Play(ArpeggioPattern.Up, 6)).IsEquivalentTo(new[] { 60, 64, 67, 72, 60, 64 }, CollectionOrdering.Matching);
        await Assert.That(Play(ArpeggioPattern.Down, 5)).IsEquivalentTo(new[] { 72, 67, 64, 60, 72 }, CollectionOrdering.Matching);
        await Assert.That(Play(ArpeggioPattern.UpDown, 8)).IsEquivalentTo(new[] { 60, 64, 67, 72, 67, 64, 60, 64 }, CollectionOrdering.Matching);
        await Assert.That(Play(ArpeggioPattern.Alberti, 4)).IsEquivalentTo(new[] { 60, 72, 67, 72 }, CollectionOrdering.Matching);
        await Assert.That(Play(ArpeggioPattern.RootFifth, 4)).IsEquivalentTo(new[] { 60, 67, 60, 67 }, CollectionOrdering.Matching);
        await Assert.That(Play(ArpeggioPattern.UpTwoOctaves, 8)).IsEquivalentTo(new[] { 60, 64, 67, 72, 72, 76, 79, 84 }, CollectionOrdering.Matching);
        // the root and its fifth by their notes, a triad in root position and inverted alike, and the pedal on the root
        await Assert.That(Play(ArpeggioPattern.RootFifth, 4, [60, 64, 67])).IsEquivalentTo(new[] { 60, 67, 60, 67 }, CollectionOrdering.Matching);
        await Assert.That(Play(ArpeggioPattern.RootFifth, 4, [55, 60, 64, 67])).IsEquivalentTo(new[] { 60, 67, 60, 67 }, CollectionOrdering.Matching);
        await Assert.That(Play(ArpeggioPattern.Pedal, 6, [55, 60, 64])).IsEquivalentTo(new[] { 60, 55, 60, 64, 60, 55 }, CollectionOrdering.Matching);
        // the outside in and the middle out, and the top a pedal over the others downwards
        await Assert.That(Play(ArpeggioPattern.Converge, 5)).IsEquivalentTo(new[] { 60, 72, 64, 67, 60 }, CollectionOrdering.Matching);
        await Assert.That(Play(ArpeggioPattern.Diverge, 4)).IsEquivalentTo(new[] { 67, 64, 72, 60 }, CollectionOrdering.Matching);
        await Assert.That(Play(ArpeggioPattern.PedalAbove, 7)).IsEquivalentTo(new[] { 72, 67, 72, 64, 72, 60, 72 }, CollectionOrdering.Matching);
        // a roll, the lowest under the two highest in 8ths of three, three and two from the bar's start, a bar of 8ths and the next
        await Assert.That(Play(ArpeggioPattern.Roll, 10)).IsEquivalentTo(new[] { 60, 67, 72, 60, 67, 72, 60, 67, 60, 67 }, CollectionOrdering.Matching);
    }

    /// <summary>A roll's cells keep to its bar's groups (<see cref="Arpeggios.RollCells" />): a dotted beat's three 8ths a cell, the others' 8ths in threes and twos.</summary>
    [Test]
    public async Task ARoll_KeepsItsCellsToTheBarsGroups()
    {
        await Assert.That(Arpeggios.RollCells(Meter.FourFour)).IsEquivalentTo(new[] { 3, 3, 2 }, CollectionOrdering.Matching);
        await Assert.That(Arpeggios.RollCells(Meter.ThreeFour)).IsEquivalentTo(new[] { 3, 3 }, CollectionOrdering.Matching);
        await Assert.That(Arpeggios.RollCells(Meter.SixEight)).IsEquivalentTo(new[] { 3, 3 }, CollectionOrdering.Matching);
        await Assert.That(Arpeggios.RollCells(Meter.NineEight)).IsEquivalentTo(new[] { 3, 3, 3 }, CollectionOrdering.Matching);
        await Assert.That(Arpeggios.RollCells(Meter.TwelveEight)).IsEquivalentTo(new[] { 3, 3, 3, 3 }, CollectionOrdering.Matching);
        await Assert.That(Arpeggios.RollCells(new Meter([4, 4, 6]))).IsEquivalentTo(new[] { 2, 2, 3 }, CollectionOrdering.Matching);
        await Assert.That(Arpeggios.RollCells(new Meter([8, 12]))).IsEquivalentTo(new[] { 3, 3, 2, 2 }, CollectionOrdering.Matching);
        // a 9/8 bar's thumb on each dotted beat, never on its last 8th
        int[] chord = [60, 64, 67, 72];
        var bar = Enumerable.Range(0, 9).Select(x => Arpeggios.Pick(ArpeggioPattern.Roll, [..chord], x, x * 0.5, false, 0, 60, 0, Meter.NineEight, x * 0.5, null)).ToArray();
        await Assert.That(bar).IsEquivalentTo(new[] { 60, 67, 72, 60, 67, 72, 60, 67, 72 }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task ThePlainestSongs_BreakTheirChordsTheCommonWays_InOneOrTwo()
    {
        var context = new GenerationContext(3);
        var figures = Enumerable.Range(0, 2000).Select(_ => Arpeggios.DrawVocabulary(context, context, context, 0, Genre.None, TrackRole.Chords, 0)).ToArray();
        var plain = figures.Select(x => x.Select(f => f.Pattern).ToArray()).ToArray();
        // and their figures uncoloured, the added ninth a wilder song's
        await Assert.That(figures.SelectMany(x => x).All(x => x.Colour == ChordColour.None)).IsTrue();

        await Assert.That(plain.SelectMany(x => x).ToHashSet().SetEquals([ArpeggioPattern.Up, ArpeggioPattern.UpDown, ArpeggioPattern.Alberti])).IsTrue();
        await Assert.That(plain.All(x => x.Length is 1 or 2 && x.Distinct().Count() == x.Length)).IsTrue();
        // every pattern at the wild end, but the roll, a genre's alone, and four at most a song
        var wild = Enumerable.Range(0, 4000).Select(_ => Arpeggios.DrawVocabulary(context, context, context, 1, Genre.None, TrackRole.Chords, 0).Select(f => f.Pattern).ToArray()).ToArray();
        await Assert.That(wild.SelectMany(x => x).Distinct().Count()).IsEqualTo(Enum.GetValues<ArpeggioPattern>().Length - 2);
        await Assert.That(wild.Max(x => x.Length)).IsEqualTo(4);
    }

    /// <summary>
    ///     A broken chord's added ninth, the chord scale's second where it is a whole tone over the root (<see cref="Arpeggios.Colours" />):
    ///     a rule, that no coloured broken note adds its chord scale's second where that is a semitone over the root, a Phrygian
    ///     chord's minor ninth; and a calibration, that the broken notes off their chord, a note of the next chord, a lead
    ///     into its change, aside, are the root's whole tone almost always where every figure is coloured, and far more of
    ///     them than where none is, the same 64 songs.
    /// </summary>
    [Test]
    public async Task AnAddedNinth_IsTheChordScalesSecond_AWholeToneOverTheRoot_NeverAMinorNinth()
    {
        Genre Coloured(ChordColour colour) => TestCorpus.Always(GenreChoices.Colour, GenreChoices.Name(colour.ToString()));
        async Task<(int Off, int Ninths)> Measure(ChordColour colour)
        {
            var (off, ninths) = (0, 0);
            foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Coloured(colour)))))
            foreach (var (track, notes) in song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack))
            // a broken chord's notes, not another part's line the part plays over its arpeggio's state, a solo's stacked note
            // among them, which the realizer places as a line and never breaks nor colours
            foreach (var note in notes.Where(x => (ArpeggioPattern)x.Value.State.GetStateValue(CompositionStateKinds.Arpeggio).Value is not (ArpeggioPattern.None or ArpeggioPattern.Roll)
                                                  && x.Value.State.GetStateValue(CompositionStateKinds.OpenChords) == 0 && !Realizer.PlaysAnothersLine(x.Value.State)))
            {
                // over a chord whose shape its state holds, a stored note of one pitch being another part's line the track plays
                if (song.HeardAt(track, note.Position) is not { } state || state.GetStateValue(StateKinds.ChordNotePitchOffsets).IsDefaultOrEmpty)
                    continue;
                var (chord, _, classes) = Realizer.GetChordNotes(state);
                var second = (chord.GetPitch(1) - chord.Root).Mod(12);
                // but a note of the part's next chord, a lead into its change
                var mark = state.GetStateValue(StateKinds.ChordChange);
                IReadOnlySet<int> next = notes.Where(x => x.Position > note.Position + 1e-9).Select(x => song.HeardAt(track, x.Position))
                    .FirstOrDefault(x => x is not null && x.GetStateValue(StateKinds.ChordChange) != mark) is { } there ? Realizer.GetChordNotes(there).Classes : new HashSet<int>();
                foreach (var pitch in note.Value.Pitches.Where(x => !classes.Contains(x.Mod(12)) && !next.Contains(x.Mod(12))))
                {
                    off++;
                    ninths += (pitch - chord.Root).Mod(12) == 2 ? 1 : 0;
                    if (colour == ChordColour.AddedNinth)
                        await Assert.That(second == 1 && (pitch - chord.Root).Mod(12) == 1).IsFalse().Because($"seed {song.Seed}, track {track} at {note.Position}: {pitch}, a minor ninth over {chord.Root}");
                }
            }

            return (off, ninths);
        }

        var (coloured, uncoloured) = (await Measure(ChordColour.AddedNinth), await Measure(ChordColour.None));
        var (share, plain) = (coloured.Ninths / (double)Math.Max(1, coloured.Off), uncoloured.Ninths / (double)Math.Max(1, uncoloured.Off));
        Console.WriteLine($"broken notes off their chord, the root's whole tone: coloured {coloured.Ninths} of {coloured.Off} ({share:P1}), uncoloured {uncoloured.Ninths} of {uncoloured.Off} ({plain:P1})");
        // seen at offsets 0 and a million: 815 and 1,314 such notes coloured, 99.0% and 99.8% of those off the chord, against
        // 0 and 1 uncoloured
        await Assert.That(coloured.Ninths).IsGreaterThan(10 * Math.Max(10, uncoloured.Ninths));
        await Assert.That(share).IsGreaterThan(0.9);
    }

    /// <summary>A section breaks its chords as often as the patterns that break it weigh against the whole chord's at its facet, in its part's vocabulary only.</summary>
    [Test]
    public async Task ASection_BreaksItsChordsAsOftenAsThePatternsWeigh_InItsVocabulary()
    {
        var context = new GenerationContext(5);
        ImmutableArray<ArpeggioFigure> vocabulary = [new(ArpeggioPattern.UpDown, ArpeggioRhythm.Steady, ChordColour.None)];
        var drawn = Enumerable.Range(0, 4000).Select(_ => Arpeggios.Draw(context, 0, Genre.None, TrackRole.Chords, vocabulary).Pattern).ToArray();

        // at the plain end the whole chord 0.7 of 1
        await Assert.That(drawn.Distinct().Order().ToArray()).IsEquivalentTo(new[] { ArpeggioPattern.None, ArpeggioPattern.UpDown }, CollectionOrdering.Matching);
        await Assert.That(drawn.Count(x => x == ArpeggioPattern.None) / 4000.0).IsBetween(0.67, 0.73);
        // a genre whose broken patterns weigh nothing at the plain end a vocabulary there all the same, its calm guitar's, and
        // its sections there their chords whole
        var jazz = Rmg.Tests.Genres.GenrePresets.Genre("jazz");
        await Assert.That(Arpeggios.DrawVocabulary(context, context, context, 0, jazz, TrackRole.Chords, 0).IsEmpty).IsFalse();
        await Assert.That(Enumerable.Range(0, 200).All(_ => Arpeggios.Draw(context, 0, jazz, TrackRole.Chords, [new(ArpeggioPattern.Up, ArpeggioRhythm.Steady, ChordColour.None)]) == ArpeggioFigure.Whole)).IsTrue();
        // and a vocabulary none of whose patterns weighs there its first
        await Assert.That(Arpeggios.DrawBroken(context, 0, Genre.None, TrackRole.Chords, [new(ArpeggioPattern.Pedal, ArpeggioRhythm.Steady, ChordColour.None)]).Pattern).IsEqualTo(ArpeggioPattern.Pedal);
    }

    /// <summary>
    ///     A calibration: Bluegrass's banjo rolls where its rhythm part's own pool names the roll and its guitar's chords are
    ///     whole: a rolled section's notes on the first 8th of each of its bar's cells, 4/4's 1st, 4th and 7th, the thumb's under
    ///     the two above them, the lowest of their cells, but where a fill, a walk or a change of chord takes the part.
    /// </summary>
    [Test]
    public async Task ABluegrassBanjo_Rolls_ItsThumbOnTheCellsFirst8ths()
    {
        var (cells, low, rolled, whole) = (0, 0, 0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre("bluegrass")))))
        {
            var traced = song.Trace.Where(x => x.Point == TracePoints.Arpeggio).ToArray();
            whole += traced.Count(x => x.Track == song.Track(TrackRole.Chords) && (ArpeggioPattern)x.Value! == ArpeggioPattern.None);
            var rolls = traced.Where(x => x.Track == song.Track(TrackRole.Rhythm) && (ArpeggioPattern)x.Value! == ArpeggioPattern.Roll).Select(x => x.Section).ToHashSet();
            rolled += rolls.Count;
            var notes = song.Song.Notes!.GetValueOrDefault(song.Track(TrackRole.Rhythm))?.Where(x => song.Map.PlayingAt(x.Position) is { } at && rolls.Contains(at.Span.SectionId)).ToArray() ?? [];
            // each note's 8th in its bar, by the map's bars, and the cell it falls in, the bar's own cells as the roll plays
            // them (Arpeggios.RollCells), a short bar's and a section's own meter's
            static (int Cell, int Start) CellOf(ImmutableArray<int> cells, double eighth)
            {
                var (at, start) = ((int)Math.Floor(eighth + 1e-6) % cells.Sum(), 0);
                for (var cell = 0; cell < cells.Length; start += cells[cell++])
                    if (at < start + cells[cell])
                        return (cell, start);
                throw new InvalidOperationException($"No cell holds the 8th {eighth}.");
            }

            var placed = notes.Select(x => (Note: x, Place: song.Map.PlaceOf(x.Position), Play: song.Map.PlayingAt(x.Position)!.Value.Index, Cells: Arpeggios.RollCells(song.Map.MeterAt(x.Position))))
                .Select(x => (x.Note, x.Play, x.Place.Bar, Eighth: x.Place.Beat * 2, Cell: CellOf(x.Cells, x.Place.Beat * 2))).ToArray();
            foreach (var cell in placed.GroupBy(x => (x.Play, x.Bar, x.Cell)).Where(x => x.Count() >= 2))
            {
                // a cell that sounds its first 8th, the thumb's
                var start = cell.Key.Cell.Start;
                var opening = cell.Where(x => Math.Abs(x.Eighth - start) < 1e-6).ToArray();
                if (opening.Length == 0)
                    continue;
                var first = opening[0].Note;
                cells++;
                low += cell.All(x => x.Note.Value.Pitches.Min() >= first.Value.Pitches.Min()) ? 1 : 0;
            }
        }

        Console.WriteLine($"{rolled} sections' banjos rolling, {whole} sections' chords whole; of {cells} cells, {low / (double)Math.Max(1, cells):P0} their thumb the lowest");
        await Assert.That(rolled).IsGreaterThan(20);
        // seen 94% of 14,781 and 13,650 cells at offsets 0 and a million
        await Assert.That(low / (double)cells).IsGreaterThan(0.6);
    }

    /// <summary>
    ///     Bluegrass's banjo rolls in even 8ths (<see cref="Articulations.ThreeFingerRoll" />), whatever its part's own
    ///     rhythm: every rolled note but a solo's on an 8th of its bar.
    /// </summary>
    [Test]
    public async Task ABluegrassBanjosRoll_IsEveryNoteOnAnEighth()
    {
        var rolled = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre("bluegrass")))))
        foreach (var note in song.Song.Notes!.GetValueOrDefault(song.Track(TrackRole.Rhythm))?.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Arpeggio).Value == (int)ArpeggioPattern.Roll
                                                                                                         && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0) ?? [])
        {
            rolled++;
            var eighth = song.Map.PlaceOf(note.Position).Beat * 2;
            await Assert.That(Math.Abs(eighth - Math.Round(eighth))).IsLessThan(1e-6).Because($"seed {song.Seed} at {note.Position}");
        }

        Console.WriteLine($"{rolled} rolled notes");
        await Assert.That(rolled).IsGreaterThan(1000);
    }

    /// <summary>A genre that keeps its chords whole never breaks them, a calm section's breaker too.</summary>
    [Test]
    public async Task AGenreOfWholeChords_NeverBreaksThem()
    {
        // and a quieter section always calm, its breaker breaking the chords where the genre lets it
        var genre = new Genre(TestCorpus.Always(GenreChoices.Arpeggio, GenreChoices.Name(nameof(ArpeggioPattern.None))).Choices
            .AddRange(TestCorpus.Always(GenreChoices.LouderForms, "quieter").Choices));
        var calm = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            await Assert.That(song.Trace.Where(x => x.Point == TracePoints.Arpeggio).All(x => (ArpeggioPattern)x.Value! == ArpeggioPattern.None)).IsTrue().Because($"seed {song.Seed}");
            // a calm section, which always names a breaker
            calm += song.Trace.Count(x => x.Point == TracePoints.SectionForm && (SectionFormKind)x.Value! == SectionFormKind.Calm);
        }

        Console.WriteLine($"{calm} calm sections");
        await Assert.That(calm).IsGreaterThan(0);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var sections = TestCorpus.Range(256).SelectMany(song => song.Trace.Where(x => x.Point == TracePoints.Arpeggio)
            .Select(x => (Pattern: (ArpeggioPattern)x.Value!, Chords: song.Trace.First(t => t.Point == TracePoints.SectionUnconventionality && t.Section == x.Section).Value is Unconventionality u ? u[Facet.Chords] : 0))).ToArray();
        foreach (var band in sections.GroupBy(x => Math.Clamp((int)(x.Chords * 5), 0, 4)).OrderBy(x => x.Key))
            Console.WriteLine($"  chords {band.Key}/5, {band.Count()} sections: broken {band.Count(x => x.Pattern != ArpeggioPattern.None) / (double)band.Count():P0}; {string.Join(", ", band.Where(x => x.Pattern != ArpeggioPattern.None).GroupBy(x => x.Pattern).OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {x.Count()}"))}");
        await Task.CompletedTask;
    }
}

using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Drums;

/// <summary>A genre's figures (<see cref="Figures" />): a player's rhythm in a section given by its figure, the kick with the riff, a double kick, a clave.</summary>
public sealed class FiguresTest
{
    /// <summary>A figure at a steady step on its meter's pulses where the step is a quarter or more, 6/8's boom on 1 and 4, its 8ths every 8th.</summary>
    [Test]
    public async Task AStepOfAQuarterOrMore_StrikesOnTheMetersPulses()
    {
        double[] In(string name, FigurePlayer player, Meter meter) => [..Figures.Of(player, name)!.StepsIn(meter)];
        await Assert.That(In("halves", FigurePlayer.Bass, Meter.FourFour)).IsEquivalentTo([0.0, 2]);
        await Assert.That(In("halves", FigurePlayer.Bass, Meter.SixEight)).IsEquivalentTo([0.0, 1.5]);
        await Assert.That(In("halves", FigurePlayer.Bass, Meter.TwelveEight)).IsEquivalentTo([0.0, 3]);
        await Assert.That(In("fourOnTheFloor", FigurePlayer.Ground, Meter.FourFour)).IsEquivalentTo([0.0, 1, 2, 3]);
        await Assert.That(In("fourOnTheFloor", FigurePlayer.Ground, Meter.SixEight)).IsEquivalentTo([0.0, 1.5]);
        await Assert.That(In("eighths", FigurePlayer.Bass, Meter.SixEight)).IsEquivalentTo([0.0, 0.5, 1, 1.5, 2, 2.5]);
    }

    /// <summary>
    ///     A steady step of a quarter or more plays only in a bar it divides evenly, the boom on 1 and 3 in 4/4, 6/8 and
    ///     12/8 but in no bar of three like pulses, 3/4's or 9/8's, whose third pulse it would strike as it does the
    ///     downbeat; a step that strikes every pulse in any.
    /// </summary>
    [Test]
    public async Task AStepOfAHalf_FitsOnlyABarItDividesEvenly()
    {
        bool Fits(string name, FigurePlayer player, Meter meter) => Figures.Of(player, name)!.Fits(meter);
        foreach (var meter in new[] { Meter.FourFour, Meter.SixEight, Meter.TwelveEight })
            await Assert.That(Fits("halves", FigurePlayer.Bass, meter)).IsTrue().Because($"{meter}");
        foreach (var meter in new[] { Meter.ThreeFour, Meter.NineEight })
        {
            await Assert.That(Fits("halves", FigurePlayer.Bass, meter)).IsFalse().Because($"{meter}");
            await Assert.That(Fits("oneAndThree", FigurePlayer.Ground, meter)).IsFalse().Because($"{meter}");
            await Assert.That(Fits("fourOnTheFloor", FigurePlayer.Ground, meter)).IsTrue().Because($"{meter}");
        }
    }

    /// <summary>How many sections play a figure of a quarter's step or more in a meter whose pulses are not its quarters, which the step's 16ths missed.</summary>
    [Test]
    [Explicit]
    public async Task ReportStepsOnPulses()
    {
        foreach (var genre in new[] { "celtic", "folk", "bluegrass", "country", "symphonic" })
        {
            var counts = TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
            {
                var song = TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre)));
                var figures = song.Trace.Where(x => x.Point == TracePoints.Figures).ToDictionary(x => x.Section, x => (ImmutableDictionary<FigurePlayer, string>)x.Value!);
                return song.Map.Sections.Count(span => figures.TryGetValue(span.SectionId, out var played)
                                                       && !span.Meter.Pulses.SequenceEqual(Enumerable.Range(0, span.Meter.Pulses.Length).Select(x => (double)x))
                                                       && played.Any(x => Figures.Of(x.Key, x.Value) is { Step: >= 4 }));
            });
            Console.WriteLine($"{genre}: {counts.Sum()} sections in a meter of other pulses playing a quarter's step or more, in {counts.Count(x => x > 0)} of 64 songs");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     A loose figure (<see cref="Figures.Loosen" />) at the plain end's strictness is the figure exactly, its onsets kept and
    ///     the player's own left out; and at any strictness a place both strike is kept.
    /// </summary>
    [Test]
    public async Task ALooseFigure_AtThePlainEnd_IsTheFigureExactly_AndKeepsWhereBothStrike()
    {
        foreach (var seed in Enumerable.Range(0, 256))
        {
            var context = new GenerationContext((ulong)seed);
            double[] own = [..Enumerable.Range(0, 16).Where(_ => context.GenerateDouble() < 0.4).Select(x => x * 0.25)];
            double[] onsets = [..Enumerable.Range(0, 16).Where(_ => context.GenerateDouble() < 0.3).Select(x => x * 0.25)];
            await Assert.That(Figures.Loosen(own, onsets, Figures.Strictness.At(0), new GenerationContext((ulong)seed))).IsEquivalentTo(onsets, CollectionOrdering.Matching).Because($"seed {seed}");
            foreach (var strictness in new[] { 0, 0.5, 1 })
            {
                var loose = Figures.Loosen(own, onsets, Figures.Strictness.At(strictness), new GenerationContext((ulong)seed));
                await Assert.That(own.Intersect(onsets).All(loose.Contains)).IsTrue().Because($"seed {seed} at {strictness}");
            }
        }
    }

    /// <summary>
    ///     The figures a player varies (<see cref="Figure.Loose" />): those across a half bar or a bar, but a clave, the swing
    ///     ride and the waltz kept exact, a figure that follows another player, and a pulse the same every beat.
    /// </summary>
    [Test]
    public async Task TheLooseFigures_AreThePatternsAcrossTheBeat_NotAClaveAFollowerOrAPulse()
    {
        var loose = Figures.All.Where(x => x.Loose).Select(x => $"{x.Player} {x.Name}").Order().ToArray();
        await Assert.That(loose).IsEquivalentTo(
            ["Backbeat breakbeat", "Backbeat dBeat", "Backbeat dembow", "Backbeat surf", "Bass bossaBass", "Bass halves", "Bass tresillo", "Bass tumbao", "Chords backbeat", "Chords charleston", "Chords doubleSkank", "Chords sixEight",
                "Comp jazzComp", "Ground breakbeat", "Ground dBeat", "Ground oneAndThree", "Ground surdo", "Ground twoStep"],
            CollectionOrdering.Matching);
    }

    /// <summary>
    ///     A name two players' figures share is a figure they play together (<see cref="Figures" />: an earlier player's
    ///     figure is a later one's where it has one of the name), so a name is shared only where meant: the blast, the
    ///     breakbeat, the d-beat, the dembow and the waltz.
    /// </summary>
    [Test]
    public async Task AFiguresName_IsSharedByPlayers_OnlyWhereTheyPlayItTogether()
    {
        var shared = Figures.All.GroupBy(x => x.Name).Where(x => x.Select(f => f.Player).Distinct().Count() > 1).Select(x => x.Key).Order().ToArray();
        await Assert.That(shared).IsEquivalentTo(["blast", "breakbeat", "dBeat", "dembow", "waltz"], CollectionOrdering.Matching);
    }

    /// <summary>
    ///     The appearances, by their places among the song's sections, whose player plays the figure named, as each plays its
    ///     figures, its own variant's or its section's, but a drum solo's, whose drums the solo plays.
    /// </summary>
    private static ImmutableHashSet<int> Playing(CorpusSong song, FigurePlayer player, string figure) =>
    [
        ..Enumerable.Range(0, song.Map.Sections.Length).Where(index => song.FiguresAt(index).GetValueOrDefault(player) == figure)
            .Except(song.Trace.Where(t => t.Point == TracePoints.DrumSolo).Select(t => ((DrumSolo)t.Value!).Index))
    ];

    /// <summary>The appearances, by their places among the song's sections, that push a bar's change an 8th early (<see cref="Pushes" />).</summary>
    private static IEnumerable<int> Pushing(CorpusSong song) => Enumerable.Range(0, song.Map.Sections.Length).Where(index => (bool)song.EntryAt(TracePoints.Push, index)!.Value!);

    /// <summary>
    ///     Every hit of the tracks given in the sections given, but a phrase's last bar and the bar before any line the drums
    ///     mark, an intro's window's end too, where a fill may take the drums, and a phrase's first beat, where the fill into
    ///     it lands, with its section and its bar's start; in the appearances given, by their places among the song's sections,
    ///     a stretch an intro or a hook intro plays as the appearance it plays.
    /// </summary>
    /// <param name="window">Whether an intro's window before the first section, which plays its first bars, is walked too.</param>
    /// <param name="state">Whether the notes are where the state places them, before a pocket moves them, rather than as played.</param>
    private static IEnumerable<(SectionSpan Span, double Bar, double Position)> Hits(CorpusSong song, IReadOnlySet<int> tracks, IEnumerable<int> appearances, bool window = false, bool state = false)
    {
        // the lines the drums mark, an intro's window's end among them, where a fill may take the bar before
        var lines = song.FillLines();
        bool OnLine(double position) => lines.Any(l => Math.Abs(l - position) < 1e-6);
        double[] positions = state
            ? [..song.Song.TrackEventStateTimelineMap.TrackTimelineMap.Where(x => tracks.Contains(x.Key)).SelectMany(x => x.Value.EventTimeline).Select(x => x.Position)]
            : [..song.Song.Notes!.Where(x => tracks.Contains(x.Key)).SelectMany(x => x.Value).Select(x => x.Position)];
        var given = appearances.ToHashSet();
        return (window ? song.Map.Plays.Where(x => !x.IsEnding).Select(x => (x.Index, x.Span)) : song.Map.Sections.Select((x, i) => (Index: i, Span: x)))
            .Where(x => given.Contains(x.Index)).Select(x => x.Span).SelectMany(span => positions
            .Where(x => x > span.Start + 1e-9 && x < span.End - 1e-9
                        && Math.Abs(Math.IEEERemainder(x - span.Start, span.Meter.PhraseDuration)) > 1e-6 && !OnLine(x))
            .Select(x => (span, Bar: span.Start + Math.Floor((x - span.Start) / span.Meter.BarDuration + 1e-9) * span.Meter.BarDuration, Position: x))
            .Where(x => Math.Abs(Math.IEEERemainder(x.Bar + span.Meter.BarDuration - span.Start, span.Meter.PhraseDuration)) > 1e-6 && !OnLine(x.Bar + span.Meter.BarDuration)));
    }

    /// <summary>
    ///     Every figure of fixed onsets a bar long, by its player and its name, but the claves and a strum, whose section draws its onsets: a figure of two bars, the
    ///     claves' and the bossa nova's, has its sides, which a test of their own checks (<see cref="AClave_StrikesOnlyOnItsThreeAndTwo" />).
    /// </summary>
    public static IEnumerable<(FigurePlayer Player, string Name)> Fixed() =>
        Figures.All.Where(x => x.Follows is null && x.Player != FigurePlayer.Claves && x.Sixteenths <= 16 && x.Hand == 0).Select(x => (x.Player, x.Name));

    /// <summary>A figure's meter as a genre names it, four's where it has none.</summary>
    private static string MeterName(Meter? meter) => meter == Meter.ThreeFour ? "3/4" : meter == Meter.SixEight ? "6/8" : "4/4";

    /// <summary>
    ///     A calibration: a figure of fixed onsets laid in a section, its player's hits there on the figure's 16ths, most
    ///     of them, but where a fill takes the drums or a line walks (measured over 32 at first, every figure 61% to 100%, the
    ///     waltz's bass and the chick on 2 and 4 the fewest, walking or filling between; the bossa nova's clave, of two
    ///     bars, then among them).
    /// </summary>
    [Test]
    [MethodDataSource(nameof(Fixed))]
    public async Task AFigure_IsPlayedOnItsSixteenths(FigurePlayer player, string name)
    {
        var figure = Figures.All.Single(x => x.Player == player && x.Name == name);
        var preset = player switch { FigurePlayer.Riff => "metal", FigurePlayer.Comp => "jazz", _ => "rock" };
        var genre = GenrePresets.With(preset, GenreChoices.Figures[player], (name, 1));
        genre = genre with
        {
            Choices = genre.Choices.SetItem(GenreChoices.Meter.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add(MeterName(figure.In), new(1, 1, 1)))
        };
        var onsets = figure.Onsets.ToHashSet();
        var (hits, on) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var tracks = player switch
            {
                FigurePlayer.Ground => DrumGroups.Kick.Tracks.ToHashSet(),
                FigurePlayer.Backbeat => DrumGroups.Snare.Tracks.ToHashSet(),
                FigurePlayer.Time => figure.Drums.IsDefault ? DrumGroups.Timekeepers.Tracks.ToHashSet() : figure.Drums.Select(DrumGroups.GetTrackNumber).ToHashSet(),
                FigurePlayer.Comp => DrumGroups.Snare.Tracks.ToHashSet(),
                FigurePlayer.Riff => [song.Song.Track(TrackRole.Riff)],
                FigurePlayer.Chords => [song.Song.Track(TrackRole.Chords)],
                _ => [song.Song.Track(TrackRole.Bass)]
            };
            foreach (var (_, bar, position) in Hits(song, tracks, Playing(song, player, name)))
            {
                hits++;
                on += onsets.Contains((int)Math.Round((position - bar) * 4)) ? 1 : 0;
            }
        }

        Console.WriteLine($"{player} {name}: {on} of {hits} hits on its 16ths, {(hits == 0 ? 0 : on / (double)hits):P0}");
        await Assert.That(hits).IsGreaterThan(0);
        // seen 63% to 100% of the figures' hits, the bass's waltz the fewest, 63% and 67% at offsets 0 and a million
        await Assert.That(on / (double)hits).IsGreaterThan(0.5);
    }

    /// <summary>The chords' figures, by their names.</summary>
    public static IEnumerable<string> ChordsFigures() => Figures.All.Where(x => x.Player == FigurePlayer.Chords).Select(x => x.Name);

    /// <summary>
    ///     A chords' figure strikes the whole chord at its every onset, a broken chord's in a section that breaks them, but
    ///     one that breaks them, an arpeggio's run, which plays the section's broken chord (<see cref="Figure.Broken" />).
    /// </summary>
    [Test]
    [MethodDataSource(nameof(ChordsFigures))]
    public async Task AChordsFigure_StrikesTheWholeChord_ButOneThatBreaksIt(string name)
    {
        var figure = Figures.Of(FigurePlayer.Chords, name)!;
        var genre = GenrePresets.With(figure.Follows is null ? "pop" : "latin", GenreChoices.Figures[FigurePlayer.Chords], (name, 1));
        genre = genre with
        {
            Choices = genre.Choices.SetItem(GenreChoices.Meter.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add(MeterName(figure.In), new(1, 1, 1)))
        };
        var (notes, broken, brokenElsewhere) = (0, 0, 0);
        // the wildest chords, which break the most, an edited song's set left out, an instrument that strums not among them; 64
        // songs, and more until one breaks its chords elsewhere, as one in 16 does and none of 192 did at offset 20811000000
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 1024), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: genre, Facets: TestCorpus.FacetsOf((Facet.Chords, 1)))))))
        {
            if (song.Seed >= 64 && brokenElsewhere > 0)
                break;
            var playing = Playing(song, FigurePlayer.Chords, name);
            // but an appearance under a solo that plays another apart
            var apart = song.Trace.Concat(song.VariantTrace).Where(x => x.Point == TracePoints.FiguresUnderSolo).Select(x => ((int Index, ImmutableDictionary<FigurePlayer, string> Figures))x.Value!)
                .Where(x => x.Figures.GetValueOrDefault(FigurePlayer.Chords) != name).Select(x => x.Index).ToHashSet();
            var spans = song.Map.Sections.Where((x, i) => playing.Contains(i) && !apart.Contains(i)).ToArray();
            var claves = song.Song.Notes!.GetValueOrDefault(DrumGroups.GetTrackNumber(DrumDefinitions.Claves))?.Select(x => x.Position).ToArray() ?? [];
            // one in clave where a fill may take the drums and the claves with them aside, as it plays the part's own rhythm in
            // a bar the claves rest in
            var track = song.Track(TrackRole.Chords);
            var hits = Hits(song, new HashSet<int> { track }, playing).Select(x => x.Position).ToHashSet();
            // and a push's note, the next bar's strike played an eighth early, which a bar of the part's own rhythm pushes
            // onto a clave stroke (seed 43 at offset 20806000000, a phrase's last bar pushed into the bar before)
            var pushed = song.Trace.Where(x => x.Point == TracePoints.PushedChanges && x.Track == track).SelectMany(x => (ImmutableArray<double>)x.Value!)
                .Select(x => x - Pushes.Early).ToArray();
            foreach (var note in song.Song.Notes!.GetValueOrDefault(track)?.ToArray() ?? [])
            {
                // the sections the figure is not in, whose broken chords break still
                if (!song.Map.Sections.Where((_, i) => playing.Contains(i)).Any(x => note.Position > x.Start - 1e-9 && note.Position < x.End - 1e-9))
                {
                    brokenElsewhere += Arpeggios.PatternOf(note.Value.State) != ArpeggioPattern.None ? 1 : 0;
                    continue;
                }
                // in its sections, one in clave with the claves' strokes, which it follows, but in a solo of the chords' own
                if (note.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 1
                    || !spans.Any(x => note.Position > x.Start - 1e-9 && note.Position < x.End - 1e-9)
                    || figure.Follows is not null && (!hits.Contains(note.Position) || !claves.Any(x => Math.Abs(x - note.Position) < 1e-6) || pushed.Any(x => Math.Abs(x - note.Position) < 1e-6)))
                    continue;
                notes++;
                if (Arpeggios.PatternOf(note.Value.State) != ArpeggioPattern.None)
                {
                    broken++;
                    if (!figure.Broken)
                        Console.WriteLine($"seed {song.Seed} at {note.Position}: {Arpeggios.PatternOf(note.Value.State)}");
                }
            }
        }

        Console.WriteLine($"{name}: {broken} of {notes} chords' notes in its sections broken, {brokenElsewhere} elsewhere");
        await Assert.That(notes).IsGreaterThan(0);
        // seen 103 to 24024 elsewhere over 64 songs, every figure (offsets 0, 20793000000 and 20794000000)
        await Assert.That(brokenElsewhere).IsGreaterThan(0);
        await Assert.That(broken > 0).IsEqualTo(figure.Broken);
    }

    /// <summary>
    ///     A calibration: the kick follows the riff's pattern before the lines are placed, which leave a few of the riff's
    ///     notes out after it, so that nearly all its hits are on the riff's notes as they end up.
    /// </summary>
    [Test]
    public async Task AKickWithTheRiff_StrikesNearlyOnlyWhereTheRiffsNotesStart()
    {
        var kicks = DrumGroups.Kick.Drums.Select(DrumGroups.GetTrackNumber).ToHashSet();
        var (hits, on) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("nuMetal")))))
        {
            // the riff where it plays, else the bass
            var leader = song.Song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Riff && song.Song.Notes!.GetValueOrDefault(x.Key)?.Count > 0).Select(x => (int?)x.Key).FirstOrDefault()
                         ?? song.Track(TrackRole.Bass);
            // the riff's notes as its pattern places them, before a held note takes the next into it
            var onsets = song.Song.TrackEventStateTimelineMap.TrackTimelineMap[leader].EventTimeline.Select(x => x.Position).ToArray();
            // an intro's window too, which plays the first section's first bars as it does
            foreach (var (span, bar, position) in Hits(song, kicks, Playing(song, FigurePlayer.Ground, "withRiff"), window: true))
            {
                // but in a bar the riff rests in, where the kick plays its own
                if (!onsets.Any(x => x >= bar - 1e-9 && x < bar + span.Meter.BarDuration - 1e-9))
                    continue;
                hits++;
                // as the notes are placed, an onset a pocket's offset away at most
                if (onsets.Any(x => Math.Abs(x - position) < 0.13))
                    on++;
            }
        }

        Console.WriteLine($"of {hits} hits of a kick with the riff, {on / (double)hits:P1} on the riff's notes");
        await Assert.That(hits).IsGreaterThan(50);
        // seen 98.1% and 97.3% at offsets 0 and a million
        await Assert.That(on / (double)hits).IsGreaterThan(0.8);
    }

    /// <summary>
    ///     A calibration: the chords comping in clave strike with the clave's strokes, Latin's on the claves and Bossa nova's on
    ///     the snare's cross-stick, but a chord held over a change of chord, struck again at the change, an 8th or a beat after
    ///     a stroke, and a push (measured over 64 songs: Latin 79%, Bossa nova 69%).
    /// </summary>
    [Test]
    [Arguments("latin")]
    [Arguments("bossa")]
    public async Task TheChordsInClave_StrikeWithTheClave(string genre)
    {
        var claves = genre == "latin" ? new HashSet<int> { DrumGroups.GetTrackNumber(DrumDefinitions.Claves) } : DrumGroups.Snare.Drums.Select(DrumGroups.GetTrackNumber).ToHashSet();
        var (hits, on) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre)))))
        {
            var strokes = song.Song.TrackEventStateTimelineMap.TrackTimelineMap.Where(x => claves.Contains(x.Key)).SelectMany(x => x.Value.EventTimeline).Select(x => x.Position).ToArray();
            foreach (var (_, _, position) in Hits(song, new HashSet<int> { song.Song.Track(TrackRole.Chords) }, Playing(song, FigurePlayer.Chords, "withClave")))
            {
                hits++;
                on += strokes.Any(x => Math.Abs(x - position) < 0.13) ? 1 : 0;
            }
        }

        Console.WriteLine($"{genre}: of {hits} chords in clave, {on / (double)Math.Max(1, hits):P1} on the clave's strokes");
        await Assert.That(hits).IsGreaterThan(50);
        await Assert.That(on / (double)hits).IsGreaterThan(0.5);
    }

    [Test]
    public async Task ADoubleKick_StrikesOnlyOnTheSixteenths()
    {
        var kicks = DrumGroups.Kick.Drums.Select(DrumGroups.GetTrackNumber).ToHashSet();
        var hits = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("metal")))))
        foreach (var (_, bar, position) in Hits(song, kicks, Playing(song, FigurePlayer.Ground, "doubleKick")))
        {
            hits++;
            var sixteenth = (position - bar) / 0.25;
            await Assert.That(Math.Abs(sixteenth - Math.Round(sixteenth))).IsLessThan(0.1).Because($"seed {song.Seed} at {position}");
        }

        await Assert.That(hits).IsGreaterThan(50);
    }

    [Test]
    public async Task ACymbalRidingABlast_StrikesOnTheEighths()
    {
        var keepers = DrumGroups.Timekeepers.Drums.Select(DrumGroups.GetTrackNumber).ToHashSet();
        var (hits, on) = (0, 0);
        // as the songs draw them, an edited song's sets left out, as hat rolls set roll the cymbal off the 8ths (seed 45, its
        // hatRolls 0.25 in one appearance)
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("blackMetal"))))))
        foreach (var (_, bar, position) in Hits(song, keepers, Playing(song, FigurePlayer.Time, "blast")))
        {
            hits++;
            var eighth = (position - bar) / 0.5;
            on += Math.Abs(eighth - Math.Round(eighth)) < 0.1 ? 1 : 0;
        }

        Console.WriteLine($"of {hits} hits of a cymbal riding a blast, {on / (double)hits:P1} on the 8ths");
        await Assert.That(hits).IsGreaterThan(50);
        await Assert.That(on).IsEqualTo(hits);
    }

    /// <summary>
    ///     The cáscara (<see cref="Figure.Over" />) on the drums keeping time struck with a stick (<see cref="Figure.Drums" />),
    ///     the hi-hat, the ride and a timbale in the role, only on its 16ths, and on the side of the section's clave where the
    ///     claves play one; never on another drum, a shaker or a hand drum keeping time; and the timbale's shell and bell
    ///     (<see cref="Figure.Sounds" />) only in it, its other playing on its heads.
    /// </summary>
    [Test]
    public async Task ACascara_IsPlayedByTheSticksKeepingTime_OnItsSixteenths_OnTheClavesSide()
    {
        var genre = GenrePresets.With("latin", GenreChoices.Figures[FigurePlayer.Time], ("cascara32", 1), ("cascara23", 1));
        var timbale = DrumGroups.GetTrackNumber(DrumDefinitions.Timbale);
        int[] sticks = [DrumGroups.GetTrackNumber(DrumDefinitions.HiHat), DrumGroups.GetTrackNumber(DrumDefinitions.Ride)];
        var (hits, onTimbale, sides, others) = (0, 0, 0, 0);
        // 256 songs, as few sections keep time on the timbale (none of 64 songs at offset 20786000000), as they draw them, an
        // edited song's sets left out, as hat rolls set roll the sticks off the cascara (seed 13, its hatRolls 1)
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 256), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: genre)))))
        {
            // each appearance's figures and kit as it plays them, its own variant's or its section's
            var keeping = new HashSet<int>();
            foreach (var index in Enumerable.Range(0, song.Map.Sections.Length))
            {
                var figures = song.FiguresAt(index);
                if (figures.GetValueOrDefault(FigurePlayer.Time) is not { } name)
                    continue;
                var figure = Figures.Of(FigurePlayer.Time, name)!;
                if (figures.GetValueOrDefault(FigurePlayer.Claves) is { } clave && Figures.Of(FigurePlayer.Claves, clave)!.Fits(Meter.FourFour))
                {
                    await Assert.That(figure.Over).IsEqualTo(clave).Because($"seed {song.Seed}, appearance {index}");
                    sides++;
                }

                var keepsTime = ((SectionKit)song.EntryAt(TracePoints.Kit, index)!.Value!).Roles.GetValueOrDefault(DrumDefinitions.Timbale, DrumRole.Colour) == DrumRole.Time;
                if (keepsTime)
                    keeping.Add(index);
                var tracks = sticks.Concat(keepsTime ? new[] { timbale } : []).ToHashSet();
                var section = Playing(song, FigurePlayer.Time, name).Intersect([index]);
                foreach (var (_, bar, position) in Hits(song, tracks, section))
                {
                    hits++;
                    onTimbale += song.Song.Notes!.ContainsKey(timbale) && tracks.Contains(timbale) && song.Song.Notes[timbale].Any(x => Math.Abs(x.Position - position) < 1e-6) ? 1 : 0;
                    await Assert.That(figure.Onsets.Any(x => Math.Abs(x - (position - bar) / 0.25) < 0.1)).IsTrue().Because($"seed {song.Seed} at {position}, {name}");
                }

                // every other drum's bar its own, none of them the cáscara's
                var onsets = figure.Onsets.ToHashSet();
                foreach (var track in song.Song.Notes!.Keys.Where(x => song.IsDrum(x) && !tracks.Contains(x)))
                foreach (var bar in Hits(song, new HashSet<int> { track }, section).GroupBy(x => x.Bar))
                {
                    others++;
                    await Assert.That(bar.Select(x => (int)Math.Round((x.Position - bar.Key) * 4)).ToHashSet().SetEquals(onsets)).IsFalse()
                        .Because($"seed {song.Seed}, {DrumGroups.GetDrum(track).Name} at {bar.Key}");
                }
            }

            // the shell and the bell only where the timbale keeps time on the cáscara
            if (song.Song.Notes!.TryGetValue(timbale, out var notes))
                foreach (var note in notes.Where(x => x.Value.Pitches[0] is DrumSounds.TimbaleShell or DrumSounds.TimbaleBell))
                    await Assert.That(song.Map.PlayingAt(note.Position) is { IsEnding: false } play && keeping.Contains(play.Index)).IsTrue().Because($"seed {song.Seed}, the timbale's {note.Value.Pitches[0]} at {note.Position}");
        }

        Console.WriteLine($"a cáscara's hits {hits}, the timbale's {onTimbale}; appearances over a clave {sides}; other drums' bars {others}");
        // seen over 256 songs 63467 to 73152 hits, 4941 to 8742 on the timbale, 34 to 41 sections over a clave, 20032 to 21641
        // other drums' bars, at offsets 0, 1000000 and 20786000000
        await Assert.That(hits).IsGreaterThan(100);
        await Assert.That(onTimbale).IsGreaterThan(0);
        await Assert.That(sides).IsGreaterThan(0);
    }

    /// <summary>
    ///     A rule: the cáscara on a timbale on its bell, louder than its drum, the likelier the louder the section, where its
    ///     shell, quieter, keeps it (<see cref="Figure.Sounds" />); Latin's songs given the cáscara, each section the timbale
    ///     keeps time on played again set half a step quieter than the song and half a step louder (at the ends the
    ///     timbale mostly leaves the cáscara to another drum), so that the same draw meets both, and the louder never moves
    ///     a section from the bell to the shell.
    /// </summary>
    [Test]
    public async Task ACascaraOnATimbale_IsOnItsBell_MoreInTheLouderSections()
    {
        var genre = GenrePresets.With("latin", GenreChoices.Figures[FigurePlayer.Time], ("cascara32", 1), ("cascara23", 1));
        var timbale = DrumGroups.GetTrackNumber(DrumDefinitions.Timbale);
        // the share of the timbale's cáscara strokes on its bell in each appearance of the section, none where it plays none
        static double?[] Bell(CorpusSong song, int track, int id) => [..song.Map.Plays.Where(x => !x.IsEnding && song.Map.Sections[x.Index].SectionId == id).Select(play =>
        {
            var codes = (song.Song.Notes!.GetValueOrDefault(track)?.ToArray() ?? []).Where(x => x.IsWithin(play.Span.Start, play.Span.End) && x.Value.Pitches[0] is DrumSounds.TimbaleShell or DrumSounds.TimbaleBell)
                .Select(x => x.Value.Pitches[0]).ToArray();
            return codes.Length == 0 ? (double?)null : codes.Count(x => x == DrumSounds.TimbaleBell) / (double)codes.Length;
        })];
        var rows = TestCorpus.InParallel(Enumerable.Range(0, 256), seed =>
        {
            var song = TestCorpus.Get(seed, new SongOverrides(Genre: genre));
            var form = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
            return song.Map.Sections.Select(x => x.SectionId).Distinct().Where(id => Bell(song, timbale, id).Any(x => x is not null)).Select(id =>
            {
                CorpusSong At(double energy) => TestCorpus.Get(seed, song.Overrides with { Sets = [new Set(form.KeyOf(id), SongSets.Energy.Name, null, energy)] });
                return (Seed: seed, Id: id, Quiet: Bell(At(-0.5), timbale, id), Loud: Bell(At(0.5), timbale, id));
            }).ToArray();
        }).SelectMany(x => x).ToArray();
        // the appearances the timbale keeps time on at both ends
        var both = rows.SelectMany(row => row.Quiet.Zip(row.Loud, (quiet, loud) => (row.Seed, row.Id, Quiet: quiet, Loud: loud)))
            .Where(x => x is { Quiet: not null, Loud: not null }).ToArray();
        Console.WriteLine($"the cáscara on a timbale in {rows.Length} sections, {both.Length} appearances at both ends: on the bell {both.Average(x => x.Quiet!.Value):P0} set quieter, "
                          + $"{both.Average(x => x.Loud!.Value):P0} louder, on the shell the rest");
        await Assert.That(both.Where(x => x.Loud < x.Quiet - 1e-9).Select(x => $"seed {x.Seed}, section {x.Id}: the bell {x.Quiet:P0} quieter, {x.Loud:P0} louder")).IsEmpty();
        // seen over 256 songs 17 and 25 appearances, on the bell 0% and 32% set quieter, 53% and 96% louder, at offsets
        // 20807000000 and 0
        await Assert.That(both.Length).IsGreaterThan(8);
        await Assert.That(both.Average(x => x.Loud!.Value)).IsGreaterThan(both.Average(x => x.Quiet!.Value));
    }

    /// <summary>
    ///     The d-beat at the plain end, played exactly: the kick on 1, the 2-and and 3, the snare with it on 2 and 4 on its
    ///     head, as under a heavy figure (<see cref="Figure.Heavy" />); but in a pushing section, whose kick anticipates a
    ///     bar's change.
    /// </summary>
    [Test]
    public async Task ADBeat_AtThePlainEnd_StrikesTheKickOn1The2AndAnd3_AndTheSnaresHeadOn2And4()
    {
        var genre = GenrePresets.With("punk", GenreChoices.Figures[FigurePlayer.Ground], ("dBeat", 1));
        var kicks = DrumGroups.Kick.Tracks.ToHashSet();
        var snares = DrumGroups.Snare.Tracks.ToHashSet();
        var (kickHits, snareHits) = (0, 0);
        // an edited song's ghosts set left out (seed 0's, ghosting its snare between the backbeat)
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: genre, Facets: TestCorpus.FacetsOf((Facet.Feel, 0)))))))
        {
            // but a pushing section's, whose kick pushes a bar's change an 8th early (Pushes)
            var pushing = Pushing(song);
            var sections = Playing(song, FigurePlayer.Ground, "dBeat").Intersect(Playing(song, FigurePlayer.Backbeat, "dBeat")).Except(pushing);
            foreach (var (_, bar, position) in Hits(song, kicks, sections))
            {
                kickHits++;
                await Assert.That(new[] { 0, 6, 8 }.Any(x => Math.Abs(x - (position - bar) / 0.25) < 0.1)).IsTrue().Because($"seed {song.Seed}, the kick at {position}");
            }

            var strokes = snares.Where(song.Song.Notes!.ContainsKey).SelectMany(x => song.Song.Notes![x]).ToLookup(x => Math.Round(x.Position, 6), x => x.Value.Pitches[0]);
            foreach (var (_, bar, position) in Hits(song, snares, sections))
            {
                snareHits++;
                await Assert.That(new[] { 4, 12 }.Any(x => Math.Abs(x - (position - bar) / 0.25) < 0.1)).IsTrue().Because($"seed {song.Seed}, the snare at {position}");
                await Assert.That(strokes[Math.Round(position, 6)]).DoesNotContain(DrumSounds.CrossStick).Because($"seed {song.Seed}, the snare at {position}");
            }
        }

        Console.WriteLine($"a d-beat's kicks {kickHits}, its snares {snareHits}");
        // seen 7159 and 7344 kicks, 5394 and 5478 snares, at offsets 0 and a million
        await Assert.That(kickHits).IsGreaterThan(100);
        await Assert.That(snareHits).IsGreaterThan(50);
    }

    /// <summary>
    ///     Four to the bar, the double skank and the dembow at the plain end, played exactly, each only in a bar
    ///     of four (four to the bar on every beat of any meter, its every pulse), its player's notes as the state places
    ///     them on the figure's 16ths alone; the dembow's kick on every beat and its snare on the 1-a, the 2-and, the 3-a and
    ///     the 4-and, never in a bar of another meter, which its snare does not fit; but in a pushing section, whose
    ///     players anticipate a bar's change.
    /// </summary>
    [Test]
    [Arguments("jazz", FigurePlayer.Chords, "fourToTheBar", new[] { 0, 4, 8, 12 })]
    [Arguments("reggae", FigurePlayer.Chords, "doubleSkank", new[] { 4, 6, 12, 14 })]
    [Arguments("latin", FigurePlayer.Ground, "dembow", new[] { 0, 4, 8, 12 })]
    [Arguments("latin", FigurePlayer.Backbeat, "dembow", new[] { 3, 6, 11, 14 })]
    public async Task AFigureOfFour_AtThePlainEnd_StrikesOnlyItsSixteenths_OnlyInABarItFits(string preset, FigurePlayer player, string name, int[] sixteenths)
    {
        // the dembow's snare drawn by its kick, and in a bar of four only; four to the bar a pulse, on every beat in a bar of three
        var drawer = player == FigurePlayer.Backbeat ? FigurePlayer.Ground : player;
        await Assert.That(Figures.Of(player, name)!.Onsets).IsEquivalentTo(sixteenths, CollectionOrdering.Matching);
        foreach (var meter in new[] { Meter.ThreeFour, Meter.SixEight, Meter.TwelveEight, Meter.NineEight })
            await Assert.That(Figures.All.Where(x => x.Name == name).All(x => x.Fits(meter))).IsEqualTo(name == "fourToTheBar").Because($"{meter}");
        var genre = GenrePresets.With(preset, GenreChoices.Figures[drawer], (name, 1));
        var tracks = player switch { FigurePlayer.Ground => DrumGroups.Kick.Tracks.ToHashSet(), FigurePlayer.Backbeat => DrumGroups.Snare.Tracks.ToHashSet(), _ => null };
        var (hits, sections, others) = (0, 0, 0);
        // the wildest songs too, which change their sections' meters
        foreach (var (seed, wild) in Enumerable.Range(0, 64).SelectMany(x => new[] { (x, false), (x, true) }))
        {
            // the meters the songs draw, an edited song's set left out
            var song = TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: genre, Base: wild ? 1 : null, Facets: wild ? null : TestCorpus.FacetsOf((Facet.Feel, 0)))));
            var playing = Playing(song, player, name);
            foreach (var index in playing)
                await Assert.That(Figures.All.Where(x => x.Name == name).All(x => x.Fits(song.Map.Sections[index].Meter))).IsTrue().Because($"seed {song.Seed}, appearance {index} in {song.Map.Sections[index].Meter}");
            others += song.Map.Sections.Where((x, i) => !playing.Contains(i) && !x.Meter.HasSameBar(Meter.FourFour)).DistinctBy(x => x.SectionId).Count();
            if (wild)
                continue;
            sections += playing.Count;
            var pushing = Pushing(song);
            // and an appearance its part solos in, the chords' solo on the chords' track
            var role = Figures.RoleOf(player);
            foreach (var (span, bar, position) in Hits(song, tracks ?? [song.Track(role)], playing.Except(pushing), state: true))
            {
                if (song.Solos.TryGetValue(song.IndexOf(span), out var solo) && (solo.Soloists.Contains(role) || solo.IsDrumSolo))
                    continue;
                hits++;
                await Assert.That(sixteenths.Any(x => Math.Abs(x - (position - bar) / 0.25) < 0.1)).IsTrue().Because($"seed {song.Seed}, {name} at {position}");
            }
        }

        Console.WriteLine($"{player} {name}: {hits} hits in {sections} sections at the plain end; {others} sections of the wildest songs in other meters");
        await Assert.That(hits).IsGreaterThan(100);
    }

    /// <summary>
    ///     A strum's strokes (<see cref="Figures.Strummed" />) on its hand's steps from the bar's start, the bar's first among
    ///     them, and every beat's down stroke struck but one tied over from a stroke struck before it, in every meter its
    ///     hand fits, at every end: the strum's in 8ths and the scratch's in 16ths, whose every step is struck, open or dead.
    /// </summary>
    [Test]
    public async Task AStrum_StrikesOnItsHandsSteps_EveryBeatButOneTiedOver()
    {
        var (strokes, tied) = (0, 0);
        foreach (var strum in Figures.All.Where(x => x.Hand > 0))
        foreach (var meter in new[] { Meter.FourFour, Meter.ThreeFour, Meter.SixEight, Meter.TwelveEight, Meter.NineEight }.Where(strum.Fits))
        foreach (var feel in new[] { 0, 0.5, 1 })
        foreach (var seed in Enumerable.Range(0, 64))
        {
            var drawn = Figures.Strummed(strum, meter, feel, Tilt.Of(2, 0), new GenerationContext((ulong)seed));
            var (onsets, dead) = (drawn.Onsets, drawn.Dead.IsDefault ? [] : drawn.Dead);
            var open = onsets.Except(dead).ToArray();
            var because = $"{strum.Name} in {meter} at {feel}, seed {seed}: {string.Join(" ", onsets)}, dead {string.Join(" ", dead)}";
            await Assert.That(open.FirstOrDefault(-1)).IsEqualTo(0).Because(because);
            await Assert.That(onsets.All(x => x % strum.Hand == 0 && x < meter.Sixteenths)).IsTrue().Because(because);
            await Assert.That(dead.All(onsets.Contains)).IsTrue().Because(because);
            if (strum.Mutes)
                await Assert.That(onsets.Length).IsEqualTo(meter.Sixteenths / strum.Hand).Because(because);
            else
                await Assert.That(dead).IsEmpty().Because(because);
            foreach (var beat in meter.Pulses.Select(x => (int)Math.Round(x * 4)).Where(x => !open.Contains(x)))
            {
                await Assert.That(open.Contains(beat - strum.Hand)).IsTrue().Because($"{because}, the beat at {beat}");
                tied++;
            }
            strokes += onsets.Length;
        }

        Console.WriteLine($"{strokes} strokes, {tied} beats tied over");
        await Assert.That(tied).IsGreaterThan(0);
    }

    /// <summary>
    ///     A short figure's chords let go of their share of the way to their next note, four to the bar's chunk and pump, as
    ///     the realizer plays its gate (<see cref="Figure.Gate" />): no note of it longer than its share of a bar, and about
    ///     half a beat on average.
    /// </summary>
    [Test]
    public async Task AShortFiguresChords_SoundTheirShareOfTheWayToTheNext()
    {
        var figure = Figures.Of(FigurePlayer.Chords, "fourToTheBar")!;
        var genre = GenrePresets.With("soul", GenreChoices.Figures[FigurePlayer.Chords], ("fourToTheBar", 1));
        var (gated, total, beats, within) = (0, 0.0, 0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var notes = song.Song.Notes![song.Track(TrackRole.Chords)].ToArray();
            for (var i = 0; i < notes.Length; i++)
            {
                // but a band's hit in stop time, as long as the band holds it, and a chord a trance gate holds to the next, which
                // it chops in time (GatedChords.Hold)
                if (notes[i].Value.State.GetStateValue(CompositionStateKinds.GateLength) is not (var gate and > 0) || song.InStopTimeOrHits(notes[i].Position)
                    || notes[i].Value.State.GetStateValue(CompositionStateKinds.Gate) != 0)
                    continue;
                await Assert.That(gate).IsEqualTo(figure.Gate);
                // its share of the way as the realizer had it, to its next note then, a bar at the most; a note a later stage
                // adds after it, a push, nearer
                await Assert.That(notes[i].Value.Duration).IsLessThanOrEqualTo(gate * song.Map.MeterAt(notes[i].Position).BarDuration + 1e-6).Because($"seed {song.Seed} at {notes[i].Position}");
                // and one a beat before the next, the chunk's own beat, its share of it, but where a later stage, a push, added
                // the next
                if (i + 1 < notes.Length && Math.Abs(notes[i + 1].Position - notes[i].Position - 1) < 1e-6)
                    (beats, within) = (beats + 1, within + (notes[i].Value.Duration <= gate + 1e-6 ? 1 : 0));
                (gated, total) = (gated + 1, total + notes[i].Value.Duration);
            }
        }

        Console.WriteLine($"{gated} chords gated, {total / Math.Max(1, gated):F2} beats long on average, {within} of {beats} a beat before the next within its share");
        await Assert.That(gated).IsGreaterThan(0);
        // seen 0.53 to 0.55 beats over 64 songs at offsets 0, 20794000000 and 20802000000, a beat's gap's share 0.45, a note
        // before a rest's longer; and 97.9% to 99.7% of those a beat before the next within it
        await Assert.That(total / gated).IsLessThan(0.7);
        await Assert.That(within / (double)Math.Max(1, beats)).IsGreaterThan(0.9);
    }

    /// <summary>
    ///     A scratch strikes every 16th of its sections on a guitar, about half of them dead, a beat struck dead only where
    ///     the stroke before it rang open; and a part's chords elsewhere, the scratch's own alone muted.
    /// </summary>
    [Test]
    public async Task AScratch_StrikesEvery16th_HalfDead_ABeatDeadOnlyAfterAnOpenStroke()
    {
        var genre = GenrePresets.With("funk", (GenreChoices.Figures[FigurePlayer.Chords], [("scratch", 1)]),
            (GenreChoices.Instruments[TrackRole.Chords], [("electricGuitarClean", 1)]));
        var (strokes, dead, sections) = (0, 0, 0);
        foreach (var seed in Enumerable.Range(0, 64))
        {
            var song = TestCorpus.Get(seed, new SongOverrides(Genre: genre));
            // a drum solo's section too, the band under it scratching
            var playing = Enumerable.Range(0, song.Map.Sections.Length).Where(index => song.FiguresAt(index).GetValueOrDefault(FigurePlayer.Chords) == "scratch").ToHashSet();
            sections += playing.Count;
            // as the song plays them, an intro's window, a hook intro and an ending as the appearances they play
            var spans = song.Map.Plays.Where(x => playing.Contains(x.Index)).Select(x => x.Span).ToArray();
            var notes = song.Song.Notes![song.Track(TrackRole.Chords)].ToArray();
            for (var i = 0; i < notes.Length; i++)
            {
                var note = notes[i];
                // but a solo's notes, the chords part soloing, whose ghosts are its soloist's
                if (note.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 1)
                    continue;
                var muted = note.Value.State.GetStateValue(CompositionStateKinds.PalmMute) > 0;
                if (!spans.Any(s => note.IsWithin(s.Start, s.End)))
                {
                    await Assert.That(muted).IsFalse().Because($"seed {seed}, a chord outside the scratch at {note.Position}");
                    continue;
                }
                strokes++;
                dead += muted ? 1 : 0;
                var inBar = song.Map.BeatInBar(note.Position);
                if (muted && song.Map.MeterAt(note.Position).Pulses.Any(x => Math.Abs(x - inBar) < 1e-6))
                    await Assert.That(i > 0 && Math.Abs(notes[i - 1].Position - note.Position + 0.25) < 1e-6 && notes[i - 1].Value.State.GetStateValue(CompositionStateKinds.PalmMute) == 0)
                        .IsTrue().Because($"seed {seed}, a beat struck dead at {note.Position}");
            }
        }

        Console.WriteLine($"{sections} sections scratched, {dead} of {strokes} strokes dead");
        await Assert.That(sections).IsGreaterThan(16);
        // seen 46% dead over 64 songs at offset 0
        await Assert.That(dead / (double)Math.Max(1, strokes)).IsBetween(0.3, 0.9);
    }

    /// <summary>
    ///     A strum is played only where the chords' instrument strums: on a guitar, its chords' notes there struck on its
    ///     hand's steps where the state places them, but in a pushing section, whose chords anticipate a bar's change; on a
    ///     piano, which comps in a strum's pattern busily rather than strums it, never, its own rhythm kept; and in Folk's
    ///     bars of three and six as in its bars of four.
    /// </summary>
    [Test]
    public async Task AStrum_IsPlayedOnlyOnAnInstrumentThatStrums_OnItsHandsSteps()
    {
        Genre On(string instrument) => GenrePresets.With("folk", (GenreChoices.Figures[FigurePlayer.Chords], [("strum", 1)]),
            (GenreChoices.Instruments[TrackRole.Chords], [(instrument, 1)]));
        var (guitar, piano) = (On("acousticGuitarSteel"), On("acousticGrandPiano"));
        var hand = Figures.Of(FigurePlayer.Chords, "strum")!.Hand * 0.25;
        var (sections, hits, otherMeters) = (0, 0, 0);
        foreach (var seed in Enumerable.Range(0, 64))
        {
            var onPiano = TestCorpus.Get(seed, new SongOverrides(Genre: piano));
            await Assert.That(Playing(onPiano, FigurePlayer.Chords, "strum")).IsEmpty().Because($"seed {seed} on the piano");
            var song = TestCorpus.Get(seed, new SongOverrides(Genre: guitar));
            var playing = Playing(song, FigurePlayer.Chords, "strum");
            sections += playing.Count;
            otherMeters += song.Map.Sections.Where((_, i) => playing.Contains(i)).DistinctBy(x => x.SectionId).Count(x => song.Map.MeterAt(x.Start).Sixteenths != 16);
            var pushing = Pushing(song);
            foreach (var (span, bar, position) in Hits(song, new HashSet<int> { song.Song.Track(TrackRole.Chords) }, playing.Except(pushing), state: true))
            {
                if (song.Solos.TryGetValue(song.IndexOf(span), out var solo) && solo.Soloists.Contains(TrackRole.Chords))
                    continue;
                hits++;
                await Assert.That(Math.Abs(Math.IEEERemainder(position - bar, hand))).IsLessThan(1e-6).Because($"seed {seed}, a strum at {position}");
            }
        }

        Console.WriteLine($"{sections} sections strummed on the guitar, {otherMeters} in a bar other than four, {hits} strokes");
        await Assert.That(sections).IsGreaterThan(64);
        await Assert.That(otherMeters).IsGreaterThan(0);
    }

    /// <summary>
    ///     Every section's clave plays in a bar of its meter, the song's clave kept where it does, where a section in a meter of
    ///     its own had been given a clave of another's, a 4/4 clave squeezed into a 6/8 bar; the wildest Latin songs, which
    ///     change their sections' meters.
    /// </summary>
    [Test]
    public async Task EverySectionsClave_FitsItsMeter()
    {
        var (sections, ofTheirOwn) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Base: 1, Genre: GenrePresets.Genre("latin")))))
        {
            // each appearance's clave as it plays it, its own variant's or its section's
            foreach (var (span, index) in song.Map.Sections.Select((x, i) => (x, i)))
            {
                if (song.FiguresAt(index).GetValueOrDefault(FigurePlayer.Claves) is not { } name)
                    continue;
                var meter = span.Meter;
                await Assert.That(Figures.Of(FigurePlayer.Claves, name)!.Fits(meter)).IsTrue().Because($"seed {song.Seed}, appearance {index}: {name} in {meter}");
                sections++;
                ofTheirOwn += meter != song.Song.Meter ? 1 : 0;
            }
        }

        Console.WriteLine($"appearances playing a clave: {sections}, in a meter other than the song's: {ofTheirOwn}");
        await Assert.That(ofTheirOwn).IsGreaterThan(0);
    }

    /// <summary>A clave strikes only on its onsets: Latin's on the claves, Bossa nova's on the snare's stroke, its cross-stick.</summary>
    [Test]
    [Arguments("latin", FigurePlayer.Claves, new[] { "clave32", "clave23" }, null)]
    [Arguments("latin", FigurePlayer.Claves, new[] { "bell68" }, "6/8")]
    [Arguments("bossa", FigurePlayer.Backbeat, new[] { "bossaClave" }, null)]
    public async Task AClave_StrikesOnlyOnItsThreeAndTwo(string genre, FigurePlayer player, string[] names, string? meter)
    {
        // a figure of another meter's songs given it
        var given = GenrePresets.Genre(genre);
        if (meter is not null)
            given = given with { Choices = given.Choices.SetItem(GenreChoices.Meter.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add(meter, new(1, 1, 1))) };
        IReadOnlySet<int> tracks = player == FigurePlayer.Claves
            ? new HashSet<int> { DrumGroups.GetTrackNumber(DrumDefinitions.Claves) }
            : DrumGroups.Snare.Drums.Select(DrumGroups.GetTrackNumber).ToHashSet();
        var (hits, sections, playing) = (0, 0, 0);
        // an edited song's ghosts set left out (seed 0's, ghosting the bossa's snare off its clave)
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: given)))))
        {
            sections += song.Map.Sections.Length;
            playing += names.Sum(name => Playing(song, player, name).Count);
            foreach (var name in names)
            {
                var figure = Figures.All.Single(x => x.Player == player && x.Name == name);
                // the bars before each section, an intro's window's among them, as a clave's side runs on across them
                var played = song.PlayedSpans;
                var barsBefore = played.Select((x, i) => (x, Bars: played.Take(i).Sum(y => y.BarCount))).ToDictionary(x => x.x, x => x.Bars);
                foreach (var (span, bar, position) in Hits(song, tracks, Playing(song, player, name)))
                {
                    hits++;
                    // its 16th in the figure's bars, one or two, counted from the song's first bar
                    var index = barsBefore[span] + span.BarOf(bar);
                    var sixteenth = (position - bar) / 0.25 + index % (figure.Sixteenths / span.Meter.Sixteenths) * span.Meter.Sixteenths;
                    await Assert.That(figure.Onsets.Any(x => Math.Abs(x - sixteenth) < 0.1)).IsTrue().Because($"seed {song.Seed} at {position}, {name}");
                }
            }
        }

        Console.WriteLine($"{genre}: {playing} of {sections} appearances play a clave, {hits} hits");
        await Assert.That(hits).IsGreaterThan(30);
    }

    /// <summary>
    ///     A calibration: a rolling bass plays the 16ths after the kick, off the beat, but for the notes the stages after
    ///     the figures place, a line's pickup or a push: 92% of its notes (October 2026).
    /// </summary>
    [Test]
    public async Task ARollingBass_PlaysOffTheBeat()
    {
        var (notes, off) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("trance")))))
        {
            var bass = song.Track(TrackRole.Bass);
            var rolling = Playing(song, FigurePlayer.Bass, "rolling");
            foreach (var span in song.Map.Sections.Where((_, i) => rolling.Contains(i)))
            foreach (var note in song.Song.Notes!.GetValueOrDefault(bass)?.Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.End - 1e-9) ?? [])
            {
                notes++;
                off += Math.Abs(note.Position - Math.Round(note.Position)) > 1e-6 ? 1 : 0;
            }
        }

        Console.WriteLine($"of {notes} notes of a rolling bass, {off / (double)notes:P1} off the beat");
        await Assert.That(notes).IsGreaterThan(200);
        // seen 91.5% and 91.8% at offsets 0 and a million
        await Assert.That(off / (double)notes).IsGreaterThan(0.8);
    }

    /// <summary>
    ///     A calibration: a tumbao's, a bossa nova's or a tresillo's bass strikes on its figure's 16ths, but for the notes the stages after
    ///     the figures place, a line's pickup or a push.
    /// </summary>
    [Test]
    [Arguments("latin", "tumbao")]
    [Arguments("bossa", "bossaBass")]
    [Arguments("jazzFunk", "tresillo")]
    public async Task ALatinBass_StrikesOnItsFiguresSixteenths(string genre, string name)
    {
        var figure = Figures.All.Single(x => x.Player == FigurePlayer.Bass && x.Name == name);
        var (notes, on) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre)))))
        {
            var bass = song.Track(TrackRole.Bass);
            var playing = Playing(song, FigurePlayer.Bass, name);
            foreach (var span in song.Map.Sections.Where((x, i) => playing.Contains(i) && x.Meter.HasSameBar(Meter.FourFour)))
            foreach (var note in song.Song.Notes!.GetValueOrDefault(bass)?.Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.End - 1e-9) ?? [])
            {
                notes++;
                var sixteenth = (note.Position - span.Start) % 4 / 0.25;
                on += figure.Onsets.Any(x => Math.Abs(x - sixteenth) < 0.1) ? 1 : 0;
            }
        }

        Console.WriteLine($"{genre}: of {notes} notes of its {name}, {on / (double)Math.Max(1, notes):P1} on its 16ths");
        // measured 72% (Latin's, its pushes an eighth early and its pickups the rest), 96% (Bossa nova's) and 96% (Jazz-funk's
        // tresillo), October 2026
        await Assert.That(notes).IsGreaterThan(200);
        await Assert.That(on / (double)notes).IsGreaterThan(0.6);
    }

    /// <summary>
    ///     A calibration: a waltz, a Country song's in three, its chords striking on 2 and 3 and its bass on 1, but for the
    ///     notes the stages after the figures place, a line's pickup or a push; and in no bar of four.
    /// </summary>
    [Test]
    public async Task AWaltz_StrikesItsChordsOn2And3_AndItsBassOn1()
    {
        var (notes, on, waltzes) = (0, 0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("country"), Meter: Meter.ThreeFour))))
        {
            var playing = Playing(song, FigurePlayer.Chords, "waltz");
            foreach (var span in song.Map.Sections.Where((_, i) => playing.Contains(i)))
            {
                await Assert.That(span.Meter.Groups.SequenceEqual(Meter.ThreeFour.Groups)).IsTrue().Because($"seed {song.Seed} section {span.SectionId}");
                waltzes++;
                foreach (var (role, onsets) in new[] { (TrackRole.Chords, new[] { 4, 8 }), (TrackRole.Bass, new[] { 0 }) })
                foreach (var note in song.Song.Notes!.GetValueOrDefault(song.Track(role))?.Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.End - 1e-9) ?? [])
                {
                    notes++;
                    var sixteenth = (note.Position - span.Start) % span.Meter.BarDuration / 0.25;
                    on += onsets.Any(x => Math.Abs(x - sixteenth) < 0.1) ? 1 : 0;
                }
            }
        }

        Console.WriteLine($"{waltzes} waltzing sections, {on / (double)Math.Max(1, notes):P1} of their {notes} notes on the waltz's beats");
        // measured 79.3% of 2266 notes in 58 sections of 32 songs, October 2026; 79.3% to 80.2% over 64 at offsets 0 and a million
        await Assert.That(waltzes).IsGreaterThan(10);
        await Assert.That(on / (double)notes).IsGreaterThan(0.6);
    }

    [Test]
    public async Task AFigureSeveralPlayersPlay_IsPlayedByAll_ABlastsKickWithItsSnareAndItsCymbal_ButInHalfOrDoubleTime()
    {
        var (blasts, alone) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("blackMetal")))))
        // the sections' and an appearance's own variant's, each with its own time feel
        foreach (var entry in song.Trace.Concat(song.VariantTrace).Where(t => t.Point == TracePoints.Figures))
        {
            var figures = (ImmutableDictionary<FigurePlayer, string>)entry.Value!;
            if (figures.GetValueOrDefault(FigurePlayer.Ground) != "blast")
                continue;
            // in its own time with them, and in half or double time the kick's 8ths alone, under the backbeat it stretches
            var stretched = (int)song.Trace.Concat(song.VariantTrace).First(t => t.Point == TracePoints.TimeFeel && t.Section == entry.Section && t.Appearance == entry.Appearance).Value! != 0;
            (blasts, alone) = (blasts + (stretched ? 0 : 1), alone + (stretched ? 1 : 0));
            await Assert.That(figures.GetValueOrDefault(FigurePlayer.Backbeat) == "blast").IsEqualTo(!stretched).Because($"seed {song.Seed}");
            await Assert.That(figures.GetValueOrDefault(FigurePlayer.Time) == "blast").IsEqualTo(!stretched).Because($"seed {song.Seed}");
        }

        await Assert.That(blasts).IsGreaterThan(5);
        await Assert.That(alone).IsGreaterThan(0);
    }

    /// <summary>A section running a figure across its bar lines plays no figure, its cycle kept.</summary>
    [Test]
    public async Task APolymeterSection_PlaysNoFigureOfFixedOnsets_ButAKickWithItsRiff()
    {
        var polymeters = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("idm")))))
        {
            // each appearance as it plays, its own variant's or its section's
            foreach (var index in Enumerable.Range(0, song.Map.Sections.Length).Where(x => song.PolymeterAt(x) is not null))
            {
                polymeters++;
                await Assert.That(song.FiguresAt(index).All(x => Figures.All.Any(f => f.Player == x.Key && f.Name == x.Value && f.Follows is not null))).IsTrue().Because($"seed {song.Seed} appearance {index}");
            }
        }

        await Assert.That(polymeters).IsGreaterThan(3);
    }

    /// <summary>A bass playing a figure keeps it: the riff is not doubled into it there (Techno's offbeat bass, listening's).</summary>
    [Test]
    public async Task ABassPlayingAFigure_IsNotDoubledWithTheRiff()
    {
        var (figured, doubled) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("techno")))))
        {
            // by the appearances that double, and each appearance's figures as it plays them, its own variant's or its section's
            var withRiff = song.Trace.Where(t => t.Point == TracePoints.LineDoubling && ((int, TrackRole, TrackRole, int))t.Value! is (_, TrackRole.Riff, TrackRole.Bass, _))
                .Select(t => (((int Index, TrackRole, TrackRole, int))t.Value!).Index).ToHashSet();
            doubled += withRiff.Count;
            foreach (var index in Enumerable.Range(0, song.Map.Sections.Length).Where(x => song.FiguresAt(x).ContainsKey(FigurePlayer.Bass)))
            {
                figured++;
                await Assert.That(withRiff.Contains(index)).IsFalse().Because($"seed {song.Seed} appearance {index}");
            }
        }

        Console.WriteLine($"Techno: {figured} sections whose bass plays a figure, {doubled} whose bass doubles the riff");
        await Assert.That(figured).IsGreaterThan(30);
        // seen 60 and 70 at offsets 0 and a million
        await Assert.That(doubled).IsGreaterThan(0);
    }

    /// <summary>
    ///     A calibration: in a song with no riff, a kick with the riff strikes with the bass standing in for it as the bass's own
    ///     figure plays it, not the bass's rhythm from before its figure (Rock with no riff, its bass on the tumbao).
    /// </summary>
    [Test]
    public async Task AKickWithTheRiff_InASongWithNone_StrikesWithTheBasssFigure()
    {
        var preset = GenrePresets.Genre("rock");
        var genre = preset with
        {
            Choices = preset.Choices
                .SetItem("parts", preset.Choices["parts"].SetItem("riff", new(0, 0, 0)))
                .SetItem(GenreChoices.Figures[FigurePlayer.Ground].Name, ImmutableDictionary<string, ByConvention>.Empty.Add("withRiff", new(1, 1, 1)))
                .SetItem(GenreChoices.Figures[FigurePlayer.Bass].Name, ImmutableDictionary<string, ByConvention>.Empty.Add("tumbao", new(1, 1, 1)))
        };
        var kicks = DrumGroups.Kick.Drums.Select(DrumGroups.GetTrackNumber).ToHashSet();
        var (hits, on) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            var onsets = song.Song.TrackEventStateTimelineMap.TrackTimelineMap[song.Track(TrackRole.Bass)].EventTimeline.Select(x => x.Position).ToArray();
            var sections = Playing(song, FigurePlayer.Ground, "withRiff").Intersect(Playing(song, FigurePlayer.Bass, "tumbao"));
            foreach (var (span, bar, position) in Hits(song, kicks, sections, window: true))
            {
                if (!onsets.Any(x => x >= bar - 1e-9 && x < bar + span.Meter.BarDuration - 1e-9))
                    continue;
                hits++;
                on += onsets.Any(x => Math.Abs(x - position) < 0.13) ? 1 : 0;
            }
        }

        Console.WriteLine($"of {hits} hits of a kick with the bass's tumbao, {on / (double)Math.Max(1, hits):P1} on the bass's notes");
        await Assert.That(hits).IsGreaterThan(50);
        // seen 99.1% and 98.6% at offsets 0 and a million
        await Assert.That(on / (double)hits).IsGreaterThan(0.8);
    }
}

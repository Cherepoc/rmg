using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Rendering;

/// <summary>How a line's bends and vibratos move in time, as rendered: how fast a bend lands, how long after it a vibrato starts.</summary>
public sealed class ShapeTimingTest
{
    /// <summary>
    ///     A shaped note as rendered: its kind, its depth, its widths, its bend's rise, its vibrato's rate and wait, whether its
    ///     instrument sings its vibrato, its length in seconds as decided and as swung, an 8th there, and its pitch over it, in
    ///     semitones, by the seconds since its start.
    /// </summary>
    internal sealed record Shaped(BendKind Kind, int Depth, int Cents, int Wide, double Rise, double Rate, double Wait, bool Sings, double Decided, double Seconds, double Eighth,
        (double At, double Semitones)[] Pitch);

    /// <summary>Every shaped note of a song's lines, their tape's drift aside, rendered as its part plays it.</summary>
    internal static IEnumerable<Shaped> ShapedNotes(CorpusSong song)
    {
        var tempo = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo);
        foreach (var (track, notes) in song.Song.Notes!)
        {
            if (song.Song.TrackDefinitions[track] is not PitchInstrumentTrack { InstrumentCode: var program })
                continue;
            var shaped = notes.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Wow) == 0 && x.Value.State.GetStateValue(CompositionStateKinds.Detune) == 0
                                          && (x.Value.State.GetStateValue(CompositionStateKinds.Bend) != 0 || x.Value.State.GetStateValue(CompositionStateKinds.Vibrato) > 0
                                              || x.Value.State.GetStateValue(CompositionStateKinds.WideVibrato) != 0)).ToArray();
            if (shaped.Length == 0)
                continue;
            var bends = ExpressionRender.Render(notes, song.Map, song.Swing, tempo, 0, []).Bends;
            foreach (var note in shaped)
            {
                var start = song.Swing.Apply(note.Position);
                var end = song.Swing.Apply(note.Position + note.Value.Duration);
                var seconds = Meter.SecondsPerBeat(tempo.GetEffectiveValueAt(note.Position));
                // the last bend written at a place, the note before's return there giving way to the note's own
                var pitch = bends.Where(x => x.Position >= start - 1e-9 && x.Position < end - 1e-9).GroupBy(x => x.Position).Select(x => x.Last())
                    .Select(x => ((x.Position - start) * seconds, (x.Value - 8192) / 8191.0 * ExpressionRender.BendRange)).ToArray();
                var state = note.Value.State;
                yield return new Shaped((BendKind)state.GetStateValue(CompositionStateKinds.Bend), state.GetStateValue(CompositionStateKinds.BendDepth),
                    state.GetStateValue(CompositionStateKinds.Vibrato), state.GetStateValue(CompositionStateKinds.WideVibrato), state.GetStateValue(CompositionStateKinds.BendRise) / 1000.0,
                    state.GetStateValue(CompositionStateKinds.VibratoRate) / 10.0, state.GetStateValue(CompositionStateKinds.VibratoDelay) / 10.0,
                    InstrumentTraits.Has(InstrumentsOverTime.ProgramOf(state, program), InstrumentTrait.SingsVibrato) || state.GetStateValue(CompositionStateKinds.Pinch) == 1,
                    note.Value.Duration * seconds, (end - start) * seconds, 0.5 * seconds, pitch);
            }
        }
    }

    /// <summary>
    ///     How long a bend takes to land, in seconds: to its top, a bend and release's, or onto the note, a scoop's, a
    ///     slide's or a prebend's; none for a bend of another kind or written nowhere, and none for a scoop already on its
    ///     note at its first sample, whose dip is not written.
    /// </summary>
    internal static double? Lands(Shaped note) =>
        Landing(note) is { } landed && (landed.At > 0 || landed != note.Pitch[0] || note.Kind is BendKind.BendAndRelease or BendKind.ReleaseAndBend) ? landed.At : null;

    /// <summary>Whether a bend written in samples never lands, none of them at its top or on its note.</summary>
    internal static bool NeverLands(Shaped note) => Lands(note.Kind) && note.Pitch.Length > 0 && Landing(note) is null;

    private static bool Lands(BendKind kind) => kind is BendKind.BendAndRelease or BendKind.ReleaseAndBend or BendKind.Scoop or BendKind.Slide or BendKind.PrebendRelease;

    /// <summary>The first sample a bend lands at, none where none does.</summary>
    private static (double At, double Semitones)? Landing(Shaped note)
    {
        var depth = Math.Abs(note.Depth);
        Func<(double At, double Semitones), bool>? landed = note.Kind switch
        {
            BendKind.BendAndRelease or BendKind.ReleaseAndBend => x => Math.Abs(x.Semitones) >= 0.9 * depth,
            BendKind.Scoop or BendKind.Slide or BendKind.PrebendRelease => x => Math.Abs(x.Semitones) <= 0.1 * depth,
            _ => null
        };
        return landed is null ? null : note.Pitch.Where(landed).Select(x => ((double, double)?)x).FirstOrDefault();
    }

    /// <summary>The songs a rule is held to: the corpus's, and Metal's and Blues', which bend and shake the most, and Surf's, whose whammy dips.</summary>
    private static Shaped[] RuledNotes() =>
    [
        ..TestCorpus.InParallel(Enumerable.Range(0, 64), seed => ShapedNotes(TestCorpus.Unpointed(TestCorpus.Get(seed))).ToArray()).SelectMany(x => x),
        ..TestCorpus.InParallel(Enumerable.Range(0, 32), seed => ShapedNotes(TestCorpus.Unpointed(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("metal"))))).ToArray()).SelectMany(x => x),
        ..TestCorpus.InParallel(Enumerable.Range(0, 32), seed => ShapedNotes(TestCorpus.Unpointed(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("blues"))))).ToArray()).SelectMany(x => x),
        ..TestCorpus.InParallel(Enumerable.Range(0, 32), seed => ShapedNotes(TestCorpus.Unpointed(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("surf"))))).ToArray()).SelectMany(x => x)
    ];

    /// <summary>
    ///     A vibrato shakes on its section's grid, its cycles a beat the grid's nearest to its rate, so that a note struck
    ///     again shakes in the pulse of the one before: where a narrow vibrato on a note bent no other way has grown, its
    ///     pitch is above the note where the grid's cycle is up and below where it is down, whenever the note started.
    /// </summary>
    [Test]
    public async Task AVibrato_ShakesOnItsSectionsGrid_WheneverItsNoteStarts()
    {
        var (checkedSamples, notesChecked) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed)))
        {
            var tempo = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo);
            foreach (var (track, notes) in song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack))
            {
                var steady = notes.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Vibrato) > 0 && x.Value.State.GetStateValue(CompositionStateKinds.Bend) == 0
                                              && x.Value.State.GetStateValue(CompositionStateKinds.Wow) == 0 && x.Value.State.GetStateValue(CompositionStateKinds.Detune) == 0).ToArray();
                if (steady.Length == 0)
                    continue;
                var bends = ExpressionRender.Render(notes, song.Map, song.Swing, tempo, 0, []).Bends;
                foreach (var note in steady)
                {
                    var (start, end) = (song.Swing.Apply(note.Position), song.Swing.Apply(note.Position + note.Value.Duration));
                    var perBeat = ExpressionRender.CyclesPerBeat(note.Value.State.GetStateValue(CompositionStateKinds.VibratoRate) / 10.0, Meter.SecondsPerBeat(tempo.GetEffectiveValueAt(note.Position)));
                    var origin = ExpressionRender.GridOrigin(song.Map, note.Position);
                    var depth = note.Value.State.GetStateValue(CompositionStateKinds.Vibrato) / 100.0;
                    // its grown part: where it sounds near its full depth, and the grid's cycle well away from crossing the note
                    var samples = bends.Where(x => x.Position >= start - 1e-9 && x.Position < end - 1e-9).GroupBy(x => x.Position).Select(x => x.Last())
                        .Select(x => (Pitch: (x.Value - 8192) / 8191.0 * ExpressionRender.BendRange, Cycle: Math.Sin(2 * Math.PI * (x.Position - origin) * perBeat)))
                        .Where(x => Math.Abs(x.Pitch) >= 0.8 * depth && Math.Abs(x.Cycle) >= 0.5).ToArray();
                    notesChecked += samples.Length > 0 ? 1 : 0;
                    foreach (var (pitch, cycle) in samples)
                    {
                        checkedSamples++;
                        await Assert.That(Math.Sign(pitch)).IsEqualTo(Math.Sign(cycle)).Because($"seed {song.Seed}, track {track} at {note.Position}");
                    }
                }
            }
        }

        Console.WriteLine($"{notesChecked} vibrato notes, {checkedSamples} samples");
        await Assert.That(notesChecked).IsGreaterThan(50);
    }

    /// <summary>
    ///     A late bend sounds its note unbent for a beat, then rises over its rise, slowly, an 8th or longer, and is bent by the
    ///     end of it, on a note long enough to hold it there.
    /// </summary>
    [Test]
    public async Task ALateBend_HoldsItsNoteABeat_ThenRisesSlowly_AndStaysBent()
    {
        var late = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => ShapedNotes(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("blues")))).ToArray())
            .SelectMany(x => x).Where(x => x.Kind == BendKind.LateBend).ToArray();
        // seen 21
        Console.WriteLine($"{late.Length} late bends in 64 Blues songs");
        await Assert.That(late.Length).IsGreaterThan(10);
        foreach (var note in late)
        {
            var (beat, depth) = (2 * note.Eighth, Math.Abs(note.Depth));
            var because = $"a late bend of {note.Decided:F3} s, rising over {note.Rise} s with a beat of {beat:F3} s";
            await Assert.That(note.Rise).IsGreaterThanOrEqualTo(note.Eighth - 1e-3).Because(because);
            await Assert.That(note.Decided).IsGreaterThanOrEqualTo(beat + 2 * note.Rise - 1e-3).Because(because);
            await Assert.That(note.Pitch.Where(x => x.At < beat - 1e-3).All(x => Math.Abs(x.Semitones) < 0.05)).IsTrue().Because(because);
            await Assert.That(note.Pitch.Where(x => x.At >= beat + note.Rise + 1e-3).All(x => Math.Abs(x.Semitones) >= 0.9 * depth - 0.05 || note.Cents > 0 || note.Wide > 0)).IsTrue().Because(because);
        }
    }

    /// <summary>
    ///     A genre's late bends, the Blues', against the same songs with none: the share of its bends but slides, dives and
    ///     fall-offs that wait, of those on a note of two beats or more, long enough to (seen 0% without, 9% to 24% with, of 32
    ///     Blues songs at two corpora, a spacious soloist's long notes many and seldom bent; of 64, 19% and 26% at offsets 0
    ///     and a million).
    /// </summary>
    [Test]
    public async Task TheBlues_BendsLate_WhereItNamesIt()
    {
        double Share(Genre genre)
        {
            var up = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => ShapedNotes(TestCorpus.Get(seed, new SongOverrides(Genre: genre))).ToArray())
                .SelectMany(x => x).Where(x => x.Kind is not (BendKind.None or BendKind.Slide or BendKind.Dive or BendKind.FallOff) && x.Decided >= 4 * x.Eighth - 1e-3).ToArray();
            return up.Count(x => x.Kind == BendKind.LateBend) / (double)Math.Max(1, up.Length);
        }

        var (named, none) = (Share(GenrePresets.Genre("blues")), Share(GenrePresets.With("blues", GenreChoices.BendTiming, ("slow", 0.3), ("late", 0))));
        Console.WriteLine($"  the Blues' bends on notes of two beats or more waiting: {named:P0}, {none:P0} with none");
        await Assert.That(none).IsEqualTo(0);
        await Assert.That(named).IsGreaterThan(0.04);
    }

    /// <summary>A vibrato's cycles a beat are the grid's, within a quarter of its rate at any tempo a song plays.</summary>
    [Test]
    public async Task AVibratosCyclesABeat_AreTheGrids_NearItsRate()
    {
        foreach (var (width, _) in Expression.Vibratos)
        foreach (var bpm in Enumerable.Range(40, 201))
        {
            var perBeat = ExpressionRender.CyclesPerBeat(width.Rate, 60.0 / bpm);
            await Assert.That(ExpressionRender.VibratoGrid.Contains(perBeat)).IsTrue();
            await Assert.That(Math.Abs(perBeat * bpm / 60 / width.Rate - 1)).IsLessThan(0.25).Because($"{width.Rate} a second at {bpm}");
        }
    }

    [Test]
    public async Task ABend_LandsWithinItsRise_QuickOrInTime_AndOnANoteLongEnoughToHoldIt()
    {
        var bent = RuledNotes().Where(x => x.Kind is BendKind.Scoop or BendKind.Slide or BendKind.BendAndRelease or BendKind.ReleaseAndBend or BendKind.PrebendRelease or BendKind.FallOff).ToArray();
        await Assert.That(bent.Length).IsGreaterThan(500);
        foreach (var note in bent)
        {
            var because = $"{note.Kind} of {note.Decided:F3} s, rising in {note.Rise:F3} s";
            // quick, or an 8th where that is slower
            await Assert.That(note.Rise is >= Expression.QuickestRise - 1e-3 and <= Expression.SlowestQuickRise + 1e-3 || Math.Abs(note.Rise - note.Eighth) < 1e-3).IsTrue().Because(because);
            await Assert.That(Expression.Fits(note.Kind, note.Rise, note.Decided, note.Eighth)).IsTrue().Because(because);
            // landing, where it is written, within the 32nd of a beat the pitch is written at
            await Assert.That(NeverLands(note)).IsFalse().Because(because);
            if (Lands(note) is { } lands)
                await Assert.That(lands).IsLessThanOrEqualTo((note.Kind == BendKind.PrebendRelease ? note.Rise + Math.Max(note.Eighth, note.Rise) : note.Rise) + note.Eighth / 16).Because(because);
        }
    }

    [Test]
    public async Task AVibrato_WaitsAShareOfItsHeldNoteInItsCycles_AfterTheAttackOrTheBendsLanding_OnANoteLongEnoughToBeHeard()
    {
        var shaking = RuledNotes().Where(x => x.Cents > 0 || x.Wide > 0).ToArray();
        await Assert.That(shaking.Length).IsGreaterThan(500);
        foreach (var note in shaking)
        {
            var because = $"{note.Kind} of {note.Decided:F3} s, a vibrato at {note.Rate} a second waiting {note.Wait} cycles";
            await Assert.That(Expression.HoldsVibrato(note.Kind, note.Rise, note.Decided, note.Eighth, note.Rate, note.Sings)).IsTrue().Because(because);
            // its wait a share of the held note, in its cycles, within its instrument's bounds
            await Assert.That(Math.Abs(note.Wait - Expression.VibratoWait(note.Kind, note.Rise, note.Decided, note.Eighth, note.Rate, note.Sings))).IsLessThan(0.051).Because(because);
            // still, or moving one way only, as its bend goes, until its cycles after the pitch holds
            var (held, _) = Expression.Held(note.Kind, note.Rise, note.Seconds, note.Eighth);
            var before = note.Pitch.Where(x => x.At < held + note.Wait / note.Rate - 1e-6).Select(x => x.Semitones).ToArray();
            var steps = before.Zip(before.Skip(1), (a, b) => Math.Sign(Math.Round(b - a, 4))).Where(x => x != 0).Distinct().Count();
            await Assert.That(steps).IsLessThanOrEqualTo(1).Because(because);
            if (note.Kind == BendKind.None)
                await Assert.That(before.All(x => Math.Abs(x) < 1e-3)).IsTrue().Because(because);
        }
    }

    /// <summary>
    ///     A bent note where it plays: its kind, whether it ends its phrase, the line resting a beat after it, starting a new
    ///     phrase or a new section, how long it is in beats, and whether its top, the note or the note bent up to, is its chord's.
    /// </summary>
    internal static IEnumerable<(BendKind Kind, bool Ends, double Beats, bool TopOnChord)> Placed(CorpusSong song) =>
        song.Song.Notes!.Values.SelectMany(notes => notes.Select((note, i) => (note, i))
            .Where(x => (BendKind)x.note.Value.State.GetStateValue(CompositionStateKinds.Bend) is not (BendKind.None or BendKind.Slide or BendKind.Dive))
            .Select(x =>
            {
                var (note, i) = x;
                var state = note.Value.State;
                var kind = (BendKind)state.GetStateValue(CompositionStateKinds.Bend);
                var ends = i + 1 >= notes.Count || notes[i + 1].Position >= note.Position + note.Value.Duration + 1 - 1e-9 || notes[i + 1].Value.State.GetStateValue(CompositionStateKinds.LinePhraseStart) > 0
                           || notes[i + 1].Position >= (song.Map.SectionAt(note.Position)?.End ?? double.MaxValue) - 1e-9;
                var top = note.Value.Pitches[0] + (kind is BendKind.BendAndRelease or BendKind.PrebendRelease ? state.GetStateValue(CompositionStateKinds.BendDepth) : 0);
                return (kind, ends, note.Value.Duration, Realizer.GetChordNotes(state).Classes.Contains(top.Mod(12)));
            }));

    [Test]
    public async Task AFallOff_EndsItsPhrase_AndAPrebend_IsHeldABeatOrMore()
    {
        var bends = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => Placed(TestCorpus.Get(seed)).ToArray())
            .Concat(TestCorpus.InParallel(Enumerable.Range(0, 32), seed => Placed(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("blues")))).ToArray()))
            .SelectMany(x => x).ToArray();
        await Assert.That(bends.Count(x => x.Kind == BendKind.FallOff)).IsGreaterThan(20);
        await Assert.That(bends.Where(x => x.Kind == BendKind.FallOff).All(x => x.Ends)).IsTrue();
        await Assert.That(bends.Where(x => x.Kind == BendKind.PrebendRelease).All(x => x.Beats >= 1 - 1e-9)).IsTrue();
    }

    [Test]
    [Explicit]
    public async Task PlacementReport()
    {
        foreach (var (name, overrides) in new (string, SongOverrides?)[] { ("the corpus", null), ("sound 0.2 given", new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Sound, 0.2)))), ("Blues", new SongOverrides(Genre: GenrePresets.Genre("blues"))) })
        {
            var bends = TestCorpus.InParallel(Enumerable.Range(0, name == "the corpus" ? 256 : 64), seed => Placed(overrides is null ? TestCorpus.Get(seed) : TestCorpus.Get(seed, overrides)).ToArray()).SelectMany(x => x).ToArray();
            string Share(Func<(BendKind Kind, bool Ends, double Beats, bool TopOnChord), bool> of, IEnumerable<(BendKind Kind, bool Ends, double Beats, bool TopOnChord)> among) =>
                among.ToArray() is var some ? $"{some.Count(of) / (double)Math.Max(1, some.Length):P0} of {some.Length}" : "";
            Console.WriteLine($"{name}: kinds {string.Join(", ", bends.GroupBy(x => x.Kind).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count() / (double)bends.Length:P0}"))}");
            Console.WriteLine($"  fall-offs ending a phrase {Share(x => x.Ends, bends.Where(x => x.Kind == BendKind.FallOff))}; prebends of a beat or more {Share(x => x.Beats >= 1 - 1e-9, bends.Where(x => x.Kind == BendKind.PrebendRelease))}");
            Console.WriteLine($"  tops on the chord: bends up {Share(x => x.TopOnChord, bends.Where(x => x.Kind is BendKind.BendAndRelease or BendKind.PrebendRelease))}, onto the note {Share(x => x.TopOnChord, bends.Where(x => x.Kind is BendKind.Scoop))}");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     A note's vibrato as the table has it (<see cref="Expression.Vibratos" />): its width in cents, or a wide one's steps,
    ///     up or a dip's down, by its sign and its rate; none for none, nor for a pinch's squeal, shaken at its own width.
    /// </summary>
    internal static Vibrato? WidthOf(StateMap state)
    {
        var (wide, cents, rate) = (state.GetStateValue(CompositionStateKinds.WideVibrato), state.GetStateValue(CompositionStateKinds.Vibrato), state.GetStateValue(CompositionStateKinds.VibratoRate));
        if (wide == 0 && cents == 0 || state.GetStateValue(CompositionStateKinds.Pinch) != 0)
            return null;
        return Expression.Vibratos.Select(v => v.Width).Single(v => wide != 0
            ? Math.Sign(v.Steps) == Math.Sign(wide) && Math.Abs(10 * v.Rate - rate) < 1e-9
            : v.Steps == 0 && v.Cents == cents);
    }

    /// <summary>The vibratos of a song's guitars and synth leads, which may shake wide, each its table's entry.</summary>
    internal static IEnumerable<Vibrato> GuitarVibratos(CorpusSong song) => song.Song.Notes!
        .Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack { InstrumentCode: >= 24 and <= 31 or >= 80 and <= 87 })
        .SelectMany(x => x.Value).Select(x => WidthOf(x.Value.State)).OfType<Vibrato>();

    [Test]
    public async Task AGenresVibratos_AreTheWidthsItNames_AJazzGuitarsNeverAStepWide_AMetalOnesOften()
    {
        Vibrato[] Of(string genre) => [..TestCorpus.InParallel(Enumerable.Range(0, 32), seed => GuitarVibratos(TestCorpus.Unpointed(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre))))).ToArray()).SelectMany(x => x)];
        var jazz = Of("jazz");
        await Assert.That(jazz.Length).IsGreaterThan(20);
        await Assert.That(jazz.All(x => x.Steps == 0)).IsTrue();
        // Metal's a step fast, never slow
        var metal = Of("metal");
        Console.WriteLine($"Metal's guitars a step wide {metal.Count(x => x.Steps != 0) / (double)metal.Length:P0} of {metal.Length}");
        await Assert.That(metal.Any(x => x is { Steps: 1, Rate: 4.5 })).IsFalse();
        await Assert.That(metal.Count(x => x.Steps != 0)).IsGreaterThan(metal.Length / 5);
    }

    [Test]
    public async Task AVibrato_SuitsItsNotesInstrument_AStepWideOnlyAnElectricGuitarsOrALeads_ABroadOrAFastOneNeverOnAStringThatRings()
    {
        // the corpus's, and the presets' that name a fast step or play acoustic guitars
        var genres = new[] { "metal", "doom", "folk", "country", "surf" };
        var songs = TestCorpus.Range(64).Select(TestCorpus.Unpointed).Concat(genres.SelectMany(genre => TestCorpus.InParallel(Enumerable.Range(0, 16), seed => TestCorpus.Unpointed(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre)))))));
        var wrong = songs.AsParallel().Select(song => song.Song.Notes!
                .Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack)
                .SelectMany(x => x.Value.Select(note => (Program: InstrumentsOverTime.ProgramOf(note.Value.State, ((PitchInstrumentTrack)song.Song.TrackDefinitions[x.Key]).InstrumentCode), note.Value.State)))
                // a dip's too, but a pinch's squeal, shaken at its own width, none of the table's
                .Select(x => (x.Program, Width: WidthOf(x.State)))
                .Where(x => x.Width is { } width && !Expression.Suits(width, x.Program))
                .Select(x => $"{song.Seed}: {Expression.LabelOf(x.Width!.Value)} on program {x.Program}").ToArray())
            .SelectMany(x => x).ToArray();
        await Assert.That(wrong).IsEmpty().Because(string.Join("; ", wrong.Take(5)));
    }

    /// <summary>A song's vibratos, each its table's entry (<see cref="WidthOf" />) with its note's instrument's sound: driven, a synth lead, clean, acoustic or other.</summary>
    internal static IEnumerable<(string Sound, Vibrato Width)> VibratosBySound(CorpusSong song) => song.Song.Notes!
        .Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack)
        .SelectMany(x => x.Value.Select(note => (Program: InstrumentsOverTime.ProgramOf(note.Value.State, ((PitchInstrumentTrack)song.Song.TrackDefinitions[x.Key]).InstrumentCode), Width: WidthOf(note.Value.State))))
        .Where(x => x.Width is not null)
        .Select(x => (x.Program switch { 29 or 30 => "driven", >= 80 and <= 87 => "lead", >= 26 and <= 28 => "clean", 24 or 25 => "acoustic", _ => "other" }, x.Width!.Value));

    [Test]
    [Explicit]
    public async Task WidthBySoundReport()
    {
        foreach (var name in new string?[] { null, "metal", "thrash", "doom", "rock", "blues", "folk", "country" })
        {
            var widths = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => VibratosBySound(name is null ? TestCorpus.Get(seed) : TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(name)))).ToArray())
                .SelectMany(x => x).ToArray();
            foreach (var sound in widths.GroupBy(x => x.Sound).Where(x => x.Key != "other").OrderBy(x => x.Key))
                Console.WriteLine($"{name ?? "the corpus"} {sound.Key}: wide {sound.Count(x => x.Width.Steps != 0) / (double)sound.Count():P0} of {sound.Count()}; " +
                                  string.Join(", ", sound.GroupBy(x => Expression.LabelOf(x.Width)).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count() / (double)sound.Count():P0}")));
        }

        await Task.CompletedTask;
    }

    [Test]
    [Explicit]
    public async Task WidthReport()
    {
        foreach (var name in new string?[] { null, "metal", "thrash", "doom", "rock", "blues", "ballad", "jazz", "fusion" })
        {
            var widths = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => GuitarVibratos(name is null ? TestCorpus.Get(seed) : TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(name)))).ToArray())
                .SelectMany(x => x).ToArray();
            Console.WriteLine($"{name ?? "the corpus"}: wide {widths.Count(x => x.Steps != 0) / (double)Math.Max(1, widths.Length):P0} of {widths.Length}; " +
                              string.Join(", ", widths.GroupBy(Expression.LabelOf).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count() / (double)widths.Length:P0}")));
        }

        await Task.CompletedTask;
    }

    private static string Spread(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return sorted.Length == 0 ? "none" : $"median {1000 * sorted[sorted.Length / 2]:0} ms, 10-90% {1000 * sorted[sorted.Length / 10]:0}-{1000 * sorted[sorted.Length * 9 / 10]:0} of {sorted.Length}";
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var (name, overrides) in new (string, SongOverrides?)[] { ("the corpus", null), ("Metal", new SongOverrides(Genre: GenrePresets.Genre("metal"))), ("Blues", new SongOverrides(Genre: GenrePresets.Genre("blues"))) })
        {
            var notes = TestCorpus.InParallel(Enumerable.Range(0, name == "the corpus" ? 256 : 64), seed => ShapedNotes(overrides is null ? TestCorpus.Get(seed) : TestCorpus.Get(seed, overrides)).ToArray()).SelectMany(x => x).ToArray();
            Console.WriteLine($"{name}:");
            foreach (var kind in new[] { BendKind.Scoop, BendKind.BendAndRelease, BendKind.PrebendRelease, BendKind.Slide, BendKind.FallOff })
                Console.WriteLine($"  {kind} lands: {Spread(notes.Where(x => x.Kind == kind).Select(Lands).OfType<double>())}");
            // a vibrato on a note bent no way, where it first moves the pitch
            var vibratos = notes.Where(x => x.Kind == BendKind.None && (x.Cents > 0 || x.Wide > 0)).ToArray();
            var onsets = vibratos.Select(x => x.Pitch.FirstOrDefault(p => Math.Abs(p.Semitones) > 0.02)).Where(x => x != default).Select(x => x.At).ToArray();
            Console.WriteLine($"  a vibrato starts: {Spread(onsets)}; sounds for {Spread(vibratos.Select(x => x.Seconds - (x.Pitch.FirstOrDefault(p => Math.Abs(p.Semitones) > 0.02) is { At: var at } && at > 0 ? at : x.Seconds)))}");
            Console.WriteLine($"  notes with a vibrato: {Spread(notes.Where(x => x.Cents > 0 || x.Wide > 0).Select(x => x.Seconds))}; of them bent too {notes.Count(x => (x.Cents > 0 || x.Wide > 0) && x.Kind != BendKind.None) / (double)Math.Max(1, notes.Count(x => x.Cents > 0 || x.Wide > 0)):P0}");
        }

        await Task.CompletedTask;
    }
}

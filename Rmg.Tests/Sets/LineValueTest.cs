using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using static Rmg.Tests.Sets.LineDeviceValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     A part's line's values set in a section (<see cref="SongSets.LineValues" />): a line's stepwiseness, used as given, its
///     layers above it given back, and a part's dynamics, a factor on its own; recorded where the part plays, and drawn on the
///     edited songs from streams of their own (<see cref="FormEdits.DrawLaneSet" />). Each song starts as no set has it
///     (<see cref="TestCorpus.Unset" />).
/// </summary>
public sealed class LineValueTest
{
    /// <summary>A form of a verse, a chorus and a bridge, played verse, chorus, verse, chorus, bridge, chorus.</summary>
    internal static readonly GivenForm WithBridge = new(new SongStructure([0, 1, 0, 1, 2, 1],
        ImmutableDictionary<int, SectionRole>.Empty.Add(0, SectionRole.Verse).Add(1, SectionRole.Chorus).Add(2, SectionRole.Bridge)));

    /// <summary>Songs of the form with a bridge, their melody in, unset.</summary>
    internal static IEnumerable<CorpusSong> Bridged(int count) => TestCorpus.Streamed(Enumerable.Range(0, count),
        seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Parts: PartsOf((TrackRole.Melody, true)), Form: WithBridge, Intro: false))));

    /// <summary>What a section drew and played of a part's line's value, as the section records it.</summary>
    private static SectionValueTrace ValueOf(CorpusSong song, int id, Settable entry) => LineDeviceValueTest.ValueOf(song, id, entry, null);

    /// <summary>A part's line's value set a section at a value.</summary>
    private static Set SetOf(CorpusSong song, int id, Settable entry, double value) => new(FormOf(song).KeyOf(id), entry.Name, null, value);

    /// <summary>The entries of a part's line's values of the parts the song plays.</summary>
    private static Settable[] PlayedEntries(CorpusSong song) => [..SongSets.LineValues.Where(x => !song.Absent.Contains(x.Part!.Value))];

    /// <summary>
    ///     A melody's stepwiseness set a section is what every bar pattern of the melody in it draws its line by, the layers
    ///     above it given back, and what its record says it played; its drawn what the bar patterns drew unset.
    /// </summary>
    [Test]
    public async Task ASetStepwiseness_IsTheBarPatternsMergedValue()
    {
        var songs = 0;
        foreach (var song in TestCorpus.Stream(32).Select(TestCorpus.Unset).Where(x => !x.Absent.Contains(TrackRole.Melody)))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var entry = SongSets.Stepwiseness[TrackRole.Melody];
            var track = song.Track(TrackRole.Melody);
            double[] Patterns(CorpusSong x) =>
                [..x.Trace.Where(t => t.Point == TracePoints.BarPattern && t.Track == track && t.Section == id).Select(t => t.StateMap.GetStateValue(CompositionStateKinds.LineStepwiseness))];
            var drawn = Patterns(song);
            await Assert.That(drawn).IsNotEmpty().Because($"seed {song.Seed}");
            await Assert.That(drawn.All(x => Math.Abs(Math.Clamp(x, 0, 1) - ValueOf(song, id, entry).Drawn.Value!.Value) < 1e-9)).IsTrue().Because($"seed {song.Seed}");
            var set = With(song, SetOf(song, id, entry, 0.9));
            await Assert.That(Patterns(set).All(x => Math.Abs(x - 0.9) < 1e-9)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(ValueOf(set, id, entry) is { Used.Value: 0.9, Rule: null }).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(ValueOf(set, id, entry).Drawn).IsEqualTo(ValueOf(song, id, entry).Drawn).Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>
    ///     Every section set every part's line's values at what it drew, for every appearance, and each variant at its own drawn
    ///     where that is otherwise, plays the song as it was, note for note, and is never told played otherwise.
    /// </summary>
    [Test]
    public async Task LineValuesSetAtTheDrawn_PlayTheSongAsItWas()
    {
        foreach (var song in TestCorpus.Stream(32).Select(TestCorpus.Unset))
        {
            var form = FormOf(song);
            var entries = PlayedEntries(song);
            Set[] sets =
            [
                ..PlayedOf(song).SelectMany(id => entries.Select(x => SetOf(song, id, x, ValueOf(song, id, x).Drawn.Value!.Value))),
                ..song.Variants.Order().SelectMany(i => entries.Where(x => ValueAt(song, i, x, null).Drawn != ValueOf(song, song.Map.Sections[i].SectionId, x).Drawn)
                    .Select(x => new Set(form.KeyOf(song.Map.Sections[i].SectionId), x.Name, null, ValueAt(song, i, x, null).Drawn.Value) { Appearance = AppearanceOf(song, i) }))
            ];
            var set = With(song, sets);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => SongSets.LineValues.Any(e => e.Name == x.Choice))).IsEmpty().Because($"seed {song.Seed}");
        }
    }

    /// <summary>
    ///     A part's dynamics set ×0 in one appearance plays every note of the part there that its bar patterns accent at an accent
    ///     scale of 0, its beats alike, the pattern's dynamics 0; but where the part plays another's line throughout, told so
    ///     (<see cref="LineDoubling" />): the first of the bass, the chords and the melody the song plays and is not told so.
    /// </summary>
    [Test]
    public async Task DynamicsAtZero_MakeThePatternsAccentScaleZero_InThatAppearance()
    {
        var songs = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            var spans = song.Map.Sections;
            if (FreeSection(song) is not { } id)
                continue;
            var at = Enumerable.Range(0, spans.Length).Last(i => spans[i].SectionId == id);
            foreach (var role in new[] { TrackRole.Bass, TrackRole.Chords, TrackRole.Melody }.Where(x => !song.Absent.Contains(x)))
            {
                var entry = SongSets.Dynamics[role];
                var set = With(song, SetOf(song, id, entry, 0) with { Appearance = AppearanceOf(song, at) });
                if (Told(set, FormOf(song).KeyOf(id), entry, null).Length > 0)
                    continue;
                var track = set.Track(role);
                // the part's own notes in the appearance, its last bar's left out, which may lead into the next, and its first
                // bar's, where the line before it may run on, its notes there the appearance before's (seed 28 at offset 1000000,
                // whose notes on the first beat and the third follow the dynamics set the appearance before); neither a copy of
                // another's line nor held on a pedal
                var second = spans[at].Start + spans[at].Meter.BarDuration;
                double[] scales =
                [
                    ..(set.Song.Notes!.TryGetValue(track, out var notes) ? notes.AsEnumerable() : [])
                        .Where(x => spans[at].IsWithin(x.Position) && x.Position > second - 1e-9 && x.Position < spans[at].LastBar - 1e-9
                                    && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0 && x.Value.State.GetStateValue(CompositionStateKinds.Pedal) == 0
                                    && x.Value.State.GetStateValue(CompositionStateKinds.AccentScale).IsSet)
                        .Select(x => x.Value.State.GetStateValue(CompositionStateKinds.AccentScale).Value)
                ];
                if (scales.Length == 0)
                    continue;
                songs++;
                await Assert.That(scales.All(x => x == 0)).IsTrue().Because($"seed {song.Seed}, {role}");
                await Assert.That(set.EntriesAt(TracePoints.BarPattern, at, track).All(x => x.StateMap.GetStateValue(CompositionStateKinds.NoteDynamics) == 0)).IsTrue()
                    .Because($"seed {song.Seed}, {role}");
                await Assert.That(ValueAt(set, at, entry, null) is { Drawn.Value: 1, Used.Value: 0 }).IsTrue().Because($"seed {song.Seed}, {role}");
                break;
            }
        }
        Console.WriteLine($"{songs} of 64 songs' parts set ×0");
        await Assert.That(songs).IsGreaterThan(32);
    }

    /// <summary>
    ///     A bass or a counter-melody that doubles another part's line in an appearance, its line's values set there at either
    ///     end: told that it doubles the line only where its notes there are alike at both ends, as it plays no note of its own;
    ///     not told where it still plays one, a walk or a phrase its source rests in, held on a pedal too.
    /// </summary>
    [Test]
    public async Task ALineValueSetWhereThePartDoublesAnothersLine_IsToldWhereItIsNotHeard()
    {
        var (told, untold) = (0, 0);
        foreach (var song in TestCorpus.Stream(96).Select(TestCorpus.Unset))
        {
            // the first appearance the bass or the counter-melody doubles another's line in, but a loop's, which plays its source's
            if (song.Trace.Where(x => x.Point == TracePoints.LineDoubling).Select(x => ((int Index, TrackRole Source, TrackRole Target, int Step))x.Value!)
                    .Where(x => x.Target is TrackRole.Bass or TrackRole.CounterMelody && !Loops(song, song.Map.Sections[x.Index].SectionId))
                    .Select(x => ((int Index, TrackRole Source, TrackRole Target, int Step)?)x).FirstOrDefault() is not { } doubling)
                continue;
            var (index, target) = (doubling.Index, doubling.Target);
            var span = song.Map.Sections[index];
            var key = FormOf(song).KeyOf(span.SectionId);
            foreach (var entry in new[] { SongSets.Stepwiseness[target], SongSets.Dynamics[target] })
            {
                CorpusSong At(double value) => With(song, new Set(key, entry.Name, null, value) { Appearance = AppearanceOf(song, index) });
                var (low, high) = (At(entry.Min!.Value), At(entry.Max!.Value));
                var notes = (CorpusSong x) => (x.Song.Notes!.TryGetValue(x.Track(target), out var n) ? n.AsEnumerable() : []).Where(n => span.IsWithin(n.Position)).ToArray();
                var rules = Told(low, key, entry, null).Select(x => x.Rule).Where(x => x.Contains("line here")).ToArray();
                var because = $"seed {song.Seed}, {entry.Name} at appearance {index}";
                if (rules.Length == 0)
                {
                    untold++;
                    await Assert.That(notes(low).Any(x => x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0)).IsTrue().Because(because);
                    continue;
                }
                told++;
                await Assert.That(rules).IsEquivalentTo([$"the {SongDescriptions.PartName(target)} doubles the {SongDescriptions.PartName(doubling.Source)}'s line here"]).Because(because);
                await Assert.That(notes(low).Select(x => (x.Position, string.Join(",", x.Value.Pitches), x.Value.Velocity))
                    .SequenceEqual(notes(high).Select(x => (x.Position, string.Join(",", x.Value.Pitches), x.Value.Velocity)))).IsTrue().Because(because);
            }
        }
        Console.WriteLine($"of the doubled appearances' line values set, {told} told not heard, {untold} not told, the part playing its own there too");
        await Assert.That(told).IsGreaterThan(0);
        await Assert.That(untold).IsGreaterThan(0);
    }

    // the notes in an appearance, by its place, their onsets and pitches, those in its last bar left out where it leads into
    // the edited one
    private static (int, double, string)[] NotesIn(CorpusSong song, int index, bool leading)
    {
        var span = song.Map.Sections[index];
        var end = leading ? span.LastBar : span.End;
        return [..song.Song.Notes!.SelectMany(t => t.Value.Where(n => span.IsWithin(n.Position) && n.Position < end - 1e-9).Select(n => (t.Key, Math.Round(n.Position, 6), string.Join(",", n.Value.Pitches))))];
    }

    /// <summary>
    ///     A melody's stepwiseness set one appearance makes it a variant of its section, playing the set, and leaves the
    ///     section's other appearances as they were, every note's onset and pitch of every part, but in the bar leading into it.
    /// </summary>
    [Test]
    public async Task AnAppearancesOwnStepwiseness_MakesItAVariant_TheOthersAsTheyWere()
    {
        var songs = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset).Where(x => !x.Absent.Contains(TrackRole.Melody)))
        {
            var spans = song.Map.Sections;
            if (FreeSection(song, id => spans.Count(x => x.SectionId == id) > 1) is not { } id)
                continue;
            songs++;
            var at = Enumerable.Range(0, spans.Length).Last(i => spans[i].SectionId == id);
            var entry = SongSets.Stepwiseness[TrackRole.Melody];
            var value = ValueAt(song, at, entry, null).Drawn.Value < 0.5 ? 1.0 : 0.0;
            var set = With(song, SetOf(song, id, entry, value) with { Appearance = AppearanceOf(song, at) });
            await Assert.That(set.Variants).IsEquivalentTo(song.Variants.Add(at)).Because($"seed {song.Seed}");
            await Assert.That(ValueAt(set, at, entry, null).Used.Value).IsEqualTo(value).Because($"seed {song.Seed}");
            foreach (var index in Enumerable.Range(0, at).Where(i => spans[i].SectionId == id))
                await Assert.That(NotesIn(set, index, index == at - 1).SequenceEqual(NotesIn(song, index, index == at - 1))).IsTrue().Because($"seed {song.Seed}, appearance {index}");
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>
    ///     A loop's riff and bass play the lines of the section they loop, made by its values: a bass's stepwiseness set the loop is
    ///     told played otherwise there, its record the source's as drawn and as played; in songs of a genre whose every section but
    ///     the first loops it.
    /// </summary>
    [Test]
    public async Task ALoopsBassValues_AreTheSectionItLoops()
    {
        var songs = 0;
        foreach (var song in SongsOf(Looping, PartsOf((TrackRole.Bass, true), (TrackRole.Riff, true)), 16))
        {
            if (PlayedOf(song).FirstOrDefault(id => song.Trace.Any(x => x.Point == TracePoints.LinesFrom && x.Section == id), -1) is not (var id and >= 0))
                continue;
            songs++;
            var first = song.Map.Sections[0].SectionId;
            var entry = SongSets.Stepwiseness[TrackRole.Bass];
            var set = With(song, SetOf(song, id, entry, ValueOf(song, first, entry).Drawn.Value < 0.5 ? 1 : 0));
            await Assert.That(ValueOf(set, id, entry) is { Rule: StageRule.Loop } value && value.Used == ValueOf(song, first, entry).Used && value.Drawn == ValueOf(song, first, entry).Drawn)
                .IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Told(set, FormOf(song).KeyOf(id), entry, null).Length).IsEqualTo(1).Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs loop their first section's bass");
        await Assert.That(songs).IsGreaterThan(8);
    }

    /// <summary>
    ///     The melody's moves in a song's bridge, from one note to the next, the top of a chord's, its pitches repeated left
    ///     out, by whether the note moved to falls on a weak beat or a strong one, which takes its chord's next note
    ///     (<see cref="LineProfile.StrongestWeakRank" />): how many of each are steps, a semitone or a tone, and how many there are.
    /// </summary>
    internal static ((int Steps, int Moves) Weak, (int Steps, int Moves) Strong) StepsIn(CorpusSong song, int index)
    {
        var span = song.Map.Sections[index];
        var tops = (song.Song.Notes!.TryGetValue(song.Track(TrackRole.Melody), out var notes) ? notes.AsEnumerable() : [])
            .Where(x => span.IsWithin(x.Position) && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0)
            .OrderBy(x => x.Position).Select(x => (Pitch: x.Value.Pitches.Max(), Strong: x.Value.State.GetStateValue(CompositionStateKinds.BeatRank) <= MelodyLayers.Line.StrongestWeakRank))
            .ToArray();
        var moves = tops.Zip(tops.Skip(1), (a, b) => (Size: Math.Abs(b.Pitch - a.Pitch), b.Strong)).Where(x => x.Size > 0).ToArray();
        (int, int) Of(bool strong) => (moves.Count(x => x.Strong == strong && x.Size <= 2), moves.Count(x => x.Strong == strong));
        return (Of(false), Of(true));
    }

    /// <summary>
    ///     The melody's stepwiseness set in the bridge of songs with one, at each value given, against the same songs unset: the
    ///     bridge's share of steps among its melody's moves onto weak beats and onto strong ones, unset and at each value, and the
    ///     stepwiseness it drew on average (<see cref="StepwisenessSetReportTest" />).
    /// </summary>
    internal static ((double Weak, double Strong) Off, (double Weak, double Strong)[] On, double Drawn, int Songs) StepShares(IEnumerable<CorpusSong> songs, params double[] values)
    {
        var (off, on, drawn, count) = ((Weak: (0, 0), Strong: (0, 0)), new ((int, int) Weak, (int, int) Strong)[values.Length], 0.0, 0);
        static (int, int) Add((int, int) a, (int Steps, int Moves) b) => (a.Item1 + b.Steps, a.Item2 + b.Moves);
        static ((int, int), (int, int)) Both(((int, int) Weak, (int, int) Strong) a, ((int, int) Weak, (int, int) Strong) b) => (Add(a.Weak, b.Weak), Add(a.Strong, b.Strong));
        foreach (var song in songs)
        {
            var bridge = Enumerable.Range(0, song.Map.Sections.Length).Single(i => song.Map.Sections[i].SectionId == 2);
            var entry = SongSets.Stepwiseness[TrackRole.Melody];
            off = Both(off, StepsIn(song, bridge));
            for (var i = 0; i < values.Length; i++)
                on[i] = Both(on[i], StepsIn(With(song, SetOf(song, 2, entry, values[i])), bridge));
            drawn += ValueOf(song, 2, entry).Drawn.Value!.Value;
            count++;
        }
        static double Share((int Steps, int Moves) x) => x.Steps / (double)Math.Max(1, x.Moves);
        return ((Share(off.Weak), Share(off.Strong)), [..on.Select(x => (Share(x.Weak), Share(x.Strong)))], drawn / Math.Max(1, count), count);
    }

    /// <summary>
    ///     The melody's own notes in the bridge of a song set 1 stepwise there: none means to leap (<see cref="CompositionStateKinds.LineStep" />
    ///     2); set 0, a good share does, the line's most (seen 28% to 32% at offsets 0 to 9000000 and the day's of 22 December). What
    ///     it means is what stepwiseness sets, not where the note lands: a strong beat takes its chord's next note, a third or a
    ///     fourth away as often, and a repeated figure its first notes again, so that the moves heard change little, onto weak beats
    ///     54.7% steps at 0 and 69.4% at 1, onto strong ones 30.2% and 36.2%, a drawn 0.68 near the top already, 65.2% and 35.3%
    ///     (offset 0, <see cref="StepwisenessSetReportTest" />).
    /// </summary>
    [Test]
    public async Task AStepwiseBridge_MeansNoLeap_ALeapyOneMany()
    {
        var (leapsAt0, notesAt0) = (0, 0);
        foreach (var song in Bridged(32))
        {
            var bridge = Enumerable.Range(0, song.Map.Sections.Length).Single(i => song.Map.Sections[i].SectionId == 2);
            var span = song.Map.Sections[bridge];
            var entry = SongSets.Stepwiseness[TrackRole.Melody];
            int[] Steps(CorpusSong x) =>
            [
                ..(x.Song.Notes!.TryGetValue(x.Track(TrackRole.Melody), out var notes) ? notes.AsEnumerable() : [])
                    .Where(n => span.IsWithin(n.Position) && n.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0)
                    .Select(n => n.Value.State.GetStateValue(CompositionStateKinds.LineStep))
            ];
            await Assert.That(Steps(With(song, SetOf(song, 2, entry, 1))).Count(x => x == 2)).IsEqualTo(0).Because($"seed {song.Seed}");
            var leapy = Steps(With(song, SetOf(song, 2, entry, 0)));
            (leapsAt0, notesAt0) = (leapsAt0 + leapy.Count(x => x == 2), notesAt0 + leapy.Length);
        }
        Console.WriteLine($"set 0, {leapsAt0} of {notesAt0} of the bridges' melody notes mean to leap");
        // the line's most: its leap chance, 0.4, of the notes that do not repeat the one before, 0.8
        await Assert.That(leapsAt0 / (double)Math.Max(1, notesAt0)).IsGreaterThan(0.2);
    }
}

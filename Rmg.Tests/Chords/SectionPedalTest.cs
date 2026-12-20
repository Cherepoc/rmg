using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Chords;

/// <summary>A pedal under a section: the bass holding one note, its home or its dominant, under the changing chords of its first phrase, of its last for the dominant, or of the whole for a drone, none under chords that never change.</summary>
public sealed class SectionPedalTest
{
    /// <summary>
    ///     The appearances that hold a pedal, in the order they play, each with the pedal it holds as it plays it, its own
    ///     variant's or its section's.
    /// </summary>
    private static Dictionary<SectionSpan, PedalPlace> Pedalling(CorpusSong song) =>
        song.Map.Sections.Select((span, index) => (span, Place: (PedalPlace?)song.EntryAt(TracePoints.SectionPedal, index)?.Value))
            .Where(x => x.Place is not null).ToDictionary(x => x.span, x => x.Place!.Value);

    /// <summary>
    ///     A rule: every bass note a pedalled phrase strikes from its start on the pedal's note, a note held into it and struck
    ///     again at a change among them, but a push of the next phrase, a key change's own pedal and its push, and a solo.
    /// </summary>
    /// <param name="genre">The songs' genre, Medieval's droning under whole sections; none for the songs' own, 256 of them, as a held note struck again at a pedal's start is rare (8 notes off it without, 30 November 2026).</param>
    [Test]
    [Arguments(null)]
    [Arguments("medieval")]
    public async Task APedalledPhrase_HoldsOneNoteInTheBass_UnderChangingChords(string? genre)
    {
        int phrases = 0, drones = 0;
        var wrong = new List<string>();
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 256), seed => TestCorpus.Get(seed,
                     new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Progression, 0.9)), Genre: genre is null ? null : Rmg.Tests.Genres.GenrePresets.Genre(genre)))))
        {
            var pedalling = Pedalling(song);
            // a song without a bass, as Medieval's may be, holds none
            if (!song.Song.Notes!.TryGetValue(song.Song.Track(TrackRole.Bass), out var bass))
                continue;
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            // a key change's own pedal, on the new key's dominant over the bar before it, which holds its own note there
            var keyPedals = ((ImmutableArray<(double Change, ImmutableArray<double> Chords, KeyChange.Device Device)>)song.Trace.Single(x => x.Point == TracePoints.KeyPreparation).Value!)
                .Where(x => x.Device == KeyChange.Device.Pedal).Select(x => (From: x.Chords[0], To: x.Change)).ToArray();
            foreach (var span in pedalling.Keys)
            {
                var (start, end) = Span(span, pedalling[span]);
                if (!ChordsChange(common, start, end))
                    continue;
                // every note struck from its start, a note struck again at a change among them, but where the band pushes into
                // the next phrase, a key change's pedal holds its own, pushed into an 8th early, or the bass solos
                var notes = bass.Where(x => x.Position >= start - 1e-9 && x.Position < end - Pushes.Early - 1e-9 && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0
                                            && !keyPedals.Any(k => x.Position >= k.From - Pushes.Early - 1e-9 && x.Position < k.To - 1e-9)).ToArray();
                if (notes.FirstOrDefault(x => x.Value.State.GetStateValue(CompositionStateKinds.Pedal) > 0) is not { Value: { } pedal })
                    continue;
                phrases++;
                // a drone the song drew, not one an edited song's set holds
                drones += pedalling[span] == PedalPlace.Drone
                          && Rmg.Tests.Sets.LineDeviceValueTest.ValueAt(song, Array.IndexOf(song.Map.Sections.ToArray(), span), SongSets.Pedal, null).Drawn.Option == "drone" ? 1 : 0;
                foreach (var note in notes.Where(x => x.Value.Pitches[0].Mod(12) != pedal.Pitches[0].Mod(12)))
                    wrong.Add($"seed {song.Seed}, section {span.SectionId} at {note.Position}: {note.Value.Pitches[0]} off the pedal's {pedal.Pitches[0]}");
            }
        }

        Console.WriteLine($"{phrases} pedalled phrases, {drones} of them drones, {wrong.Count} notes off the pedal");
        Console.WriteLine(string.Join("\n", wrong.Take(10)));
        await Assert.That(phrases).IsGreaterThan(5);
        await Assert.That(drones > 0).IsEqualTo(genre is not null);
        await Assert.That(wrong).IsEmpty();
    }

    /// <summary>
    ///     A song with no bass holds its sections' pedals in the pad, as an open fifth: every pad note a pedalled phrase
    ///     strikes over changing chords its root and the fifth over it, the octave too where the range has it, one root to
    ///     the phrase, the plainest songs' too, whose genres' pedals reach them; a song with a bass none in its pad (#291).
    /// </summary>
    /// <param name="genre">The droning genres, Medieval's and Dungeon synth's.</param>
    [Test]
    [Arguments("medieval")]
    [Arguments("dungeon")]
    public async Task WithNoBass_ThePadHoldsThePedal_AsAnOpenFifth(string genre)
    {
        var preset = Rmg.Tests.Genres.GenrePresets.Genre(genre);
        SongOverrides Overrides(bool bass, double? plain) => new(Base: plain, Facets: plain is null ? TestCorpus.FacetsOf((Facet.Progression, 0.9)) : null,
            Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.Bass, bass).Add(TrackRole.Pad, true), Genre: preset);
        var rows = TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
        {
            var faults = new List<string>();
            var (phrases, plainPhrases, notes, example) = (0, 0, 0, (string?)null);
            foreach (var (bass, plain) in new[] { (false, (double?)null), (true, null), (false, 0) })
            {
                var song = TestCorpus.Get(seed, Overrides(bass, plain));
                var pad = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Pad))?.ToArray() ?? [];
                var flagged = pad.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Pedal) > 0).ToArray();
                // a song with a bass holds its pedals there
                if (bass)
                {
                    if (flagged.Length > 0)
                        faults.Add($"seed {seed} with a bass: the pad holds a pedal at {flagged[0].Position}");
                    continue;
                }

                var pedalling = Pedalling(song);
                var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
                // but the bar before a key change, which a key change's pedal holds on its own root
                var keyChanges = ((ImmutableArray<KeyChange>)song.Trace.Single(x => x.Point == TracePoints.KeyChange).Value!).Select(x => x.Position).ToArray();
                foreach (var span in pedalling.Keys)
                {
                    var (start, end) = Span(span, pedalling[span]);
                    if (!ChordsChange(common, start, end))
                        continue;
                    // the notes struck for the phrase, not one the next section pushes an eighth early into its end, nor the
                    // pad's solo, which plays its own line over the pedal
                    var struck = pad.Where(x => x.Position >= start - 1e-9 && x.Position < end - Pushes.Early - 1e-9
                                                && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0
                                                && !keyChanges.Any(k => x.Position >= k - span.Meter.BarDuration - 1e-9 && x.Position < k - 1e-9)).ToArray();
                    if (struck.Length == 0)
                        continue;
                    phrases++;
                    plainPhrases += plain is null ? 0 : 1;
                    notes += struck.Length;
                    var roots = new HashSet<int>();
                    foreach (var note in struck)
                    {
                        var pitches = note.Value.Pitches.Order().ToArray();
                        var open = pitches.Length >= 2 && pitches.All(x => (x - pitches[0]) is 0 or 7 or 12) && pitches.Contains(pitches[0] + 7);
                        if (note.Value.State.GetStateValue(CompositionStateKinds.Pedal) == 0 || !open)
                            faults.Add($"seed {seed} at {note.Position}: the pad plays {string.Join(" ", pitches)} under a {pedalling[span]} pedal");
                        roots.Add(pitches[0].Mod(12));
                    }

                    if (roots.Count > 1)
                        faults.Add($"seed {seed} at {start}: the pad holds roots {string.Join(" ", roots)} under one pedal");
                    example ??= $"seed {seed}, a {pedalling[span]} pedal from {start} to {end}: {string.Join(", ", struck.Take(3).Select(x => $"{x.Position} {string.Join("-", x.Value.Pitches.Order())}"))}";
                }
            }

            return (Faults: faults, Phrases: phrases, Plain: plainPhrases, Notes: notes, Example: example);
        });
        Console.WriteLine($"{genre}: {rows.Sum(x => x.Phrases)} phrases held by the pad, {rows.Sum(x => x.Plain)} of them the plainest songs', {rows.Sum(x => x.Notes)} notes; {rows.Select(x => x.Example).FirstOrDefault(x => x is not null)}");
        await Assert.That(rows.SelectMany(x => x.Faults).Take(5)).IsEmpty();
        await Assert.That(rows.Sum(x => x.Phrases)).IsGreaterThan(10);
        await Assert.That(rows.Sum(x => x.Plain)).IsGreaterThan(0);
    }

    /// <summary>No pedal under chords that never change, a vamp's or a home held, which it would only flatten onto one note; in Djent's songs, which vamp and pedal both.</summary>
    [Test]
    public async Task NoPedal_IsHeldUnderOneChord()
    {
        var (pedalled, unchanging) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre("djent")))))
        {
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            var pedalling = Pedalling(song);
            var bass = song.Song.Notes![song.Song.Track(TrackRole.Bass)];
            // but where a key change's pedal leads into the new key, a bar before it
            var keyChanges = ((ImmutableArray<KeyChange>)song.Trace.Single(x => x.Point == TracePoints.KeyChange).Value!).Select(x => x.Position).ToArray();
            foreach (var span in pedalling.Keys)
            {
                pedalled++;
                var (start, end) = Span(span, pedalling[span]);
                if (ChordsChange(common, start, end))
                    continue;
                unchanging++;
                var held = bass.Where(x => x.Position >= start - 1e-9 && x.Position < end - 1e-9 && x.Value.State.GetStateValue(CompositionStateKinds.Pedal) > 0
                                           && !keyChanges.Any(k => x.Position >= k - span.Meter.BarDuration - 1e-9 && x.Position < k - 1e-9));
                await Assert.That(held.Any()).IsFalse().Because($"seed {song.Seed} at {start}");
            }
        }

        Console.WriteLine($"{pedalled} pedalled appearances, {unchanging} of them over one chord");
        await Assert.That(unchanging).IsGreaterThan(2);
    }

    /// <summary>
    ///     How many of the droning genres' sections a pedal sounds under, the bass's or the pad's, in the songs with a bass
    ///     and those without, by whether they have a pad (#291).
    /// </summary>
    [Test]
    [Explicit]
    [Arguments("medieval")]
    [Arguments("dungeon")]
    public async Task Report_SectionsOverAPedal_ByTheirBassAndPad(string genre)
    {
        var rows = TestCorpus.InParallel(Enumerable.Range(0, 128), seed =>
        {
            var song = TestCorpus.Get(seed, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre(genre)));
            var notes = song.Song.Notes!;
            var (bass, pad) = (notes.ContainsKey(song.Song.Track(TrackRole.Bass)), notes.ContainsKey(song.Song.Track(TrackRole.Pad)));
            var pedalled = notes.Values.SelectMany(x => x).Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Pedal) > 0).Select(x => x.Position).ToArray();
            var sections = song.Song.Map!.Sections;
            return (Kind: bass ? "with a bass" : pad ? "no bass, a pad" : "neither", Sections: sections.Length, Over: sections.Count(s => pedalled.Any(s.IsWithin)));
        });
        Console.WriteLine($"{genre}: {rows.Sum(x => x.Over)} of {rows.Sum(x => x.Sections)} sections over a pedal ({rows.Sum(x => x.Over) / (double)rows.Sum(x => x.Sections):P1})");
        foreach (var group in rows.GroupBy(x => x.Kind))
            Console.WriteLine($"  {group.Key}: {group.Count()} songs, {group.Sum(x => x.Over)} of {group.Sum(x => x.Sections)} sections ({group.Sum(x => x.Over) / (double)Math.Max(1, group.Sum(x => x.Sections)):P1})");
        await Assert.That(rows.Length).IsEqualTo(128);
    }

    /// <summary>Where a section's pedal is held: its first phrase, its last, counted from the section's start, as the stage takes them, or the whole of it.</summary>
    private static (double Start, double End) Span(SectionSpan span, PedalPlace place) => place switch
    {
        PedalPlace.Home => (span.Start, Math.Min(span.End, span.Start + span.Meter.PhraseDuration)),
        PedalPlace.Dominant => (span.Phrases.Last().Start, span.End),
        _ => (span.Start, span.End)
    };

    /// <summary>Whether a chord changes, its root or its move by semitones, a planed chord's, after a position and before another.</summary>
    private static bool ChordsChange(StateTimelineMap common, double start, double end)
    {
        (int, int) Chord(double at) => (common.GetEffectiveStateMapAt(at).GetStateValue(StateKinds.ChordRoot), common.GetEffectiveStateMapAt(at).GetStateValue(StateKinds.ChordShift));
        return common.GetStateTimeline(StateKinds.ChordChange).Any(x => x.Position > start + 1e-9 && x.Position < end - 1e-9 && Chord(x.Position) != Chord(start));
    }
}

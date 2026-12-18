using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Takes;

/// <summary>A take or a set for one appearance of a section (<see cref="Take.Appearance" />), which its section's other appearances leave as they were.</summary>
public sealed class AppearanceEditTest
{
    private static readonly (SectionKey Chorus, SectionKey Verse) Keys = (new SectionKey(~(long)SectionRole.Chorus), new SectionKey(~(long)SectionRole.Verse));

    /// <summary>
    ///     An appearance's own take wins there over every appearance's, its part's over its section's, and its section's over
    ///     every appearance's part's; every appearance's still reaches it where it has none of its own, and a take of one
    ///     number names one draw, for every appearance or one.
    /// </summary>
    [Test]
    public async Task AnAppearancesOwnTake_WinsThere_EveryAppearancesReachingItWhereItHasNone()
    {
        var (chorus, verse) = Keys;
        var (second, first) = (new Appearance(1, 0), new Appearance(0, 0));
        const ulong seed = 12345;
        var every = new SongTakes([new Take(chorus, TrackRole.Melody, 2, null)], ImmutableDictionary<int, TrackRole>.Empty);
        var takes = new SongTakes([new Take(chorus, TrackRole.Melody, 2, null), new Take(chorus, null, 3, null) { Appearance = second }, new Take(chorus, TrackRole.Bass, 0, null) { Appearance = second }],
            ImmutableDictionary<int, TrackRole>.Empty);
        // every appearance's alone where none is its own
        await Assert.That(takes.At(first).Apply(seed, chorus, TrackRole.Melody, null)).IsEqualTo(every.Apply(seed, chorus, TrackRole.Melody, null));
        await Assert.That(takes.At(first).Apply(seed, chorus, null, null)).IsEqualTo(seed);
        // the appearance's section take over every appearance's melody take, its bass kept as made
        var whole = new SongTakes([new Take(chorus, null, 3, null)], ImmutableDictionary<int, TrackRole>.Empty);
        await Assert.That(takes.At(second).Apply(seed, chorus, TrackRole.Melody, null)).IsEqualTo(whole.Apply(seed, chorus, TrackRole.Melody, null));
        await Assert.That(takes.At(second).Apply(seed, chorus, TrackRole.Bass, null)).IsEqualTo(seed);
        // a section without takes as it was, and every appearance's takes read alone without an appearance
        await Assert.That(takes.At(second).Apply(seed, verse, TrackRole.Melody, null)).IsEqualTo(seed);
        await Assert.That(takes.Apply(seed, chorus, null, null)).IsEqualTo(seed);
        await Assert.That(takes.HasOwn(chorus, second)).IsTrue();
        await Assert.That(takes.HasOwn(chorus, first) || takes.HasOwn(verse, second)).IsFalse();
    }

    /// <summary>A bar pattern's take for one appearance draws that letter's seeds there alone, the take for every appearance of the letter elsewhere, as one number names one draw.</summary>
    [Test]
    public async Task AnAppearancesOwnLetterTake_WinsThere_AndNamesTheSameDraw()
    {
        var (chorus, _) = Keys;
        var (second, first) = (new Appearance(1, 0), new Appearance(0, 0));
        const ulong seed = 12345;
        var takes = new SongTakes([new Take(chorus, TrackRole.Bass, 2, 1), new Take(chorus, TrackRole.Bass, 3, 1) { Appearance = second }], ImmutableDictionary<int, TrackRole>.Empty);
        var (every, three) = (new SongTakes([new Take(chorus, TrackRole.Bass, 2, 1)], ImmutableDictionary<int, TrackRole>.Empty),
            new SongTakes([new Take(chorus, TrackRole.Bass, 3, 1)], ImmutableDictionary<int, TrackRole>.Empty));
        await Assert.That(takes.At(second).ApplyLetter(seed, chorus, TrackRole.Bass, 1)).IsEqualTo(three.ApplyLetter(seed, chorus, TrackRole.Bass, 1));
        await Assert.That(takes.At(first).ApplyLetter(seed, chorus, TrackRole.Bass, 1)).IsEqualTo(every.ApplyLetter(seed, chorus, TrackRole.Bass, 1));
        await Assert.That(takes.At(second).ApplyLetter(seed, chorus, TrackRole.Bass, 0)).IsEqualTo(seed);
        await Assert.That(takes.HasOwn(chorus, second) && !takes.HasOwn(chorus, first)).IsTrue();
    }

    /// <summary>A rhythm's setting for one appearance replaces that setting there alone, the rhythm's other settings as every appearance has them.</summary>
    [Test]
    public async Task AnAppearancesOwnRhythmSetting_ReplacesThatSettingAlone()
    {
        var (chorus, _) = Keys;
        var second = new Appearance(1, 0);
        var rhythm = GenreChoices.Rhythms[RhythmPart.Melody].Name;
        var drawn = new MelodyBusyness(0.5);
        var sets = new SongSets([new Set(chorus, rhythm, "busyness", 0.9), new Set(chorus, rhythm, "speed", 0.2) { Appearance = second }]);
        await Assert.That(sets.At(second).Busyness(chorus, Genre.None, drawn).Value).IsEqualTo(sets.Busyness(chorus, Genre.None, drawn).Value);
        var own = new SongSets([new Set(chorus, rhythm, "busyness", 0.9), new Set(chorus, rhythm, "busyness", 0.1) { Appearance = second }]);
        await Assert.That(own.At(second).Busyness(chorus, Genre.None, drawn).Value).IsLessThan(own.Busyness(chorus, Genre.None, drawn).Value);
    }

    /// <summary>An appearance's own set of a choice replaces every appearance's of the choice there, a rhythm's every setting, and leaves the other appearances every appearance's.</summary>
    [Test]
    public async Task AnAppearancesOwnSet_ReplacesEveryAppearancesOfItsChoiceThere()
    {
        var (chorus, _) = Keys;
        var (second, first) = (new Appearance(1, 0), new Appearance(0, 0));
        var feel = GenreChoices.PartFeels[RhythmPart.Bass].Name;
        var (player, figure) = GenreChoices.Figures.First();
        var (one, other) = (GenreChoices.PartFeels[RhythmPart.Bass].Options[0].Name, GenreChoices.PartFeels[RhythmPart.Bass].Options[1].Name);
        var sets = new SongSets([new Set(chorus, feel, one, null), new Set(chorus, figure.Name, figure.Options[0].Name, null), new Set(chorus, feel, other, null) { Appearance = second }]);
        await Assert.That(sets.At(first).Feel(chorus, RhythmPart.Bass)).IsEqualTo(sets.Feel(chorus, RhythmPart.Bass));
        await Assert.That(sets.At(second).Feel(chorus, RhythmPart.Bass)).IsEqualTo(new SongSets([new Set(chorus, feel, other, null)]).Feel(chorus, RhythmPart.Bass));
        await Assert.That(sets.At(second).Figure(chorus, player)).IsEqualTo(figure.Options[0].Name);
        await Assert.That(sets.HasOwn(chorus, second) && !sets.HasOwn(chorus, first)).IsTrue();
    }

    /// <summary>
    ///     The notes in an appearance, by its index in the song's order, their onsets and pitches, or their velocities and
    ///     lengths too, those in its bar before the next appearance left out where it leads into the edited one.
    /// </summary>
    private static (int, double, string)[] NotesIn(CorpusSong song, int index, Func<int, bool> tracks, bool full, bool leading = false)
    {
        var span = song.Map.Sections[index];
        var end = leading ? span.LastBar : span.End;
        return
        [
            ..song.Song.Notes!.Where(x => tracks(x.Key)).SelectMany(t => t.Value.Where(n => span.IsWithin(n.Position) && n.Position < end - 1e-9)
                .Select(n => (t.Key, Math.Round(n.Position, 6), full ? $"{string.Join(",", n.Value.Pitches)}/{n.Value.Velocity:F6}/{n.Value.Duration:F6}" : string.Join(",", n.Value.Pitches))))
        ];
    }

    /// <summary>
    ///     A take of a section's or a part's for the last appearance of a section that plays more than once draws that
    ///     appearance again in most songs, and leaves the section's appearances before it as they were, every note's onset and
    ///     pitch of every part in them, but in the bar leading into it, which leads into what it plays now; their velocities
    ///     and lengths, which a part's dynamics over the song and a note held into the next shape, and a drum the song lands
    ///     once where it is heard nowhere else, are the take's reach, measured.
    /// </summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnAppearancesTake_DrawsItAgain_TheSectionsAppearancesBeforeItAsTheyWere(bool melody)
    {
        var (changed, songs, reach, landed) = (0, 0, 0, 0);
        foreach (var song in TestCorpus.Stream(64).Where(x => !melody || x.Song.TrackDefinitions.Values.Any(t => t.Role == TrackRole.Melody)))
        {
            var form = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
            var identities = (ImmutableArray<(int Ordinal, int Copy)>)song.Trace.Single(x => x.Point == TracePoints.AppearanceIdentities).Value!;
            var spans = song.Map.Sections;
            // the section that plays most often, the earliest of those, and its last appearance
            if (spans.GroupBy(x => x.SectionId).Where(x => x.Count() > 1).OrderByDescending(x => x.Count()).ThenBy(x => x.Key).FirstOrDefault() is not { } repeated)
                continue;
            var at = Enumerable.Range(0, spans.Length).Last(i => spans[i].SectionId == repeated.Key);
            // the song's own takes kept, an edited corpus's of another appearance, which the take leaves as it was too, but one of
            // the same appearance, whose take this is
            var take = new Take(form.KeyOf(repeated.Key), melody ? TrackRole.Melody : null, 1, null) { Appearance = new Appearance(identities[at].Ordinal, identities[at].Copy) };
            var taken = TestCorpus.Get(song.Seed, song.Overrides with
            {
                Takes = [..(song.Overrides.Takes ?? []).Where(x => (x.Section, x.Appearance) != (take.Section, take.Appearance)), take]
            });
            var before = Enumerable.Range(0, at).Where(i => spans[i].SectionId == repeated.Key).ToArray();
            // but a drum heard once in the song, landed where the song plays it nowhere else (FillGenerator.LandTheUnheard),
            // which a drum the take leaves out of its appearance moves: the drum coverage's reach
            bool Landed(CorpusSong x, int track) => x.Song.IsDrum(track) && x.Song.Notes!.TryGetValue(track, out var notes) && notes.Count() == 1;
            bool Kept(int track) => !Landed(song, track) && !Landed(taken, track);
            landed += song.Song.Notes!.Keys.Concat(taken.Song.Notes!.Keys).Distinct().Any(x => !Kept(x)) ? 1 : 0;
            foreach (var index in before)
                await Assert.That(NotesIn(taken, index, Kept, false, index == at - 1).SequenceEqual(NotesIn(song, index, Kept, false, index == at - 1)))
                    .IsTrue().Because($"seed {song.Seed}, appearance {index}");
            Func<int, bool> tracks = melody ? x => song.Song.TrackDefinitions[x].Role == TrackRole.Melody : _ => true;
            songs++;
            changed += NotesIn(taken, at, tracks, true).SequenceEqual(NotesIn(song, at, tracks, true)) ? 0 : 1;
            reach += before.All(i => NotesIn(taken, i, _ => true, true).SequenceEqual(NotesIn(song, i, _ => true, true))) ? 0 : 1;
        }
        Console.WriteLine($"{changed} of {songs} songs' last appearance of a section drawn otherwise by its {(melody ? "melody's" : "section's")} take; "
                          + $"the appearances before it otherwise in {reach}, a velocity, a length, a lead into it or a drum landed once ({landed} songs land one)");
        await Assert.That(changed).IsGreaterThan(songs / 2);
    }

    /// <summary>The stages' streams a section's decisions after the song is put together are drawn from, once for each section as its appearances play it.</summary>
    private static readonly ImmutableHashSet<SongStream> StageStreams =
    [
        SongStream.Figures, SongStream.FiguresUnderSolos, SongStream.StopTime, SongStream.EnsembleHits, SongStream.Pushes, SongStream.InnerLines, SongStream.Suspensions,
        SongStream.SectionPedal, SongStream.CallAndResponse, SongStream.Polymeter, SongStream.Ghosts, SongStream.FillFeet, SongStream.MutatingSections
    ];

    /// <summary>
    ///     A section take for the last appearance of a section that plays more than once has every stage after the song is put
    ///     together draw that appearance's decisions apart, its figures, stops, pushes, ghosts and pedals among them: from the
    ///     seeds the take for every appearance draws the section's from, as the trace records the streams
    ///     (<see cref="TracePoints.TakenStream" />), and the section's other appearances' from their own as before. Their
    ///     notes are not compared: a take for every appearance moves what the song draws by the sections' drums too.
    /// </summary>
    [Test]
    public async Task AnAppearancesSectionTake_MakesItsStagesDecisionsItsOwn()
    {
        var (songs, own) = (0, 0);
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
            var identities = (ImmutableArray<(int Ordinal, int Copy)>)song.Trace.Single(x => x.Point == TracePoints.AppearanceIdentities).Value!;
            var spans = song.Map.Sections;
            // the section that plays most often, the earliest of those, and its last appearance, as a take draws it again
            if (spans.GroupBy(x => x.SectionId).Where(x => x.Count() > 1).OrderByDescending(x => x.Count()).ThenBy(x => x.Key).FirstOrDefault() is not { } repeated)
                continue;
            var at = Enumerable.Range(0, spans.Length).Last(i => spans[i].SectionId == repeated.Key);
            var key = form.KeyOf(repeated.Key);
            var take = new Take(key, null, 1, null);
            var appearance = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [take with { Appearance = new Appearance(identities[at].Ordinal, identities[at].Copy) }] });
            var every = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [take] });
            // each stage's stream drawn once at the section's place, its seed as the takes have it, and the section's own
            static TakenStream[] Drawn(CorpusSong x, SectionKey key) =>
                [..x.Trace.Where(t => t.Point == TracePoints.TakenStream).Select(t => (TakenStream)t.Value!).Where(t => t.Place.Section == key && StageStreams.Contains(t.Stream))];
            var (made, taken) = (Drawn(appearance, key), Drawn(every, key));
            songs++;
            // every stream the take for every appearance draws again drawn so for the appearance too, and as made for the others
            own += taken.Length > 0 && taken.All(x => made.Any(m => m.Stream == x.Stream && m.Taken == x.Taken && m.Taken != m.Own))
                                    && taken.All(x => made.Any(m => m.Stream == x.Stream && m.Taken == m.Own)) ? 1 : 0;
        }
        Console.WriteLine($"{own} of {songs} songs' last appearance of a section drawing its stages' decisions by its own section take as the take for every appearance draws the section's");
        // seen 64 of 64 at offset 0, the stages deciding by the section alone 0
        await Assert.That(own).IsGreaterThan(songs / 2);
    }

    /// <summary>
    ///     A melody take for the first appearance of the song's first section, which a loop and the song's scale are the
    ///     section's of, draws that appearance's melody again in most songs. The section's later appearances follow it only by
    ///     their reach, measured, not bounded: their pitches the Realizer places by what came before, a device made from the
    ///     appearance's notes quoting it as heard (a later chorus's chords on its melody's rhythm), the rests the next one draws
    ///     by the parts it rested; the section itself was made first and a variant writes nothing it owns.
    /// </summary>
    [Test]
    public async Task AVariantOfTheSongsFirstSection_DrawsItsMelodyAgain()
    {
        var (songs, changed, onsets, pitches) = (0, 0, 0, 0);
        foreach (var song in TestCorpus.Stream(64).Where(x => x.Song.TrackDefinitions.Values.Any(t => t.Role == TrackRole.Melody)))
        {
            var form = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
            var spans = song.Map.Sections;
            var later = Enumerable.Range(1, spans.Length - 1).Where(i => spans[i].SectionId == spans[0].SectionId).ToArray();
            if (later.Length == 0)
                continue;
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(spans[0].SectionId), TrackRole.Melody, 1, null) { Appearance = new Appearance(0, 0) }] });
            static IEnumerable<(int, double)> Onsets((int Track, double Position, string)[] notes) => notes.Select(x => (x.Track, x.Position));
            songs++;
            Func<int, bool> melody = x => song.Song.TrackDefinitions[x].Role == TrackRole.Melody;
            changed += NotesIn(taken, 0, melody, false).SequenceEqual(NotesIn(song, 0, melody, false)) ? 0 : 1;
            onsets += later.All(i => Onsets(NotesIn(taken, i, _ => true, false)).SequenceEqual(Onsets(NotesIn(song, i, _ => true, false)))) ? 0 : 1;
            pitches += later.All(i => NotesIn(taken, i, _ => true, false).SequenceEqual(NotesIn(song, i, _ => true, false))) ? 0 : 1;
        }
        Console.WriteLine($"{changed} of {songs} songs' first appearance's melody drawn otherwise by its own take; the section's later appearances' onsets otherwise in {onsets}, their onsets or pitches in {pitches}");
        await Assert.That(changed).IsGreaterThan(songs / 2);
    }

    /// <summary>A take or a set of an appearance the song does not play, of a section it plays, is not applied, the song as it was, and says why.</summary>
    [Test]
    public async Task AnEditOfAnAppearanceNotPlayed_IsNotApplied()
    {
        // an edited song's set left out, as the edits below take its place (seed 0's ghosts)
        var song = TestCorpus.Unset(TestCorpus.Untaken(TestCorpus.Get(0)));
        var form = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
        var key = form.KeyOf(form.SectionIds[0]);
        var missing = new Appearance(99, 0);
        var feel = GenreChoices.PartFeels[RhythmPart.Bass];
        var taken = TestCorpus.Get(0, song.Overrides with
        {
            Takes = [new Take(key, null, 1, null) { Appearance = missing }], Sets = [new Set(key, feel.Name, feel.Options[0].Name, null) { Appearance = missing }]
        });
        await Assert.That(taken.Song.Edits!.NotApplied.Select(x => (x.Edit, x.Section, x.Appearance)))
            .IsEquivalentTo([("take", (long?)key.Value, (Appearance?)missing), ("set", key.Value, missing)]);
        IEnumerable<(int, double, string)> Notes(CorpusSong x) => x.Song.Notes!.SelectMany(t => t.Value.Select(n => (t.Key, n.Position, string.Join(",", n.Value.Pitches))));
        await Assert.That(Notes(taken).SequenceEqual(Notes(song))).IsTrue();
    }
}

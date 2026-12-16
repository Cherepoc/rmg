using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Takes;

/// <summary>Another take of a section's draws or a part's in it (<see cref="Take" />), as the editor asks for one.</summary>
public sealed class TakeTest
{
    private static SongStructure FormOf(CorpusSong song) => (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

    /// <summary>A section's chords, bar patterns and plays, by section and track, as its trace has them.</summary>
    private static Dictionary<(string Point, int Section, int Track), ImmutableArray<int>> SectionDraws(CorpusSong song) => song.Trace
        .Where(x => x.Point is TracePoints.Progression or TracePoints.BarLetters or TracePoints.SectionLength)
        .ToDictionary(x => (x.Point, x.Section, x.Track), x => x.Value is int plays ? [plays] : (ImmutableArray<int>)x.Value!);

    /// <summary>
    ///     A take of a section draws its chords or its bar patterns again in most songs, and leaves every other section's
    ///     draws as they were, and its own plays, so that the form stays the song's.
    /// </summary>
    [Test]
    public async Task ASectionsTake_DrawsItAgain_EveryOtherSectionAsItWas_AndItsPlays()
    {
        var (changed, songs) = (0, 0);
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var id = form.SectionIds[form.SectionIds.Length / 2];
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(id), null, 1, null)] });
            var (before, after) = (SectionDraws(song), SectionDraws(taken));
            foreach (var (key, value) in before.Where(x => x.Key.Section != id || x.Key.Point == TracePoints.SectionLength))
                await Assert.That(after[key].SequenceEqual(value)).IsTrue().Because($"seed {song.Seed}, {key}");
            songs++;
            changed += before.Where(x => x.Key.Section == id).Any(x => !after[x.Key].SequenceEqual(x.Value)) ? 1 : 0;
        }
        Console.WriteLine($"{changed} of {songs} songs' taken sections drawn otherwise");
        // seen 64 of 64 at offset 0
        await Assert.That(changed).IsGreaterThan(songs / 2);
    }

    /// <summary>
    ///     A take of the drums in a section draws its drums again and leaves what its parts share, its chords and the other
    ///     parts' bar patterns, as they were.
    /// </summary>
    [Test]
    public async Task APartsTake_DrawsItsPartAgain_TheChordsAndTheOtherPartsAsTheyWere()
    {
        var (changed, songs, outside, pitched) = (0, 0, 0, 0);
        foreach (var song in TestCorpus.Stream(64).Where(x => x.PlaysDrums))
        {
            var form = FormOf(song);
            var id = form.SectionIds[0];
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(id), TrackRole.Drum, 1, null)] });
            var (before, after) = (SectionDraws(song), SectionDraws(taken));
            foreach (var (key, value) in before.Where(x => x.Key.Track != FillGenerator.DrumsTrace))
                await Assert.That(after[key].SequenceEqual(value)).IsTrue().Because($"seed {song.Seed}, {key}");
            var spans = song.Map.Sections.Where(x => x.SectionId == id).ToArray();
            IEnumerable<(int, double, double)> Notes(CorpusSong x, bool drums, bool within) => x.Song.Notes!.Where(t => x.Song.IsDrum(t.Key) == drums)
                .SelectMany(t => t.Value.Where(n => spans.Any(s => s.IsWithin(n.Position)) == within).Select(n => (t.Key, Math.Round(n.Position, 6), n.Value.Velocity)));
            songs++;
            changed += Notes(song, true, true).SequenceEqual(Notes(taken, true, true)) ? 0 : 1;
            // the reach measured, which the rule does not bound: the drums elsewhere, a fill into the section as the section
            // has it and one into the next reading the taken one's, and the pitched parts in the section, a part pushing with
            // the kick (Reach)
            outside += Notes(song, true, false).SequenceEqual(Notes(taken, true, false)) ? 0 : 1;
            pitched += Notes(song, false, true).SequenceEqual(Notes(taken, false, true)) ? 0 : 1;
        }
        Console.WriteLine($"{changed} of {songs} songs' drums drawn otherwise in their first section; the drums elsewhere in {outside}, the pitched parts in it in {pitched}");
        // seen 60 of 64 at offset 0
        await Assert.That(changed).IsGreaterThan(songs / 2);
    }

    /// <summary>
    ///     A part's original kept under its section's take (take 0) draws its own streams from their own seeds, those its
    ///     section's parts share from the section's take; a part's take wins over its section's for its own, and two takes of
    ///     one number at two addresses draw apart.
    /// </summary>
    [Test]
    public async Task APartsOriginalKept_DrawsItsOwnAsMade_ThePartsTakeWinning_AndAddressesApart()
    {
        var (chorus, verse) = (new SectionKey(~(long)SectionRole.Chorus), new SectionKey(~(long)SectionRole.Verse));
        const ulong seed = 12345;
        var kept = new SongTakes([new Take(chorus, null, 1, null), new Take(chorus, TrackRole.Melody, 0, null)], ImmutableDictionary<int, TrackRole>.Empty);
        await Assert.That(kept.Apply(seed, chorus, TrackRole.Melody)).IsEqualTo(seed);
        await Assert.That(kept.Apply(seed, chorus, null)).IsNotEqualTo(seed);
        await Assert.That(kept.Apply(seed, chorus, TrackRole.Bass)).IsEqualTo(kept.Apply(seed, chorus, null));
        await Assert.That(kept.Apply(seed, verse, TrackRole.Melody)).IsEqualTo(seed);

        var own = new SongTakes([new Take(chorus, null, 1, null), new Take(chorus, TrackRole.Melody, 1, null), new Take(verse, null, 1, null)], ImmutableDictionary<int, TrackRole>.Empty);
        await Assert.That(own.Apply(seed, chorus, TrackRole.Melody)).IsNotEqualTo(own.Apply(seed, chorus, null));
        await Assert.That(own.Apply(seed, verse, null)).IsNotEqualTo(own.Apply(seed, chorus, null));
    }

    /// <summary>Every song stream has a tag, where it is placed, and a part's names its part, so that a take knows what of it to reach.</summary>
    [Test]
    public async Task EverySongStream_HasATag()
    {
        foreach (var stream in Enum.GetValues<SongStream>())
        {
            var tag = SongTakes.TagOf(stream);
            await Assert.That(tag.Part is not null).IsEqualTo(tag.Scope == StreamScope.Part).Because($"{stream}");
        }
    }

    /// <summary>The song's streams placed in its sections, their seeds as the takes have them, as its trace records them.</summary>
    private static TakenStream[] Taken(CorpusSong song) => [..song.Trace.Where(x => x.Point == TracePoints.TakenStream).Select(x => (TakenStream)x.Value!)];

    /// <summary>
    ///     The section a stream's place is in, looked up here from its place and the song's map: a section by itself, an
    ///     appearance its section, and a position the appearance it is in or the last before it, a line the one it leads into;
    ///     before the first, a hook intro its chorus and an intro of entries' window the first section, which they play as, and
    ///     an intro of its own none.
    /// </summary>
    private static SectionKey? SectionOf(CorpusSong song, StreamPlace place)
    {
        var (form, map) = (FormOf(song), song.Map);
        if (place.Section is { } section)
            return section;
        if (place.Appearance is { } index)
            return form.KeyOf(map.Sections[index].SectionId);
        var at = place.Position!.Value;
        if (map.Sections.LastOrDefault(x => x.Start <= at + 1e-9) is { } span)
            return form.KeyOf(span.SectionId);
        var intro = at >= -1e-9 && at < map.Origin - 1e-9;
        return intro && map.Intro.Kind == IntroKind.Hook ? form.KeyOf(map.Sections[map.Intro.Source].SectionId)
            : intro && map.Window is not null ? form.KeyOf(map.Sections[0].SectionId)
            : null;
    }

    /// <summary>
    ///     A take of a section draws again every song stream placed in it, but the song's plan's, and no other: with a take of
    ///     the whole section, those its parts share, its parts' own and those by a track; with a take of its drums, the drums'
    ///     own and those by a drum's track; and with no take, none. The section each is in is looked up here from its place.
    /// </summary>
    [Test]
    public async Task ATake_DrawsTheSongsStreamsPlacedInItsSectionAgain_AndNoOther()
    {
        var (songs, reached) = (0, 0);
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Untaken))
        {
            var form = FormOf(song);
            var key = form.KeyOf(form.SectionIds[form.SectionIds.Length / 2]);
            await Assert.That(Taken(song).Where(x => x.Taken != x.Own)).IsEmpty().Because($"seed {song.Seed}");
            foreach (var part in new TrackRole?[] { null, TrackRole.Drum })
            {
                // its places looked up on its own map, which a take may lengthen, a deceiving section's last pass played again
                var made = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(key, part, 1, null)] });
                var taken = Taken(made);
                bool Reaches(TakenStream x) => SectionOf(made, x.Place) == key && SongTakes.TagOf(x.Stream).Scope is not (StreamScope.Song or StreamScope.Plan)
                                               && (part is null || x.Part == part);
                await Assert.That(taken.Where(x => (x.Taken != x.Own) != Reaches(x))).IsEmpty().Because($"seed {song.Seed}, {part}");
                reached += part is null && taken.Any(x => x.Taken != x.Own) ? 1 : 0;
            }
            songs++;
        }
        Console.WriteLine($"{reached} of {songs} songs' section takes drew song streams again");
        // seen 64 of 64 at offset 0, before the song's streams were taken (2b) none
        await Assert.That(reached).IsGreaterThan(songs / 2);
    }

    /// <summary>What takes change of a song, measured over songs (<see cref="Reach" />).</summary>
    /// <param name="Songs">The songs measured.</param>
    /// <param name="Section">The song streams' seeds a section's take draws again, by the stream, over the songs.</param>
    /// <param name="Spill">The songs whose notes out of the taken section a section's take changes, and beyond the bar before each of its appearances.</param>
    /// <param name="Drummed">The songs measured with drums.</param>
    /// <param name="Drums">The song streams' seeds a drums' take draws again, by the stream, over the songs with drums.</param>
    /// <param name="DrumsOut">The songs whose drums out of the section a drums' take changes, and beyond the bar before each of its appearances.</param>
    /// <param name="PitchedOut">The songs whose pitched parts out of the section a drums' take changes, and beyond the bar before each of its appearances.</param>
    private sealed record TakeReach(int Songs, Dictionary<SongStream, int> Section, (int Out, int Beyond) Spill, int Drummed, Dictionary<SongStream, int> Drums,
        (int Out, int Beyond) DrumsOut, (int Out, int Beyond) PitchedOut);

    /// <summary>
    ///     How far a take reaches into a song: a section's take, of the middle section, the song streams' seeds it draws again
    ///     and the songs whose notes out of it change; a drums' take, of the first, the seeds it draws again and the drums and
    ///     the pitched parts out of it. Out of a section, the bar before each of its appearances apart, where a fill, a drop or
    ///     a line's run into it plays, as the section it leads into has it.
    /// </summary>
    private static TakeReach Reach(int count)
    {
        var (songs, spill, drummed, drumsOut, pitchedOut) = (0, (0, 0), 0, (0, 0), (0, 0));
        var (section, drums) = (new Dictionary<SongStream, int>(), new Dictionary<SongStream, int>());
        // whether two songs' notes of the tracks given differ out of the spans given, and out of them beyond the bar before
        // each, as 1s to count
        static (int Out, int Beyond) Out(CorpusSong song, CorpusSong taken, Func<int, bool> tracks, SectionSpan[] spans)
        {
            bool Before(double position) => spans.Any(x => position >= x.Start - song.Map.BarBefore(x.Start) - 1e-6 && position < x.Start);
            int Differ(Func<double, bool> at) => NotesOf(song, tracks, at).SequenceEqual(NotesOf(taken, tracks, at)) ? 0 : 1;
            bool Outside(double position) => !spans.Any(x => x.IsWithin(position));
            return (Differ(Outside), Differ(x => Outside(x) && !Before(x)));
        }
        static (int, int) Add((int, int) a, (int, int) b) => (a.Item1 + b.Item1, a.Item2 + b.Item2);
        static void Count(Dictionary<SongStream, int> counts, CorpusSong taken)
        {
            foreach (var stream in Taken(taken).Where(x => x.Taken != x.Own).Select(x => x.Stream))
                counts[stream] = counts.GetValueOrDefault(stream) + 1;
        }
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(count).Select(TestCorpus.Untaken))
        {
            var form = FormOf(song);
            var id = form.SectionIds[form.SectionIds.Length / 2];
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(id), null, 1, null)] });
            songs++;
            Count(section, taken);
            spill = Add(spill, Out(song, taken, _ => true, [..song.Map.Sections.Where(x => x.SectionId == id)]));
            if (!song.PlaysDrums)
                continue;
            var first = form.SectionIds[0];
            var drumsTaken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(first), TrackRole.Drum, 1, null)] });
            SectionSpan[] firstSpans = [..song.Map.Sections.Where(x => x.SectionId == first)];
            drummed++;
            Count(drums, drumsTaken);
            drumsOut = Add(drumsOut, Out(song, drumsTaken, song.Song.IsDrum, firstSpans));
            pitchedOut = Add(pitchedOut, Out(song, drumsTaken, x => !song.Song.IsDrum(x), firstSpans));
        }
        return new TakeReach(songs, section, spill, drummed, drums, drumsOut, pitchedOut);
    }

    /// <summary>The notes of a song's tracks given where they start at the positions given: their track, start, velocity and pitches.</summary>
    private static (int, double, double, string)[] NotesOf(CorpusSong song, Func<int, bool> tracks, Func<double, bool> at) => [
        ..song.Song.Notes!.Where(x => tracks(x.Key)).SelectMany(t => t.Value.Where(n => at(n.Position))
            .Select(n => (t.Key, Math.Round(n.Position, 6), n.Value.Velocity, string.Join(",", n.Value.Pitches))))
    ];

    private static void Print(TakeReach reach)
    {
        static string Top(Dictionary<SongStream, int> counts, int songs) =>
            string.Join(", ", counts.OrderByDescending(x => x.Value).Take(10).Select(x => $"{x.Key} {x.Value / (double)songs:F1}"));
        Console.WriteLine($"a section's take: {reach.Section.Values.Sum() / (double)reach.Songs:F1} seeds a song drawn again, of {reach.Section.Count} streams; the most a song: "
                          + Top(reach.Section, reach.Songs));
        Console.WriteLine($"  notes out of the section changed in {reach.Spill.Out} of {reach.Songs} songs, beyond the bar before it in {reach.Spill.Beyond}");
        Console.WriteLine($"a drums' take: {reach.Drums.Values.Sum() / (double)reach.Drummed:F1} seeds a song drawn again, of {reach.Drums.Count} streams; the most a song: "
                          + Top(reach.Drums, reach.Drummed));
        Console.WriteLine($"  drums out of the section changed in {reach.DrumsOut.Out} of {reach.Drummed} songs, beyond the bar before it in {reach.DrumsOut.Beyond}; "
                          + $"the pitched parts out of it in {reach.PitchedOut.Out}, beyond the bar before it in {reach.PitchedOut.Beyond}");
    }

    /// <summary>How far a take reaches into a song (<see cref="Reach" />), within wide bounds against the mechanism breaking.</summary>
    [Test]
    public async Task ATakesReach_IsWithinItsBounds()
    {
        var reach = Reach(64);
        Print(reach);
        // seen at offset 0: 152.2 seeds a song for a section's take, 32.6 for a drums' take, before the song's
        // streams were taken (2b) none
        await Assert.That(reach.Section.Values.Sum()).IsGreaterThan(reach.Songs * 10);
        await Assert.That(reach.Drums.Values.Sum()).IsGreaterThan(reach.Drummed * 2);
        // the notes out of a taken section beyond the bar before it, which its chords' voicings lead on into: seen 62 of 64,
        // 2b's 62
        await Assert.That(reach.Spill.Beyond).IsGreaterThan(reach.Songs / 2);
        // and a drums' take reaching the drums out of its section beyond the bar before it, where a fill into it plays, in
        // few songs: seen 22 of 64, 2b's 20
        await Assert.That(reach.DrumsOut.Beyond).IsLessThan(reach.Drummed / 2);
    }

    /// <summary>How far a take reaches into a song (<see cref="Reach" />), the numbers a change to takes is tuned against.</summary>
    [Test]
    [Explicit]
    public async Task Report_TakesReach()
    {
        Print(Reach(64));
        await Task.CompletedTask;
    }

    /// <summary>A take of a section the song does not play is not applied, the song as its seed makes it, and says why.</summary>
    [Test]
    public async Task ATakeOfASectionNotPlayed_IsNotApplied()
    {
        var song = TestCorpus.Get(0);
        var missing = Enum.GetValues<SectionRole>().Select(x => new SectionKey(~(long)x)).First(x => !FormOf(song).SectionIds.Any(id => FormOf(song).KeyOf(id) == x));
        var taken = TestCorpus.Get(0, song.Overrides with { Takes = [new Take(missing, null, 1, null)] });
        await Assert.That(taken.Song.Edits!.NotApplied.Select(x => (x.Edit, x.Section, x.Part, x.Letter))).IsEquivalentTo([("take", (long?)missing.Value, (string?)null, (int?)null)]);
        IEnumerable<(int, double, string)> Notes(CorpusSong x) => x.Song.Notes!.SelectMany(t => t.Value.Select(n => (t.Key, n.Position, string.Join(",", n.Value.Pitches))));
        await Assert.That(Notes(taken).SequenceEqual(Notes(song))).IsTrue();
    }

    /// <summary>
    ///     A take's seed is mixed through a domain no stream or place is: a 64-bit constant, none of the song's or a section's
    ///     streams' numbers, nor a place's (a track, a facet or an id), all of them small, so that a take draws apart from
    ///     every draw of the song's.
    /// </summary>
    [Test]
    public async Task ATakesDomain_IsNoStreamNorPlace()
    {
        await Assert.That(SongTakes.TakeDomain).IsGreaterThan((long)uint.MaxValue);
        await Assert.That(Enum.GetValues<SongStream>().Select(x => (long)x)).DoesNotContain(SongTakes.TakeDomain);
    }

    /// <summary>A part's bar letters in each section, as its trace has them, the drums' by every drum.</summary>
    private static Dictionary<(int Section, TrackRole Part), ImmutableArray<int>> LettersOf(CorpusSong song) => song.Trace.Where(x => x.Point == TracePoints.BarLetters)
        .ToDictionary(x => (x.Section, x.Track == FillGenerator.DrumsTrace ? TrackRole.Drum : song.Song.TrackDefinitions[x.Track].Role), x => (ImmutableArray<int>)x.Value!);

    /// <summary>The letters whose rhythm a part's letter lends in a section (<see cref="PhraseScheme.Borrowed" />), as its bar patterns' trace has them, the letter itself among them.</summary>
    private static ImmutableHashSet<int> Lending(CorpusSong song, int section, TrackRole part, int letter) =>
    [
        letter,
        ..song.Trace.Where(x => x.Point == TracePoints.BarPattern && x.Section == section && song.Song.TrackDefinitions.TryGetValue(x.Track, out var track) && track.Role.Source() == part)
            .SelectMany(x => ((PhraseScheme)x.Value!).Borrowed.Where(b => b.Value == letter).Select(b => b.Key))
    ];

    /// <summary>
    ///     A song's notes bar by bar, every bar of every appearance by its index, its bar and the part, a part by its tracks'
    ///     roles, the riff's twin's the riff's: each part's onsets and pitches in it, and with their velocities.
    /// </summary>
    private static (Dictionary<(int Appearance, int Bar, TrackRole Part), string> Shape, Dictionary<(int Appearance, int Bar, TrackRole Part), string> Full) BarNotes(CorpusSong song)
    {
        var (shape, full) = (new Dictionary<(int, int, TrackRole), string>(), new Dictionary<(int, int, TrackRole), string>());
        var spans = song.Map.Sections;
        foreach (var (track, timeline) in song.Song.Notes!)
            foreach (var note in timeline)
                if (spans.Select((span, index) => (span, index)).FirstOrDefault(x => x.span.IsWithin(note.Position)) is { span: { } span } at)
                {
                    var key = (at.index, span.BarOf(note.Position), song.Song.TrackDefinitions[track].Role.Source());
                    var played = $"{track}:{Math.Round(note.Position, 6)}:{string.Join(",", note.Value.Pitches)}";
                    shape[key] = shape.GetValueOrDefault(key, "") + played + ";";
                    full[key] = full.GetValueOrDefault(key, "") + $"{played}:{note.Value.Velocity};";
                }
        return (shape, full);
    }

    /// <summary>How a bar pattern's take is heard in the bars of its letter: their onsets or pitches changed, their velocities alone, or nothing.</summary>
    private enum Heard
    {
        Nothing,
        Velocity,
        OnsetsOrPitches
    }

    /// <summary>What a bar pattern's take changed of a song.</summary>
    /// <param name="Heard">How the part's bars of the letter, or of a letter borrowing its rhythm, changed.</param>
    /// <param name="Kept">The bar patterns' states of the letter of the part in the section the take left as they were.</param>
    /// <param name="Taken">The bar patterns' states of the letter of the part in the section.</param>
    /// <param name="PatternsElsewhere">The bar patterns' states the take changed but those of the letter, or one borrowing its rhythm, of the part in the section.</param>
    /// <param name="Part">Whether the part's other bars in the section changed somewhere.</param>
    /// <param name="Elsewhere">Whether the part's bars out of the section changed somewhere.</param>
    /// <param name="Others">Whether another part's bars changed somewhere.</param>
    private sealed record LetterReach(Heard Heard, int Kept, int Taken, int PatternsElsewhere, bool Part, bool Elsewhere, bool Others);

    /// <summary>
    ///     A bar pattern's take of a song, as the page offers it: of the middle section, the part and the letter by the song's
    ///     seed among those the view gives the parts playing in its appearances, every bar of that letter of that part
    ///     wherever the section plays; none where no part plays a letter there. The part is the view's, a riff's twin its own.
    /// </summary>
    private static (CorpusSong Taken, int Section, TrackRole Part, int Letter)? TakeALetter(CorpusSong song)
    {
        var form = FormOf(song);
        var id = form.SectionIds[form.SectionIds.Length / 2];
        var appearances = SongViews.Make(song.Song, song.Rendered, song.Trace, song.VariantTrace).Appearances.Where(x => x.Id == id).ToArray();
        var parts = appearances.SelectMany(x => x.Letters.Keys).Distinct().Order().ToArray();
        if (parts.Length == 0)
            return null;
        var part = parts[song.Seed % parts.Length];
        var letters = appearances.SelectMany(x => x.Letters.GetValueOrDefault(part, [])).Distinct().Order().ToArray();
        var letter = letters[song.Seed / parts.Length % letters.Length];
        return (TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(id), part, 1, letter)] }), id, part, letter);
    }

    /// <summary>What a bar pattern's take of a song changed (<see cref="TakeALetter" />): its bar patterns' states, and its notes bar by bar.</summary>
    private static LetterReach Changed(CorpusSong song, CorpusSong taken, int section, TrackRole part, int letter)
    {
        part = part.Source();
        var lending = Lending(song, section, part, letter);
        var pattern = LettersOf(song)[(section, part)];
        bool OfThePart(int track) => song.Song.TrackDefinitions.TryGetValue(track, out var definition) && definition.Role.Source() == part;
        // the bar patterns' states, by track, section and bar of the pattern, a melody's answer's after its question's
        static ILookup<(int Track, int Section, int Bar), StateMap> States(CorpusSong x) => x.Trace.Where(e => e.Point == TracePoints.BarPattern)
            .ToLookup(e => (e.Track, e.Section, e.Bar), e => e.StateMap);
        var (statesBefore, statesAfter) = (States(song), States(taken));
        var keys = statesBefore.Select(x => x.Key).Union(statesAfter.Select(x => x.Key)).ToArray();
        var ofTheLetter = keys.Where(x => x.Section == section && OfThePart(x.Track) && pattern[x.Bar % pattern.Length] == letter)
            .SelectMany(x => statesBefore[x].Zip(statesAfter[x], (before, after) => before == after)).ToArray();
        var elsewhere = keys.Where(x => !(x.Section == section && OfThePart(x.Track) && lending.Contains(pattern[x.Bar % pattern.Length])))
            .Count(x => !statesBefore[x].SequenceEqual(statesAfter[x]));

        var ((shapeBefore, fullBefore), (shapeAfter, fullAfter)) = (BarNotes(song), BarNotes(taken));
        var spans = song.Map.Sections;
        var bars = fullBefore.Keys.Union(fullAfter.Keys).ToArray();
        bool Within((int Appearance, int Bar, TrackRole Part) key) => spans[key.Appearance].SectionId == section;
        bool OfTheLetter((int Appearance, int Bar, TrackRole Part) key) => Within(key) && key.Part == part && lending.Contains(pattern[key.Bar % pattern.Length]);
        bool Differs((int, int, TrackRole) key) => fullBefore.GetValueOrDefault(key) != fullAfter.GetValueOrDefault(key);
        var heard = bars.Where(OfTheLetter).Any(x => shapeBefore.GetValueOrDefault(x) != shapeAfter.GetValueOrDefault(x)) ? Heard.OnsetsOrPitches
            : bars.Where(OfTheLetter).Any(Differs) ? Heard.Velocity
            : Heard.Nothing;
        return new LetterReach(heard, ofTheLetter.Count(x => x), ofTheLetter.Length, elsewhere, bars.Where(x => Within(x) && x.Part == part && !OfTheLetter(x)).Any(Differs),
            bars.Where(x => !Within(x) && x.Part == part).Any(Differs), bars.Where(x => x.Part != part).Any(Differs));
    }

    /// <summary>
    ///     A bar pattern's take, of a part and a letter the view offers, is applied, draws every bar pattern of that letter of
    ///     that part in that section again, and no other bar pattern of any part, a letter borrowing its rhythm apart
    ///     (<see cref="PhraseScheme.Borrowed" />). How it is heard in the letter's bars, its onsets or pitches, its velocities
    ///     alone or not at all, is measured, and how far the notes beyond them change, a line's later bars placed after the
    ///     bars taken, a drum's fill reading its last bar, a part pushing with the kick.
    /// </summary>
    [Test]
    public async Task ALettersTake_DrawsThatLettersBarPatternsAgain_AndNoOther()
    {
        var (songs, part, elsewhere, others) = (0, 0, 0, 0);
        var heard = new Dictionary<Heard, int>();
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Untaken))
        {
            if (TakeALetter(song) is not var (taken, section, role, letter))
                continue;
            await Assert.That(taken.Song.Edits!.NotApplied).IsEmpty().Because($"seed {song.Seed}, {role} {letter} in section {section}: {string.Join("; ", taken.Song.Edits!.NotApplied.Select(x => x.Reason))}");
            var reach = Changed(song, taken, section, role, letter);
            await Assert.That(reach.Taken).IsGreaterThan(0).Because($"seed {song.Seed}, {role} {letter} in section {section}");
            await Assert.That(reach.Kept).IsEqualTo(0).Because($"seed {song.Seed}, {role} {letter} in section {section}");
            await Assert.That(reach.PatternsElsewhere).IsEqualTo(0).Because($"seed {song.Seed}, {role} {letter} in section {section}");
            songs++;
            heard[reach.Heard] = heard.GetValueOrDefault(reach.Heard) + 1;
            part += reach.Part ? 1 : 0;
            elsewhere += reach.Elsewhere ? 1 : 0;
            others += reach.Others ? 1 : 0;
        }
        Console.WriteLine($"of {songs} songs' taken letters' bars, onsets or pitches changed in {heard.GetValueOrDefault(Heard.OnsetsOrPitches)}, velocities alone in "
                          + $"{heard.GetValueOrDefault(Heard.Velocity)}, nothing in {heard.GetValueOrDefault(Heard.Nothing)}; the part's other bars in the section changed in {part}, "
                          + $"the part out of it in {elsewhere}, another part in {others}");
        // seen at offset 0: onsets or pitches in 59 of 64, velocities alone in 5, nothing in 0; the part's other bars in the section 21,
        // the part out of it 10, another part 10
        await Assert.That(heard.GetValueOrDefault(Heard.OnsetsOrPitches)).IsGreaterThan(songs / 4);
    }

    /// <summary>
    ///     A bar pattern's take draws its seed through a key of its own: none a take of its part or its section of the same
    ///     number gives, nor another letter's; a riff's twin's is its riff's, and a letter not given keeps the seed.
    /// </summary>
    [Test]
    public async Task ALettersTake_DrawsApartFromItsPartsAndSections()
    {
        var chorus = new SectionKey(~(long)SectionRole.Chorus);
        const ulong seed = 12345;
        var takes = new SongTakes([new Take(chorus, TrackRole.Bass, 1, 0), new Take(chorus, TrackRole.Bass, 1, 1), new Take(chorus, TrackRole.RiffTwin, 1, 0)],
            ImmutableDictionary<int, TrackRole>.Empty);
        var (part, section) = (new SongTakes([new Take(chorus, TrackRole.Bass, 1, null)], ImmutableDictionary<int, TrackRole>.Empty),
            new SongTakes([new Take(chorus, null, 1, null)], ImmutableDictionary<int, TrackRole>.Empty));
        var taken = takes.ApplyLetter(seed, chorus, TrackRole.Bass, 0);
        await Assert.That(taken).IsNotEqualTo(seed);
        await Assert.That(taken).IsNotEqualTo(part.Apply(seed, chorus, TrackRole.Bass));
        await Assert.That(taken).IsNotEqualTo(section.Apply(seed, chorus, null));
        await Assert.That(taken).IsNotEqualTo(takes.ApplyLetter(seed, chorus, TrackRole.Bass, 1));
        await Assert.That(takes.ApplyLetter(seed, chorus, TrackRole.Bass, 2)).IsEqualTo(seed);
        await Assert.That(takes.ApplyLetter(seed, chorus, TrackRole.Riff, 0)).IsNotEqualTo(seed);
        await Assert.That(takes.ApplyLetter(seed, chorus, TrackRole.Riff, 0)).IsEqualTo(takes.ApplyLetter(seed, chorus, TrackRole.RiffTwin, 0));
        // and a letter's take leaves its part's streams as they were
        await Assert.That(takes.Apply(seed, chorus, TrackRole.Bass)).IsEqualTo(seed);
    }

    /// <summary>The song as its seed makes it: every note's track, start and pitches.</summary>
    private static IEnumerable<(int, double, string)> NotesOf(CorpusSong song) => song.Song.Notes!.SelectMany(t => t.Value.Select(n => (t.Key, n.Position, string.Join(",", n.Value.Pitches))));

    /// <summary>
    ///     A bar pattern's take the section does not play is not applied, the song as its seed makes it, and says why: a letter
    ///     past its part's patterns there, a part that plays nothing there, and a loop's bass, which plays the lines it loops.
    /// </summary>
    [Test]
    public async Task ALettersTakeTheSectionDoesNotPlay_IsNotApplied()
    {
        async Task NotApplied(CorpusSong song, Take take, string reason)
        {
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [take] });
            // told by its section, its part by the view's name and its letter, which the page finds the take by
            await Assert.That(taken.Song.Edits!.NotApplied.Select(x => (x.Edit, x.Section, x.Part, x.Letter)))
                .IsEquivalentTo([("take", (long?)take.Section.Value, (string?)GenreChoices.Name(take.Part!.Value.ToString()), take.Letter)]).Because($"seed {song.Seed}");
            await Assert.That(taken.Song.Edits!.NotApplied[0].Reason).Contains(reason).Because($"seed {song.Seed}, {take}");
            await Assert.That(NotesOf(taken).SequenceEqual(NotesOf(song))).IsTrue().Because($"seed {song.Seed}");
        }

        var first = TestCorpus.Get(0);
        var form = FormOf(first);
        var playing = SongViews.Make(first.Song, first.Rendered, first.Trace, first.VariantTrace).Appearances.First(x => x.Letters.ContainsKey(TrackRole.Drum));
        await NotApplied(first, new Take(form.KeyOf(playing.Id), TrackRole.Drum, 1, LettersOf(first)[(playing.Id, TrackRole.Drum)].Max() + 1), "no bar pattern");

        // a part with patterns drawn in a section none of whose appearances it plays in
        var resting = false;
        foreach (var song in TestCorpus.Stream(256))
            if (LettersOf(song).Keys.Select(x => ((int Section, TrackRole Part)?)x).FirstOrDefault(x => x!.Value.Part is not TrackRole.Bass and not TrackRole.Riff
                    && song.Map.Sections.Where(span => span.SectionId == x.Value.Section).ToArray() is { Length: > 0 } spans && spans.All(span => song.Resting(span).Contains(x.Value.Part))) is var (section, part))
            {
                await NotApplied(song, new Take(FormOf(song).KeyOf(section), part, 1, 0), "nothing of the");
                resting = true;
                break;
            }
        await Assert.That(resting).IsTrue().Because("a part resting in a section");

        // and a loop's bass, in a genre whose sections loop
        var looping = false;
        var loops = new SongOverrides(Genre: TestCorpus.Always(GenreChoices.Loop, "sections"));
        for (var seed = 0; seed < 64 && !looping; seed++)
        {
            var song = TestCorpus.Get(seed, loops);
            if (song.Trace.FirstOrDefault(x => x.Point == TracePoints.LinesFrom) is { } loop && !song.Absent.Contains(TrackRole.Bass))
            {
                await NotApplied(song, new Take(FormOf(song).KeyOf(loop.Section), TrackRole.Bass, 1, 0), "lines there");
                looping = true;
            }
        }
        await Assert.That(looping).IsTrue().Because("a loop's bass");
    }

    /// <summary>A take numbered below 1, a bar pattern's of no part or of no letter, or two at one address, fails the check, as the request does with a 400.</summary>
    [Test]
    public async Task ATakeThatIsNoTake_FailsItsCheck()
    {
        var key = new SectionKey(~(long)SectionRole.Chorus);
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, null, 0, null)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Bass, 1, null), new Take(key, TrackRole.Bass, 2, null)]).Check()).Throws<ArgumentException>();
        new SongOverrides(Takes: [new Take(key, null, 1, null), new Take(key, TrackRole.Bass, 0, null)]).Check();
        // a bar pattern's take of no part, of a letter outside A to Z, numbered 0, or two at a riff's address, its twin's its own
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, null, 1, 0)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Bass, 1, -1)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Bass, 1, 26)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Bass, 0, 0)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Riff, 1, 0), new Take(key, TrackRole.RiffTwin, 2, 0)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Bass, 1, 1), new Take(key, TrackRole.Bass, 2, 1)]).Check()).Throws<ArgumentException>();
        new SongOverrides(Takes: [new Take(key, TrackRole.Bass, 1, null), new Take(key, TrackRole.Bass, 2, 0), new Take(key, TrackRole.Bass, 1, 1)]).Check();
    }
}

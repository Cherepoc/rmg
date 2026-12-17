using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Takes;

/// <summary>Another take of a section's draws or a part's in it (<see cref="Take" />), as the editor asks for one.</summary>
public sealed class TakeTest
{
    private static SongStructure FormOf(CorpusSong song) => (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

    /// <summary>The takes a song could not apply, a set an edited corpus's song is given told apart.</summary>
    private static ImmutableArray<NotApplied> TakesNotApplied(CorpusSong song) => [..song.Song.Edits!.NotApplied.Where(x => x.Edit == "take")];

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
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Untaken))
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
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Untaken).Where(x => x.PlaysDrums))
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
        await Assert.That(kept.Apply(seed, chorus, TrackRole.Melody, null)).IsEqualTo(seed);
        await Assert.That(kept.Apply(seed, chorus, null, null)).IsNotEqualTo(seed);
        await Assert.That(kept.Apply(seed, chorus, TrackRole.Bass, null)).IsEqualTo(kept.Apply(seed, chorus, null, null));
        await Assert.That(kept.Apply(seed, verse, TrackRole.Melody, null)).IsEqualTo(seed);

        var own = new SongTakes([new Take(chorus, null, 1, null), new Take(chorus, TrackRole.Melody, 1, null), new Take(verse, null, 1, null)], ImmutableDictionary<int, TrackRole>.Empty);
        await Assert.That(own.Apply(seed, chorus, TrackRole.Melody, null)).IsNotEqualTo(own.Apply(seed, chorus, null, null));
        await Assert.That(own.Apply(seed, verse, null, null)).IsNotEqualTo(own.Apply(seed, chorus, null, null));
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

    /// <summary>Whether two songs' notes of the tracks given differ out of the spans given, and out of them beyond the bar before each, as 1s to count.</summary>
    private static (int Out, int Beyond) Out(CorpusSong song, CorpusSong taken, Func<int, bool> tracks, SectionSpan[] spans)
    {
        bool Before(double position) => spans.Any(x => position >= x.Start - song.Map.BarBefore(x.Start) - 1e-6 && position < x.Start);
        int Differ(Func<double, bool> at) => NotesOf(song, tracks, at).SequenceEqual(NotesOf(taken, tracks, at)) ? 0 : 1;
        bool Outside(double position) => !spans.Any(x => x.IsWithin(position));
        return (Differ(Outside), Differ(x => Outside(x) && !Before(x)));
    }

    private static (int, int) Add((int, int) a, (int, int) b) => (a.Item1 + b.Item1, a.Item2 + b.Item2);

    /// <summary>Counts the song streams whose seeds a take drew again, by the stream.</summary>
    private static void Count(Dictionary<SongStream, int> counts, CorpusSong taken)
    {
        foreach (var stream in Taken(taken).Where(x => x.Taken != x.Own).Select(x => x.Stream))
            counts[stream] = counts.GetValueOrDefault(stream) + 1;
    }

    /// <summary>
    ///     How far a drums' take across the song reaches into a song: the song streams' seeds it draws again, by the stream,
    ///     the most drawn named, and the songs whose pitched parts change, over the songs with drums.
    /// </summary>
    private static (int Drummed, Dictionary<SongStream, int> Seeds, string[] Top, int Pitched) AcrossReach(int count)
    {
        var (drummed, pitched, seeds) = (0, 0, new Dictionary<SongStream, int>());
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(count).Select(TestCorpus.Untaken).Where(x => x.PlaysDrums))
        {
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(null, TrackRole.Drum, 1, null)] });
            drummed++;
            Count(seeds, taken);
            pitched += NotesOf(song, x => !song.Song.IsDrum(x), _ => true).SequenceEqual(NotesOf(taken, x => !song.Song.IsDrum(x), _ => true)) ? 0 : 1;
        }
        return (drummed, seeds, [..seeds.OrderByDescending(x => x.Value).Take(8).Select(x => $"{x.Key} {x.Value / (double)drummed:F1}")], pitched);
    }

    /// <summary>
    ///     How far a concern's take of the middle section reaches into a song, by the concern: the song streams' seeds it draws
    ///     again, which only a section's every draw takes, and the songs whose notes out of it change, and beyond the bar
    ///     before each of its appearances.
    /// </summary>
    private static Dictionary<TakeConcern, (int Seeds, (int Out, int Beyond) Spill)> ConcernReach(int count)
    {
        var reach = Enum.GetValues<TakeConcern>().ToDictionary(x => x, _ => (Seeds: 0, Spill: (0, 0)));
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(count).Select(TestCorpus.Untaken))
        {
            var form = FormOf(song);
            var id = form.SectionIds[form.SectionIds.Length / 2];
            foreach (var concern in Enum.GetValues<TakeConcern>())
            {
                var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(id), null, 1, null) { Concern = concern }] });
                var (seeds, spill) = reach[concern];
                reach[concern] = (seeds + Taken(taken).Count(x => x.Taken != x.Own), Add(spill, Out(song, taken, _ => true, [..song.Map.Sections.Where(x => x.SectionId == id)])));
            }
        }
        return reach;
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
        var (drummed, acrossSeeds, acrossStreams, pitched) = AcrossReach(64);
        Console.WriteLine($"a drums' take across the song: {acrossSeeds.Values.Sum() / (double)drummed:F1} seeds a song drawn again, of {acrossSeeds.Count} streams; "
                          + $"the pitched parts changed in {pitched} of {drummed} songs; {string.Join(", ", acrossStreams)}");
        foreach (var (concern, (seeds, spill)) in ConcernReach(64))
            Console.WriteLine($"a {concern} take: {seeds / 64.0:F1} song seeds a song drawn again; notes out of the section changed in {spill.Out} of 64 songs, beyond the bar before it in {spill.Beyond}");
        await Task.CompletedTask;
    }

    /// <summary>A take of a section the song does not play is not applied, the song as its seed makes it, and says why.</summary>
    [Test]
    public async Task ATakeOfASectionNotPlayed_IsNotApplied()
    {
        var song = TestCorpus.Untaken(TestCorpus.Get(0));
        var missing = Enum.GetValues<SectionRole>().Select(x => new SectionKey(~(long)x)).First(x => !FormOf(song).SectionIds.Any(id => FormOf(song).KeyOf(id) == x));
        var taken = TestCorpus.Get(0, song.Overrides with { Takes = [new Take(missing, null, 1, null)] });
        await Assert.That(TakesNotApplied(taken).Select(x => (x.Edit, x.Section, x.Part, x.Letter))).IsEquivalentTo([("take", (long?)missing.Value, (string?)null, (int?)null)]);
        IEnumerable<(int, double, string)> Notes(CorpusSong x) => x.Song.Notes!.SelectMany(t => t.Value.Select(n => (t.Key, n.Position, string.Join(",", n.Value.Pitches))));
        await Assert.That(Notes(taken).SequenceEqual(Notes(song))).IsTrue();
        // a concern's told by its name, which the page finds the take by
        var chords = TestCorpus.Get(0, song.Overrides with { Takes = [new Take(missing, null, 1, null) { Concern = TakeConcern.Chords }] });
        await Assert.That(TakesNotApplied(chords).Select(x => (x.Edit, x.Section, x.Part, x.Concern))).IsEquivalentTo([("take", (long?)missing.Value, (string?)null, (string?)"chords")]);
    }

    /// <summary>
    ///     A take's seed is mixed through a domain no stream or place is: a 64-bit constant, none of the song's or a section's
    ///     streams' numbers, nor a place's (a track, a facet or an id), all of them small, so that a take draws apart from
    ///     every draw of the song's.
    /// </summary>
    [Test]
    public async Task ATakesDomain_IsNoStreamNorPlace()
    {
        foreach (var domain in new[] { SongTakes.TakeDomain, SongTakes.LetterDomain, SongTakes.ConcernDomain })
        {
            await Assert.That(domain).IsGreaterThan((long)uint.MaxValue);
            await Assert.That(Enum.GetValues<SongStream>().Select(x => (long)x)).DoesNotContain(domain);
        }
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
            await Assert.That(TakesNotApplied(taken)).IsEmpty().Because($"seed {song.Seed}, {role} {letter} in section {section}: {string.Join("; ", TakesNotApplied(taken).Select(x => x.Reason))}");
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
        await Assert.That(taken).IsNotEqualTo(part.Apply(seed, chorus, TrackRole.Bass, null));
        await Assert.That(taken).IsNotEqualTo(section.Apply(seed, chorus, null, null));
        await Assert.That(taken).IsNotEqualTo(takes.ApplyLetter(seed, chorus, TrackRole.Bass, 1));
        await Assert.That(takes.ApplyLetter(seed, chorus, TrackRole.Bass, 2)).IsEqualTo(seed);
        await Assert.That(takes.ApplyLetter(seed, chorus, TrackRole.Riff, 0)).IsNotEqualTo(seed);
        await Assert.That(takes.ApplyLetter(seed, chorus, TrackRole.Riff, 0)).IsEqualTo(takes.ApplyLetter(seed, chorus, TrackRole.RiffTwin, 0));
        // and a letter's take leaves its part's streams as they were
        await Assert.That(takes.Apply(seed, chorus, TrackRole.Bass, null)).IsEqualTo(seed);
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
            await Assert.That(TakesNotApplied(taken).Select(x => (x.Edit, x.Section, x.Part, x.Letter)))
                .IsEquivalentTo([("take", take.Section?.Value, (string?)GenreChoices.Name(take.Part!.Value.ToString()), take.Letter)]).Because($"seed {song.Seed}");
            await Assert.That(TakesNotApplied(taken)[0].Reason).Contains(reason).Because($"seed {song.Seed}, {take}");
            await Assert.That(NotesOf(taken).SequenceEqual(NotesOf(song))).IsTrue().Because($"seed {song.Seed}");
        }

        // each song as no take has it, an edited corpus's own left out
        var first = TestCorpus.Untaken(TestCorpus.Get(0));
        var form = FormOf(first);
        var playing = SongViews.Make(first.Song, first.Rendered, first.Trace, first.VariantTrace).Appearances.First(x => x.Letters.ContainsKey(TrackRole.Drum));
        await NotApplied(first, new Take(form.KeyOf(playing.Id), TrackRole.Drum, 1, LettersOf(first)[(playing.Id, TrackRole.Drum)].Max() + 1), "no bar pattern");

        // a part with patterns drawn in a section none of whose appearances it plays in
        var resting = false;
        foreach (var song in TestCorpus.Stream(256).Select(TestCorpus.Untaken))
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
            var song = TestCorpus.Untaken(TestCorpus.Get(seed, loops));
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
        // a section's take of a riff's twin its riff's, so that two at one address are refused
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Riff, 1, null), new Take(key, TrackRole.RiffTwin, 2, null)]).Check()).Throws<ArgumentException>();
        // a concern's of a part or a letter, of no concern, numbered below 0, or two at one address, its appearance's apart
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Bass, 1, null) { Concern = TakeConcern.Chords }]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Bass, 1, 0) { Concern = TakeConcern.Plays }]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, null, 1, null) { Concern = (TakeConcern)9 }]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, null, -1, null) { Concern = TakeConcern.Chords }]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, null, 1, null) { Concern = TakeConcern.Chords }, new Take(key, null, 2, null) { Concern = TakeConcern.Chords }]).Check())
            .Throws<ArgumentException>();
        new SongOverrides(Takes:
        [
            new Take(key, null, 1, null), new Take(key, null, 0, null) { Concern = TakeConcern.Chords }, new Take(key, null, 2, null) { Concern = TakeConcern.Plays },
            new Take(key, null, 0, null) { Concern = TakeConcern.Chords, Appearance = new Appearance(1, 0) }
        ]).Check();
        // a part's across the song numbered 0, of no part, of a letter, a concern or an appearance, or two of one part, a riff's
        // twin's its riff's
        await Assert.That(() => new SongOverrides(Takes: [new Take(null, TrackRole.Bass, 0, null)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(null, null, 1, null)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(null, TrackRole.Bass, 1, 0)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(null, null, 1, null) { Concern = TakeConcern.Chords }]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(null, TrackRole.Bass, 1, null) { Appearance = new Appearance(0, 0) }]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(null, TrackRole.Bass, 1, null), new Take(null, TrackRole.Bass, 2, null)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(null, TrackRole.Riff, 1, null), new Take(null, TrackRole.RiffTwin, 2, null)]).Check()).Throws<ArgumentException>();
        new SongOverrides(Takes: [new Take(null, TrackRole.Bass, 1, null), new Take(key, TrackRole.Bass, 0, null), new Take(null, TrackRole.Drum, 2, null), new Take(key, null, 1, null)]).Check();
        // a fill's of no section, of a part but the drums', of a letter or a concern, numbered 0, or two at one address
        await Assert.That(() => new SongOverrides(Takes: [new Take(null, TrackRole.Drum, 1, null) { Fill = true }]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Bass, 1, null) { Fill = true }]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, null, 1, null) { Fill = true }]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Drum, 1, 0) { Fill = true }]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Drum, 0, null) { Fill = true }]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Drum, 1, null) { Fill = true }, new Take(key, TrackRole.Drum, 2, null) { Fill = true }]).Check())
            .Throws<ArgumentException>();
        new SongOverrides(Takes:
        [
            new Take(key, TrackRole.Drum, 1, null) { Fill = true }, new Take(key, TrackRole.Drum, 1, null), new Take(key, TrackRole.Drum, 2, null) { Fill = true, Appearance = new Appearance(1, 0) }
        ]).Check();
    }

    /// <summary>Every section stream is a part's, of a concern or neither, by an exhaustive switch each, never both, and one drawn by a track of none.</summary>
    [Test]
    public async Task EverySectionStream_IsAPartsOrAConcernsOrNeither()
    {
        foreach (var stream in Enum.GetValues<SectionStream>())
        {
            var (part, concern) = (SongTakes.PartOf(stream), SongTakes.ConcernOf(stream));
            await Assert.That(part is not null && concern is not null).IsFalse().Because($"{stream}");
            await Assert.That(SongTakes.IsByTrack(stream) && concern is not null).IsFalse().Because($"{stream}");
        }
        await Assert.That(SongTakes.ConcernOf(SectionStream.Progression)).IsEqualTo(TakeConcern.Chords);
        await Assert.That(SongTakes.ConcernOf(SectionStream.Arrangement)).IsEqualTo(TakeConcern.Plays);
        await Assert.That(SongTakes.ConcernOf(SectionStream.BarStates)).IsNull();
    }

    /// <summary>
    ///     A concern's take wins over its section's take for the streams of its concern, an appearance's own before every
    ///     appearance's: the appearance's concern, the appearance's every draw, every appearance's concern, every appearance's
    ///     every draw; it leaves a part's streams and another concern's to them, draws apart from a section's take and another
    ///     concern's of its number, and its take 0 keeps the original.
    /// </summary>
    [Test]
    public async Task AConcernsTake_WinsForItsStreams_InItsOrder_AndDrawsApart()
    {
        var (chorus, second) = (new SectionKey(~(long)SectionRole.Chorus), new Appearance(1, 0));
        const ulong seed = 12345;
        var none = ImmutableDictionary<int, TrackRole>.Empty;
        SongTakes Of(params Take[] takes) => new(takes, none);
        Take Section(long number, Appearance? at = null) => new(chorus, null, number, null) { Appearance = at };
        Take Chords(long number, Appearance? at = null) => new(chorus, null, number, null) { Concern = TakeConcern.Chords, Appearance = at };
        // a take for one appearance names the same draw as the take for every appearance of its number
        ulong Drawn(Take take, TrackRole? part, TakeConcern? concern) => Of(take with { Appearance = null }).Apply(seed, chorus, part, concern);

        var all = Of(Section(2), Chords(3), Section(4, second), Chords(5, second));
        await Assert.That(all.At(second).Apply(seed, chorus, null, TakeConcern.Chords)).IsEqualTo(Drawn(Chords(5), null, TakeConcern.Chords));
        await Assert.That(all.At(second).Apply(seed, chorus, null, TakeConcern.Plays)).IsEqualTo(Drawn(Section(4), null, null));
        await Assert.That(all.At(second).Apply(seed, chorus, null, null)).IsEqualTo(Drawn(Section(4), null, null));
        await Assert.That(all.Apply(seed, chorus, null, TakeConcern.Chords)).IsEqualTo(Drawn(Chords(3), null, TakeConcern.Chords));
        await Assert.That(all.Apply(seed, chorus, null, TakeConcern.Plays)).IsEqualTo(Drawn(Section(2), null, null));
        await Assert.That(all.Apply(seed, chorus, TrackRole.Melody, null)).IsEqualTo(Drawn(Section(2), null, null));
        // the appearance's every draw over every appearance's concern
        await Assert.That(Of(Chords(3), Section(4, second)).At(second).Apply(seed, chorus, null, TakeConcern.Chords)).IsEqualTo(Drawn(Section(4), null, null));
        await Assert.That(Of(Chords(3), Section(4, second)).HasOwn(chorus, second)).IsTrue();
        await Assert.That(Of(Chords(5, second)).HasOwn(chorus, second)).IsTrue();

        // apart from a section's take and another concern's of the same number, and as it was without a section's take
        var one = Drawn(Chords(1), null, TakeConcern.Chords);
        await Assert.That(one).IsNotEqualTo(seed);
        await Assert.That(one).IsNotEqualTo(Drawn(Section(1), null, null));
        await Assert.That(one).IsNotEqualTo(Of(new Take(chorus, null, 1, null) { Concern = TakeConcern.Plays }).Apply(seed, chorus, null, TakeConcern.Plays));
        await Assert.That(Of(Chords(1)).Apply(seed, chorus, null, null)).IsEqualTo(seed);
        // its take 0 keeps the original under the section's take, which still takes the rest
        var kept = Of(Section(1), Chords(0));
        await Assert.That(kept.Apply(seed, chorus, null, TakeConcern.Chords)).IsEqualTo(seed);
        await Assert.That(kept.Apply(seed, chorus, null, TakeConcern.Plays)).IsEqualTo(Drawn(Section(1), null, null));
        // and a concern's take of a part or a letter is none
        await Assert.That(() => Of(new Take(chorus, TrackRole.Bass, 1, null) { Concern = TakeConcern.Chords })).Throws<ArgumentException>();
    }

    /// <summary>
    ///     A part's take across the song (no section) comes after every take of a section: a section's take, its part's, that
    ///     part's take 0 and an appearance's own beat it there, and elsewhere it draws the part's streams again; a section's
    ///     stream's own seed in, the same draw out wherever the section, so that its section's own seed makes it its own; apart
    ///     from a section's take of its part of the same number; a riff's twin's its riff's; no other part's nor a stream its
    ///     parts share.
    /// </summary>
    [Test]
    public async Task APartsTakeAcrossTheSong_ComesAfterEverySectionsTake_AndDrawsApart()
    {
        var (chorus, verse, second) = (new SectionKey(~(long)SectionRole.Chorus), new SectionKey(~(long)SectionRole.Verse), new Appearance(1, 0));
        const ulong seed = 12345;
        var none = ImmutableDictionary<int, TrackRole>.Empty;
        SongTakes Of(params Take[] takes) => new(takes, none);
        var across = Of(new Take(null, TrackRole.Melody, 2, null));
        var drawn = across.Apply(seed, chorus, TrackRole.Melody, null);
        await Assert.That(drawn).IsNotEqualTo(seed);
        await Assert.That(across.Apply(seed, verse, TrackRole.Melody, null)).IsEqualTo(drawn);
        await Assert.That(drawn).IsNotEqualTo(Of(new Take(chorus, TrackRole.Melody, 2, null)).Apply(seed, chorus, TrackRole.Melody, null));
        await Assert.That(across.Apply(seed, chorus, TrackRole.Bass, null)).IsEqualTo(seed);
        await Assert.That(across.Apply(seed, chorus, null, null)).IsEqualTo(seed);
        await Assert.That(across.Apply(seed, chorus, null, TakeConcern.Chords)).IsEqualTo(seed);
        // a section's take, its part's, its part's take 0 and an appearance's own beat it there, the other sections keeping it
        var section = Of(new Take(null, TrackRole.Melody, 2, null), new Take(chorus, null, 1, null));
        await Assert.That(section.Apply(seed, chorus, TrackRole.Melody, null)).IsEqualTo(Of(new Take(chorus, null, 1, null)).Apply(seed, chorus, TrackRole.Melody, null));
        await Assert.That(section.Apply(seed, verse, TrackRole.Melody, null)).IsEqualTo(drawn);
        await Assert.That(Of(new Take(null, TrackRole.Melody, 2, null), new Take(chorus, TrackRole.Melody, 0, null)).Apply(seed, chorus, TrackRole.Melody, null)).IsEqualTo(seed);
        await Assert.That(Of(new Take(null, TrackRole.Melody, 2, null), new Take(chorus, TrackRole.Melody, 3, null)).Apply(seed, chorus, TrackRole.Melody, null))
            .IsEqualTo(Of(new Take(chorus, TrackRole.Melody, 3, null)).Apply(seed, chorus, TrackRole.Melody, null));
        var own = Of(new Take(null, TrackRole.Melody, 2, null), new Take(chorus, null, 1, null) { Appearance = second });
        await Assert.That(own.At(second).Apply(seed, chorus, TrackRole.Melody, null)).IsEqualTo(Of(new Take(chorus, null, 1, null)).Apply(seed, chorus, TrackRole.Melody, null));
        await Assert.That(own.At(new Appearance(0, 0)).Apply(seed, chorus, TrackRole.Melody, null)).IsEqualTo(drawn);
        await Assert.That(own.HasOwn(chorus, new Appearance(0, 0))).IsFalse();
        // a riff's twin's its riff's
        await Assert.That(Of(new Take(null, TrackRole.RiffTwin, 1, null)).Apply(seed, chorus, TrackRole.Riff, null))
            .IsEqualTo(Of(new Take(null, TrackRole.Riff, 1, null)).Apply(seed, chorus, TrackRole.Riff, null));
        await Assert.That(Of(new Take(chorus, TrackRole.RiffTwin, 1, null)).Apply(seed, chorus, TrackRole.Riff, null))
            .IsEqualTo(Of(new Take(chorus, TrackRole.Riff, 1, null)).Apply(seed, chorus, TrackRole.Riff, null)).And.IsNotEqualTo(seed);
        // and none of no part, of a letter, a concern or an appearance
        await Assert.That(() => Of(new Take(null, null, 1, null))).Throws<ArgumentException>();
        await Assert.That(() => Of(new Take(null, TrackRole.Bass, 1, 0))).Throws<ArgumentException>();
        await Assert.That(() => Of(new Take(null, TrackRole.Bass, 1, null) { Appearance = second })).Throws<ArgumentException>();
    }

    /// <summary>
    ///     A fill's take nests on the drums' seed as their take or their section's has it: it draws a line's seed again where
    ///     given, the appearance's own before every appearance's, apart from the drums' take and their letters' of its number,
    ///     and leaves every stream's seed, and a section without one, as they were; it makes no appearance a variant.
    /// </summary>
    [Test]
    public async Task AFillsTake_NestsOnTheDrumsSeed_AndDrawsApart()
    {
        var (chorus, verse, second) = (new SectionKey(~(long)SectionRole.Chorus), new SectionKey(~(long)SectionRole.Verse), new Appearance(1, 0));
        const ulong seed = 12345;
        var none = ImmutableDictionary<int, TrackRole>.Empty;
        SongTakes Of(params Take[] takes) => new(takes, none);
        Take Fill(long number, Appearance? at = null) => new(chorus, TrackRole.Drum, number, null) { Fill = true, Appearance = at };
        var one = Of(Fill(1));
        var drawn = one.ApplyFill(seed, chorus);
        await Assert.That(drawn).IsNotEqualTo(seed);
        await Assert.That(one.ApplyFill(seed, verse)).IsEqualTo(seed);
        await Assert.That(one.ApplyFill(seed + 1, chorus)).IsNotEqualTo(drawn);
        await Assert.That(drawn).IsNotEqualTo(Of(new Take(chorus, TrackRole.Drum, 1, null)).Apply(seed, chorus, TrackRole.Drum, null));
        await Assert.That(drawn).IsNotEqualTo(Of(new Take(chorus, TrackRole.Drum, 1, 0)).ApplyLetter(seed, chorus, TrackRole.Drum, 0));
        await Assert.That(one.Apply(seed, chorus, TrackRole.Drum, null)).IsEqualTo(seed);
        // the appearance's own before every appearance's, one number one draw
        var both = Of(Fill(1), Fill(2, second));
        await Assert.That(both.At(second).ApplyFill(seed, chorus)).IsEqualTo(Of(Fill(2)).ApplyFill(seed, chorus));
        await Assert.That(both.At(new Appearance(0, 0)).ApplyFill(seed, chorus)).IsEqualTo(drawn);
        await Assert.That(both.HasOwn(chorus, second)).IsFalse();
        // and none of no section, of another part, or of a letter
        await Assert.That(() => Of(new Take(null, TrackRole.Drum, 1, null) { Fill = true })).Throws<ArgumentException>();
        await Assert.That(() => Of(new Take(chorus, TrackRole.Bass, 1, null) { Fill = true })).Throws<ArgumentException>();
        await Assert.That(() => Of(new Take(chorus, TrackRole.Drum, 1, 0) { Fill = true })).Throws<ArgumentException>();
    }

    /// <summary>The drums' decision at every line, by its position, as the trace has them, written out structurally.</summary>
    private static Dictionary<double, string> FillDecisions(CorpusSong song) => song.Trace.Where(x => x.Point == TracePoints.FillDecision)
        .Select(x => (FillDecision)x.Value!).GroupBy(x => Math.Round(x.Line, 6)).ToDictionary(x => x.Key, x => string.Join(" | ", x.Select(d => Shape(d, 0))));

    /// <summary>
    ///     A fill's take of the middle section draws the drums' decision at the line into each of its appearances again and
    ///     leaves every other line's as it was; it draws the fill into it otherwise in most songs. How far its notes reach is
    ///     measured: the drums and the pitched parts out of the bar before each of its appearances and their first beat.
    /// </summary>
    [Test]
    public async Task AFillsTake_DrawsTheFillIntoItsSectionAgain_EveryOtherLineAsItWas()
    {
        var (songs, otherwise, drums, pitched, none) = (0, 0, 0, 0, 0);
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Untaken).Where(x => x.PlaysDrums))
        {
            var form = FormOf(song);
            var id = form.SectionIds[form.SectionIds.Length / 2];
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(id), TrackRole.Drum, 1, null) { Fill = true }] });
            // none where no fill can lead into any of its appearances, the song as it was
            if (TakesNotApplied(taken) is [{ Reason: var reason }])
            {
                await Assert.That(reason).Contains("no fill can lead into it").Because($"seed {song.Seed}");
                await Assert.That(NotesOf(taken).SequenceEqual(NotesOf(song))).IsTrue().Because($"seed {song.Seed}");
                none++;
                continue;
            }
            await Assert.That(TakesNotApplied(taken)).IsEmpty().Because($"seed {song.Seed}");
            var lines = song.Map.Sections.Where(x => x.SectionId == id).Select(x => Math.Round(x.Start, 6)).ToHashSet();
            var (before, after) = (FillDecisions(song), FillDecisions(taken));
            await Assert.That(after.Keys.Order()).IsEquivalentTo(before.Keys.Order()).Because($"seed {song.Seed}");
            foreach (var (line, decision) in before.Where(x => !lines.Contains(x.Key)))
                await Assert.That(after[line]).IsEqualTo(decision).Because($"seed {song.Seed} at {line}");
            songs++;
            otherwise += before.Where(x => lines.Contains(x.Key)).Any(x => after[x.Key] != x.Value) ? 1 : 0;
            // the notes out of the bar before each line into the section and the line itself, where the fill and its landing play
            bool Outside(double position) => !song.Map.Sections.Where(x => x.SectionId == id)
                .Any(x => position >= x.Start - song.Map.BarBefore(x.Start) - 1e-6 && position <= x.Start + 1e-6);
            drums += NotesOf(song, song.Song.IsDrum, Outside).SequenceEqual(NotesOf(taken, song.Song.IsDrum, Outside)) ? 0 : 1;
            pitched += NotesOf(song, x => !song.Song.IsDrum(x), Outside).SequenceEqual(NotesOf(taken, x => !song.Song.IsDrum(x), Outside)) ? 0 : 1;
        }
        Console.WriteLine($"{otherwise} of {songs} songs' fills into the section drawn otherwise; out of the bar before it and its first beat, the drums changed in {drums}, "
                          + $"the pitched parts in {pitched}; not applied where no fill can lead into it in {none}");
        // seen 59 of 60 at offset 0, 4 not applied; out of the bar before and the first beat the drums in 6, a drum never heard landed at
        // another line (FillGenerator.LandTheUnheard), and the pitched parts in 4, a kick-out's bass over a drop's build longer
        // than a bar and velocities alone, by a hundredth or two
        await Assert.That(otherwise).IsGreaterThan(songs / 2);
    }

    /// <summary>
    ///     A fill's take of one appearance, the second of the middle section where it plays twice or more, draws the drums'
    ///     decision at that appearance's line again and leaves every other line's as it was, the section's other appearances'
    ///     among them; it draws the fill there otherwise in most songs. One where no fill can lead into it is not applied.
    /// </summary>
    [Test]
    public async Task AnAppearancesFillTake_DrawsItsLineAgain_TheSectionsOtherAppearancesAsTheyWere()
    {
        var (songs, otherwise, none) = (0, 0, 0);
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Untaken).Where(x => x.PlaysDrums))
        {
            var form = FormOf(song);
            var id = form.SectionIds[form.SectionIds.Length / 2];
            var spans = song.Map.Sections.Select((span, index) => (span, index)).Where(x => x.span.SectionId == id).ToArray();
            if (spans.Length < 2)
                continue;
            var identities = (ImmutableArray<(int Ordinal, int Copy)>)song.Trace.Single(x => x.Point == TracePoints.AppearanceIdentities).Value!;
            var (span, index) = spans[1];
            var taken = TestCorpus.Get(song.Seed, song.Overrides with
            {
                Takes = [new Take(form.KeyOf(id), TrackRole.Drum, 1, null) { Fill = true, Appearance = new Appearance(identities[index].Ordinal, identities[index].Copy) }]
            });
            if (TakesNotApplied(taken) is [{ Reason: var reason }])
            {
                await Assert.That(reason).Contains("no fill can lead into it").Because($"seed {song.Seed}");
                await Assert.That(NotesOf(taken).SequenceEqual(NotesOf(song))).IsTrue().Because($"seed {song.Seed}");
                none++;
                continue;
            }
            await Assert.That(TakesNotApplied(taken)).IsEmpty().Because($"seed {song.Seed}");
            var line = Math.Round(span.Start, 6);
            var (before, after) = (FillDecisions(song), FillDecisions(taken));
            await Assert.That(after.Keys.Order()).IsEquivalentTo(before.Keys.Order()).Because($"seed {song.Seed}");
            foreach (var (at, decision) in before.Where(x => x.Key != line))
                await Assert.That(after[at]).IsEqualTo(decision).Because($"seed {song.Seed} at {at}");
            songs++;
            otherwise += after[line] != before[line] ? 1 : 0;
        }
        Console.WriteLine($"{otherwise} of {songs} songs' fills into one appearance drawn otherwise, {none} not applied where no fill can lead into it");
        // seen 54 of 55 at offset 0, 4 not applied
        await Assert.That(otherwise).IsGreaterThan(songs / 2);
    }

    /// <summary>
    ///     A fill's take of the song's first appearance is not applied where no fill can lead into it, the song as its seed
    ///     makes it: a cold start or a count-in, whose line lands alone, and a first section whose drums rest or come in late;
    ///     where it is applied, a line is there, after an intro the drums fill out of.
    /// </summary>
    [Test]
    public async Task AFillsTakeOfTheFirstAppearance_IsNotAppliedWhereNoFillCanLeadIntoIt()
    {
        var (applied, notApplied) = (0, 0);
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Untaken).Where(x => x.PlaysDrums))
        {
            var form = FormOf(song);
            var key = form.KeyOf(song.Map.Sections[0].SectionId);
            // the appearance the song plays first, by what it is, which an edited order may have played later in the base
            var (ordinal, copy) = ((ImmutableArray<(int Ordinal, int Copy)>)song.Trace.Single(x => x.Point == TracePoints.AppearanceIdentities).Value!)[0];
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(key, TrackRole.Drum, 1, null) { Fill = true, Appearance = new Appearance(ordinal, copy) }] });
            var told = TakesNotApplied(taken);
            if (song.Map.Intro.Kind is IntroKind.Cold or IntroKind.CountIn)
                await Assert.That(told).IsNotEmpty().Because($"seed {song.Seed}, {song.Map.Intro.Kind}");
            if (told.IsEmpty)
            {
                await Assert.That(FillDecisions(song).ContainsKey(Math.Round(song.Map.Sections[0].Start, 6))).IsTrue().Because($"seed {song.Seed}");
                applied++;
                continue;
            }
            await Assert.That(told.Select(x => (x.Edit, x.Section, x.Part, x.Fill))).IsEquivalentTo([("take", (long?)key.Value, (string?)"drum", (bool?)true)]).Because($"seed {song.Seed}");
            await Assert.That(told[0].Reason).Contains("no fill can lead into it").Because($"seed {song.Seed}");
            await Assert.That(NotesOf(taken).SequenceEqual(NotesOf(song))).IsTrue().Because($"seed {song.Seed}");
            notApplied++;
        }
        Console.WriteLine($"a fill's take of the first appearance applied in {applied} songs, not applied in {notApplied}");
        // seen 12 and 52 at offset 0
        await Assert.That(notApplied).IsGreaterThan(0);
    }

    /// <summary>In a song whose drums mark its form, whose marks replace the fills, the view shows no fill and a fill's take is not applied, the song as its seed makes it.</summary>
    [Test]
    public async Task InASongWhoseDrumsMarkTheForm_NoFillIsShown_AndAFillsTakeIsNotApplied()
    {
        var marking = new Genre(ImmutableDictionary<string, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty
            .Add(GenreChoices.DrumJob.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add("marks", new(1, 1, 1))));
        var song = TestCorpus.Stream(16).Select(x => TestCorpus.Untaken(TestCorpus.Get(x.Seed, new SongOverrides(Genre: marking)))).First(x => x.PlaysDrums);
        await Assert.That((DrumJob)song.Trace.Single(x => x.Point == TracePoints.DrumJob).Value!).IsEqualTo(DrumJob.Marks);
        await Assert.That(SongViews.Make(song.Song, song.Rendered, song.Trace, song.VariantTrace).Appearances.All(x => x.Fill is null)).IsTrue();
        var key = FormOf(song).KeyOf(song.Map.Sections[^1].SectionId);
        var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(key, TrackRole.Drum, 1, null) { Fill = true }] });
        await Assert.That(TakesNotApplied(taken).Select(x => x.Reason)).IsEquivalentTo(["the song's drums mark its form, playing no fills"]);
        await Assert.That(NotesOf(taken).SequenceEqual(NotesOf(song))).IsTrue();
    }

    /// <summary>A fill's take in a song without drums is not applied, the song as its seed makes it, and says why, by its section, the drums and the fill.</summary>
    [Test]
    public async Task AFillsTakeInASongWithoutDrums_IsNotApplied()
    {
        var song = TestCorpus.Untaken(TestCorpus.Get(0, new SongOverrides(Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.Drum, false))));
        var key = FormOf(song).KeyOf(FormOf(song).SectionIds[0]);
        var taken = TestCorpus.Get(0, song.Overrides with { Takes = [new Take(key, TrackRole.Drum, 1, null) { Fill = true }] });
        await Assert.That(TakesNotApplied(taken).Select(x => (x.Edit, x.Section, x.Part, x.Fill))).IsEquivalentTo([("take", (long?)key.Value, (string?)"drum", (bool?)true)]);
        await Assert.That(TakesNotApplied(taken)[0].Reason).Contains("no drums");
        await Assert.That(NotesOf(taken).SequenceEqual(NotesOf(song))).IsTrue();
    }

    /// <summary>
    ///     The view's fill into each appearance is the drums' decision at its start where a fill plays, its bar the one the fill
    ///     starts in, and none where none plays or the drums mark the form.
    /// </summary>
    [Test]
    public async Task TheViewsFillIntoAnAppearance_IsTheFillAtItsStart()
    {
        var (fills, appearances) = (0, 0);
        foreach (var song in TestCorpus.Stream(16))
        {
            var view = SongViews.Make(song.Song, song.Rendered, song.Trace, song.VariantTrace);
            // read from the song's entries and its variants', as the view reads them; the fills stage records none as a variant's
            var marks = (DrumJob)song.Trace.Single(x => x.Point == TracePoints.DrumJob).Value! == DrumJob.Marks;
            var decisions = marks ? [] : song.Trace.Concat(song.VariantTrace).Where(x => x.Point == TracePoints.FillDecision).Select(x => (FillDecision)x.Value!).ToArray();
            for (var index = 0; index < view.Appearances.Length; index++)
            {
                var start = song.Map.Sections[index].Start;
                var fill = decisions.FirstOrDefault(x => Math.Abs(x.Line - start) < 1e-6 && x.Span > 0);
                var shown = view.Appearances[index].Fill;
                appearances++;
                await Assert.That(shown is not null).IsEqualTo(fill is not null).Because($"seed {song.Seed}, appearance {index}");
                if (shown is null)
                    continue;
                fills++;
                await Assert.That(shown.End).IsEqualTo(view.Appearances[index].Start).Within(1e-6).Because($"seed {song.Seed}, appearance {index}");
                await Assert.That(view.Bars[shown.Bar]).IsLessThanOrEqualTo(shown.Start + 1e-6);
                await Assert.That(shown.Bar + 1 == view.Bars.Length || view.Bars[shown.Bar + 1] > shown.Start + 1e-6).IsTrue().Because($"seed {song.Seed}, appearance {index}");
            }
        }
        Console.WriteLine($"{fills} of {appearances} appearances with a fill into them");
        await Assert.That(fills).IsGreaterThan(0);
    }

    /// <summary>A song's bar patterns' states, by track, section and bar of the pattern, as its trace has them.</summary>
    private static ILookup<(int Track, int Section, int Bar), StateMap> PatternStates(CorpusSong song) => song.Trace.Where(e => e.Point == TracePoints.BarPattern)
        .ToLookup(e => (e.Track, e.Section, e.Bar), e => e.StateMap);

    /// <summary>
    ///     A drums' take across the song, with the drums' take 0 in the song's first section, draws again every song stream of
    ///     the drums' placed in every other section and no other, and leaves every pitched part's bar patterns as they were; it
    ///     draws the drums' bar patterns otherwise in most of the other sections they play in. The first section's drums are
    ///     measured, not held: the song's drums covered across its sections (<see cref="DrumCoverage" />) may move a drum into
    ///     or out of it when the other sections' kits change.
    /// </summary>
    [Test]
    public async Task APartsTakeAcrossTheSong_DrawsThePartAgainInEverySection_ASectionsOwnTakeBeatingIt()
    {
        var (songs, sections, otherwise, kept) = (0, 0, 0, 0);
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Untaken).Where(x => x.PlaysDrums))
        {
            var form = FormOf(song);
            var (first, key) = (form.SectionIds[0], form.KeyOf(form.SectionIds[0]));
            var made = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(null, TrackRole.Drum, 1, null), new Take(key, TrackRole.Drum, 0, null)] });
            await Assert.That(TakesNotApplied(made)).IsEmpty().Because($"seed {song.Seed}");
            bool Reaches(TakenStream x) => SectionOf(made, x.Place) is { } at && at != key && SongTakes.TagOf(x.Stream).Scope is not (StreamScope.Song or StreamScope.Plan)
                                           && x.Part == TrackRole.Drum;
            await Assert.That(Taken(made).Where(x => (x.Taken != x.Own) != Reaches(x))).IsEmpty().Because($"seed {song.Seed}");
            var (before, after) = (PatternStates(song), PatternStates(made));
            foreach (var group in before.Where(x => !song.Song.IsDrum(x.Key.Track)))
                await Assert.That(after[group.Key].SequenceEqual(group)).IsTrue().Because($"seed {song.Seed}, {group.Key}");
            songs++;
            kept += before.Where(x => x.Key.Section == first && song.Song.IsDrum(x.Key.Track)).All(x => after[x.Key].SequenceEqual(x)) ? 1 : 0;
            foreach (var other in before.Where(x => x.Key.Section != first && song.Song.IsDrum(x.Key.Track)).GroupBy(x => x.Key.Section))
            {
                sections++;
                otherwise += other.Any(x => !after[x.Key].SequenceEqual(x)) ? 1 : 0;
            }
        }
        Console.WriteLine($"{otherwise} of {sections} sections' drums drawn otherwise by a drums' take across the song, over {songs} songs; the first section's, kept, as they were in {kept}");
        // seen 232 of 232 sections at offset 0, the first section's drums as they were in 54 of 64
        await Assert.That(otherwise).IsGreaterThan(sections / 2);
    }

    /// <summary>A part's take across the song where nothing of the part plays is not applied, the song as its seed makes it, and says why, by the part.</summary>
    [Test]
    public async Task APartsTakeAcrossTheSongWhereItPlaysNowhere_IsNotApplied()
    {
        var song = TestCorpus.Untaken(TestCorpus.Stream(64).First(x => x.Absent.Contains(TrackRole.CounterMelody)));
        var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(null, TrackRole.CounterMelody, 1, null)] });
        await Assert.That(TakesNotApplied(taken).Select(x => (x.Edit, x.Section, x.Part))).IsEquivalentTo([("take", (long?)null, (string?)"counterMelody")]);
        await Assert.That(TakesNotApplied(taken)[0].Reason).Contains("nothing of the");
        await Assert.That(NotesOf(taken).SequenceEqual(NotesOf(song))).IsTrue();
    }

    /// <summary>
    ///     A soloist's take across the song is applied where the soloist solos, its notes added after the sections; it draws
    ///     its answers and its track's expression again, its line being the section's (<see cref="SongStream.SoloLines" />).
    /// </summary>
    [Test]
    public async Task ASoloistsTakeAcrossTheSong_IsApplied_WhereTheSongHasASoloist()
    {
        var (songs, otherwise) = (0, 0);
        foreach (var song in TestCorpus.Stream(64).Where(x => x.Solos.Values.Any(s => s.Soloists.Contains(TrackRole.Solo))))
        {
            songs++;
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [..song.Overrides.Takes ?? [], new Take(null, TrackRole.Solo, 1, null)] });
            await Assert.That(TakesNotApplied(taken).Count(x => x.Section is null)).IsEqualTo(0).Because($"seed {song.Seed}");
            otherwise += NotesOf(taken).SequenceEqual(NotesOf(song)) ? 0 : 1;
        }

        Console.WriteLine($"{otherwise} of {songs} songs with a soloist played otherwise by its take across the song");
        await Assert.That(songs).IsGreaterThan(0);
    }

    /// <summary>A section's every typed value the trace records at the points given, by point, section and track, several in their order, written out structurally.</summary>
    private static Dictionary<(string Point, int Section, int Track), string> Values(CorpusSong song, ImmutableHashSet<string> points) => song.Trace
        .Where(x => points.Contains(x.Point))
        .GroupBy(x => (x.Point, x.Section, x.Track))
        .ToDictionary(x => x.Key, x => string.Join(" | ", x.Select(e => Shape(e.Value, 0))));

    /// <summary>A typed value written out by its members, a collection by its items, a set's in order, so that two values alike read alike.</summary>
    private static string Shape(object? value, int depth) => value switch
    {
        null => "null",
        string text => text,
        double number => number.ToString("R"),
        Enum or ValueType when value.GetType().IsPrimitive || value is Enum => value.ToString()!,
        System.Collections.IEnumerable items when value.GetType().GetInterfaces().Any(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IReadOnlySet<>)) =>
            "{" + string.Join(",", items.Cast<object?>().Select(x => Shape(x, depth + 1)).Order()) + "}",
        System.Collections.IEnumerable items => "[" + string.Join(",", items.Cast<object?>().Select(x => Shape(x, depth + 1))) + "]",
        _ when depth > 6 => value.ToString()!,
        _ => value.GetType().Name + "(" + string.Join(",", value.GetType().GetProperties(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public).Where(x => x.GetIndexParameters().Length == 0 && x.Name != "EqualityContract")
            .Select(x => $"{x.Name}={Shape(x.GetValue(value), depth + 1)}")) + ")"
    };

    /// <summary>A section's harmony as its trace has it (<c>RecordHarmony</c>), a loop's its source's, and its deceiving cadence.</summary>
    private static readonly ImmutableHashSet<string> HarmonyPoints =
    [
        TracePoints.Loop, TracePoints.SectionHome, TracePoints.Turnaround, TracePoints.Vamp, TracePoints.Planing, TracePoints.SectionScale, TracePoints.HarmonicRhythm,
        TracePoints.Progression, TracePoints.NamedProgression, TracePoints.CadenceRaise, TracePoints.CadentialSixFour, TracePoints.ChordScales, TracePoints.DeceptiveCadence
    ];

    /// <summary>A section's draws outside its chords: its phrases, its bar patterns' letters, its plays, its feel, its breakdown and who plays in each appearance.</summary>
    private static readonly ImmutableHashSet<string> OtherPoints =
    [
        TracePoints.PhraseScheme, TracePoints.BarLetters, TracePoints.SectionLength, TracePoints.Feel, TracePoints.TimeFeel, TracePoints.Breakdown, TracePoints.Arrangement
    ];

    /// <summary>The sections that play the song's first section's harmony, a loop, as either song has them.</summary>
    private static HashSet<int> Looping(CorpusSong song, CorpusSong taken) =>
        [..song.Trace.Concat(taken.Trace).Where(x => x.Point == TracePoints.Loop && x.Value is true).Select(x => x.Section)];

    /// <summary>
    ///     A Chord changes take of a section (<see cref="TakeConcern.Chords" />) leaves every draw outside its chords as it
    ///     was, its phrases, letters, plays, feel, breakdown and who plays, and every other section's harmony but a loop's of
    ///     it; it draws its progression, its harmonic rhythm or its chords' scales otherwise in most songs.
    /// </summary>
    [Test]
    public async Task AChordChangesTake_DrawsTheSectionsChordsAgain_AndNothingElse()
    {
        var (songs, changed) = (0, 0);
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Untaken))
        {
            var form = FormOf(song);
            var id = form.SectionIds[form.SectionIds.Length / 2];
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(id), null, 1, null) { Concern = TakeConcern.Chords }] });
            await Assert.That(TakesNotApplied(taken)).IsEmpty().Because($"seed {song.Seed}");
            var (others, otherAfter) = (Values(song, OtherPoints), Values(taken, OtherPoints));
            foreach (var (key, value) in others)
                await Assert.That(otherAfter.GetValueOrDefault(key)).IsEqualTo(value).Because($"seed {song.Seed}, {key}");
            var looping = Looping(song, taken);
            var (harmony, harmonyAfter) = (Values(song, HarmonyPoints), Values(taken, HarmonyPoints));
            foreach (var (key, value) in harmony.Where(x => x.Key.Section != id && !looping.Contains(x.Key.Section)))
                await Assert.That(harmonyAfter.GetValueOrDefault(key)).IsEqualTo(value).Because($"seed {song.Seed}, {key}");
            songs++;
            changed += harmony.Where(x => x.Key.Section == id && x.Key.Point is TracePoints.Progression or TracePoints.HarmonicRhythm or TracePoints.ChordScales)
                .Any(x => harmonyAfter.GetValueOrDefault(x.Key) != x.Value) ? 1 : 0;
        }
        Console.WriteLine($"{changed} of {songs} songs' Chord changes takes drew the progression, the harmonic rhythm or the chords' scales otherwise");
        // seen 61 of 64 at offset 0
        await Assert.That(changed).IsGreaterThan(songs / 2);
    }

    /// <summary>
    ///     A Who plays take of a section (<see cref="TakeConcern.Plays" />) leaves every section's harmony and every bar
    ///     pattern's letters as they were; it draws who rests in the section's appearances otherwise in some songs.
    /// </summary>
    [Test]
    public async Task AWhoPlaysTake_DrawsWhoRestsAgain_TheHarmonyAndLettersAsTheyWere()
    {
        var (songs, changed) = (0, 0);
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Untaken))
        {
            var form = FormOf(song);
            var id = form.SectionIds[form.SectionIds.Length / 2];
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(id), null, 1, null) { Concern = TakeConcern.Plays }] });
            ImmutableHashSet<string> kept = [..HarmonyPoints, TracePoints.BarLetters, TracePoints.PhraseScheme];
            var (before, after) = (Values(song, kept), Values(taken, kept));
            foreach (var (key, value) in before)
                await Assert.That(after.GetValueOrDefault(key)).IsEqualTo(value).Because($"seed {song.Seed}, {key}");
            songs++;
            var (rests, restsAfter) = (Values(song, [TracePoints.Arrangement]), Values(taken, [TracePoints.Arrangement]));
            changed += rests.Where(x => x.Key.Section == id).Any(x => restsAfter.GetValueOrDefault(x.Key) != x.Value) ? 1 : 0;
        }
        Console.WriteLine($"{changed} of {songs} songs' Who plays takes drew who rests in the section's appearances otherwise");
        // seen 55 of 64 at offset 0
        await Assert.That(changed).IsGreaterThan(0);
    }

    /// <summary>
    ///     A section's take with its Chord changes take 0, its chords kept: every section's harmony as it was in every song, the
    ///     section otherwise in most; the share whose chord names as they play are all as they were is measured, which who
    ///     plays, the section's form and a reharmonisation of its melody drawn again may still change (<see cref="SongHarmony" />).
    /// </summary>
    [Test]
    public async Task ASectionsTake_WithItsChordsKept_KeepsTheHarmony_TheSectionOtherwise()
    {
        var (songs, otherwise, named, rooted) = (0, 0, 0, 0);
        // a chord's root as its name begins, its letter and its accidental
        static string Root(string chord) => chord.Length > 1 && chord[1] is '#' or 'b' ? chord[..2] : chord[..1];
        // each song as no take has it, an edited corpus's own left out
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Untaken))
        {
            var form = FormOf(song);
            var key = form.KeyOf(form.SectionIds[form.SectionIds.Length / 2]);
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(key, null, 1, null), new Take(key, null, 0, null) { Concern = TakeConcern.Chords }] });
            var (before, after) = (Values(song, HarmonyPoints), Values(taken, HarmonyPoints));
            await Assert.That(after.Count).IsEqualTo(before.Count).Because($"seed {song.Seed}");
            foreach (var (point, value) in before)
                await Assert.That(after.GetValueOrDefault(point)).IsEqualTo(value).Because($"seed {song.Seed}, {point}");
            songs++;
            var spans = song.Map.Sections.Where(x => form.KeyOf(x.SectionId) == key).ToArray();
            otherwise += NotesOf(song, _ => true, x => spans.Any(s => s.IsWithin(x))).SequenceEqual(NotesOf(taken, _ => true, x => spans.Any(s => s.IsWithin(x)))) ? 0 : 1;
            named += song.Rendered.Harmony.Select(x => (Math.Round(x.Position, 6), x.Key, x.Chord)).SequenceEqual(taken.Rendered.Harmony.Select(x => (Math.Round(x.Position, 6), x.Key, x.Chord))) ? 1 : 0;
            // the roots alone, a change of chord the same root's merged with the one before
            static IEnumerable<string> Roots(CorpusSong x) => x.Rendered.Harmony.Select(c => Root(c.Chord)).Where((root, i) => i == 0 || Root(x.Rendered.Harmony[i - 1].Chord) != root);
            rooted += Roots(song).SequenceEqual(Roots(taken)) ? 1 : 0;
        }
        Console.WriteLine($"{otherwise} of {songs} songs' sections played otherwise with their chords kept; the chord names all as they were in {named}, their roots in {rooted}");
        // seen 64 of 64 at offset 0; the chord names all kept in 56 at offset 0 and 49 at 20803000000, their roots in 58 and 53
        // (before the chords' shapes were drawn as the chords are, 2 and 57): the rest named otherwise where who plays, a
        // texture or the section's form leave another part to name a chord or none, and where the melody drawn again is
        // reharmonised otherwise
        await Assert.That(otherwise).IsGreaterThan(songs / 2);
        await Assert.That(named).IsGreaterThan(songs / 2);
    }
}

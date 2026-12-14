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
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(id), null, 1)] });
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
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(id), TrackRole.Drum, 1)] });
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
        var kept = new SongTakes([new Take(chorus, null, 1), new Take(chorus, TrackRole.Melody, 0)], ImmutableDictionary<int, TrackRole>.Empty);
        await Assert.That(kept.Apply(seed, chorus, TrackRole.Melody)).IsEqualTo(seed);
        await Assert.That(kept.Apply(seed, chorus, null)).IsNotEqualTo(seed);
        await Assert.That(kept.Apply(seed, chorus, TrackRole.Bass)).IsEqualTo(kept.Apply(seed, chorus, null));
        await Assert.That(kept.Apply(seed, verse, TrackRole.Melody)).IsEqualTo(seed);

        var own = new SongTakes([new Take(chorus, null, 1), new Take(chorus, TrackRole.Melody, 1), new Take(verse, null, 1)], ImmutableDictionary<int, TrackRole>.Empty);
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
        foreach (var song in TestCorpus.Stream(64))
        {
            var form = FormOf(song);
            var key = form.KeyOf(form.SectionIds[form.SectionIds.Length / 2]);
            await Assert.That(Taken(song).Where(x => x.Taken != x.Own)).IsEmpty().Because($"seed {song.Seed}");
            foreach (var part in new TrackRole?[] { null, TrackRole.Drum })
            {
                // its places looked up on its own map, which a take may lengthen, a deceiving section's last pass played again
                var made = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(key, part, 1)] });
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
        foreach (var song in TestCorpus.Stream(count))
        {
            var form = FormOf(song);
            var id = form.SectionIds[form.SectionIds.Length / 2];
            var taken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(id), null, 1)] });
            songs++;
            Count(section, taken);
            spill = Add(spill, Out(song, taken, _ => true, [..song.Map.Sections.Where(x => x.SectionId == id)]));
            if (!song.PlaysDrums)
                continue;
            var first = form.SectionIds[0];
            var drumsTaken = TestCorpus.Get(song.Seed, song.Overrides with { Takes = [new Take(form.KeyOf(first), TrackRole.Drum, 1)] });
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
        var taken = TestCorpus.Get(0, song.Overrides with { Takes = [new Take(missing, null, 1)] });
        await Assert.That(taken.Song.Edits!.NotApplied.Select(x => x.Edit)).IsEquivalentTo(["take"]);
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

    /// <summary>A take numbered below 1, or two at one address, fails the check, as the request does with a 400.</summary>
    [Test]
    public async Task ATakeThatIsNoTake_FailsItsCheck()
    {
        var key = new SectionKey(~(long)SectionRole.Chorus);
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, null, 0)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Takes: [new Take(key, TrackRole.Bass, 1), new Take(key, TrackRole.Bass, 2)]).Check()).Throws<ArgumentException>();
        new SongOverrides(Takes: [new Take(key, null, 1), new Take(key, TrackRole.Bass, 0)]).Check();
    }
}

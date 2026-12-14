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
            // the reach measured, which the rule does not bound: the drums elsewhere, a fill into the next section reading
            // the taken one's, and the pitched parts in the section, a part pushing with the kick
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
        var kept = new SongTakes([new Take(chorus, null, 1), new Take(chorus, TrackRole.Melody, 0)]);
        await Assert.That(kept.Apply(seed, chorus, TrackRole.Melody)).IsEqualTo(seed);
        await Assert.That(kept.Apply(seed, chorus, null)).IsNotEqualTo(seed);
        await Assert.That(kept.Apply(seed, chorus, TrackRole.Bass)).IsEqualTo(kept.Apply(seed, chorus, null));
        await Assert.That(kept.Apply(seed, verse, TrackRole.Melody)).IsEqualTo(seed);

        var own = new SongTakes([new Take(chorus, null, 1), new Take(chorus, TrackRole.Melody, 1), new Take(verse, null, 1)]);
        await Assert.That(own.Apply(seed, chorus, TrackRole.Melody)).IsNotEqualTo(own.Apply(seed, chorus, null));
        await Assert.That(own.Apply(seed, verse, null)).IsNotEqualTo(own.Apply(seed, chorus, null));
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

using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Tests.Arrangements;

/// <summary>
///     The riddim (<see cref="Texture.Alones" />): the drums and the bass playing a phrase or an appearance alone together,
///     a genre's, the band coming back after them.
/// </summary>
public sealed class RiddimTest
{
    /// <summary>The genres that name the riddim among the parts alone.</summary>
    private static readonly string[] RiddimGenres = ["dub", "reggae", "disco", "funk", "funkRock", "jazzFunk", "soul", "hipHop"];

    private static readonly ImmutableHashSet<TrackRole> Riddim = [TrackRole.Drum, TrackRole.Bass];

    /// <summary>
    ///     A riddim stretch, an appearance's first phrase or the whole of an appearance of one, sounds the drums and the bass
    ///     and only them: both strike in it, and no other part strikes a note in it but a landing on its first beat out of the section before and a walk or a
    ///     pickup in its last beat, nor a riser, an effect into a drop; and in an appearance of more phrases the band comes
    ///     back after it, a part besides the drums and the bass striking in the phrases after.
    /// </summary>
    [Test]
    public async Task ARiddimStretch_SoundsOnlyTheDrumsAndTheBass_TheBandComingBackAfterIt()
    {
        var (stretches, returns, wrong) = (0, 0, new List<string>());
        foreach (var (name, song) in RiddimGenres.SelectMany(name => TestCorpus.Streamed(Enumerable.Range(0, 32),
                     seed => TestCorpus.Get(seed, new SongOverrides(Genre: Genres.GenrePresets.Genre(name), Facets: TestCorpus.FacetsOf((Facet.Form, 1))))).Select(song => (name, song))))
        foreach (var (span, index) in song.Map.Sections.Select((x, i) => (x, i)).Where(x => song.Texture(x.x) is { Kind: TextureKind.Alone } texture && texture.Alone.SetEquals(Riddim)))
        {
            stretches++;
            var texture = song.Texture(span);
            var whole = texture.PhraseSilent.All(x => x.IsEmpty);
            var (start, end) = whole ? (span.Start, span.End) : (span.Phrases.First().Start, span.Phrases.First().End);
            // the drums and the bass both striking in it
            foreach (var role in Riddim.Where(role => !song.Song.Notes!.Any(x => song.Song.TrackDefinitions[x.Key].Role == role && x.Value.Any(n => n.Position > start - 1e-6 && n.Position < end - 1e-9))))
                wrong.Add($"{name} seed {song.Seed}, section {index}: no {role} in the riddim at {start}-{end}");
            var others = song.Song.Notes!.Where(x => !Riddim.Contains(song.Song.TrackDefinitions[x.Key].Role)).ToArray();
            foreach (var (track, notes) in others)
            foreach (var note in notes.Where(n => n.Position > start + 1e-6 && n.Position < end - 1 - 1e-9 && !Risers.IsRiser(n.Value.State)))
                wrong.Add($"{name} seed {song.Seed}, section {index}: {song.Song.TrackDefinitions[track].Role} at {note.Position} in {start}-{end}");
            if (whole)
                continue;
            returns++;
            if (!others.Any(x => x.Value.Any(n => n.Position >= end - 1e-9 && n.Position < span.End - 1e-9 && !Risers.IsRiser(n.Value.State))))
                wrong.Add($"{name} seed {song.Seed}, section {index}: no band after the riddim at {end}");
        }

        Console.WriteLine($"{stretches} riddim stretches, {returns} of them a first phrase");
        await Assert.That(wrong).IsEmpty().Because(string.Join("; ", wrong.Take(5)));
        // 111 stretches and 70 first phrases seen (22 November 2026)
        await Assert.That(stretches).IsGreaterThan(40);
        await Assert.That(returns).IsGreaterThan(20);
    }

    /// <summary>
    ///     A pool naming the riddim alone plays the drums and the bass alone, the rest left out of the first phrase; but never
    ///     where the drums only mark the form, nor where the drums or the bass do not play, the section then steady.
    /// </summary>
    [Test]
    public async Task APoolOfTheRiddim_LeavesTheDrumsAndTheBassAlone_ButWhereEitherCannotCarryIt()
    {
        var genre = new Genre(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
            .Add(GenreChoices.Texture.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("alone", new ByConvention(1, 1, 1)))
            .Add(GenreChoices.Alone.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("riddim", new ByConvention(1, 1, 1))));
        TrackRole[] band = [TrackRole.Melody, TrackRole.Chords, TrackRole.Bass, TrackRole.Pad, TrackRole.Drum];
        var context = new GenerationContext(5);
        for (var i = 0; i < 50; i++)
        {
            var (kind, resting, silent, alone, _) = Texture.Draw(context, 0.5, 2, band, band, genre, default, false, SectionRole.Free, null);
            await Assert.That(kind).IsEqualTo(TextureKind.Alone);
            await Assert.That(alone.SetEquals(Riddim)).IsTrue();
            await Assert.That(resting).IsEmpty();
            await Assert.That(silent[0].SetEquals([TrackRole.Melody, TrackRole.Chords, TrackRole.Pad])).IsTrue();
            await Assert.That(silent[1]).IsEmpty();
        }

        await Assert.That(Texture.Draw(context, 0.5, 2, band, band, genre, default, true, SectionRole.Free, null).Kind).IsEqualTo(TextureKind.Steady);
        TrackRole[] noBass = [TrackRole.Melody, TrackRole.Chords, TrackRole.Drum];
        await Assert.That(Texture.Draw(context, 0.5, 2, noBass, noBass, genre, default, false, SectionRole.Free, null).Kind).IsEqualTo(TextureKind.Steady);
        TrackRole[] riddimOnly = [TrackRole.Bass, TrackRole.Drum];
        await Assert.That(Texture.Draw(context, 0.5, 2, riddimOnly, riddimOnly, genre, default, false, SectionRole.Free, null).Kind).IsEqualTo(TextureKind.Steady);
    }

    /// <summary>
    ///     How often the riddim genres play the riddim, the same songs with it and with its option left out of their pools:
    ///     the share of their appearances played riddim, and its stretches' lengths in bars, a dub's long stretches.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var name in RiddimGenres)
        {
            var on = Genres.GenrePresets.Genre(name);
            var off = on with { Choices = on.Choices.SetItem(GenreChoices.Alone.Name, on.Choices[GenreChoices.Alone.Name].Remove("riddim")) };
            string Measure(Genre genre)
            {
                var songs = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre)));
                var appearances = songs.Sum(x => x.Map.Sections.Count());
                var alone = songs.Sum(song => song.Map.Sections.Count(x => song.Texture(x).Kind == TextureKind.Alone));
                var bars = songs.SelectMany(song => song.Map.Sections.Where(x => song.Texture(x) is { Kind: TextureKind.Alone } t && t.Alone.SetEquals(Riddim))
                    .Select(x => song.Texture(x).PhraseSilent.All(p => p.IsEmpty) ? x.BarCount : (int)Math.Round((x.Phrases.First().End - x.Phrases.First().Start) / x.Meter.BarDuration))).ToArray();
                var songsWith = songs.Count(song => song.Map.Sections.Any(x => song.Texture(x) is { Kind: TextureKind.Alone } t && t.Alone.SetEquals(Riddim)));
                return $"alone {alone / (double)appearances:P1} of {appearances} appearances, riddim {bars.Length / (double)appearances:P1} in {songsWith} of 64 songs, " +
                       $"its stretches {string.Join(", ", bars.GroupBy(x => x).OrderBy(x => x.Key).Select(x => $"{x.Key} bars {x.Count()}"))}";
            }

            Console.WriteLine($"{name}: on {Measure(on)}; off {Measure(off)}");
        }

        await Task.CompletedTask;
    }
}

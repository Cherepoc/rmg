using Rmg.Core.Songs;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Forms;

public sealed class SongIntroTest
{
    private static CorpusSong[] Songs => TestCorpus.Range(64);

    private static CorpusSong[] Of(IntroKind intro) => Songs.Where(x => x.Map.Intro.Kind == intro).ToArray();

    private static bool PercussionOnly(CorpusSong song, int sectionId) =>
        song.Trace.Any(x => x.Point == TracePoints.PercussionOnly && x.Section == sectionId && (bool)x.Value!);

    private static CorpusSong[] Entries => Of(IntroKind.Entries);

    // where an intro's window starts: at the song's start for bars of its own, or at the first section's
    private static double WindowStart(CorpusSong song) => song.Map.Intro.Window.IsBefore ? 0 : song.Origin;

    /// <summary>
    ///     In every genre, a song sounds from its first bar, its intro too, where its drums only mark the form and play in
    ///     its sections alone (<see cref="DrumMarks" />): a Medieval song once came in on its drums alone, which the marks
    ///     then cleared, and sat silent for four bars; a sparse song's parts resting through their first bar, its earliest
    ///     coming in on its first beat (<see cref="SilentStart" />). And no section's appearance is silent: an IDM song's
    ///     second section once rested every part it had, its rests drawn alone covering them all
    ///     (<see cref="GeneratedSection" />). And its intro one its genre names, where it names its intros. One pass over the
    ///     genres' songs for all, as they are made once: 16 a preset, 32 of the songs' own.
    /// </summary>
    [Test]
    public async Task ASong_SoundsFromItsFirstBar_AndInEverySection_AndOpensAsItsGenreNames_InEveryGenre()
    {
        foreach (var preset in GenrePresets.All.Prepend(null))
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, preset is null ? 32 : 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: preset is null ? null : GenrePresets.Genre(preset)))))
        {
            var genre = preset?.Id;
            if (preset is not null && preset.Choices.TryGetValue(GenreChoices.Intro.Name, out var intros))
            {
                var named = intros.Where(x => x.Value.ValueKind == System.Text.Json.JsonValueKind.Array ? x.Value.EnumerateArray().Any(y => y.GetInt32() > 0) : x.Value.GetInt32() > 0)
                    .Select(x => x.Key).ToHashSet();
                var intro = song.Map.Intro;
                var opensAlone = song.Trace.Single(x => x.Point == TracePoints.OpeningAlone).Value is not null && intro.Kind == IntroKind.Entries;
                await Assert.That(named.Contains(GenreChoices.Name(intro.Kind.ToString())) || opensAlone || intro.Kind == IntroKind.Cold && named.Count == 0)
                    .IsTrue().Because($"{genre} seed {song.Seed}: {intro.Kind}");
            }

            var notes = song.Song.Notes!.Values.SelectMany(x => x).Select(x => x.Position).Order().ToArray();
            await Assert.That(notes.Length).IsGreaterThan(0).Because($"{genre ?? "the songs"} seed {song.Seed}");
            await Assert.That(notes[0]).IsLessThan(song.Song.Meter.BarDuration).Because($"{genre ?? "the songs"} seed {song.Seed}");
            foreach (var span in song.Map.Sections)
                await Assert.That(notes.Any(x => x >= span.Start - 1e-9 && x < span.End - 1e-9)).IsTrue().Because($"{genre ?? "the songs"} seed {song.Seed} at {span.Start}");
        }
    }

    [Test]
    public async Task AnIntrosParts_ComeInFromItsStart_InTheirOrder_AndSomeAtItsEnd()
    {
        foreach (var song in Entries)
        {
            var intro = song.Map.Intro;
            var entries = intro.Entries.Select(x => x.Entry).ToArray();
            var window = intro.Window.Bars * song.Map.Meter.BarDuration;

            await Assert.That(entries[0]).IsEqualTo(0);
            await Assert.That(entries.Zip(entries.Skip(1)).All(x => x.First <= x.Second)).IsTrue();
            // the parts left at its end, where one comes in alone at its start
            if (entries.Length > 1)
                await Assert.That(entries[^1]).IsEqualTo(window);
            await Assert.That(entries.All(x => x % song.Map.Meter.BarDuration == 0 && x <= window)).IsTrue();
            await Assert.That(intro.Duration).IsEqualTo(intro.Window.IsBefore ? window : 0);
        }

        await Assert.That(Entries.Length).IsGreaterThan(20);
    }

    /// <summary>
    ///     A club intro over the first section whole brings its parts in a pattern at a time, every entry on a pattern's or, where it plays its pattern fewer times than parts come in, a phrase's, or a bar's where it has fewer phrases too,
    ///     start and the parts left at the section's end, some after its first pattern, as a club track opens on its beat.
    /// </summary>
    [Test]
    public async Task AClubIntroOverItsFirstSection_BringsItsPartsInAPatternAtATime()
    {
        var (whole, late) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Rmg.Tests.Genres.GenrePresets.Genre("techno")))))
        {
            var intro = song.Map.Intro;
            if (intro is not { Kind: IntroKind.Entries, Window.Whole: true })
                continue;
            whole++;
            var first = song.Map.Sections[0];
            await Assert.That(intro.Window.Bars * first.Meter.BarDuration).IsEqualTo(first.Duration).Within(1e-6).Because($"seed {song.Seed}");
            // each on a pattern's line, or a phrase's where the section plays its pattern fewer times than parts come in, or a
            // bar's where it has fewer phrases than that too
            var (entering, plays, phrases) = (intro.Entries.Count(x => x.Entry < first.Duration - 1e-6), (int)Math.Round(first.Duration / first.Meter.PatternDuration),
                (int)Math.Round(first.Duration / first.Meter.PhraseDuration));
            var unit = plays >= entering ? first.Meter.PatternDuration : phrases >= entering ? first.Meter.PhraseDuration : first.Meter.BarDuration;
            foreach (var entry in intro.Entries)
            {
                var off = entry.Entry % unit;
                await Assert.That(Math.Min(off, unit - off)).IsLessThan(1e-6).Because($"seed {song.Seed}, {entry.Part} at {entry.Entry}");
            }
            late += intro.Entries.Any(x => x.Entry > first.Meter.PatternDuration - 1e-6 && x.Entry < first.Duration - 1e-6) ? 1 : 0;
        }

        Console.WriteLine($"{whole} of 64 Techno songs over the first section whole, {late} bringing a part in after its first pattern");
        await Assert.That(whole).IsGreaterThan(20);
        await Assert.That(late).IsGreaterThan(5);
    }

    [Test]
    public async Task EveryPart_IsLeftOutUntilItComesIn_ButForTheDrumsFillIntoTheLanding()
    {
        var entries = 0;
        foreach (var song in Entries)
        {
            var window = song.Map.Intro.Window.Bars * song.Map.Meter.BarDuration;
            foreach (var entry in song.Map.Intro.Entries)
            foreach (var track in entry.Tracks)
            {
                if (!song.Song.Notes!.TryGetValue(track, out var notes) || notes.Count == 0)
                    continue;
                entries++;

                // a fill leads the drums in where the band lands, a bar at most
                var from = WindowStart(song) + entry.Entry - (entry.Part.Role == TrackRole.Drum && entry.Entry == window ? song.Map.Meter.BarDuration : 0);
                await Assert.That(notes.Min(x => x.Position)).IsGreaterThanOrEqualTo(from - 1e-9)
                    .Because($"seed {song.Seed}, {entry.Part} at {entry.Entry}");
            }
        }

        await Assert.That(entries).IsGreaterThan(0);
    }

    [Test]
    public async Task AnIntroOfItsOwnBars_EndsWithTheBandLanding()
    {
        // over 128 songs, as 64 at 20803000000 held only 5 such intros; seen 15 to 23 at 0, 20802000000 and 20803000000
        var songs = TestCorpus.Range(128).Where(x => x.Map.Intro.Kind == IntroKind.Entries && x.Map.Intro.Window.IsBefore && x.HasDrums(x.Map.Sections[0])).ToArray();
        foreach (var song in songs)
        {
            // the band comes in on a crash, where the first section's drums play, or now and then the vibraslap, pushed an 8th early now and then, or on the
            // percussion into a section of it
            var landsOn = PercussionOnly(song, song.Map.Sections[0].SectionId)
                ? DrumGroups.Percussion.Drums.SelectMany(x => x.ArticulationCodes)
                : DrumGroups.Accents.Drums.SelectMany(x => x.ArticulationCodes);
            // an 8th early in straight time, and a little more in a tuplet feel, whose step can be longer than an 8th
            await Assert.That(song.Drums.Any(x => x.Position >= song.Origin - 0.75 && x.Position <= song.Origin && landsOn.Contains(x.Value.Offset)))
                .IsTrue()
                .Because($"seed {song.Seed}");
        }

        Console.WriteLine($"{songs.Length} intros of their own bars with the drums landing");
        await Assert.That(songs.Length).IsGreaterThan(5);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var songs = TestCorpus.Range(256).Where(x => x.Map.Intro.Kind == IntroKind.Entries).ToArray();
        var firsts = songs.GroupBy(x => x.Map.Intro.Entries[0].Part.ToString()).OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {x.Count()}");
        var melodyEarly = songs.Count(x => x.Map.Intro.Entries.Any(y => y.Part.Role == TrackRole.Melody && y.Entry < x.Map.Intro.Window.Bars * x.Map.Meter.BarDuration));
        var inWindow = songs.Select(x => x.Map.Intro.Entries.Count(y => y.Entry < x.Map.Intro.Window.Bars * x.Map.Meter.BarDuration) / (double)x.Map.Intro.Entries.Length).Average();
        var windows = songs.GroupBy(x => x.Map.Intro.Window).OrderBy(x => x.Key.Bars).Select(x => $"{x.Key.Bars}{(x.Key.IsBefore ? " before" : " in")} {x.Count()}");
        Console.WriteLine($"{songs.Length} intros of entries; windows {string.Join(", ", windows)}; first in {string.Join(", ", firsts)}; " +
                          $"the melody in the window {melodyEarly}; {inWindow:P0} of the parts come in in it");
        await Task.CompletedTask;
    }

    [Test]
    public async Task CountIn_ClicksThePedalHiHat_OrADrySoundTheSongHas_OnThePulses()
    {
        var songs = Of(IntroKind.CountIn);
        foreach (var song in songs)
        {
            var clicks = song.Drums.Where(x => x.Position < song.Origin).ToArray();
            // the first count-in sound whose drum the song has, the pedal hi-hat's where it has a hi-hat, or where it has none of
            // them, the first sound of its lowest drum
            var has = song.Song.TrackDefinitions.Keys.Where(song.IsDrum).Order().Select(DrumGroups.GetDrum).ToArray();
            var expected = FormLayers.CountInSounds.Where(x => has.Contains(x.Drum)).Select(x => (int?)x.Sound).FirstOrDefault() ?? has[0].Sounds[0].Code;

            // a bar of them, on the meter's pulses or its second half of them
            var pulses = song.Map.Meter.Pulses;
            var places = clicks.Select(x => x.Position).ToArray();
            await Assert.That(song.Origin).IsEqualTo(song.Map.Meter.BarDuration);
            await Assert.That(places.SequenceEqual(pulses) || places.SequenceEqual(pulses.Skip(pulses.Length / 2))).IsTrue();
            await Assert.That(clicks.Select(x => x.Value.Offset).Distinct().Count()).IsEqualTo(1);
            await Assert.That(clicks[0].Value.Offset).IsEqualTo(expected).Because($"seed {song.Seed}");
        }

        await Assert.That(songs.Length).IsGreaterThan(0);
    }
}

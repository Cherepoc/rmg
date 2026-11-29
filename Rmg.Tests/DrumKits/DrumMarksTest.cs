using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Tests.DrumKits;

/// <summary>The drums marking the form, a genre's: struck where the form moves, never keeping time.</summary>
public sealed class DrumMarksTest
{
    private static Genre Marking(double often = 0.5, double swells = 0.5) => new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
        .Add(GenreChoices.DrumJob.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("marks", new(1, 1, 1)))
        .Add(GenreChoices.Marks.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("often", new(often, often, often)).Add("swells", new(swells, swells, swells))));

    private static DrumJob Job(CorpusSong song) => (DrumJob)song.Trace.Single(x => x.Point == TracePoints.DrumJob).Value!;

    [Test]
    public async Task TheSongs_KeepTime_Always()
    {
        foreach (var song in TestCorpus.Stream(64))
            await Assert.That(Job(song)).IsEqualTo(DrumJob.Groove);
    }

    [Test]
    public async Task MarkingDrums_StrikeOnlyWhereTheFormMoves_OrRollIntoASection_OrSwellThroughItsStart_OneOrTwoOfThem()
    {
        var marked = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Marking()))))
        {
            await Assert.That(Job(song)).IsEqualTo(DrumJob.Marks);
            var drums = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PercussionInstrumentTrack && x.Value.Count > 0).ToArray();
            await Assert.That(drums.Length).IsLessThanOrEqualTo(2).Because($"seed {song.Seed}");
            var map = song.Map;
            var changes = song.ChordChanges;
            bool Marks(double at) =>
                song.PlayedSpans.Any(span => Math.Abs(at - span.Start) < DrumMarks.SwellBeats + 1e-6
                                         || at > span.Start && at < span.End && Math.Abs(Math.IEEERemainder(at - span.Start, span.Meter.PhraseDuration)) < 1e-6)
                || changes.Any(x => Math.Abs(x - at) < 1e-6)
                || Math.Abs(at - map.Ending.Start) < DrumMarks.SwellBeats + 1e-6;
            foreach (var (_, notes) in drums)
            foreach (var note in notes)
                await Assert.That(Marks(note.Position)).IsTrue().Because($"seed {song.Seed} at {note.Position}");
            marked += drums.Sum(x => x.Value.Count);
        }

        await Assert.That(marked).IsGreaterThan(0);
    }

    /// <summary>
    ///     An intro of entries' window of bars of its own marked as the first section it plays, its drums' entry heard,
    ///     rather than its drums' notes taken out and nothing marking it.
    /// </summary>
    [Test]
    public async Task AWindowOfEntries_IsMarked_AsItsSection()
    {
        var genre = new Genre(Marking().Choices
            .Add(GenreChoices.Intro.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("entries", new ByConvention(1, 1, 1)))
            .Add(GenreChoices.IntroWindow.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("fourBars", new ByConvention(1, 1, 1))));
        var (windows, marked) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            if (song.Map.Window is not { } window)
                continue;
            windows++;
            marked += song.Song.Notes!.Where(x => song.IsDrum(x.Key)).Any(x => x.Value.Any(n => n.IsWithin(window.Start, window.End))) ? 1 : 0;
        }

        Console.WriteLine($"{marked} of {windows} windows of entries marked");
        await Assert.That(windows).IsGreaterThan(8);
        // measured 39, 37 and 27 of 64 at offsets 0, 153000000 and 621000000; 16 of 32 at offset 0 against 6, the rolls and
        // swells into the first section alone, where the window was not walked
        await Assert.That(marked).IsGreaterThan(windows / 3);
    }

    /// <summary>A roll into a section, the beat before it rolled and nothing after, ends on a strike on its drum at the section's start.</summary>
    [Test]
    public async Task ARollIntoASection_EndsOnItsFirstStrike()
    {
        var rolls = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Marking()))))
        foreach (var (_, notes) in song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PercussionInstrumentTrack && x.Value.Count > 0))
        foreach (var start in song.PlayedSpans.Select(x => x.Start).Append(song.Map.Ending.Start).Distinct())
        {
            if (notes.Count(n => n.Position > start - 1 - 1e-6 && n.Position < start - 1e-6) < 2 || notes.Any(n => n.Position > start + 1e-6 && n.Position < start + 1))
                continue;
            rolls++;
            await Assert.That(notes.Any(n => Math.Abs(n.Position - start) < 1e-6)).IsTrue().Because($"seed {song.Seed} at {start}");
        }

        Console.WriteLine($"{rolls} rolls into a section");
        await Assert.That(rolls).IsGreaterThan(10);
    }

    /// <summary>Drums marking the form, which keep no time, neither flam, drag, ghost nor roll their hats, a genre naming them all.</summary>
    [Test]
    public async Task MarkingDrums_PlayNoOrnamentsGhostsNorHatRolls()
    {
        static ImmutableDictionary<string, ByConvention> All(params string[] names) => names.ToImmutableDictionary(x => x, _ => new ByConvention(1, 1, 1));
        var genre = new Genre(Marking().Choices.Add(GenreChoices.Rudiments.Name, All("flams", "drags")).Add(GenreChoices.Ghosts.Name, All("sections"))
            .Add(GenreChoices.HatRolls.Name, All("bars")));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            await Assert.That(((bool, bool))song.Trace.Single(x => x.Point == TracePoints.DrumOrnaments).Value!).IsEqualTo((false, false)).Because($"seed {song.Seed}");
            await Assert.That(song.Trace.Where(x => x.Point == TracePoints.Ghosts).All(x => !(bool)x.Value!)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(song.Trace.Where(x => x.Point == TracePoints.HatRolls).All(x => ((ImmutableArray<(double, double, int)>)x.Value!).IsEmpty)).IsTrue().Because($"seed {song.Seed}");
        }
    }

    /// <summary>A song marking its form plays a kit that colours, the orchestra's where its genre names none, and of its genre's pool where it does.</summary>
    [Test]
    public async Task MarkingDrums_PlayAKitThatColours_NeverABands()
    {
        var withBrushes = new Genre(Marking().Choices.Add(GenreChoices.Kit.Name, ImmutableDictionary<string, ByConvention>.Empty
            .Add("room", new ByConvention(1, 1, 1)).Add("brush", new ByConvention(1, 1, 1))));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Marking()))))
            await Assert.That(song.Song.Draws!.Kit).IsEqualTo(DrumMarks.Kits[0]).Because($"seed {song.Seed}");
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Genre: withBrushes))))
            await Assert.That(song.Song.Draws!.Kit).IsEqualTo(40).Because($"seed {song.Seed}");
    }

    [Test]
    public async Task ASwell_QuickensAndGrowsToItsPeak_ThenSlowsAndFades()
    {
        // a note at the middle of the velocity scale, where a sum scaled by a factor would not swell at all
        var notes = DrumMarks.Roll(new RealizedNote([49], 0, 1, StateMap.Default), 8, DrumMarks.SwellBeats, DrumMarks.SwellBeats, 8).ToArray();
        var peak = notes.MaxBy(x => x.Value.Velocity)!;
        await Assert.That(peak.Position).IsEqualTo(8).Within(0.2);
        // as heard, the first stroke the share of the peak's it is meant to be, or the scale's softest
        double Heard(TimelineItem<RealizedNote> x) => Rmg.Core.Rendering.Render.ToMidiVelocity(x.Value.Velocity);
        await Assert.That(Heard(notes.First())).IsEqualTo(Math.Max(Heard(peak) * DrumMarks.RollFrom, 0.2)).Within(1e-3);
        await Assert.That(notes.All(x => Math.Abs(x.Position - 8) <= DrumMarks.SwellBeats + 1e-9)).IsTrue();
        var (rise, fall) = (notes.TakeWhile(x => x.Position <= peak.Position).ToArray(), notes.SkipWhile(x => x.Position < peak.Position).ToArray());
        // louder and closer up to the peak, softer and further apart after it, but where the scale's softest holds two alike
        bool Softest(TimelineItem<RealizedNote> x) => Heard(x) <= 0.2 + 1e-3;
        await Assert.That(rise.Zip(rise.Skip(1)).All(x => x.Second.Value.Velocity > x.First.Value.Velocity || Softest(x.First))).IsTrue();
        await Assert.That(fall.Zip(fall.Skip(1)).All(x => x.Second.Value.Velocity < x.First.Value.Velocity || Softest(x.Second))).IsTrue();
        var gaps = notes.Zip(notes.Skip(1)).Select(x => x.Second.Position - x.First.Position).ToArray();
        await Assert.That(gaps[0]).IsGreaterThan(gaps[rise.Length - 1]);
        await Assert.That(gaps[^1]).IsGreaterThan(gaps[rise.Length - 1]);
    }

    /// <summary>How often the drums mark the form, a bar's hits and where they fall, by how often a genre has them.</summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var (often, swells) in new[] { (0.0, 0.5), (0.5, 0.0), (0.5, 0.5), (0.5, 1.0), (1.0, 0.5) })
        {
            var songs = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Marking(often, swells))));
            var (bars, hits, starts, phrases, rolls, sections, swelling) = (0.0, 0, 0, 0, 0, 0, 0);
            foreach (var song in songs)
            {
                var map = song.Map;
                bars += map.Sections.Sum(x => x.Duration / x.Meter.BarDuration);
                var notes = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PercussionInstrumentTrack).SelectMany(x => x.Value).ToArray();
                hits += notes.Length;
                starts += notes.Count(n => map.Sections.Any(s => Math.Abs(n.Position - s.Start) < 1e-6) || Math.Abs(n.Position - map.Ending.Start) < 1e-6);
                phrases += notes.Count(n => map.Sections.Any(s => n.Position > s.Start + 1e-6 && n.Position < s.End && Math.Abs(Math.IEEERemainder(n.Position - s.Start, s.Meter.PhraseDuration)) < 1e-6));
                rolls += notes.Count(n => map.Sections.Any(s => n.Position > s.Start - 1 - 1e-6 && n.Position < s.Start - 1e-6));
                // a swell's fading notes after a section's start
                sections += map.Sections.Length;
                swelling += map.Sections.Count(s => notes.Count(n => n.Position > s.Start + 1e-6 && n.Position <= s.Start + DrumMarks.SwellBeats + 1e-6) >= 3);
            }

            Console.WriteLine($"often {often}, swells {swells}: sections swelling {swelling / (double)sections:P0}, hits a bar {hits / bars:F2}, at a section's start or the ending {starts / (double)hits:P0}, a phrase's {phrases / (double)hits:P0}, rolls' notes {rolls / (double)hits:P0}, a chord's change the rest");
        }

        await Task.CompletedTask;
    }
}

using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;

namespace Rmg.Tests.Chords;

public sealed class RoleChordTest
{
    private const int DrawCount = 5_000;

    private static readonly string[] CadenceShapeNames = ["Seventh", "Seven-sus4", "Sus4", "Triad", "Ninth", "Nine-sus4"];

    [Test]
    [Arguments(0.0)]
    [Arguments(0.5)]
    public async Task HomeChords_StayPlain_ButInTheWildestSongs(double chords)
    {
        var unconventionality = new HarmonicUnconventionality(chords, Genre.None);
        var context = new GenerationContext(1);

        var levels = Enumerable.Range(0, DrawCount)
            .Select(_ => unconventionality.GenerateHomeChord(context).Shape.Unconventionality)
            .ToArray();

        await Assert.That(levels.Max()).IsLessThanOrEqualTo(1);
    }

    /// <summary>
    ///     A genre whose shapes the home's levels lean none of, of level 2 alone, or beside a strange one named only at the
    ///     plain end, where the home plays no strange level, plays a home of its shapes, where the home had thrown.
    /// </summary>
    [Test]
    public async Task AGenreWhoseShapesTheHomeLeansNoneOf_PlaysItsShapesAtHome_HoweverPlainOrWild()
    {
        Dictionary<string, ByConvention>[] pools =
        [
            new() { ["ninth"] = new(1, 1, 1), ["shell"] = new(1, 1, 1), ["sevenSus4"] = new(1, 1, 1) },
            new() { ["ninth"] = new(1, 1, 1), ["eleventh"] = new(1, 0, 0) }
        ];
        var context = new GenerationContext(1);
        foreach (var pool in pools)
        {
            var genre = Genre.Read(new Dictionary<string, IReadOnlyDictionary<string, ByConvention>> { ["chordShape"] = pool }, out _)!;
            foreach (var chords in new[] { 0, 0.5, 1 })
            {
                var names = Enumerable.Range(0, 500).Select(_ => GenreChoices.Name(new HarmonicUnconventionality(chords, genre).GenerateHomeChord(context).Shape.Name)).ToHashSet();
                await Assert.That(names.All(pool.ContainsKey)).IsTrue().Because($"chords {chords}: {string.Join(", ", names)}");
            }
        }
    }

    [Test]
    public async Task TheWildestHomeChords_AreStrange()
    {
        var unconventionality = new HarmonicUnconventionality(1, Genre.None);
        var context = new GenerationContext(1);

        var levels = Enumerable.Range(0, DrawCount).Select(_ => unconventionality.GenerateHomeChord(context).Shape.Unconventionality).ToArray();

        await Assert.That(levels.All(x => x >= 3)).IsTrue();
    }

    [Test]
    public async Task ThePlainestCadences_AreTriads_AndMiddlingOnes_CadenceShapes_TheSeventhMostOften()
    {
        var context = new GenerationContext(1);
        var plainest = Enumerable.Range(0, DrawCount).Select(_ => new HarmonicUnconventionality(0, Genre.None).GenerateCadenceChord(context).Shape.Name).ToArray();
        var middling = Enumerable.Range(0, DrawCount)
            .Select(_ => new HarmonicUnconventionality(0.5, Genre.None).GenerateCadenceChord(context).Shape)
            .Where(x => x.Unconventionality <= 2)
            .Select(x => x.Name)
            .ToArray();

        await Assert.That(plainest.All(x => x == "Triad")).IsTrue();
        await Assert.That(middling.All(CadenceShapeNames.Contains)).IsTrue();
        await Assert.That(middling.CountBy(x => x).MaxBy(x => x.Value).Key).IsEqualTo("Seventh");
    }

    [Test]
    public async Task UnconventionalCadences_KeepTheirStrangeness()
    {
        var unconventionality = new HarmonicUnconventionality(1, Genre.None);
        var context = new GenerationContext(1);

        var levels = Enumerable.Range(0, DrawCount)
            .Select(_ => unconventionality.GenerateCadenceChord(context).Shape.Unconventionality)
            .ToArray();

        await Assert.That(levels.All(x => x >= 3)).IsTrue();
    }

    [Test]
    public async Task Songs_PlayRoleChordsInTheHomeAndCadenceChords_AndPoolChordsBetween()
    {
        var entries = 0;
        foreach (var song in TestCorpus.Stream(8))
        {
            var rhythms = song.Trace.Where(x => x.Point == TracePoints.HarmonicRhythm).ToDictionary(x => x.Section, x => (HarmonicRhythm)x.Value!);
            // a planed section's chords all the home's (PlaningTest)
            var planed = song.Trace.Where(x => x.Point == TracePoints.Planing && x.Value is not null).Select(x => x.Section).ToHashSet();
            foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.Chord && !planed.Contains(x.Section)))
            {
                entries++;
                // the note's place in the pattern: its bar's start and its place in the bar
                var rhythm = rhythms[entry.Section];
                var chord = rhythm.IndexAt(entry.Bar % rhythm.Meter.PatternBarCount * rhythm.Meter.BarDuration + entry.Position);
                var hasRoleChord = !entry.StateMap.GetStateValue(CompositionStateKinds.RoleChord).IsEmpty;
                await Assert.That(hasRoleChord).IsEqualTo(chord == 0 || chord == rhythm.Count - 1).Because($"bar {entry.Bar}, chord {chord} of {rhythm.Count}");
            }
        }

        await Assert.That(entries).IsGreaterThan(0);
    }
}

using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>The bass under a riff on a driven guitar, which a band's bass plays with.</summary>
public sealed class DrivenRiffBassTest
{
    private static readonly string[] Genres = ["rock", "metal", "djent", "nuMetal", "punk"];

    private static bool IsDriven(CorpusSong song) =>
        song.Song.TrackDefinitions.TryGetValue(song.Track(TrackRole.Riff), out var riff) && InstrumentTraits.Has(((PitchInstrumentTrack)riff).InstrumentCode, InstrumentTrait.Driven);

    private static CorpusSong[] Songs(string genre) => TestCorpus.InParallel(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre))));

    /// <summary>Whether a note of the track sounds in the span.</summary>
    private static bool Sounds(CorpusSong song, int track, double start, double end) =>
        song.Song.Notes!.GetValueOrDefault(track)?.Any(x => x.Position < end - 1e-9 && x.Position + x.Value.Duration > start + 1e-6) ?? false;

    /// <summary>
    ///     The bass plays every phrase the riff plays, but in the opening, a section it sits out, a section the twin leads,
    ///     whose lead line the bass plays its own under, and a phrase its texture leaves it out of, as the riff opening a
    ///     section alone.
    /// </summary>
    [Test]
    public async Task UnderADrivenRiff_TheBass_PlaysEveryPhraseItPlays_ButInTheOpening_AndInASectionItSitsOut()
    {
        var phrases = 0;
        foreach (var (genre, song) in Genres.SelectMany(x => Songs(x).Select(song => (x, song))).Where(x => IsDriven(x.song)))
        {
            var events = song.Song.TrackEventStateTimelineMap.TrackTimelineMap;
            if (!events.ContainsKey(song.Track(TrackRole.Bass)))
                continue;
            bool Plays(int track, double start, double end) => events[track].EventTimeline.Any(x => x.Position >= start - 1e-9 && x.Position < end - 1e-9);
            var twinLed = song.Trace.Where(x => x.Point == TracePoints.TwinLead && (bool)x.Value!).Select(x => x.Section).ToHashSet();
            foreach (var span in song.Map.Sections.Skip(1).Where(x => Plays(song.Track(TrackRole.Bass), x.Start, x.End) && !twinLed.Contains(x.SectionId)))
            {
                var silent = song.Texture(span).PhraseSilent;
                foreach (var ((_, start, end), phrase) in span.Phrases.Select((x, p) => (x, p)))
                {
                    if (!Plays(song.Track(TrackRole.Riff), start, end) || phrase < silent.Length && silent[phrase].Contains(TrackRole.Bass))
                        continue;
                    phrases++;
                    await Assert.That(Plays(song.Track(TrackRole.Bass), start, end)).IsTrue().Because($"{genre} seed {song.Seed}, phrase at {start}");
                }
            }
        }

        await Assert.That(phrases).IsGreaterThan(100);
    }

    /// <summary>
    ///     The bass plays under every phrase of a driven riff by the program the riff sounds in the section, its form's or the
    ///     instrument it switches to there (<see cref="InstrumentsOverTime" />), not its own: in songs whose parts switch
    ///     instrument often, a section whose riff sounds a driven guitar has the bass in every phrase the riff plays, but in
    ///     the opening, a section it sits out, one the twin leads and a phrase its texture leaves it out of; and a section whose
    ///     riff sounds a clean one has none of it but where the bass doubles the riff of its own.
    /// </summary>
    [Test]
    public async Task UnderARiffSoundingADrivenGuitar_TheBass_PlaysEveryPhraseItPlays()
    {
        var (sections, switched, phrases, clean) = (0, 0, 0, 0);
        var overrides = (string genre) => new SongOverrides(Genre: GenrePresets.Genre(genre), Facets: ImmutableDictionary<Facet, double>.Empty.Add(Facet.Sound, 0.9));
        foreach (var (genre, song) in Genres.SelectMany(genre => TestCorpus.InParallel(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, overrides(genre))).Select(song => (genre, song))))
        {
            var notes = song.Song.Notes!;
            if (notes.GetValueOrDefault(song.Track(TrackRole.Riff)) is not { } riff || notes.GetValueOrDefault(song.Track(TrackRole.Bass)) is not { } bass)
                continue;
            var own = ((PitchInstrumentTrack)song.Song.TrackDefinitions[song.Track(TrackRole.Riff)]).InstrumentCode;
            var twinLed = song.Trace.Where(x => x.Point == TracePoints.TwinLead && (bool)x.Value!).Select(x => x.Section).ToHashSet();
            // the appearances whose bass plays the riff with it, a doubling of the pair's own, by their places
            var withRiff = song.Trace.Where(t => t.Point == TracePoints.LineDoubling && t.Value is (int, TrackRole.Riff, TrackRole.Bass, int)).Select(t => (((int Index, TrackRole, TrackRole, int))t.Value!).Index).ToHashSet();
            bool Plays(Rmg.Core.Events.EventTimeline<RealizedNote> line, double start, double end) => line.Any(x => x.Position >= start - 1e-9 && x.Position < end - 1e-9);
            foreach (var (span, index) in song.Map.Sections.Select((x, i) => (x, i)).Skip(1).Where(x => Plays(bass, x.x.Start, x.x.End) && !twinLed.Contains(x.x.SectionId)))
            {
                // the program most of the riff's own notes there sound, a solo's and a variant's bars aside
                var programs = riff.Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.End - 1e-9 && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0)
                    .Select(x => InstrumentsOverTime.ProgramOf(x.Value.State, own)).ToArray();
                if (programs.Length == 0)
                    continue;
                var program = programs.GroupBy(x => x).MaxBy(x => x.Count())!.Key;
                // a riff sounding a clean guitar there, its own driven or not, no bass under it but the pair's
                if (!InstrumentTraits.Has(program, InstrumentTrait.Driven))
                {
                    if (withRiff.Contains(index))
                        continue;
                    clean += program != own ? 1 : 0;
                    await Assert.That(bass.Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.End - 1e-9 && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == (int)TrackRole.Riff + 1)).IsEmpty()
                        .Because($"{genre} seed {song.Seed}, section at {span.Start}, the riff on {program}, its own {own}");
                    continue;
                }
                sections++;
                switched += program != own ? 1 : 0;
                var silent = song.Texture(span).PhraseSilent;
                foreach (var ((_, start, end), phrase) in span.Phrases.Select((x, p) => (x, p)))
                {
                    if (!Plays(riff, start, end) || phrase < silent.Length && silent[phrase].Contains(TrackRole.Bass))
                        continue;
                    phrases++;
                    await Assert.That(Plays(bass, start, end)).IsTrue().Because($"{genre} seed {song.Seed}, phrase at {start}, the riff on {program}, its own {own}");
                }
            }
        }

        Console.WriteLine($"{sections} sections of a riff sounding a driven guitar, {switched} of them on another than its own, {phrases} phrases; {clean} switched to a clean one");
        await Assert.That(switched).IsGreaterThan(10);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var genre in Genres)
        {
            var (bars, without) = (0, new Dictionary<string, int>());
            foreach (var song in Songs(genre).Where(IsDriven))
            {
                // the intro's bars as the section it plays as has them, a hook's its chorus's; an intro of its own in
                // the song's first meter, cut at the first section
                var introBars = song.Map.Plays.Where(x => !x.IsEnding && !x.IsOwn).Select(x => x.Span).FirstOrDefault() is { } intro
                    ? intro.Bars
                    : new SectionSpan(-1, 0, song.Origin, song.Map.Meter, 0).Bars;
                foreach (var (_, t, end) in introBars)
                    if (Sounds(song, song.Track(TrackRole.Riff), t, end))
                    {
                        bars++;
                        if (!Sounds(song, song.Track(TrackRole.Bass), t, end))
                            without["intro"] = without.GetValueOrDefault("intro") + 1;
                    }

                foreach (var span in song.Map.Sections)
                {
                    var whole = !Sounds(song, song.Track(TrackRole.Bass), span.Start, span.End);
                    foreach (var (_, t, end) in span.Bars)
                    {
                        if (!Sounds(song, song.Track(TrackRole.Riff), t, end))
                            continue;
                        bars++;
                        if (Sounds(song, song.Track(TrackRole.Bass), t, end))
                            continue;
                        var cause = whole ? "whole section" : span.Start < song.Origin + 1e-9 ? "opening" : "within a section";
                        without[cause] = without.GetValueOrDefault(cause) + 1;
                    }
                }
            }

            Console.WriteLine($"{genre}: {bars} bars of a driven riff, without the bass {without.Values.Sum() / (double)bars:P1}: " +
                              string.Join(", ", without.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / (double)bars:P1}")));
        }

        await Task.CompletedTask;
    }
}

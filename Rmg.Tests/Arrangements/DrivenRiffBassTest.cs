using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>
///     The bass under a riff on a driven guitar, which a band's bass plays with: a rule of the arrangement, which the textures
///     and the sections' rests keep, no stage filling the bass in.
/// </summary>
public sealed class DrivenRiffBassTest
{
    private static readonly string[] Genres = ["rock", "metal", "djent", "nuMetal", "punk"];

    private static bool IsDriven(CorpusSong song) =>
        song.Song.TrackDefinitions.TryGetValue(song.Track(TrackRole.Riff), out var riff) && InstrumentTraits.Has(((PitchInstrumentTrack)riff).InstrumentCode, InstrumentTrait.Driven);

    private static CorpusSong[] Songs(string genre, int count) => TestCorpus.InParallel(Enumerable.Range(0, count), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre))));

    /// <summary>A part's notes, but a riser the song gives it to carry, a reverse cymbal on its channel, which it does not play (<see cref="Risers" />).</summary>
    private static Rmg.Core.Events.TimelineItem<RealizedNote>[] Played(CorpusSong song, TrackRole role) =>
        song.Song.Notes!.GetValueOrDefault(song.Track(role))?.Where(x => !Risers.IsRiser(x.Value.State)).ToArray() ?? [];

    /// <summary>The riff's own line, not a solo's on its part, the soloist's line and not the riff's, under which the bass plays its own.</summary>
    private static Rmg.Core.Events.TimelineItem<RealizedNote>[] OwnLine(CorpusSong song) =>
        [..Played(song, TrackRole.Riff).Where(x => x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0)];

    /// <summary>Whether a note the part plays sounds in the span.</summary>
    private static bool Sounds(CorpusSong song, TrackRole role, double start, double end) =>
        Played(song, role).Any(x => x.Position < end - 1e-9 && x.Position + x.Value.Duration > start + 1e-6);

    /// <summary>
    ///     A bass playing the riff's notes plays them singly in its own register, never the octaves the riff plays in a
    ///     section, whether it doubles the riff or fills a phrase under a driven one.
    /// </summary>
    [Test]
    public async Task TheBassPlayingTheRiffsNotes_NeverPlaysThemInOctaves()
    {
        var notes = 0;
        foreach (var (genre, song) in Genres.SelectMany(x => Songs(x, 64).Select(song => (x, song))))
            foreach (var note in Played(song, TrackRole.Bass).Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == (int)TrackRole.Riff + 1))
            {
                notes++;
                await Assert.That(note.Value.State.GetStateValue(CompositionStateKinds.Octave)).IsEqualTo(0).Because($"{genre} seed {song.Seed}, at {note.Position}");
            }

        await Assert.That(notes).IsGreaterThan(100);
    }

    /// <summary>
    ///     The bass plays every phrase the riff plays, but in the opening, a section it sits out, a section the twin leads,
    ///     whose lead line the bass plays its own under, and a phrase its texture leaves it out of, as the riff opening a
    ///     section alone; a riser the bass carries is none of its playing, and a solo on the riff's part none of the riff's.
    /// </summary>
    [Test]
    public async Task UnderADrivenRiff_TheBass_PlaysEveryPhraseItPlays_ButInTheOpening_AndInASectionItSitsOut()
    {
        var phrases = 0;
        foreach (var (genre, song) in Genres.SelectMany(x => Songs(x, 128).Select(song => (x, song))).Where(x => IsDriven(x.song)))
        {
            if (!song.Song.Notes!.ContainsKey(song.Track(TrackRole.Bass)))
                continue;
            // the riff's own line, not a solo's on its part, the soloist's line under which the bass plays its own
            var lines = new Dictionary<TrackRole, Rmg.Core.Events.TimelineItem<RealizedNote>[]> { [TrackRole.Bass] = Played(song, TrackRole.Bass), [TrackRole.Riff] = OwnLine(song) };
            bool Plays(TrackRole role, double start, double end) => lines[role].Any(x => x.Position >= start - 1e-9 && x.Position < end - 1e-9);
            var twinLed = song.Trace.Where(x => x.Point == TracePoints.TwinLead && (bool)x.Value!).Select(x => x.Section).ToHashSet();
            foreach (var span in song.Map.Sections.Skip(1).Where(x => Plays(TrackRole.Bass, x.Start, x.End) && !twinLed.Contains(x.SectionId)))
            {
                var silent = song.Texture(span).PhraseSilent;
                foreach (var ((_, start, end), phrase) in span.Phrases.Select((x, p) => (x, p)))
                {
                    if (!Plays(TrackRole.Riff, start, end) || phrase < silent.Length && silent[phrase].Contains(TrackRole.Bass))
                        continue;
                    phrases++;
                    await Assert.That(Plays(TrackRole.Bass, start, end)).IsTrue().Because($"{genre} seed {song.Seed}, phrase at {start}");
                }
            }
        }

        await Assert.That(phrases).IsGreaterThan(100);
    }

    /// <summary>
    ///     The bass plays under every phrase of a driven riff by the program the riff sounds in the section, its form's or the
    ///     instrument it switches to there (<see cref="InstrumentsOverTime" />), not its own: in songs whose parts switch
    ///     instrument often, a section whose riff sounds a driven guitar has the bass in every phrase the riff plays, but in
    ///     the opening, a section it sits out, one the twin leads and a phrase its texture leaves it out of, a riser the bass
    ///     carries none of its playing.
    /// </summary>
    [Test]
    public async Task UnderARiffSoundingADrivenGuitar_TheBass_PlaysEveryPhraseItPlays()
    {
        var (sections, switched, phrases) = (0, 0, 0);
        var overrides = (string genre) => new SongOverrides(Genre: GenrePresets.Genre(genre), Facets: ImmutableDictionary<Facet, double>.Empty.Add(Facet.Sound, 0.9));
        foreach (var (genre, song) in Genres.SelectMany(genre => TestCorpus.InParallel(Enumerable.Range(0, 128), seed => TestCorpus.Get(seed, overrides(genre))).Select(song => (genre, song))))
        {
            var (riff, bass) = (OwnLine(song), Played(song, TrackRole.Bass));
            if (riff.Length == 0 || bass.Length == 0)
                continue;
            var own = ((PitchInstrumentTrack)song.Song.TrackDefinitions[song.Track(TrackRole.Riff)]).InstrumentCode;
            var twinLed = song.Trace.Where(x => x.Point == TracePoints.TwinLead && (bool)x.Value!).Select(x => x.Section).ToHashSet();
            bool Plays(Rmg.Core.Events.TimelineItem<RealizedNote>[] line, double start, double end) => line.Any(x => x.Position >= start - 1e-9 && x.Position < end - 1e-9);
            foreach (var span in song.Map.Sections.Skip(1).Where(x => Plays(bass, x.Start, x.End) && !twinLed.Contains(x.SectionId)))
            {
                // the program most of the riff's own notes there sound, a solo's and a variant's bars aside
                var programs = riff.Where(x => x.Position >= span.Start - 1e-9 && x.Position < span.End - 1e-9 && x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0)
                    .Select(x => InstrumentsOverTime.ProgramOf(x.Value.State, own)).ToArray();
                if (programs.Length == 0)
                    continue;
                var program = programs.GroupBy(x => x).MaxBy(x => x.Count())!.Key;
                if (!InstrumentTraits.Has(program, InstrumentTrait.Driven))
                    continue;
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

        Console.WriteLine($"{sections} sections of a riff sounding a driven guitar, {switched} of them on another than its own, {phrases} phrases");
        await Assert.That(switched).IsGreaterThan(10);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var genre in Genres)
        {
            var (bars, without) = (0, new Dictionary<string, int>());
            foreach (var song in Songs(genre, 32).Where(IsDriven))
            {
                // the intro's bars as the section it plays as has them, a hook's its chorus's; an intro of its own in
                // the song's first meter, cut at the first section
                var introBars = song.Map.Plays.Where(x => !x.IsEnding && !x.IsOwn).Select(x => x.Span).FirstOrDefault() is { } intro
                    ? intro.Bars
                    : new SectionSpan(-1, 0, song.Origin, song.Map.Meter, 0).Bars;
                foreach (var (_, t, end) in introBars)
                    if (Sounds(song, TrackRole.Riff, t, end))
                    {
                        bars++;
                        if (!Sounds(song, TrackRole.Bass, t, end))
                            without["intro"] = without.GetValueOrDefault("intro") + 1;
                    }

                foreach (var span in song.Map.Sections)
                {
                    var whole = !Sounds(song, TrackRole.Bass, span.Start, span.End);
                    foreach (var (_, t, end) in span.Bars)
                    {
                        if (!Sounds(song, TrackRole.Riff, t, end))
                            continue;
                        bars++;
                        if (Sounds(song, TrackRole.Bass, t, end))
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

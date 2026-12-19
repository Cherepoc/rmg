using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using static Rmg.Tests.Sets.DrumDeviceValueTest;
using static Rmg.Tests.Sets.LineDeviceValueTest;
using static Rmg.Tests.Sets.SoundValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     How a part's sound plays set (<see cref="SongSets.SoundDevices" />), over more songs than the rules
///     (<see cref="SoundValueTest" />) meet, each song unset and set alike.
/// </summary>
public sealed class SoundValueReportTest
{
    // a part's notes in an appearance, every stretch it plays as, as a text compared before and after a set: where, what, how
    // long and loud, and on what and how struck
    private static string NotesIn(CorpusSong song, TrackRole role, int index) => !song.Song.Notes!.TryGetValue(song.Track(role), out var notes) ? ""
        : string.Join(" ", notes.Where(n => song.Map.PlayingAt(n.Position)?.Index == index).Select(n => $"{n.Position:F3}:{string.Join(",", n.Value.Pitches)}:{n.Value.Duration:F3}:{n.Value.Velocity:F3}"
                                                                                                          + $":{n.Value.State.GetStateValue(CompositionStateKinds.Program)}:{n.Value.State.GetStateValue(CompositionStateKinds.PalmMute)}"
                                                                                                          + $":{n.Value.State.GetStateValue(CompositionStateKinds.Strum):F3}"));

    // a part's notes picked in an appearance's own stretch
    private static int Picked(CorpusSong song, TrackRole role, int index)
    {
        var span = song.Map.Plays.Single(x => x.Index == index && x.IsOwn && !x.IsEnding).Span;
        return song.Song.Notes!.TryGetValue(song.Track(role), out var notes)
            ? notes.Count(x => x.IsWithin(span.Start, span.End) && x.Value.State.GetStateValue(CompositionStateKinds.Articulation).Value.TremoloStep > 0)
            : 0;
    }

    /// <summary>
    ///     Each sound set otherwise than it drew, alone, in the first appearance of a section of each song neither first nor
    ///     looping, its part the next by the song's seed among those that play it: how often it plays as set, by which rule
    ///     otherwise, in how many its part's notes change, a tremolo set on its picked notes, and each level's MIDI steps between
    ///     its ends. The target: a sound set plays as set but where a calm section or a build's condition holds it, its notes
    ///     changing where its part plays notes it touches; a tremolo set on picking; a level some 15 to 20 MIDI steps either side
    ///     of the genre's own, about 30 between its ends.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        var families = SongSets.PartDevices.SelectMany(family => family.Values.First().Kind == SetKind.Pool ? [(family, (string?)null)]
            : family.Values.SelectMany(x => x.Options).Distinct().Select(o => (family, (string?)o))).ToArray();
        // the corpus's songs, and post-rock's picking and building half the time, as the corpus's never build
        var picking = GenrePresets.With("postRock", Rmg.Core.Composition.GenreChoices.Articulation, ("tremolo", 0.5), ("tremoloBuild", 0.5));
        foreach (var (name, made) in new (string, Func<int, CorpusSong>)[]
                 {
                     ("the corpus", seed => TestCorpus.Unset(TestCorpus.Get(seed))),
                     ("post-rock picking and building half the time", seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: picking))))
                 })
            Measure(name, made, families);
        await Task.CompletedTask;
    }

    private static void Measure(string name, Func<int, CorpusSong> made, (ImmutableDictionary<TrackRole, Settable> family, string? option)[] families)
    {
        var measures = TestCorpus.Streamed(Enumerable.Range(0, 64), seed =>
        {
            var song = made(seed);
            var rows = new List<(string Name, StageRule? Rule, bool Moved, int Picked, double Steps)>();
            if (FreeSection(song) is not { } id)
                return rows;
            var at = AppearancesOf(song, id)[0];
            foreach (var (family, option) in families)
            {
                var entries = family.OrderBy(x => ((int)x.Key + seed) % 16).Select(x => x.Value).Where(x => SoundAt(song, at, x, option) is not null).ToArray();
                if (entries.Length == 0)
                    continue;
                var entry = entries[0];
                var role = SongSets.PartOfEntry(entry.Name, option)!.Value;
                // and a build set on, as well, where it may play, unbuilt and refused nothing: an appearance into a louder one on an
                // instrument struck again
                if (option == "built" && SongSets.Tremolos.SelectMany(x => Enumerable.Range(0, song.Map.Sections.Length).Select(i => (Role: x.Key, Entry: x.Value, Index: i, Value: SoundAt(song, i, x.Value, option))))
                        .FirstOrDefault(x => x.Value is { Drawn.Value: 0, Refused.IsEmpty: true }) is { Value: not null } free)
                {
                    var on = With(song, SoundSet(song, free.Index, free.Entry, option, new SetValue(option, 1)));
                    rows.Add(("section.tremolo built where it may", SoundAt(on, free.Index, free.Entry, option)!.Rule, NotesIn(on, free.Role, free.Index) != NotesIn(song, free.Role, free.Index), -1, 0));
                }
                var set = With(song, SoundSet(song, at, entry, option, OtherSound(entry, option, SoundAt(song, at, entry, option)!.Drawn)));
                var value = SoundAt(set, at, entry, option)!;
                // a build's cause, as the song tells it, its kinds counted apart
                if (option == "built" && value.Rule is not null)
                    rows.Add(($"build refused: {string.Join("; ", set.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Choice == entry.Name)
                        .Select(x => x.Rule.Contains("is not struck again") ? "its instrument is not struck again" : x.Rule))}", value.Rule, false, -1, 0));
                rows.Add(($"{SongSets.FamilyOf(entry)} {option}", value.Rule, NotesIn(set, role, at) != NotesIn(song, role, at), value.Used.Value == 1 && option == "picked" ? Picked(set, role, at) : -1, 0));
            }
            foreach (var option in SongSets.Levels.Options.Where(x => SoundAt(song, at, SongSets.Levels, x) is not null))
            {
                var role = SongSets.PartOfOption(option);
                double Mean(double end) => With(song, SoundSet(song, at, SongSets.Levels, option, new SetValue(option, end))) is var set && set.Song.Notes!
                    .Where(x => set.Song.TrackDefinitions[x.Key].Role == role).SelectMany(x => x.Value).Where(x => set.Map.PlayingAt(x.Position)?.Index == at)
                    .Select(x => Render.ToMidiVelocity(x.Value.Velocity)).DefaultIfEmpty(double.NaN).Average() is var mean ? mean : double.NaN;
                rows.Add(($"levels {option}", null, true, -1, 127 * (Mean(1) - Mean(0))));
            }
            return rows;
        }).SelectMany(x => x).ToArray();
        Console.WriteLine($"{name}:");
        foreach (var group in measures.GroupBy(x => x.Name))
        {
            var sets = group.Count();
            var line = $"  {group.Key}: {sets} set, {group.Count(x => x.Rule is null) / (double)sets:P0} as set, "
                       + string.Join("", group.Where(x => x.Rule is not null).GroupBy(x => x.Rule).Select(x => $"{x.Key} {x.Count()}, "));
            line += group.Key.StartsWith("levels")
                ? $"MIDI steps between the ends: mean {group.Where(x => !double.IsNaN(x.Steps)).Select(x => x.Steps).DefaultIfEmpty(double.NaN).Average():F1}, "
                  + $"from {group.Where(x => !double.IsNaN(x.Steps)).Select(x => x.Steps).DefaultIfEmpty(double.NaN).Min():F1} to {group.Where(x => !double.IsNaN(x.Steps)).Select(x => x.Steps).DefaultIfEmpty(double.NaN).Max():F1}"
                : $"its part's notes changed in {group.Count(x => x.Moved) / (double)sets:P0}"
                  + (group.Key.EndsWith("picked") ? $", picked notes in {group.Count(x => x.Picked > 0)} of the {group.Count(x => x.Picked >= 0)} set on that play it" : "");
            Console.WriteLine(line);
        }
    }
}

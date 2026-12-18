using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Takes;

/// <summary>
///     How much of a section's chords Keep the chords too keeps under a take of every draw of it (map.js keepChords, plan 3b
///     §1.8): a section of each song neither first nor looping taken again, and the share of its chords, by root and
///     quality on every beat of every appearance, the same as the song unedited plays them, with 2e's Chord changes take 0
///     alone and with the section's mode, its chords' pace and its chords set beside it as the song made them, as 3b once
///     wrote them. The target: nearly every chord kept, a passing or borrowed chord, which the take's facets and energy may
///     lean, differing now and then; seen at offset 0 of 64 songs, the take alone keeping 16.9% of 5965 beats, the take 0
///     97.4%, and the sets beside it 97.4%, the same 156 beats differing in the same 7 songs; and with a second edit beside
///     the take, the take 0 alone and with the sets alike again: the energy set otherwise 97.8% (5 songs differing), the
///     texture 96.8% (8), a section played again before it 90.8% (9), the meter 35.5% of 4374 beats (60), its chords laid
///     over other bars. The take 0 draws the harmony's values from the streams it keeps, so Keep the chords too writes it
///     alone, no sets.
/// </summary>
public sealed class KeepChordsReportTest
{
    private static SongStructure FormOf(CorpusSong song) => (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

    /// <summary>A section of the song's that is not its first and does not loop, its middle appearance's where it is such; none where the song has none.</summary>
    private static int? FreeSection(CorpusSong song)
    {
        var first = song.Map.Sections[0].SectionId;
        var free = song.Map.Sections.Select(x => x.SectionId).Distinct()
            .Where(id => id != first && !song.Trace.Any(x => x.Point == TracePoints.LinesFrom && x.Section == id)).ToArray();
        var middle = song.Map.Sections[song.Map.Sections.Length / 2].SectionId;
        return free.Length == 0 ? null : free.Contains(middle) ? middle : free[0];
    }

    /// <summary>A chord's root and the quality of its triad, by its name: "Am7" as "A m", "Cmaj7" as "C", "Gsus4" as "G sus".</summary>
    private static string Triad(string chord)
    {
        if (chord == SongHarmony.NoChord)
            return chord;
        var root = ChordNames.KeyNames.Where(chord.StartsWith).MaxBy(x => x.Length)!;
        var suffix = chord[root.Length..];
        var quality = suffix.StartsWith("dim") || suffix.StartsWith("m7♭5") ? "dim"
            : suffix.StartsWith('m') && !suffix.StartsWith("maj") ? "m"
            : suffix.Contains("aug") || suffix.Contains("♯5") ? "aug"
            : suffix.Contains("sus") || suffix.Contains("(no3)") || suffix == "5" ? "no third"
            : "";
        return $"{root} {quality}";
    }

    /// <summary>The chord on each beat of each appearance of a section, by root and quality, as the song plays it.</summary>
    private static string[][] ChordsOf(CorpusSong song, int id)
    {
        var changes = song.Rendered.Harmony;
        string At(double position) => changes.LastOrDefault(x => x.Position <= position + 1e-6) is { } change ? Triad(change.Chord) : SongHarmony.NoChord;
        return
        [
            ..song.Map.Sections.Where(x => x.SectionId == id)
                .Select(span => Enumerable.Range(0, (int)Math.Floor(span.End - span.Start + 1e-6)).Select(beat => At(span.Start + beat)).ToArray())
        ];
    }

    /// <summary>The beats two songs' appearances of a section share, and those of them whose chords are the same, appearance by appearance.</summary>
    private static (int Beats, int Same) Compare(string[][] unedited, string[][] edited)
    {
        var (beats, same) = (0, 0);
        foreach (var (a, b) in unedited.Zip(edited))
            for (var beat = 0; beat < Math.Min(a.Length, b.Length); beat++)
            {
                beats++;
                same += a[beat] == b[beat] ? 1 : 0;
            }
        return (beats, same);
    }

    /// <summary>
    ///     The sets Keep the chords too would write a section, of every appearance, each as the song unedited played it: its mode, its
    ///     chords' pace, and its chords, the template where it played one, else its own.
    /// </summary>
    private static Set[] KeptSets(CorpusSong song, int id)
    {
        var key = FormOf(song).KeyOf(id);
        var values = song.Trace.Where(x => x.Point == TracePoints.SectionValue && x.Section == id).Select(x => (SectionValueTrace)x.Value!)
            .Where(x => x.Appearance is null).ToDictionary(x => x.Choice, x => x.Used.Option!);
        var template = values[SongSets.Progression.Name];
        return
        [
            new Set(key, SongSets.Mode.Name, values[SongSets.Mode.Name], null),
            new Set(key, SongSets.HarmonicRhythm.Name, values[SongSets.HarmonicRhythm.Name], null),
            template == Rmg.Core.Composition.Progressions.Drawn ? new Set(key, SongSets.Chords.Name, values[SongSets.Chords.Name], null) : new Set(key, SongSets.Progression.Name, template, null)
        ];
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var (songs, keptSongs, setSongs) = (0, 0, 0);
        (int Beats, int Same) taken = (0, 0), kept = (0, 0), set = (0, 0);
        foreach (var song in TestCorpus.Stream(64).Select(x => TestCorpus.Untaken(TestCorpus.Unset(x))))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            Take[] everything = [new Take(key, null, 1, null)];
            Take[] chordsKept = [..everything, new Take(key, null, 0, null) { Concern = TakeConcern.Chords }];
            var unedited = ChordsOf(song, id);
            (int Beats, int Same) Of(Take[] takes, Set[]? sets) => Compare(unedited, ChordsOf(TestCorpus.Get(song.Seed, song.Overrides with { Takes = [..takes], Sets = sets is null ? null : [..sets] }), id));
            static (int Beats, int Same) Add((int Beats, int Same) a, (int Beats, int Same) b) => (a.Beats + b.Beats, a.Same + b.Same);
            taken = Add(taken, Of(everything, null));
            var (keptHere, setHere) = (Of(chordsKept, null), Of(chordsKept, KeptSets(song, id)));
            kept = Add(kept, keptHere);
            set = Add(set, setHere);
            keptSongs += keptHere.Same < keptHere.Beats ? 1 : 0;
            setSongs += setHere.Same < setHere.Beats ? 1 : 0;
        }
        Console.WriteLine($"of {songs} songs' sections taken again, the chords the same as unedited on {taken.Same / (double)taken.Beats:P1} of {taken.Beats} beats under the take alone "
                          + $"({taken.Beats - taken.Same} differing), {kept.Same / (double)kept.Beats:P1} of {kept.Beats} with 2e's Chord changes take 0 ({kept.Beats - kept.Same}), "
                          + $"{set.Same / (double)set.Beats:P1} of {set.Beats} with 3b's sets beside it ({set.Beats - set.Same}); songs with a chord differing: {keptSongs} with 2e's, {setSongs} with 3b's");
        await Task.CompletedTask;
    }

    /// <summary>What a section drew of a value, as the section itself records it, its first record's.</summary>
    private static SetValue DrawnOf(CorpusSong song, int id, string choice) =>
        song.Trace.Where(x => x.Point == TracePoints.SectionValue && x.Section == id).Select(x => (SectionValueTrace)x.Value!).First(x => x.Choice == choice).Drawn;

    /// <summary>
    ///     A second edit beside the take, by its name, which may draw the section's harmony again: its energy, its meter or its
    ///     texture set otherwise than it drew, or a section played again before its first appearance, the one before it, the
    ///     plays lean kept as the page keeps it with an order of its own; the sets it adds, and the form it gives.
    /// </summary>
    private static (string Name, Func<CorpusSong, int, (Set[] Sets, GivenForm? Form)> Edit)[] SecondEdits { get; } =
    [
        ("energy", (song, id) =>
        {
            var drawn = DrawnOf(song, id, SongSets.Energy.Name).Value!.Value;
            var value = Math.Round((drawn + 1 <= 2 ? drawn + 1 : drawn - 1) * 4) / 4;
            return ([new Set(FormOf(song).KeyOf(id), SongSets.Energy.Name, null, value)], null);
        }),
        ("meter", (song, id) =>
            ([new Set(FormOf(song).KeyOf(id), SongSets.Meter.Name, DrawnOf(song, id, SongSets.Meter.Name).Option == "3/4" ? "6/8" : "3/4", null)], null)),
        ("texture", (song, id) =>
            ([new Set(FormOf(song).KeyOf(id), SongSets.Texture.Name, SongSets.Texture.Options.First(x => x != DrawnOf(song, id, SongSets.Texture.Name).Option), null)], null)),
        ("a section inserted before it", (song, id) =>
        {
            var form = FormOf(song);
            var at = form.SectionIds.IndexOf(id);
            ImmutableArray<FormPlace> order = [..Enumerable.Range(0, form.SectionIds.Length).SelectMany(i => i == at ? [new FormPlace(at - 1, 1), new FormPlace(i, 0)] : new[] { new FormPlace(i, 0) })];
            return ([], new GivenForm(form, order));
        })
    ];

    /// <summary>
    ///     Whether Keep the chords too's sets keep more than its take 0 where another edit beside the take may draw the
    ///     section's harmony again (<see cref="SecondEdits" />): under each, the chords the same as unedited with the take 0
    ///     alone and with the sets beside it, over the same songs and sections as <see cref="Report" />.
    /// </summary>
    [Test]
    [Explicit]
    public async Task UnderASecondEditReport()
    {
        var songs = TestCorpus.Stream(64).Select(x => TestCorpus.Untaken(TestCorpus.Unset(x))).Where(x => FreeSection(x) is not null).ToArray();
        foreach (var (name, edit) in SecondEdits)
        {
            (int Beats, int Same) kept = (0, 0), set = (0, 0);
            var (keptSongs, setSongs) = (0, 0);
            foreach (var song in songs)
            {
                var id = FreeSection(song)!.Value;
                var key = FormOf(song).KeyOf(id);
                Take[] takes = [new Take(key, null, 1, null), new Take(key, null, 0, null) { Concern = TakeConcern.Chords }];
                var (sets, form) = edit(song, id);
                var lean = (((double Lean, bool HasTarget))song.Trace.Single(x => x.Point == TracePoints.PlaysLean).Value!).Lean;
                var unedited = ChordsOf(song, id);
                (int Beats, int Same) Of(Set[] given) => Compare(unedited, ChordsOf(TestCorpus.Get(song.Seed, song.Overrides with
                {
                    Takes = [..takes], Sets = [..given], Form = form ?? song.Overrides.Form, PlaysLean = form is null ? song.Overrides.PlaysLean : lean
                }), id));
                var (keptHere, setHere) = (Of(sets), Of([..sets, ..KeptSets(song, id)]));
                kept = (kept.Beats + keptHere.Beats, kept.Same + keptHere.Same);
                set = (set.Beats + setHere.Beats, set.Same + setHere.Same);
                keptSongs += keptHere.Same < keptHere.Beats ? 1 : 0;
                setSongs += setHere.Same < setHere.Beats ? 1 : 0;
            }
            Console.WriteLine($"{name}: of {songs.Length} songs, the chords the same as unedited on {kept.Same / (double)kept.Beats:P1} of {kept.Beats} beats with the take 0 alone "
                              + $"({keptSongs} songs differing), {set.Same / (double)set.Beats:P1} of {set.Beats} with the sets beside it ({setSongs} songs differing)");
        }
        await Task.CompletedTask;
    }
}

using System.Collections.Immutable;
using System.Text.Encodings.Web;
using System.Text.Json;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Listening;

/// <summary>
///     The questions the page's listening mode asks (<c>Client/listening.json</c>): each a device heard with and without,
///     in a genre where it plays, the corpus seeds where the trace finds it playing.
/// </summary>
public sealed class ListeningQuestionsTest
{
    /// <summary>How many songs each question is heard over.</summary>
    private const int Seeds = 6;

    /// <param name="Id">How a verdict names the question, a word or two.</param>
    /// <param name="Text">What the listener is asked.</param>
    /// <param name="Decides">What the answer decides.</param>
    /// <param name="Genre">The preset the songs are made in, none for the songs' own.</param>
    /// <param name="Skip">The stages the song without the device leaves out.</param>
    /// <param name="GenrePatch">
    ///     The options the song without the device lays over its genre's, by choice and option, the genre's others as they
    ///     are: an amount or its three ends; none for none.
    /// </param>
    /// <param name="At">Where the song first plays the device, in beats, as its trace and notes have it; none where it does not.</param>
    /// <param name="In">The sections the device plays in, where alone it is listened to; every section for none.</param>
    /// <param name="With">The settings the songs with the device are given, by the page's name, as its steps; none for none.</param>
    /// <param name="Without">The settings the songs without it are given, as <paramref name="With" />.</param>
    /// <param name="Places">
    ///     Where the device plays, in beats, each heard from the bar before it, alike in the two songs; none
    ///     for a device that plays throughout what it is heard in, heard from a pattern's start.
    /// </param>
    /// <param name="Contrast">
    ///     Where a device that is a contrast within the song first plays its other side, in beats, which the song is heard
    ///     from, the bar before, so that both are heard in it, its place still where the songs differ: a line plain before
    ///     it is picked; none for a device heard at its place alone.
    /// </param>
    /// <param name="WithPatch">The options the song with the device lays over its genre's, as <paramref name="GenrePatch" />: a device the preset lacks added; none for none.</param>
    private sealed record Question(
        string Id,
        string Text,
        string Decides,
        string? Genre,
        string[] Skip,
        Dictionary<string, Dictionary<string, object>>? GenrePatch,
        Func<CorpusSong, double?> At,
        Func<CorpusSong, SectionSpan, bool>? In = null,
        Dictionary<string, int>? With = null,
        Dictionary<string, int>? Without = null,
        Func<CorpusSong, double[]>? Places = null,
        Dictionary<string, Dictionary<string, object>>? WithPatch = null,
        Func<CorpusSong, double?>? Contrast = null
    );

    private static readonly Question[] Questions =
    [
        new("orchestral-marks", "An Orchestral piece whose drums mark its form, striking its section starts and swelling into some, at its preset's amounts, against the same marks at the songs' own: a difference you hear, or the same piece?",
            "Whether a genre's drums' marks keep amounts of their own (marks, Orchestral's often 55 and swells 70, Ambient's, Medieval's and Dungeon's near them), against the songs' own, 50 and 50; heard the same, the choice cut, the swells' chance raised to the four presets'.", "orchestral", [],
            new() { ["marks"] = new() { ["often"] = 50, ["swells"] = 50 } },
            x => Marked(x).Select(v => (double?)v).FirstOrDefault(), Places: Marked),
        new("techno-mutation", "A Techno track whose drums take an edit now and then, a hit shifted, dropped or doubled and kept bar after bar until a phrase snaps back, against the same track holding its programmed groove: techno's slow variation, or a broken beat out of style?",
            "Whether Techno's groove mutates (mutation.bars, Techno's 0-5-15, its unpinned drums edited in 30% of its sections), against never; heard out of style, none in Techno, or its edits leaned to shifts and ratchets.", "techno", [],
            new() { ["mutation"] = new() { ["bars"] = 0 } },
            x => Edited(x).Select(v => (double?)v).FirstOrDefault(), Places: Edited),
        new("funk-riff-chord", "A Funk riff, on the clavinet or a guitar, striking a chord, its note on top, on the first beat of a new section, against its single note there: a hit that marks the section, or a lump in the line?",
            "How often a riff on an instrument that plays chords lands on a chord where a section starts (lineChords.riff, 50 at every end, every genre's, two or three notes), against never; heard a lump, lowered, heard a hit, raised.", "funk", [],
            new() { ["lineChords"] = new() { ["riff"] = 0 } },
            x => RiffChords(x).Select(v => (double?)v).FirstOrDefault(), Places: RiffChords),
        new("disco-run", "A Disco counter-melody, the strings, running an octave in 16ths into a new section, against the change without the run: a lift into the section, or a flourish you would not miss?",
            "Whether Disco's counter-melody runs into a change of section (lineRun.counterMelody, Disco's 30-40-50, no other genre's), against never; not told apart, the run and its choice cut.", "disco", [],
            new() { ["lineRun"] = new() { ["counterMelody"] = 0 } },
            x => Runs(x).Select(v => (double?)v).FirstOrDefault(), Places: Runs),
        new("jazz-landing", "A Jazz solo whose runs land on the new chord's note where the chord changes, against the same runs going where their cells take them: the line making the changes, or no different?",
            "Whether a solo's run lands on a change of chord (soloLanding.runs, the songs' own 100-70-0, no preset's), against never; not told apart, as in Rock before (solo-landing), the landing cut.", "jazz", [],
            new() { ["soloLanding"] = new() { ["runs"] = 0 } },
            x => Landed(x).Select(v => (double?)v).FirstOrDefault(), Places: Landed),
        new("jazz-solo-own", "A Jazz solo over a section sung before, a line of its own, against the same solo replaying the head note for note, as about half of Jazz's do: a solo, or the tune again?",
            "Whether Jazz's solos are each a line of their own (solos.own 100), against Jazz's 0-50-100, about half on the melody; heard more like solos, own raised to about 0-85-100 in the presets whose solos improvise, the folk presets' kept.", "jazz", [],
            null,
            x => OwnSolos(x).Select(v => (double?)v).FirstOrDefault(), Places: OwnSolos,
            WithPatch: new() { ["solos"] = new() { ["own"] = 100 } }),
        new("rock-switch", "A Rock song's part moving to another instrument for a section, another of its family's or of its role's, against every part on its own instrument throughout: a fresh colour, or the band changing hands for no reason?",
            "Whether a song's parts switch instruments now and then (instrumentSwitches.sections, the songs' own 0-1.5-100, Rock's 6% of its parts' sections), against never; not heard better, the songs' own none at every end, Orchestral's and a preset's that names it kept.", "rock", [],
            new() { ["instrumentSwitches"] = new() { ["sections"] = 0 } },
            x => Switched(x).Select(v => (double?)v).FirstOrDefault(), Places: Switched),
        new("soul-shuffle", "A swung Soul song shuffling its 8ths, against the same song swinging its 16ths, as Soul's swung songs under about 107 a minute do: the soul groove, or a lope?",
            "Whether Soul's swung songs swing their 8ths at all but the slowest tempos (feelValues.sixteenths 0, its 16ths swung only under about 53 a minute), against the songs' own reach, its 16ths swung under about 107; heard the better groove, Soul's sixteenths 0.", "soul", [],
            null,
            x => Shuffled(x) ? x.Origin : null,
            WithPatch: new() { ["feelValues"] = new() { ["sixteenths"] = 0 } }),
        new("chiptune-glide", "A Chiptune lead sliding into some of its notes, the likelier into a leap and a phrase's last note, against every note started on its pitch: a chip tune's portamento, or a smear on the tune?",
            "Whether Chiptune's lead glides (glide.lead 0-10-20, against the songs' own none), into half the notes it may slide into; heard a portamento, Chiptune's 0-10-20 and 16-bit game's 0-5-15.", "chiptune", [],
            null,
            x => Glided(x).Select(v => (double?)v).FirstOrDefault(), Places: Glided,
            WithPatch: new() { ["glide"] = new() { ["lead"] = new[] { 0, 10, 20 } } })
    ];

    /// <summary>A song's notes of a role's parts, in order.</summary>
    private static IEnumerable<TimelineItem<RealizedNote>> Notes(CorpusSong song, TrackRole role) =>
        song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key].Role == role).SelectMany(x => x.Value).OrderBy(x => x.Position);

    /// <summary>A song of a question's made as the song without its device is, its genre patched as the page patches it.</summary>
    private static CorpusSong Without(CorpusSong song, string id) => TestCorpus.Get(song.Seed, OverridesOf(Questions.Single(x => x.Id == id), true));

    /// <summary>Where the drums marking the song's form play a mark the song without the genre's amounts does not, or leave one out it plays, in beats (<see cref="TracePoints.DrumMarks" />).</summary>
    private static double[] Marked(CorpusSong song)
    {
        static HashSet<(int, double)> Of(CorpusSong of) =>
        [
            ..((ImmutableArray<int>)of.Trace.Single(x => x.Point == TracePoints.DrumMarks).Value!).SelectMany(t => of.Song.Notes![t].Select(n => (t, Math.Round(n.Position, 6))))
        ];
        var (with, without) = (Of(song), Of(Without(song, "orchestral-marks")));
        return [..with.Except(without).Union(without.Except(with)).Select(x => x.Item2).Distinct().Order()];
    }

    /// <summary>
    ///     Where the drums play a note the song without its edits does not, or leave one out it plays, in the sections whose
    ///     drums take an edit (<see cref="TracePoints.Mutations" />), in beats.
    /// </summary>
    private static double[] Edited(CorpusSong song)
    {
        var mutated = song.Trace.Where(x => x.Point == TracePoints.Mutations).Select(x => ((int Index, int Made))x.Value!).Where(x => x.Made > 0).Select(x => x.Index).ToHashSet();
        if (mutated.Count == 0)
            return [];
        var drums = song.Song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Drum).Select(x => x.Key).ToArray();
        HashSet<(int, double)> Of(CorpusSong of) =>
            [..drums.Where(of.Song.Notes!.ContainsKey).SelectMany(t => of.Song.Notes![t].Where(n => song.Map.PlayingAt(n.Position) is { IsEnding: false } play && mutated.Contains(play.Index))
                .Select(n => (t, Math.Round(n.Position, 6))))];
        var (with, without) = (Of(song), Of(Without(song, "techno-mutation")));
        return [..with.Except(without).Union(without.Except(with)).Select(x => x.Item2).Distinct().Order()];
    }

    /// <summary>Where the riff lands on a chord at a section's start, its note stacked over the band's chord (<see cref="LineChords" />), in beats.</summary>
    private static double[] RiffChords(CorpusSong song)
    {
        var starts = song.Map.Plays.Where(x => !x.IsEnding).Select(x => x.Span.Start).ToArray();
        return [..Notes(song, TrackRole.Riff).Where(x => x.Value.Pitches.Length > 1 && x.Value.State.GetStateValue(CompositionStateKinds.LineVoices) > 1 && starts.Any(s => Math.Abs(s - x.Position) < 1e-6))
            .Select(x => x.Position).Distinct()];
    }

    /// <summary>
    ///     Where the counter-melody's runs into a section start, an octave's notes in 16ths (<see cref="TracePoints.LineFill" />,
    ///     <see cref="LineFills.Run" />), in beats, its first note played there.
    /// </summary>
    private static double[] Runs(CorpusSong song)
    {
        var counter = song.Song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.CounterMelody).Select(x => x.Key).ToHashSet();
        return [..song.Trace.Where(x => x.Point == TracePoints.LineFill && counter.Contains(x.Track)).Select(x => (x.Track, Run: ((double Line, double[] Positions))x.Value!))
            .Where(x => x.Run.Positions.Length == LineFills.RunNotes && x.Run.Positions.Select((p, k) => Math.Abs(x.Run.Line - (LineFills.RunNotes - k) * LineFills.RunStep - p) < 1e-6).All(y => y))
            .Where(x => song.Song.Notes!.TryGetValue(x.Track, out var notes) && notes.Any(n => Math.Abs(n.Position - x.Run.Positions[0]) < 1e-6))
            .Select(x => x.Run.Positions[0]).Order()];
    }

    /// <summary>
    ///     Where a solo's run lands on a change of chord (<see cref="TracePoints.SoloLanding" />), in beats, and a note there
    ///     plays otherwise in the song without the landing: not a landing traced in a line no part plays there.
    /// </summary>
    private static double[] Landed(CorpusSong song)
    {
        var landed = song.Trace.Where(x => x.Point == TracePoints.SoloLanding).Select(x => ((double Position, int Move))x.Value!).Select(x => x.Position).Distinct().Order().ToArray();
        if (landed.Length == 0)
            return [];
        var without = Without(song, "jazz-landing");
        HashSet<(int, int)> At(CorpusSong of, double position) =>
            [..of.Song.Notes!.SelectMany(x => x.Value.Where(n => Math.Abs(n.Position - position) < 1e-6).SelectMany(n => n.Value.Pitches.Select(p => (x.Key, p))))];
        return [..landed.Where(x => !At(song, x).SetEquals(At(without, x)))];
    }

    /// <summary>
    ///     Where a solo of its own starts that the song as its preset is plays on the melody (<see cref="TracePoints.SoloGestures" />),
    ///     the tune it plays there dense enough to follow, two notes a bar over its first four (<see cref="TracePoints.SoloTune" />),
    ///     in beats.
    /// </summary>
    private static double[] OwnSolos(CorpusSong song)
    {
        static Dictionary<int, bool> Of(CorpusSong of) => of.Trace.Where(x => x.Point == TracePoints.SoloGestures)
            .Select(x => ((int Index, bool IsOwn, SoloLines.Segment[] Plan))x.Value!).GroupBy(x => x.Index).ToDictionary(x => x.Key, x => x.All(y => y.IsOwn));
        var without = Without(song, "jazz-solo-own");
        var (owns, tuned) = (Of(song), Of(without));
        var tunes = without.Trace.Where(x => x.Point == TracePoints.SoloTune).Select(x => ((double Position, int Pitch, double Held)[])x.Value!).SelectMany(x => x).Select(x => x.Position).ToArray();
        bool Followed(SectionSpan span) => tunes.Count(x => x >= span.Start - 1e-9 && x < span.Start + 4 * span.Meter.BarDuration - 1e-9) >= 8;
        return [..owns.Where(x => x.Value && tuned.TryGetValue(x.Key, out var own) && !own && Followed(song.Map.Sections[x.Key])).Select(x => song.Map.Sections[x.Key].Start).Order()];
    }

    /// <summary>
    ///     Where a part switched to another instrument in a section first plays it, its first note there on the instrument
    ///     switched to, in beats (<see cref="TracePoints.InstrumentOverTime" />); not a section playing a variant of its own
    ///     instrument, nor one whose notes a later stage plays on another, a guitar's calm or heavy form or a solo's line;
    ///     and the part playing another in the bar before it, so that the switch is heard as one, from the bar before.
    /// </summary>
    private static double[] Switched(CorpusSong song) =>
    [
        ..song.Trace.Where(x => x.Point == TracePoints.InstrumentOverTime).Select(x => (x.Track, Played: ((int Index, TrackRole, int Program, ArticulationMode, int))x.Value!))
            .Where(x => x.Played.Program != ((PitchInstrumentTrack)song.Song.TrackDefinitions[x.Track]).InstrumentCode)
            .SelectMany(x => song.Song.Notes![x.Track].Where(n => song.Map.PlayingAt(n.Position) is { IsEnding: false } play && play.Index == x.Played.Index).Take(1)
                .Where(n => InstrumentsOverTime.ProgramOf(n.Value.State, -1) == x.Played.Program
                            && song.Song.Notes![x.Track].Any(b => b.Position < n.Position - 1e-9 && b.Position >= n.Position - song.Map.BarBefore(n.Position) - 1e-9
                                                                 && InstrumentsOverTime.ProgramOf(b.Value.State, ((PitchInstrumentTrack)song.Song.TrackDefinitions[x.Track]).InstrumentCode) != x.Played.Program)))
            .Select(x => x.Position).Distinct().Order()
    ];

    /// <summary>Whether a song swings its 8ths where the song as its preset is swings its 16ths (<see cref="TracePoints.Swing" />).</summary>
    private static bool Shuffled(CorpusSong song)
    {
        static Swing Of(CorpusSong of) => (Swing)of.Trace.Single(x => x.Point == TracePoints.Swing).Value!;
        var (with, without) = (Of(song), Of(Without(song, "soul-shuffle")));
        return with is { Delay: > 0, Period: 1 } && without is { Delay: > 0, Period: 0.5 };
    }

    /// <summary>Where the lead slides into a note that the song as its preset is starts on its pitch (<see cref="BendKind.Slide" />), in beats.</summary>
    private static double[] Glided(CorpusSong song)
    {
        static HashSet<double> Of(CorpusSong of) =>
            [..Notes(of, TrackRole.Melody).Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Bend) == (int)BendKind.Slide).Select(x => Math.Round(x.Position, 6))];
        return [..Of(song).Except(Of(Without(song, "chiptune-glide"))).Order()];
    }

    /// <summary>The page's questions file, in the repository the tests run from.</summary>
    private static string QuestionsFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "Rmg.WebApi", "Client")))
            directory = directory.Parent;
        return Path.Combine(directory?.FullName ?? throw new InvalidOperationException("No repository above the tests."), "Rmg.WebApi", "Client", "listening.json");
    }

    /// <summary>How long a listener hears a song from where to listen, in seconds, which its difference is measured over.</summary>
    private const double Heard = 16;

    /// <summary>How many of the corpus's songs that play a question's device are measured, of which the most different are asked.</summary>
    private const int Candidates = 24;

    /// <summary>How near the best a place to listen may be and still be taken for being earlier, as a share of the best.</summary>
    private const double NearBest = 0.9;

    /// <summary>
    ///     A question's patch of one side as the page lays it: its options, and of a choice its genre does not name, every
    ///     other option at the songs' own amounts, as a choice named switches off the options it leaves out, so that the two
    ///     songs differ by the device alone; none for no patch.
    /// </summary>
    private static Dictionary<string, Dictionary<string, object>>? PatchOf(Question question, bool without)
    {
        if ((without ? question.GenrePatch : question.WithPatch) is not { } sidePatch)
            return null;
        var named = question.Genre is null ? [] : GenrePresets.All.Single(x => x.Id == question.Genre).Choices;
        var patch = new Dictionary<string, Dictionary<string, object>>();
        foreach (var (choice, options) in sidePatch)
        {
            var completed = options.ToDictionary(x => x.Key, x => x.Value);
            if (!named.ContainsKey(choice))
                foreach (var option in GenreChoices.All.Single(x => x.Name == choice).Options.Where(x => !options.ContainsKey(x.Name)))
                {
                    int[] ends = [..new[] { option.Own.Plain, option.Own.Tuned, option.Own.Wild }.Select(x => x * 100).Select(x => Math.Abs(x - Math.Round(x)) < 1e-9
                        ? (int)Math.Round(x) : throw new InvalidOperationException($"{question.Id}: {choice}'s {option.Name} is no whole percent, which a genre could give."))];
                    completed[option.Name] = ends.Distinct().Count() == 1 ? ends[0] : ends;
                }
            patch[choice] = completed;
        }
        return patch;
    }

    /// <summary>A question's genre as its song of one side has it, its choices patched as the page patches them; none for no genre.</summary>
    private static Genre? GenreOf(Question question, bool without)
    {
        if (question.Genre is null)
            return null;
        var preset = GenrePresets.All.Single(x => x.Id == question.Genre);
        if (PatchOf(question, without) is not { } patch)
            return GenrePresets.Genre(preset);
        var choices = new Dictionary<string, Dictionary<string, JsonElement>>(preset.Choices);
        // every option the patch names its amount, the genre's others as they are, as the page lays it (listening.js)
        foreach (var (choice, options) in patch)
        {
            var patched = choices.TryGetValue(choice, out var own) ? new Dictionary<string, JsonElement>(own) : [];
            foreach (var (option, amount) in options)
                patched[option] = JsonSerializer.SerializeToElement(amount);
            choices[choice] = patched;
        }
        return GenrePresets.Genre(preset with { Choices = choices });
    }

    /// <summary>A question's songs of one side as the page asks for them: its genre, patched for the side without, and the settings the side gives.</summary>
    private static SongOverrides OverridesOf(Question question, bool without)
    {
        var settings = (without ? question.Without : question.With) ?? [];
        if (settings.Keys.Except(["darkness", "intensity"]).FirstOrDefault() is { } other)
            throw new InvalidOperationException($"{question.Id}: the setting {other} is not one a question gives.");
        double? Mood(string name) => settings.TryGetValue(name, out var step) ? Rmg.Core.Composition.Mood.OfAmount(Rmg.WebApi.Songs.StepScale.ToAmount(step)) : null;
        return new SongOverrides(Genre: GenreOf(question, without), Darkness: Mood("darkness"), Intensity: Mood("intensity"));
    }

    /// <summary>How many bars before a place of a device's the two songs' difference is looked for from, as a build or a pickup leads into it.</summary>
    private const int LookBack = 4;

    /// <summary>How many parts a song names to listen to at most, and how much of the most different's difference one makes at least to be named.</summary>
    private const int Listened = 3;

    private const double ListenedShare = 0.25;

    /// <summary>
    ///     A song of a question heard with its device and without, at a place of its device's, or, of a device playing
    ///     throughout, at a pattern's start, as a figure is stated in its first bar and played again in the rest, which
    ///     alone may differ, in the sections the device plays in: how much the two differ where they differ the most, at
    ///     the earliest place nearly as different, where to listen and where to start, the bar before, in seconds, and the
    ///     parts that differ the most there, to listen to; and how many of its places nothing differs within a bar of;
    ///     none where no place is the device's.
    /// </summary>
    private static ((double Difference, double At, double From, string[] Listen)? Heard, int Missed) Measure(Question question, int seed, CorpusSong with, double first)
    {
        var without = SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), OverridesOf(question, true), question.Skip.ToImmutableHashSet(), CancellationToken.None);
        var difference = new HeardDifference(with.Rendered, Rmg.Core.Rendering.Render.RenderSong(without));
        double Seconds(double position) => with.Rendered.SecondsAt(Math.Max(0, position));
        double BarBefore(double position) => position - with.Map.BarBefore(position);
        // a place listened at where the two songs' difference holding it starts, after a stretch alike in both, a build,
        // a pickup or an approach into it among the device's, from the bar before, so that what leads in is the same in both
        // and the device what is heard next; a place differing all the bars before it is inside another's difference, and
        // one where nothing differs within a bar of it one its trace has wrong, or where it is not heard
        (double At, double From)? HeardAt(double position)
        {
            var bar = with.Map.BarBefore(position);
            var look = position - LookBack * bar;
            if (difference.FirstDifference(Seconds(look), Seconds(position + with.Map.MeterAt(position).BarDuration)) is not { } at
                || at <= Seconds(look) + 1e-6 && look > 1e-9)
                return null;
            return (at, Math.Max(0, at - (Seconds(position) - Seconds(position - bar))));
        }
        bool IsMissed(double position) =>
            difference.FirstDifference(Seconds(BarBefore(position)), Seconds(position + with.Map.MeterAt(position).BarDuration)) is null;
        (double At, double From)[] places;
        var missed = 0;
        if (question.Places is { } placesOf)
        {
            var all = placesOf(with).Where(x => x >= first - 1e-9).Distinct().Order().ToArray();
            places = [..all.Select(HeardAt).OfType<(double, double)>().Distinct()];
            missed = all.Count(IsMissed);
        }
        else
            places =
            [
                ..with.Map.Sections
                    .Where(x => x.End > first + 1e-9 && (question.In?.Invoke(with, x) ?? true))
                    .SelectMany(x => x.Patterns.Where(p => p.End > first + 1e-9))
                    .Select(p => (Seconds(p.Start), Seconds(BarBefore(p.Start))))
            ];
        var measured = places.Select(x => (Difference: difference.Between(x.At, x.At + Heard), x.At, x.From)).ToArray();
        if (measured.Length == 0)
            return (null, missed);
        var best = measured.Max(x => x.Difference);
        var (most, at, from) = measured.First(x => x.Difference >= best * NearBest - 1e-9);
        // a contrast heard from its other side, the bar before it
        if (question.Contrast?.Invoke(with) is { } other && Seconds(BarBefore(other)) < from)
            from = Seconds(BarBefore(other));
        var parts = difference.Parts(at, at + Heard).OrderByDescending(x => x.Value).ToArray();
        // a part once, at its largest share, which its second take or its other instrument would name again
        return ((most, at, from, [..parts.Where(x => x.Value >= parts.FirstOrDefault().Value * ListenedShare).DistinctBy(x => x.Key.Split(" (")[0]).Take(Listened).Select(x => x.Key)]), missed);
    }

    /// <summary>
    ///     Writes the questions where the page reads them, each with the songs of the corpus's that play its device whose
    ///     device is heard the most, by how much the song with it and without it differ (<see cref="HeardDifference" />),
    ///     and where to listen in each; and says how much more than the first songs that play it, which it asked before.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Write()
    {
        var written = new List<object>();
        foreach (var question in Questions)
        {
            var overrides = OverridesOf(question, false);
            // the first songs that play the device, each measured where it plays
            var playing = TestCorpus.InParallel(Enumerable.Range(0, 128), seed =>
                {
                    var song = TestCorpus.Get(seed, overrides);
                    return question.At(song) is { } at ? (Seed: seed, Measure: Measure(question, seed, song, at)) : (seed, (null, 0));
                })
                .Where(x => x.Measure.Heard is not null || x.Measure.Missed > 0).Take(Candidates).ToArray();
            // a song with no place heard after a stretch alike is never asked
            var missed = playing.Sum(x => x.Measure.Missed);
            if (missed > 0 || playing.Any(x => x.Measure.Heard is null))
                Console.WriteLine($"{question.Id}: {missed} places with nothing differing a bar either side, {playing.Count(x => x.Measure.Heard is null)} songs of {playing.Length} with no place heard after a stretch alike");
            var measured = playing.Where(x => x.Measure.Heard is not null).Select(x => (x.Seed, x.Measure.Heard!.Value.Difference, x.Measure.Heard.Value.At, x.Measure.Heard.Value.From, x.Measure.Heard.Value.Listen)).ToArray();
            // a song the device plays in but that sounds the same without it, as another device plays it there too, never asked
            var asked = measured.Where(x => x.Difference > 0).OrderByDescending(x => x.Difference).Take(Seeds).OrderBy(x => x.Seed).ToArray();
            Console.WriteLine($"{question.Id}: {measured.Length} songs measured, {measured.Count(x => x.Difference <= 0)} the same without, the first {Seeds} differing {measured.Take(Seeds).Select(x => x.Difference).DefaultIfEmpty().Average():F2} on the average, " +
                              $"those asked {asked.Select(x => x.Difference).DefaultIfEmpty().Average():F2}, from {asked.Select(x => x.Difference).DefaultIfEmpty().Min():F2}");
            if (asked.Length < Seeds)
                throw new InvalidOperationException($"{question.Id}: fewer than {Seeds} songs sound other with its device than without.");
            written.Add(new
            {
                id = question.Id,
                question = question.Text,
                decides = question.Decides,
                genre = question.Genre,
                // an object of choices always, as the page reads it, empty where the song without the device patches none
                with = new { genre = PatchOf(question, false) ?? new Dictionary<string, Dictionary<string, object>>(), settings = question.With ?? [] },
                without = new { skip = question.Skip, genre = PatchOf(question, true) ?? new Dictionary<string, Dictionary<string, object>>(), settings = question.Without ?? [] },
                seeds = asked.Select(x => new { seed = Base62.FromSeed(TestCorpus.SongSeed(x.Seed)), at = Math.Round(x.At, 1), from = Math.Round(x.From, 1), listen = x.Listen }).ToArray()
            });
        }

        var path = QuestionsFile();
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(written, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n");
    }

    /// <summary>
    ///     Every question's stages ones a song may leave out, its id short enough for its verdicts, every question with songs
    ///     to hear, and the file as the code has it: its wording, and its songs heard where it says, as the commit's songs play.
    /// </summary>
    [Test]
    public async Task EveryQuestion_LeavesOutStagesThatMayBe_AndHasSongs()
    {
        // a round of ten at most, as a listener answers no more at a sitting
        await Assert.That(Questions.Length).IsLessThanOrEqualTo(10);
        foreach (var question in Questions)
        {
            await Assert.That(question.Skip.All(SongGenerator.SkippableStages.Contains)).IsTrue().Because(question.Id);
            // its verdicts kept whole, the longest choice after its id
            await Assert.That($"{question.Id}:without".Length).IsLessThanOrEqualTo(Rmg.WebApi.Analytics.AnalyticsEndpoints.DetailLength).Because(question.Id);
            // and a verdict the server takes
            await Assert.That(Rmg.WebApi.Analytics.AnalyticsEndpoints.IsVerdict($"{question.Id}:with")).IsTrue().Because(question.Id);
            // and its patch switching off no option it does not name: a choice its genre leaves to the songs named whole
            var named = question.Genre is null ? [] : GenrePresets.All.Single(x => x.Id == question.Genre).Choices;
            foreach (var (choice, options) in (PatchOf(question, false) ?? []).Concat(PatchOf(question, true) ?? []))
                if (!named.ContainsKey(choice))
                    await Assert.That(options.Keys.ToHashSet().SetEquals(GenreChoices.All.Single(x => x.Name == choice).Options.Select(x => x.Name))).IsTrue().Because($"{question.Id}: {choice}");
        }

        var path = QuestionsFile();
        using var file = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        var ids = file.RootElement.EnumerateArray().Select(x => x.GetProperty("id").GetString()).ToImmutableHashSet();
        await Assert.That(ids.SetEquals(Questions.Select(x => x.Id))).IsTrue().Because("listening.json is written again by Write");
        foreach (var question in file.RootElement.EnumerateArray())
            await Assert.That(question.GetProperty("seeds").GetArrayLength()).IsGreaterThan(0).Because(question.GetProperty("id").GetString()!);
        // and every question asking as the code has it: its genre, the stages it leaves out and its patch, which a change
        // to the code makes Write written again for
        foreach (var asked in Questions)
        {
            var entry = file.RootElement.EnumerateArray().Single(x => x.GetProperty("id").GetString() == asked.Id);
            string Json(object? value) => JsonSerializer.Serialize(value);
            await Assert.That(entry.GetProperty("genre").ValueKind == JsonValueKind.Null ? null : entry.GetProperty("genre").GetString()).IsEqualTo(asked.Genre).Because(asked.Id);
            await Assert.That(Json(entry.GetProperty("without").GetProperty("skip"))).IsEqualTo(Json(asked.Skip)).Because(asked.Id);
            await Assert.That(Json(entry.GetProperty("with").GetProperty("genre"))).IsEqualTo(Json(PatchOf(asked, false) ?? new Dictionary<string, Dictionary<string, object>>())).Because(asked.Id);
            await Assert.That(Json(entry.GetProperty("without").GetProperty("genre"))).IsEqualTo(Json(PatchOf(asked, true) ?? new Dictionary<string, Dictionary<string, object>>())).Because(asked.Id);
            await Assert.That(Json(entry.GetProperty("with").GetProperty("settings"))).IsEqualTo(Json(asked.With ?? [])).Because(asked.Id);
            await Assert.That(Json(entry.GetProperty("without").GetProperty("settings"))).IsEqualTo(Json(asked.Without ?? [])).Because(asked.Id);
            // its wording, and its songs heard where they were written to be, the device still played there, which a commit
            // changing songs writes again (Write)
            await Assert.That(entry.GetProperty("question").GetString()).IsEqualTo(asked.Text).Because(asked.Id);
            await Assert.That(entry.GetProperty("decides").GetString()).IsEqualTo(asked.Decides).Because(asked.Id);
            foreach (var written in entry.GetProperty("seeds").EnumerateArray())
            {
                var seed = (int)(Base62.ToSeed(written.GetProperty("seed").GetString()!)!.Value - TestCorpus.SongSeed(0));
                var song = TestCorpus.Get(seed, OverridesOf(asked, false));
                var because = $"{asked.Id}, seed {written.GetProperty("seed").GetString()}";
                await Assert.That(asked.At(song)).IsNotNull().Because(because);
                var heard = Measure(asked, seed, song, asked.At(song)!.Value).Heard;
                await Assert.That(heard is { } place && Math.Abs(Math.Round(place.At, 1) - written.GetProperty("at").GetDouble()) < 1e-6).IsTrue().Because(because);
            }
        }
    }
}

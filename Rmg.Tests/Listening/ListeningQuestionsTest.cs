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
///     in a genre where it plays, the corpus seeds where the trace finds it playing. The questions wait in a queue
///     (<see cref="Queue" />), in the order they are to be asked, a new one put at its end; the round deployed is its first
///     ten (<see cref="Round" />), which <see cref="Write" /> writes and the page asks, the rest waiting unwritten. A
///     round answered, its questions are taken off the queue's head, and those after move up into the next.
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
    /// <param name="In">The sections the device plays in, where alone it is listened to, for a device given no places; every section for none.</param>
    /// <param name="With">The settings the songs with the device are given, by the page's name, as its steps; none for none.</param>
    /// <param name="Without">The settings the songs without it are given, as <paramref name="With" />.</param>
    /// <param name="Places">
    ///     Where the device plays, in beats, each heard from the bar before it, alike in the two songs; none
    ///     for a device that plays throughout what it is heard in, heard from a pattern's start.
    /// </param>
    /// <param name="Part">
    ///     The part its device plays, by the name the page lists it under, which each of its songs names to listen to, a
    ///     song whose other parts answering the device drown it not asked; none for any.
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
        string? Part = null
    );

    /// <summary>How many questions a round asks at most, as a listener answers no more at a sitting.</summary>
    private const int RoundSize = 10;

    /// <summary>The questions not yet asked, in the order they are to be asked, a round from the head at a time.</summary>
    private static readonly Question[] Queue =
    [
        new("ballad-octave", "A Power ballad's last chorus sung an octave up, every note of its tune over where the earlier choruses sat, against the last chorus where they sat: the climax the song builds to, or a tune pushed too high?",
            "Whether the ballad and pop genres take the song's last louder return, its last chorus most often, up the octave (louderForms.melody, Power ballad 40-50-60, Pop and Soul and Symphonic metal 20-30-40, Country and Synthwave 15-25-35, Rock 10-20-30, the songs' own none: OctaveUp, the melody raised whole where it has room within a fifth over its part's range and its instrument's top, its unison copies with it), here every song's raised where it has room against none, its last chorus asked, and the melody in octaves in neither, as a line doubled an octave down sounds its raised top already (round 27, three of six heard the same); heard worse, the genres' chances lowered or taken out.", "ballad", [],
            new() { ["louderForms"] = new() { ["melody"] = 0 }, ["doubling"] = new() { ["octaves"] = 0 } },
            x => OctavesUp(x) is { Length: > 0 } at ? at[0] : null, Places: OctavesUp, Part: "Melody",
            WithPatch: new() { ["louderForms"] = new() { ["melody"] = 100 }, ["doubling"] = new() { ["octaves"] = 0 } }),
        new("trap-triplet-flow", "A Trap melody's bar sung in triplets, three notes to a beat running against the straight hi-hats, a phrase's second or fourth bar most often, against the same bar in the melody's straight rhythm: the rapper's flow that rides the beat, or a bar that stumbles?",
            "Whether the rap genres sing a bar of a section's melody in triplets (sung.triplets, Trap 20-35-50, Hip-hop 10-20-30, the songs' own none: MelodyLayers.Triplets, one bar of the pattern a phrase's second or fourth by preference, a cycle of a beat and a third down to its thirds and fuller than the melody's other bars, in 4/4 and bars as long as whole cycles of it, in a straight feel, a melody already in triplets heard the same with it (round 27); 23% of Trap's sections and 17% of Hip-hop's), here every section's against none; heard worse, the genres' chances lowered or taken out.", "trap", [],
            new() { ["sung"] = new() { ["triplets"] = 0 } },
            x => TripletBars(x) is { Length: > 0 } at ? at[0] : null, Places: TripletBars, Part: "Melody",
            WithPatch: new() { ["sung"] = new() { ["triplets"] = 100 } }),
        new("trap-hat-rolls", "A Trap hi-hat rolling the bar's last beat in 32nds or 16th triplets, growing louder into the next bar, against the hi-hat keeping its time there: the trap's own hat, or a clatter?",
            "Whether Trap's hi-hat rolls a bar's last beat (hatRolls.bars, Trap 35-50-60, Nu metal 0-3-8, IDM 0-10-40, Hip-hop 0-0-10, the songs' own none: HatRolls, the time drum's last beat in 32nds or 16th triplets, crescendo, none where the drums mark the form or a fill or stop time keeps it out), against none.", "trap", [],
            new() { ["hatRolls"] = new() { ["bars"] = 0 } },
            x => HatRollsAt(x) is { Length: > 0 } at ? at[0] : null, Places: HatRollsAt),
        new("hiphop-loop", "A Hip-hop song's later sections on its first section's chords, one progression looping through the track, against each section on chords of its own: the beat's loop, or sections all alike?",
            "Whether Hip-hop's sections play the song's first section's chords again (loop.sections, Hip-hop, Trap and Techno 90-90-70, Electronic and the Blues 80-80-60, Dub 80-90-80, down to Nu metal's 10-25-30, the songs' own none: SectionGenerator.Loop, its riff and bass as the first made them), against every section's chords drawn.", "hipHop", [],
            new() { ["loop"] = new() { ["sections"] = 0 } },
            x => Looped(x) is { Length: > 0 } at ? at[0] : null, Places: Looped),
        new("symphonic-solo-together", "A Symphonic metal solo's two soloists playing at once, each its own line over the band, against the two trading phrases, one after the other: a duel's climax, or a tangle?",
            "Whether a shared solo's soloists play together (soloShare.together, Symphonic metal 40-50-60, Thrash 20-30-40, Jazz 5-10-20, trading 100 in each: Solos, a solo of two soloists or more), against trading phrases alone.", "symphonic", [],
            new() { ["soloShare"] = new() { ["together"] = 0, ["trading"] = 100 } },
            x => SharedSolos(x) is { Length: > 0 } at ? at[0] : null, Places: SharedSolos,
            WithPatch: new() { ["soloShare"] = new() { ["together"] = 100, ["trading"] = 0 } }),
        new("trance-intro-section", "A Trance intro bringing its parts in one by one over the whole first section, a part a pattern, against bringing them in over its first phrase: the club track's long build-in, or a wait?",
            "Whether the club genres' intro entries span the first section whole (introWindow.section, Electronic, Techno, Trance, Psytrance and Drum and bass 100-70-50, against the phrase's 0-30-40, four bars' 0-10-20 and two bars' 0-5-10: FormLayers.IntroWindows), against over its first phrase.", "trance", [],
            new() { ["introWindow"] = new() { ["section"] = 0, ["phrase"] = 100, ["fourBars"] = 0, ["twoBars"] = 0 } },
            x => x.Map.Intro.Kind == IntroKind.Entries ? 0 : null, Places: x => x.Map.Intro.Kind == IntroKind.Entries ? [0] : [],
            WithPatch: new() { ["introWindow"] = new() { ["section"] = 100, ["phrase"] = 0, ["fourBars"] = 0, ["twoBars"] = 0 } }),
        new("medieval-fourths", "A Medieval line harmonised in parallel fourths and fifths, open and hollow as organum, against the same line in thirds and sixths: the old sound, or bare?",
            "Whether Medieval's harmonised lines move in fourths and fifths (harmonyInterval.fourths, Medieval 100 against thirds 30-40-60, Fusion 20-40-60 against thirds 100, the songs' own 0-5-40: LineDoubling), against thirds and sixths alone.", "medieval", [],
            new() { ["harmonyInterval"] = new() { ["fourths"] = 0 } },
            x => InFourths(x) is { Length: > 0 } at ? at[0] : null, Places: InFourths),
        new("fusion-lydian", "A Fusion chord sounding its own Lydian, the raised fourth over a major chord, against the chord's other modes there: fusion's bright colour, or a wrong note?",
            "Whether Fusion's chords in a mode of their own take Lydian over a major chord (ownMode.lydian, Fusion 100 beside Dorian 100, melodic minor 80, Mixolydian 50 and Phrygian 0-10-20; the songs' own 100-30-20: ChordScales, an own mode keeping the chord's triad), against its other modes.", "fusion", [],
            new() { ["ownMode"] = new() { ["lydian"] = 0 } },
            x => OwnModes(x) is { Length: > 0 } at ? at[0] : null, Places: OwnModes, Part: "Chords"),
        new("metal-fill-double-kick", "A Metal drum fill run over a double kick in 16ths, the feet rolling under the toms, against the fill over no feet: the genre's thunder, or clutter?",
            "Whether the metal genres' fills keep a double kick under them (fillFeet.doubleKick, Thrash and Black metal 0-50-60, Metal and Symphonic metal 0-40-50, Djent 0-20-30, Doom and Nu metal 0-5-10: FillLayers.Feet), against no feet.", "metal", [],
            new() { ["fillFeet"] = new() { ["doubleKick"] = 0 } },
            x => DoubleKickFills(x) is { Length: > 0 } at ? at[0] : null, Places: DoubleKickFills, Part: "Kick"),
        new("postrock-measured-tremolo", "A Post-rock guitar tremolo-picking in measured 16ths, the strokes counted in time, against picking as fast as the hand goes: a pulse you feel, or less of a shimmer?",
            "Whether Post-rock's tremolo picks in measured 16ths (tremoloSpeed.measured, Post-rock 30 against fast 100, Surf and Black metal none: Articulations.Tremolo), against as fast as the hand plays alone.", "postRock", [],
            new() { ["tremoloSpeed"] = new() { ["measured"] = 0, ["fast"] = 100 } },
            x => Tremolos(x) is { Length: > 0 } at ? at[0] : null, Places: Tremolos,
            WithPatch: new() { ["tremoloSpeed"] = new() { ["measured"] = 100, ["fast"] = 0 } })
    ];

    /// <summary>Where a solo of two soloists or more plays, each appearance's start, in beats (<see cref="Solos" />).</summary>
    private static double[] SharedSolos(CorpusSong song) =>
        [..song.Trace.Where(x => x.Point == TracePoints.Solo).Select(x => ((int Index, SoloPlan Plan))x.Value!).Where(x => x.Plan.Soloists.Length > 1).Select(x => song.Map.Sections[x.Index].Start).Order()];

    /// <summary>Where a line is harmonised in fourths or fifths, each appearance's start, in beats (<see cref="LineDoubling" />).</summary>
    private static double[] InFourths(CorpusSong song) =>
        [..song.Trace.Where(x => x.Point == TracePoints.LineDoubling).Select(x => ((int Index, TrackRole Source, TrackRole Target, int Step))x.Value!)
            .Where(x => x.Step != 0 && LineDoubling.IntervalOf(x.Step) == "fourths").Select(x => song.Map.Sections[x.Index].Start).Distinct().Order()];

    /// <summary>Where a section's chords take a mode of their own, each appearance's start, in beats (<see cref="ChordScaleKind.Own" />).</summary>
    private static double[] OwnModes(CorpusSong song)
    {
        var own = song.Trace.Where(x => x.Point == TracePoints.ChordScales && ((ImmutableArray<ChordScale>)x.Value!).Any(s => s.Kind == ChordScaleKind.Own)).Select(x => x.Section).ToHashSet();
        return [..song.Map.Sections.Where(x => own.Contains(x.SectionId)).Select(x => x.Start).Order()];
    }

    /// <summary>Where a fill runs over a double kick, each fill's start, in beats (<see cref="FillLayers.Feet" />).</summary>
    private static double[] DoubleKickFills(CorpusSong song) =>
        [..song.Trace.Where(x => x.Point == TracePoints.FillFeet).Select(x => ((double From, double To, FillFeet Feet))x.Value!).Where(x => x.Feet == FillFeet.DoubleKick).Select(x => x.From).Order()];

    /// <summary>Where a part tremolo-picks, each appearance's start, in beats (<see cref="Articulations.Tremolo" />).</summary>
    private static double[] Tremolos(CorpusSong song) =>
        [..song.Trace.Where(x => x.Point == TracePoints.Tremolo).Select(x => ((int Index, double Step))x.Value!).Select(x => song.Map.Sections[x.Index].Start).Distinct().Order()];

    /// <summary>Where a song's hi-hat rolls, each roll's start, in beats (<see cref="Rmg.Core.Composition.HatRolls" />).</summary>
    private static double[] HatRollsAt(CorpusSong song) =>
        [..song.Trace.Where(e => e.Point == TracePoints.HatRolls).SelectMany(e => (ImmutableArray<(double From, double To, int Rate)>)e.Value!).Select(r => r.From).Order()];

    /// <summary>Where a song's sections play its first section's chords again, each such appearance's start but the first section's own, in beats (<see cref="SectionGenerator.Loop" />).</summary>
    private static double[] Looped(CorpusSong song)
    {
        var looped = song.Trace.Where(x => x.Point == TracePoints.Loop && (bool)x.Value!).Select(x => x.Section).ToHashSet();
        var first = song.Map.Sections[0].SectionId;
        return [..song.Map.Sections.Where(x => x.SectionId != first && looped.Contains(x.SectionId)).Select(x => x.Start).Order()];
    }

    /// <summary>Where a song's melody sings a bar in triplets, the bar's start at every pass of its section's pattern, in beats (<see cref="MelodyLayers.Triplets" />).</summary>
    private static double[] TripletBars(CorpusSong song)
    {
        var bars = song.Trace.Where(x => x.Point == TracePoints.TripletFlow && x.Value is not null).ToDictionary(x => x.Section, x => (int)x.Value!);
        return
        [
            ..song.PlayedSpans.Where(x => bars.ContainsKey(x.SectionId))
                .SelectMany(x => Enumerable.Range(0, (int)Math.Ceiling(x.Duration / x.Meter.PatternDuration - 1e-9)).Select(i => x.Start + i * x.Meter.PatternDuration + bars[x.SectionId] * x.Meter.BarDuration).Where(x.IsWithin))
                .Order()
        ];
    }

    /// <summary>
    ///     Where a song's melody goes up the octave in a chorus, each raised appearance's start, in beats (<see cref="OctaveUp" />):
    ///     a chorus's, as the question asks of the last chorus, not a verse's coming back last, which a listener takes for no
    ///     chorus (round 27's third song).
    /// </summary>
    private static double[] OctavesUp(CorpusSong song)
    {
        var structure = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
        return
        [
            ..song.Trace.Where(x => x.Point == TracePoints.OctaveUp).Select(x => ((int Index, bool Raised))x.Value!).Where(x => x.Raised).Select(x => song.Map.Sections[x.Index])
                .Where(x => structure.Roles[x.SectionId] == SectionRole.Chorus).Select(x => x.Start).Order()
        ];
    }

    /// <summary>The round asked, the queue's first ten, which <c>Client/listening.json</c> holds.</summary>
    private static Question[] Round => [..Queue.Take(RoundSize)];

    /// <summary>Whether a song's parts to listen to name the part a question's device plays, any for a question naming none.</summary>
    private static bool Names(Question question, string[] listen) => question.Part is not { } part || listen.Any(x => x.Split(" (")[0] == part);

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

    /// <summary>
    ///     A question's genre as its song of one side has it, its choices patched as the page patches them, a question in no
    ///     genre given its patch alone, as the page lays it over none; none for no genre and no patch.
    /// </summary>
    private static Genre? GenreOf(Question question, bool without)
    {
        var preset = question.Genre is null ? null : GenrePresets.All.Single(x => x.Id == question.Genre);
        if (PatchOf(question, without) is not { } patch)
            return preset is null ? null : GenrePresets.Genre(preset);
        preset ??= new GenrePresets.Preset("", "", "", []);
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
    private static ((double Difference, double At, double From, string[] Listen)? Heard, int Missed) Measure(Question question, CorpusSong with, double first)
    {
        var without = SongGenerator.GenerateSong(with.SongSeed, OverridesOf(question, true), question.Skip.ToImmutableHashSet(), CancellationToken.None);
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
        var parts = difference.Parts(at, at + Heard).OrderByDescending(x => x.Value).ToArray();
        // a part once, at its largest share, which its second take or its other instrument would name again
        return ((most, at, from, [..parts.Where(x => x.Value >= parts.FirstOrDefault().Value * ListenedShare).DistinctBy(x => x.Key.Split(" (")[0]).Take(Listened).Select(x => x.Key)]), missed);
    }

    /// <summary>
    ///     Writes the round's questions where the page reads them, each with the songs of the corpus's that play its device whose
    ///     device is heard the most, by how much the song with it and without it differ (<see cref="HeardDifference" />),
    ///     and where to listen in each; and says how much more than the first songs that play it, which it asked before.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Write()
    {
        // the questions' songs are the corpus's own, which the page asks for by seed, never another offset's
        if (TestCorpus.Offset != 0)
            throw new InvalidOperationException($"Write writes the questions over the corpus's own songs, at RMG_CORPUS_OFFSET 0, not {TestCorpus.Offset}.");
        var written = new List<object>();
        foreach (var question in Round)
        {
            var overrides = OverridesOf(question, false);
            // the first songs that play the device, each measured where it plays
            var playing = TestCorpus.InParallel(Enumerable.Range(0, 128), seed =>
                {
                    var song = TestCorpus.Get(seed, overrides);
                    return question.At(song) is { } at ? (Seed: seed, Measure: Measure(question, song, at)) : (seed, (null, 0));
                })
                .Where(x => x.Measure.Heard is not null || x.Measure.Missed > 0).Take(Candidates).ToArray();
            // a song with no place heard after a stretch alike is never asked
            var missed = playing.Sum(x => x.Measure.Missed);
            if (missed > 0 || playing.Any(x => x.Measure.Heard is null))
                Console.WriteLine($"{question.Id}: {missed} places with nothing differing a bar either side, {playing.Count(x => x.Measure.Heard is null)} songs of {playing.Length} with no place heard after a stretch alike");
            var measured = playing.Where(x => x.Measure.Heard is not null).Select(x => (x.Seed, x.Measure.Heard!.Value.Difference, x.Measure.Heard.Value.At, x.Measure.Heard.Value.From, x.Measure.Heard.Value.Listen)).ToArray();
            // a song the device plays in but that sounds the same without it, as another device plays it there too, never asked
            // and of a question naming its device's part, one whose parts to listen to name it
            var asked = measured.Where(x => x.Difference > 0 && Names(question, x.Listen)).OrderByDescending(x => x.Difference).Take(Seeds).OrderBy(x => x.Seed).ToArray();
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
    ///     Every queued question's stages ones a song may leave out, its id short enough for its verdicts and none twice, the
    ///     round's every question with songs to hear, and the file as the code has it, the round and no other: its wording, and its songs heard where it says, as the commit's songs play.
    /// </summary>
    [Test]
    public async Task EveryQuestion_LeavesOutStagesThatMayBe_AndHasSongs()
    {
        // every question of the queue's askable when its round comes, each once
        await Assert.That(Queue.Select(x => x.Id).Distinct().Count()).IsEqualTo(Queue.Length);
        foreach (var question in Queue)
        {
            await Assert.That(question.Skip.All(SongGenerator.SkippableStages.Contains)).IsTrue().Because(question.Id);
            // its sections to listen in given only where it gives no places, which Measure would read in their place
            await Assert.That(question.In is null || question.Places is null).IsTrue().Because($"{question.Id}: sections and places both given");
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
        // the round of ten at most, as a listener answers no more at a sitting, the queue's head in its order
        var ids = file.RootElement.EnumerateArray().Select(x => x.GetProperty("id").GetString()!).ToArray();
        await Assert.That(ids.Length).IsLessThanOrEqualTo(RoundSize);
        await Assert.That(ids.SequenceEqual(Round.Select(x => x.Id))).IsTrue().Because("listening.json is the round, written again by Write");
        foreach (var question in file.RootElement.EnumerateArray())
            await Assert.That(question.GetProperty("seeds").GetArrayLength()).IsGreaterThan(0).Because(question.GetProperty("id").GetString()!);
        // every written song made and measured as its question hears it, in parallel, the songs' measures then asserted in
        // order, as each costs two songs made and rendered
        var songs = Round.SelectMany(asked => file.RootElement.EnumerateArray().Single(x => x.GetProperty("id").GetString() == asked.Id).GetProperty("seeds").EnumerateArray()
            .Select(written => (Asked: asked, Seed: written.GetProperty("seed").GetString()!))).ToArray();
        var heards = TestCorpus.InParallel(Enumerable.Range(0, songs.Length), i =>
        {
            var song = TestCorpus.OfSongSeed(Base62.ToSeed(songs[i].Seed)!.Value, OverridesOf(songs[i].Asked, false));
            return songs[i].Asked.At(song) is { } at ? Measure(songs[i].Asked, song, at).Heard : null;
        }).Select((x, i) => (songs[i].Asked.Id, songs[i].Seed, Heard: x)).ToDictionary(x => (x.Id, x.Seed), x => x.Heard);
        // and every question asking as the code has it: its genre, the stages it leaves out and its patch, which a change
        // to the code makes Write written again for
        foreach (var asked in Round)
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
                var because = $"{asked.Id}, seed {written.GetProperty("seed").GetString()}";
                // none where the song no longer plays the device, or plays it nowhere heard
                var heard = heards[(asked.Id, written.GetProperty("seed").GetString()!)];
                await Assert.That(heard is { } place && Math.Abs(Math.Round(place.At, 1) - written.GetProperty("at").GetDouble()) < 1e-6).IsTrue().Because(because);
                // and where the page starts it, and the parts it names to listen to, as they are written
                await Assert.That(Math.Abs(Math.Round(heard!.Value.From, 1) - written.GetProperty("from").GetDouble()) < 1e-6).IsTrue().Because($"{because}: its start");
                await Assert.That(written.GetProperty("listen").EnumerateArray().Select(x => x.GetString()!).SequenceEqual(heard.Value.Listen)).IsTrue()
                    .Because($"{because}: its parts, {string.Join(", ", heard.Value.Listen)}");
                await Assert.That(Names(asked, heard.Value.Listen)).IsTrue().Because($"{because}: its parts name {asked.Part}");
            }
        }
    }
}

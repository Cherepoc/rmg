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

    /// <summary>Jazz's soloists in a duel, the solo part and the chords, its others out, declared before the questions that read it.</summary>
    private static readonly Dictionary<string, object> Duellists = new() { ["solo"] = 100, ["chords"] = 100, ["melody"] = 0, ["bass"] = 0, ["drum"] = 0 };

    private static readonly Question[] Questions =
    [
        new("pop-groove-hold", "A Pop beat held steady, its backbeat on 2 and 4 and its groove the same bar after bar, against the same song's beat moving as the songs move it: a pop song's pulse, or a drum machine?",
            "How steady a beat is held (The presets against their sentences, Pop's beat without groove hold; grooveHold.held, the songs' 50), here 100 against 50; heard better, Pop given it, worse, left as it is.", "pop", [],
            null,
            x => x.Map.Sections[0].Start,
            WithPatch: new() { ["grooveHold"] = new() { ["held"] = 100 } }),
        new("blues-loose", "A Blues song whose chords stray from the twelve bars' changes now and then, against the same song keeping to them: a band stretching the form, or the blues lost?",
            "Whether Blues' twelve bars are loose enough (The presets against their sentences; strictness.rules 50-90-80), here 20 against its own; heard better, lowered, worse, kept.", "blues", [],
            null,
            x => x.Map.Sections[0].Start,
            WithPatch: new() { ["strictness"] = new() { ["rules"] = 20 } }),
        new("pop-melody-rests", "A Pop song whose melody rests through a section now and then, the band carrying it, against the same song with the melody resting as the songs rest it: room to breathe, or the tune gone missing?",
            "How often a section goes without the melody (Rests, entries and textures, melody-less sections; rests.melody, the songs' 50), here 100 against 50; heard better, raised, worse, kept.", "pop", [],
            null,
            x => MelodyRests(x).Select(v => (double?)v).FirstOrDefault(), Places: MelodyRests,
            WithPatch: new() { ["rests"] = new() { ["melody"] = 100 } }),
        new("metal-solos", "A Metal song with its guitar solo, against the same song with none: the solo a metal song needs, or one it could do without?",
            "Whether Metal solos as often as it does (The presets against their sentences, Metal's solos in 91% of songs; solos.sections 5-12-30), here its own on the solo part alone against none; heard worse, lowered.", "metal", [],
            new() { ["solos"] = new() { ["sections"] = 0 } },
            x => SoloPartSolos(x).Select(v => (double?)v).FirstOrDefault(), Places: SoloPartSolos,
            WithPatch: new() { ["soloists"] = new() { ["solo"] = 100, ["riff"] = 0, ["drum"] = 0 } }),
        new("pop-counter-melody", "A Pop song with a counter-melody, a second line answering the tune, against the same song without it: fuller, or two tunes at once?",
            "How often a song plays a counter-melody (The Composition and Parts panels, the counter-melody in 60% of songs; Pop's parts.counterMelody 45), here always against never; heard better, raised, worse, lowered.", "pop", [],
            new() { ["parts"] = new() { ["counterMelody"] = 0 } },
            x => x.Map.Sections[0].Start,
            WithPatch: new() { ["parts"] = new() { ["counterMelody"] = 100 } }),
        new("metal-groove-hold", "A Metal beat held steady, its backbeat on 2 and 4 and its groove the same bar after bar, against the same song's beat moving as the songs move it: a metal band's drive, or a drum machine?",
            "How steady a beat is held (The presets against their sentences, Metal's beat without groove hold; grooveHold.held, the songs' 50), here 100 against 50; heard better, Metal given it, worse, left as it is.", "metal", [],
            null,
            x => x.Map.Sections[0].Start,
            WithPatch: new() { ["grooveHold"] = new() { ["held"] = 100 } }),
        new("folk-percussion", "A Folk song on hand percussion alone, against the same song on a drum kit: a folk band's, or a song missing its drums?",
            "Whether Folk plays on percussion as often as it does (The drums, the percussion songs; drumSetup.percussion 20-25-25), here percussion alone against the kit alone; heard better, raised, worse, lowered.", "folk", [],
            new() { ["drumSetup"] = new() { ["kit"] = 100, ["kitAndPercussion"] = 0, ["percussion"] = 0 } },
            x => x.Map.Sections[0].Start,
            WithPatch: new() { ["drumSetup"] = new() { ["kit"] = 0, ["kitAndPercussion"] = 0, ["percussion"] = 100 } }),
        new("pop-abcd", "A Pop section whose bars each play a phrase of their own, four different, against the same section repeating its bars as Pop does: a tune that goes somewhere, or one with nothing to hold on to?",
            "How many new bars a phrase brings (Phrases, question and answer; Pop's phraseScheme aaab 100, abab 60, aaaa 40, aaba 40), here four different bars against its own; heard better, ABCD given Pop, worse, kept out.", "pop", [],
            null,
            x => x.Map.Sections[0].Start,
            WithPatch: new() { ["phraseScheme"] = new() { ["aaab"] = 0, ["abab"] = 0, ["aaaa"] = 0, ["aaba"] = 0, ["abcd"] = 100 } }),
        new("jazz-duel", "A Jazz solo shared by two soloists, trading its phrases, against the same solo played by one: a band's conversation, or a solo cut into pieces?",
            "How often two soloists share a solo (Solos; Jazz's soloCount.two 10-20-30 beside one 100), here two always against one, the solo part and the chords; heard better, raised, worse, lowered.", "jazz", [],
            new() { ["soloCount"] = new() { ["one"] = 100, ["two"] = 0, ["three"] = 0 }, ["soloists"] = Duellists },
            x => PitchedSolos(x).Select(v => (double?)v).FirstOrDefault(), Places: PitchedSolos,
            WithPatch: new() { ["soloCount"] = new() { ["one"] = 0, ["two"] = 100, ["three"] = 0 }, ["soloists"] = Duellists }),
        new("ballad-broken-pulse", "A Ballad's piano or guitar breaking its chords in a steady run of notes, each chord's pattern played whole, against the same song breaking them in the part's own rhythm, a note or two a chord: a flowing accompaniment, or a busy one?",
            "Whether a broken chord plays in a steady pulse (BrokenPulse, the owner's ask of 10 November 2026; the stage against none), here a Ballad's piano and guitar; heard better, kept, worse, taken out or slowed.", "ballad", ["Broken pulse"],
            null,
            x => PulsedSections(x).Select(v => (double?)v).FirstOrDefault(), Places: PulsedSections)
    ];

    /// <summary>Where a song's piano or guitar plays its broken chords in a steady pulse, each appearance of such a section but a solo's and one a solo part plays in, in beats.</summary>
    private static double[] PulsedSections(CorpusSong song)
    {
        var pulsed = song.Trace.Where(x => x.Point == TracePoints.BrokenPulse && song.Song.TrackDefinitions[x.Track] is PitchInstrumentTrack { InstrumentCode: < 8 or >= 24 and < 32 })
            .Select(x => x.Section).ToHashSet();
        // and none where a solo part plays, or in the bars it is heard from, whose line would be heard over it
        bool Solos(SectionSpan span) => Notes(song, TrackRole.Solo).Any(x => x.Position >= span.Start - LookBack * span.Meter.BarDuration - 1e-9 && x.Position < span.End - 1e-9);
        return [..song.Map.Sections.Where(x => pulsed.Contains(x.SectionId) && !song.IsSolo(x) && !Solos(x)).Select(x => x.Start)];
    }

    /// <summary>Where a song plays its last section once more, the second pass's start, in beats; none where it does not.</summary>
    private static double? LastRepeat(CorpusSong song) =>
        (bool)song.Trace.Single(x => x.Point == TracePoints.LastRepeat).Value!
            ? song.Map.Sections.Zip(song.Map.Sections.Skip(1)).Last(x => x.First.SectionId == x.Second.SectionId).Second.Start
            : null;

    /// <summary>Where a song's sections rest its melody that the song without its rests' device plays it in, in beats.</summary>
    private static double[] MelodyRests(CorpusSong song)
    {
        var without = Without(song, "pop-melody-rests");
        bool Plays(CorpusSong of, SectionSpan span) => Notes(of, TrackRole.Melody).Any(x => x.Position >= span.Start - 1e-9 && x.Position < span.End - 1e-9);
        return [..song.Map.Sections.Where(x => !Plays(song, x) && Plays(without, x)).Select(x => x.Start)];
    }

    /// <summary>Where a song's pitched solos start, in beats.</summary>
    private static double[] PitchedSolos(CorpusSong song) =>
        [..song.Solos.Where(x => !x.Value.IsDrumSolo).Select(x => song.Map.Sections[x.Key].Start).Order()];

    /// <summary>Where a song's solos played by its solo part alone start, in beats.</summary>
    private static double[] SoloPartSolos(CorpusSong song) =>
        [..song.Solos.Where(x => x.Value.Soloists is [TrackRole.Solo]).Select(x => song.Map.Sections[x.Key].Start).Order()];

    /// <summary>A song's notes of a role's parts, in order.</summary>
    private static IEnumerable<TimelineItem<RealizedNote>> Notes(CorpusSong song, TrackRole role) =>
        song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key].Role == role).SelectMany(x => x.Value).OrderBy(x => x.Position);

    /// <summary>A song of a question's made as the song without its device is, its genre patched as the page patches it.</summary>
    private static CorpusSong Without(CorpusSong song, string id) => TestCorpus.OfSongSeed(song.SongSeed, OverridesOf(Questions.Single(x => x.Id == id), true));

    /// <summary>The sections the trace finds a point in, of a track or of any.</summary>
    private static HashSet<int> SectionsOf(CorpusSong song, string point, Func<StateTraceEntry, bool>? takes = null) =>
        [..song.Trace.Where(x => x.Point == point && (takes?.Invoke(x) ?? true)).Select(x => x.Section)];

    /// <summary>Where a song first plays a section of those, in beats; none where it plays none.</summary>
    private static double? FirstOf(CorpusSong song, HashSet<int> sections) => song.Map.Sections.FirstOrDefault(x => sections.Contains(x.SectionId))?.Start;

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
                    return question.At(song) is { } at ? (Seed: seed, Measure: Measure(question, song, at)) : (seed, (null, 0));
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
                var song = TestCorpus.OfSongSeed(Base62.ToSeed(written.GetProperty("seed").GetString()!)!.Value, OverridesOf(asked, false));
                var because = $"{asked.Id}, seed {written.GetProperty("seed").GetString()}";
                await Assert.That(asked.At(song)).IsNotNull().Because(because);
                var heard = Measure(asked, song, asked.At(song)!.Value).Heard;
                await Assert.That(heard is { } place && Math.Abs(Math.Round(place.At, 1) - written.GetProperty("at").GetDouble()) < 1e-6).IsTrue().Because(because);
            }
        }
    }
}

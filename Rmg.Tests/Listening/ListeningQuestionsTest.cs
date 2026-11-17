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
        new("dungeon-timpani", "A Dungeon synth song's bass played on the timpani, against the same bass on a synth bass, a contrabass, a tuba or a bassoon: a dungeon's drums of doom, or a bass that lost its line?",
            "Whether Dungeon synth's bass keeps the timpani in its pool (instrument.bass's timpani 10-15-30, built with the instruments where they belong), here the timpani alone against the pool without it; heard worse, taken out.", "dungeon", [],
            new() { ["instrument.bass"] = new() { ["timpani"] = 0 } },
            x => Played(x, TrackRole.Bass, 47).Select(v => (double?)v).FirstOrDefault(), Places: x => Played(x, TrackRole.Bass, 47),
            WithPatch: new() { ["instrument.bass"] = new() { ["timpani"] = 100, ["synthBass2"] = 0, ["contrabass"] = 0, ["tuba"] = 0, ["bassoon"] = 0 } }),
        new("orchestral-timpani", "An Orchestral song's bass played on the timpani, against the same bass on a contrabass, a tuba or a bassoon: the orchestra's drums under it, or a bass that lost its line?",
            "As dungeon-timpani, in Orchestral (instrument.bass's timpani 10-20-30); heard worse, taken out.", "orchestral", [],
            new() { ["instrument.bass"] = new() { ["timpani"] = 0 } },
            x => Played(x, TrackRole.Bass, 47).Select(v => (double?)v).FirstOrDefault(), Places: x => Played(x, TrackRole.Bass, 47),
            WithPatch: new() { ["instrument.bass"] = new() { ["timpani"] = 100, ["contrabass"] = 0, ["tuba"] = 0, ["bassoon"] = 0 } }),
        new("jazz-organ-bass", "A Jazz song's bass played on the organ, against the same bass on an upright or a contrabass: an organ trio's left hand, or out of place?",
            "Whether Jazz's bass keeps the organ in its pool (instrument.bass's drawbarOrgan 0-10-20), here the organ alone against the pool without it; heard worse, taken out.", "jazz", [],
            new() { ["instrument.bass"] = new() { ["drawbarOrgan"] = 0 } },
            x => Played(x, TrackRole.Bass, 16).Select(v => (double?)v).FirstOrDefault(), Places: x => Played(x, TrackRole.Bass, 16),
            WithPatch: new() { ["instrument.bass"] = new() { ["drawbarOrgan"] = 100, ["acousticBass"] = 0, ["contrabass"] = 0 } }),
        new("soul-organ-bass", "A Soul song's bass played on the organ, against the same bass on an electric or an upright bass: an organist's bass pedals, or out of place?",
            "As jazz-organ-bass, in Soul (instrument.bass's drawbarOrgan 10-15-20); heard worse, taken out.", "soul", [],
            new() { ["instrument.bass"] = new() { ["drawbarOrgan"] = 0 } },
            x => Played(x, TrackRole.Bass, 16).Select(v => (double?)v).FirstOrDefault(), Places: x => Played(x, TrackRole.Bass, 16),
            WithPatch: new() { ["instrument.bass"] = new() { ["drawbarOrgan"] = 100, ["electricBassFinger"] = 0, ["acousticBass"] = 0 } }),
        new("darkjazz-church-pad", "A Dark jazz song's pad held on the church organ, against the same pad on strings, choirs or a warm synth: a smoky room's chill, or out of place?",
            "Whether Dark jazz's pad keeps the church organ in its pool (instrument.pad's churchOrgan 60), here the organ alone against the pool without it; heard worse, taken out.", "darkJazz", [],
            new() { ["instrument.pad"] = new() { ["churchOrgan"] = 0 } },
            x => Played(x, TrackRole.Pad, 19).Select(v => (double?)v).FirstOrDefault(), Places: x => Played(x, TrackRole.Pad, 19),
            WithPatch: new() { ["instrument.pad"] = new() { ["churchOrgan"] = 100, ["stringEnsemble1"] = 0, ["choirAahs"] = 0, ["pad2Warm"] = 0, ["atmosphereFX4"] = 0, ["synthStrings1"] = 0 } }),
        new("idm-musicbox-riff", "An IDM song's riff played on a music box or a kalimba, against the same riff on a square or a saw lead: a toy's glitter, or too sweet?",
            "Whether IDM's riff keeps the music box and the kalimba in its pool (instrument.riff's musicBox 40, kalimba 30), here those two alone against the pool without them; heard worse, taken out.", "idm", [],
            new() { ["instrument.riff"] = new() { ["musicBox"] = 0, ["kalimba"] = 0 } },
            x => Played(x, TrackRole.Riff, 10, 108).Select(v => (double?)v).FirstOrDefault(), Places: x => Played(x, TrackRole.Riff, 10, 108),
            WithPatch: new() { ["instrument.riff"] = new() { ["musicBox"] = 100, ["kalimba"] = 100, ["lead1Square"] = 0, ["lead2Sawtooth"] = 0, ["lead8BassAndLead"] = 0 } }),
        new("chiptune-saw-chords", "A Chiptune song's chords on a saw wave, against the same chords on a square wave: a brighter buzz, or a harsher one?",
            "Whether Chiptune's chords keep the saw in their pool beside the square (instrument.chords's lead2Sawtooth 60), here the saw alone against the square alone; heard worse, the saw taken out of the chords.", "chiptune", [],
            new() { ["instrument.chords"] = new() { ["lead2Sawtooth"] = 0, ["lead1Square"] = 100 } },
            x => Played(x, TrackRole.Chords, 81).Select(v => (double?)v).FirstOrDefault(), Places: x => Played(x, TrackRole.Chords, 81),
            WithPatch: new() { ["instrument.chords"] = new() { ["lead2Sawtooth"] = 100, ["lead1Square"] = 0 } }),
        new("bluegrass-tune-break", "A Bluegrass break playing the song's tune on the banjo or a guitar, the fill rolling between its notes, against the same break playing a line of its own: the tune passed round the band, or a break you cannot follow?",
            "Whether a Bluegrass break plays the tune as often as it does (solos.own 0-20-40, the break on the melody rebuilt 22 October 2026, folk-tune withdrawn unanswered), here as it is against every break its own (own 100); heard better, kept, worse, own raised.", "bluegrass", [],
            new() { ["solos"] = new() { ["own"] = 100 } },
            x => TuneBreaks(x).Select(v => (double?)v).FirstOrDefault(), Places: TuneBreaks)
    ];

    /// <summary>Where a song's part of a role plays on one of those General MIDI programs, each appearance of such a section but a solo's, in beats.</summary>
    private static double[] Played(CorpusSong song, TrackRole role, params int[] programs)
    {
        var notes = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack track && track.Role == role && programs.Contains(track.InstrumentCode))
            .SelectMany(x => x.Value).Select(x => x.Position).ToArray();
        return [..song.Map.Sections.Where(x => !song.IsSolo(x) && notes.Any(n => n >= x.Start - 1e-9 && n < x.End - 1e-9)).Select(x => x.Start)];
    }

    /// <summary>Where a song's break plays the melody's tune, each such solo's start, in beats.</summary>
    private static double[] TuneBreaks(CorpusSong song)
    {
        var tuned = SectionsOf(song, TracePoints.SoloTune);
        return [..song.Map.Sections.Where(x => song.IsSolo(x) && tuned.Contains(x.SectionId)).Select(x => x.Start)];
    }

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

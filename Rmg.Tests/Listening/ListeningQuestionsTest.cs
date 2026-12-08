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
        // the owner heard Hip-hop's and Trap's pitched parts "too musical" (8 December 2026), though they loop as a beat
        // does (LoopnessReportTest: 93% of their chords' bars played again exactly, 1.4 chords in 8 bars): which of a
        // band's ways they keep, its tune, its full chords or its horns, makes them so; their pad, held
        // quietly under the band, measured faint (0.05 to 0.07) and not asked
        new("hiphop-no-tune", "Hip-hop's verses with no melody at all, the beat alone for a rapper, against its verses as they are, a tune in some: a rap beat, or a beat with nothing on top?",
            "Whether a Hip-hop verse should never carry a tune (voice.verses 60-70-70; resting them kept as hiphop-verses in round 2, here every verse against some); heard better, raised to 100.", "hipHop", [],
            null, x => Verses(x) is { Length: > 0 } at ? at[0].Start : null, In: (x, span) => Verses(x).Contains(span), Part: "Melody",
            WithPatch: new() { ["voice"] = new() { ["verses"] = 100 } }),
        new("hiphop-bare-chords", "Hip-hop's chords as bare triads and fifths, no sevenths or ninths, against its own jazz chords: a sample's dark loop, or chords too plain?",
            "Whether Hip-hop's sevenths and ninths make it lounge rather than rap (chordShape seventh 100-100-60, ninth 60-65-60, add9 30-30-20, shell 20-25-25; 3.1 notes a chord against Pop's 2.3), here triads and fifths alone; heard better, the jazz shapes lowered.", "hipHop", [],
            null, x => x.Map.Sections[0].Start, Part: "Chords",
            WithPatch: new() { ["chordShape"] = new() { ["seventh"] = 0, ["ninth"] = 0, ["add9"] = 0, ["shell"] = 0, ["minorMajorSeventh"] = 0, ["triad"] = 100, ["powerChord"] = 40 } }),
        new("hiphop-plain-leads", "A Hip-hop melody with no saxophone or trumpet, no vibrato, swell or chorus, and no solo, against its own: a beat's plain loop, or a tune with its colour taken away?",
            "Whether Hip-hop's horns and their expression make it jazz rather than rap (instrument.melody tenorSax 20-25-30, altoSax 10-15-20, mutedTrumpet 20-25-30; effects vibrato 0-20-40, swell 0-30-50, chorus 0-30-50; solos 0-1-4); heard better, lowered.", "hipHop", [],
            null, x => x.Map.Sections[0].Start, Part: "Melody",
            WithPatch: new()
            {
                ["instrument.melody"] = new() { ["tenorSax"] = 0, ["altoSax"] = 0, ["mutedTrumpet"] = 0 },
                ["effects"] = new() { ["vibrato"] = 0, ["swell"] = 0, ["chorus"] = 0 },
                ["solos"] = new() { ["sections"] = 0 }
            }),
        new("trap-bare-chords", "Trap's chords as bare triads and fifths, no sevenths, against its own: a dark loop, or chords too plain?",
            "Whether Trap's sevenths and suspensions make it too lush (chordShape seventh 50, sus2 20, minorMajorSeventh 0-10-20; 3.3 notes a chord against Pop's 2.3), here triads and fifths alone; heard better, lowered.", "trap", [],
            null, x => x.Map.Sections[0].Start, Part: "Chords",
            WithPatch: new() { ["chordShape"] = new() { ["seventh"] = 0, ["sus2"] = 0, ["minorMajorSeventh"] = 0, ["triad"] = 100, ["powerChord"] = 40 } }),
        new("punk-dbeat", "A Punk section's drums on the d-beat, the kick on one, the and of two and three, the snare on two and four, against its drums' own groove: a hardcore band's charge, or a beat that stumbles?",
            "Whether Punk's d-beat is worth its weight (figure.ground dBeat 30-40-40, Figures.cs, Black metal's and Thrash's too); heard worse, its weight lowered or taken out.", "punk", [],
            new() { ["figure.ground"] = new() { ["dBeat"] = 0 } },
            x => Figured(x, FigurePlayer.Ground, "dBeat") is { Length: > 0 } at ? at[0] : null, Places: x => Figured(x, FigurePlayer.Ground, "dBeat"), Part: "Kick",
            WithPatch: new() { ["figure.ground"] = new() { ["dBeat"] = 100 } }),
        new("trap-808-glide", "A Trap bass gliding into its notes from the note before, as an 808 slides, against the bass striking each note: the 808's slide, or a bass that smears?",
            "Whether Trap's bass glides (glide.bass 40-60-70, Expression: half the notes it may slid into, on a bass that bends; Hip-hop 5-10-20); heard not told apart, as Chiptune's lead glide measured faint, kept; heard worse, lowered.", "trap", [],
            new() { ["glide"] = new() { ["bass"] = 0 } },
            x => Glided(x) is { Length: > 0 } at ? at[0] : null, Places: Glided, Part: "Bass",
            WithPatch: new() { ["glide"] = new() { ["bass"] = 100 } }),
        new("surf-eastern-scales", "A Surf song on a Middle Eastern scale, the Phrygian dominant or the double harmonic, the second a semitone over the tonic and the third major, against the same song on its other scales: Misirlou's colour, or a melody that sounds wrong?",
            "Whether Surf's Phrygian dominant and double harmonic scales are worth their weight (scale phrygianDominant 20-50-60, doubleHarmonicMajor 5-30-40), here the two alone against the others; heard worse, lowered.", "surf", [],
            new() { ["scale"] = new() { ["phrygianDominant"] = 0, ["doubleHarmonicMajor"] = 0 } },
            x => x.Map.Sections[0].Start, Part: "Melody",
            WithPatch: new() { ["scale"] = new() { ["naturalMinor"] = 0, ["major"] = 0, ["harmonicMinor"] = 0, ["mixolydian"] = 0, ["phrygianDominant"] = 100, ["doubleHarmonicMajor"] = 100 } }),
        new("celtic-slip-jig", "A Celtic song in 9/8, a slip jig's three groups of three 8ths, against the same song in 6/8: a slip jig's lilt, or a bar a beat too long?",
            "Whether Celtic's 9/8 is worth its weight (meter 9/8 10-10-15, Meter.Options; Medieval's 0-10-30), here 9/8 alone against 6/8 alone; heard worse, lowered or taken out.", "celtic", [],
            new() { ["meter"] = new() { ["4/4"] = 0, ["3/4"] = 0, ["12/8"] = 0, ["9/8"] = 0 } },
            x => x.Map.Sections[0].Start,
            WithPatch: new() { ["meter"] = new() { ["6/8"] = 0, ["4/4"] = 0, ["3/4"] = 0, ["12/8"] = 0, ["9/8"] = 100 } }),
        new("trap-two-chords", "A Trap section looping two chords, the tonic and the flat sixth or the flat second, against the section's own chords: Trap's dark loop, or chords that go nowhere?",
            "Whether Trap's two-chord loops are worth their weight (progression minorTwo 40-30-20, phrygianTwo 30-25-15, Progressions.Templates), here every section on them against none; heard worse, lowered.", "trap", [],
            new() { ["progression"] = new() { ["minorTwo"] = 0, ["phrygianTwo"] = 0 } },
            x => Named(x, "minorTwo", "phrygianTwo") is { Length: > 0 } at ? at[0] : null, Places: x => Named(x, "minorTwo", "phrygianTwo"), Part: "Chords",
            WithPatch: new() { ["progression"] = new() { ["drawn"] = 0, ["minorTwo"] = 100, ["phrygianTwo"] = 100 } }),
        new("metal-aeolian-climb", "A Metal section climbing i, flat VI, flat VII, i, against the section's own chords: metal's anthem climb, or a cliché?",
            "Whether Metal's aeolian climb is worth its weight (progression aeolianClimb 40-30-20; Symphonic metal's and Trance's too), here every section on it against none; heard worse, lowered.", "metal", [],
            new() { ["progression"] = new() { ["aeolianClimb"] = 0 } },
            x => Named(x, "aeolianClimb") is { Length: > 0 } at ? at[0] : null, Places: x => Named(x, "aeolianClimb"), Part: "Chords",
            WithPatch: new() { ["progression"] = new() { ["drawn"] = 0, ["andalusian"] = 0, ["modalShuttle"] = 0, ["aeolianClimb"] = 100 } }),
        new("soul-fifties-circle", "A Soul section on the fifties' I, vi, IV, V or a circle of fifths, against the section's own chords: a soul standard's turn, or chords too plain?",
            "Whether Soul's fifties and circle progressions are worth their weight (progression fifties 30-25-15, circle 20-20-10; Jazz's circle too), here every section on them against none; heard worse, lowered.", "soul", [],
            new() { ["progression"] = new() { ["fifties"] = 0, ["circle"] = 0 } },
            x => Named(x, "fifties", "circle") is { Length: > 0 } at ? at[0] : null, Places: x => Named(x, "fifties", "circle"), Part: "Chords",
            WithPatch: new() { ["progression"] = new() { ["drawn"] = 0, ["fifties"] = 100, ["circle"] = 100 } }),
        new("country-train-beat", "A Country section's snare in even 8ths, the train beat, against its drums' own backbeat: a train's chug, or a snare that never rests?",
            "Whether Country's train beat is worth its weight (figure.backbeat trainBeat 10-20-30, Figures.cs; Surf's the same); heard worse, lowered or taken out.", "country", [],
            new() { ["figure.backbeat"] = new() { ["trainBeat"] = 0 } },
            x => Figured(x, FigurePlayer.Backbeat, "trainBeat") is { Length: > 0 } at ? at[0] : null, Places: x => Figured(x, FigurePlayer.Backbeat, "trainBeat"), Part: "Acoustic Snare",
            WithPatch: new() { ["figure.backbeat"] = new() { ["trainBeat"] = 100 } }),
        new("thrash-reverse-gallop", "A Thrash riff in a reverse gallop, two 16ths and an 8th each beat, against the riff's own rhythm: a thrash riff's drive, or a stumble?",
            "Whether Thrash's reverse gallop is worth its weight (figure.riff reverseGallop 10-15-20, Figures.cs; Metal 5-10-15), the gallop asked before but never the reverse; heard worse, lowered.", "thrash", [],
            new() { ["figure.riff"] = new() { ["reverseGallop"] = 0 } },
            x => Figured(x, FigurePlayer.Riff, "reverseGallop") is { Length: > 0 } at ? at[0] : null, Places: x => Figured(x, FigurePlayer.Riff, "reverseGallop"),
            WithPatch: new() { ["figure.riff"] = new() { ["reverseGallop"] = 100 } }),
        new("surf-tom-time", "A Surf song keeping time on its toms, the tom-tom beat, against the hi-hat keeping it: surf's jungle drums, or a kit too busy?",
            "Whether Surf's toms keeping time are worth their weight (drumRole.time tom 30-50-60 against the hi-hat 100; Nu metal, Doom and Symphonic metal lower), here the toms alone against the hi-hat alone; heard worse, lowered.", "surf", [],
            new() { ["drumRole.time"] = new() { ["tom"] = 0, ["ride"] = 0 } },
            x => x.Map.Sections[0].Start,
            WithPatch: new() { ["drumRole.time"] = new() { ["hiHat"] = 0, ["ride"] = 0, ["tom"] = 100 } })
    ];

    /// <summary>A song's verses where it plays them, in every appearance, by its form's roles (<see cref="TracePoints.SongForm" />).</summary>
    private static SectionSpan[] Verses(CorpusSong song)
    {
        var roles = song.Trace.Where(x => x.Point == TracePoints.SongForm).Select(x => (SongStructure)x.Value!).Single().Roles;
        return [..song.Map.Sections.Where(x => roles.GetValueOrDefault(x.SectionId) == SectionRole.Verse)];
    }

    /// <summary>Where a song's sections a player plays a figure in start, in beats, in every appearance (<see cref="TracePoints.Figures" />).</summary>
    private static double[] Figured(CorpusSong song, FigurePlayer player, string figure)
    {
        var sections = song.Trace.Where(x => x.Point == TracePoints.Figures && ((ImmutableDictionary<FigurePlayer, string>)x.Value!).GetValueOrDefault(player) == figure).Select(x => x.Section).ToHashSet();
        return [..song.PlayedSpans.Where(x => sections.Contains(x.SectionId)).Select(x => x.Start).Distinct().Order()];
    }

    /// <summary>Where a song's sections playing one of a genre's named progressions start, in beats, in every appearance (<see cref="TracePoints.NamedProgression" />).</summary>
    private static double[] Named(CorpusSong song, params string[] names)
    {
        var sections = song.Trace.Where(x => x.Point == TracePoints.NamedProgression && x.Value is string name && names.Contains(name)).Select(x => x.Section).ToHashSet();
        return [..song.PlayedSpans.Where(x => sections.Contains(x.SectionId)).Select(x => x.Start).Distinct().Order()];
    }

    /// <summary>Where the bass slides into a note (<see cref="BendKind.Slide" />), in beats.</summary>
    private static double[] Glided(CorpusSong song) =>
    [
        ..song.Song.Notes![song.Track(TrackRole.Bass)].Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Bend) == (int)BendKind.Slide).Select(x => Math.Round(x.Position, 6)).Distinct().Order()
    ];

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

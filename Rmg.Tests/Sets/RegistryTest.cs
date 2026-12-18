using System.Collections;
using System.Collections.Immutable;
using System.Reflection;
using System.Text.RegularExpressions;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Sets;

/// <summary>
///     The registry of what the editor sets (<see cref="SongSets.Settable" />) kept complete: every option of the genre's
///     choices covered by an entry (<see cref="Settable.Names" />) or classed apart from them in one frozen table, each choice
///     an entry covers or awaits named only as often and by the files that name it today, and every entry outside the parts'
///     choices recording what it drew and played wherever it is drawn, in a variant too, which holds it to its landing. A
///     choice handed to a helper that reads it, as a line's tension is to the section's (<c>AddLine</c>), is counted where it is
///     handed on, not where it is read: the guard's blind spot.
/// </summary>
public sealed class RegistryTest
{
    /// <summary>A class of the options no entry names.</summary>
    private enum Class
    {
        /// <summary>Drawn per section, appearance or part in it, its entry due in a later step of the phase, named by its reason.</summary>
        AwaitingEntry,

        /// <summary>Drawn per section, appearance or part in it, and left for later: the section's structure, past the owner's scope for the phase, or found by the audit and deferred.</summary>
        Later,

        /// <summary>The song's: its own draw, a lean read wherever, a draw finer than a section's, its mix or its form.</summary>
        SongWide
    }

    // the reasons each class gives
    private static readonly ImmutableDictionary<Class, ImmutableArray<string>> Reasons = new Dictionary<Class, ImmutableArray<string>>
    {
        [Class.AwaitingEntry] = ["step 3", "step 5", "step 6", "step 7", "step 8", "step 9"],
        [Class.Later] = ["structure", "scope", "audit"],
        [Class.SongWide] = ["song", "lean", "finer", "mix", "form"]
    }.ToImmutableDictionary();

    /// <summary>A row of the table: options of a choice, every one of them at the count it has or those named, their class and its reason.</summary>
    private sealed record Row(string Choice, ImmutableArray<string>? Options, int? Count, Class Class, string Reason);

    // every option of a choice, as many as it has
    private static Row Every(string choice, int count, Class @class, string reason) => new(choice, null, count, @class, reason);

    // the options of a choice named, spaced
    private static Row Of(string choice, string options, Class @class, string reason) => new(choice, [..options.Split(' ')], null, @class, reason);

    /// <summary>
    ///     Every option of the genre's choices that no entry names, classed by the stream it is drawn from, as its read sites
    ///     draw it (18 December 2026): a section's, a variant's, an appearance's or a part's in one awaiting its entry or left
    ///     for later; a song's, a lean's, one finer than a section's, the mix's or the form's the song's. A step that lands an
    ///     entry takes its options out of it.
    /// </summary>
    private static readonly ImmutableArray<Row> Table =
    [
        // its entry in step 3
        Every("hatRolls", 1, Class.AwaitingEntry, "step 3"),
        Every("hatRollRate", 3, Class.AwaitingEntry, "step 3"),
        Every("ghosts", 1, Class.AwaitingEntry, "step 3"),
        Every("ghostNotes", 1, Class.AwaitingEntry, "step 3"),
        Every("stopTime", 2, Class.AwaitingEntry, "step 3"),
        Every("ensembleHits", 1, Class.AwaitingEntry, "step 3"),
        Every("push", 1, Class.AwaitingEntry, "step 3"),
        Every("polymeter", 2, Class.AwaitingEntry, "step 3"),
        Every("polymeterCell", 11, Class.AwaitingEntry, "step 3"),
        // its entry in step 5
        Every("deceptiveCadence", 1, Class.AwaitingEntry, "step 5"),
        Every("turnaround", 1, Class.AwaitingEntry, "step 5"),
        Every("planing", 2, Class.AwaitingEntry, "step 5"),
        Every("vamp", 1, Class.AwaitingEntry, "step 5"),
        // its entry in step 6
        Of("harmonyDevices", "innerLine suspension pedal", Class.AwaitingEntry, "step 6"),
        Every("sectionPedal", 3, Class.AwaitingEntry, "step 6"),
        Every("lineChords", 2, Class.AwaitingEntry, "step 6"),
        Every("soloAnswers", 1, Class.AwaitingEntry, "step 6"),
        Every("callAndResponse", 1, Class.AwaitingEntry, "step 6"),
        // its entry in step 7
        Of("articulation", "legato roll stabs letRing frames deadNotes tremolo tremoloBuild", Class.AwaitingEntry, "step 7"),
        Every("articulationModes", 3, Class.AwaitingEntry, "step 7"),
        Every("levels", 8, Class.AwaitingEntry, "step 7"),
        // its entry in step 8
        Every("solos", 7, Class.AwaitingEntry, "step 8"),
        Every("soloCount", 3, Class.AwaitingEntry, "step 8"),
        Every("soloShare", 2, Class.AwaitingEntry, "step 8"),
        Every("soloists", 9, Class.AwaitingEntry, "step 8"),
        Every("instrument.solo", 128, Class.AwaitingEntry, "step 8"),
        // its entry in step 9
        Every("drumRoleMoves", 2, Class.AwaitingEntry, "step 9"),
        Every("drumRole.ground", 23, Class.AwaitingEntry, "step 9"),
        Every("drumRole.backbeat", 23, Class.AwaitingEntry, "step 9"),
        Every("drumRole.time", 23, Class.AwaitingEntry, "step 9"),
        Every("drumRole.colour", 23, Class.AwaitingEntry, "step 9"),
        // structure
        Every("loop", 1, Class.Later, "structure"),
        Of("rubato", "returns changes", Class.Later, "structure"),
        Every("drop", 2, Class.Later, "structure"),
        Every("dropKind", 2, Class.Later, "structure"),
        Every("breakdown", 1, Class.Later, "structure"),
        Every("phraseScheme", 7, Class.Later, "structure"),
        Every("course", 4, Class.Later, "structure"),
        Every("phrases", 4, Class.Later, "structure"),
        Every("phraseBars", 3, Class.Later, "structure"),
        Of("sectionChanges", "shortBar", Class.Later, "structure"),
        Of("riffSection", "verses", Class.Later, "structure"),
        Every("louderForms", 6, Class.Later, "structure"),
        // scope
        Every("cadenceRaise", 1, Class.Later, "scope"),
        Every("cadentialSixFour", 1, Class.Later, "scope"),
        Of("chordScales", "dominant", Class.Later, "scope"),
        Of("mutation", "sections", Class.Later, "scope"),
        Every("surfDrop", 1, Class.Later, "scope"),
        Of("doubling", "octaves harmony riff rhythm block imitation channelEcho unison", Class.Later, "scope"),
        Every("harmonyInterval", 3, Class.Later, "scope"),
        // audit
        Every("feel", 11, Class.Later, "audit"),
        Every("lineScale", 9, Class.Later, "audit"),
        Of("sung", "halves triplets", Class.Later, "audit"),
        Every("fillFeet", 3, Class.Later, "audit"),
        Of("mixFilter", "dips", Class.Later, "audit"),
        Every("drumSoloFeet", 4, Class.Later, "audit"),
        Every("riffScale", 9, Class.Later, "audit"),
        // song
        Every("tempo", 3, Class.SongWide, "song"),
        Every("tempoBand", 3, Class.SongWide, "song"),
        Every("length", 3, Class.SongWide, "song"),
        Every("darkness", 3, Class.SongWide, "song"),
        Every("intensity", 3, Class.SongWide, "song"),
        Every("moodEnergy", 1, Class.SongWide, "song"),
        Of("feelChances", "swing lilt waltz", Class.SongWide, "song"),
        Every("timeChanges", 1, Class.SongWide, "song"),
        Every("colour", 8, Class.SongWide, "song"),
        Of("harmonyDevices", "reharmonised", Class.SongWide, "song"),
        Every("ornaments", 3, Class.SongWide, "song"),
        Every("glide", 2, Class.SongWide, "song"),
        Every("effects", 9, Class.SongWide, "song"),
        Every("vibratoWidth", 7, Class.SongWide, "song"),
        Every("gateParts", 4, Class.SongWide, "song"),
        Of("articulation", "soloGhosts tremoloThrough", Class.SongWide, "song"),
        Every("tremoloSpeed", 2, Class.SongWide, "song"),
        Every("pins", 10, Class.SongWide, "song"),
        Every("rudiments", 2, Class.SongWide, "song"),
        Of("rubato", "openings", Class.SongWide, "song"),
        Of("mutation", "songs", Class.SongWide, "song"),
        Every("stops", 1, Class.SongWide, "song"),
        Of("keyChanges", "lastSection", Class.SongWide, "song"),
        Every("soloLanding", 1, Class.SongWide, "song"),
        Every("soloStyle", 4, Class.SongWide, "song"),
        Every("soloPatterns", 3, Class.SongWide, "song"),
        Every("courseReaders", 2, Class.SongWide, "song"),
        Every("drumJob", 2, Class.SongWide, "song"),
        Every("kit", 8, Class.SongWide, "song"),
        Every("parts", 10, Class.SongWide, "song"),
        Every("drumSetup", 3, Class.SongWide, "song"),
        Every("drumPieces", 23, Class.SongWide, "song"),
        // lean
        Every("feelValues", 3, Class.SongWide, "lean"),
        Every("arpeggio", 17, Class.SongWide, "lean"),
        Every("rootMotion", 7, Class.SongWide, "lean"),
        Every("rootDegree", 7, Class.SongWide, "lean"),
        Every("strictness", 1, Class.SongWide, "lean"),
        Every("cadenceDegree", 7, Class.SongWide, "lean"),
        Every("melodyRange", 1, Class.SongWide, "lean"),
        Every("bass", 1, Class.SongWide, "lean"),
        Every("glideRate", 1, Class.SongWide, "lean"),
        Every("grooveHold", 1, Class.SongWide, "lean"),
        Every("pocket", 1, Class.SongWide, "lean"),
        Every("fills", 1, Class.SongWide, "lean"),
        Every("roleLength", 3, Class.SongWide, "lean"),
        Every("dynamics", 5, Class.SongWide, "lean"),
        Every("instrumentSwitches", 2, Class.SongWide, "lean"),
        Every("marks", 2, Class.SongWide, "lean"),
        Every("register", 8, Class.SongWide, "lean"),
        Every("tuning", 3, Class.SongWide, "lean"),
        Every("drumSounds", 6, Class.SongWide, "lean"),
        Every("drumStrokes", 6, Class.SongWide, "lean"),
        // finer
        Every("chordShape", 34, Class.SongWide, "finer"),
        Every("voicing", 5, Class.SongWide, "finer"),
        Of("chordScales", "applied borrowed own mediant minorMediant", Class.SongWide, "finer"),
        Every("ownMode", 5, Class.SongWide, "finer"),
        Every("passingChords", 1, Class.SongWide, "finer"),
        Every("passingKind", 5, Class.SongWide, "finer"),
        Every("tension", 2, Class.SongWide, "finer"),
        Every("appoggiatura", 2, Class.SongWide, "finer"),
        Every("bassApproach", 7, Class.SongWide, "finer"),
        Every("bassLanding", 5, Class.SongWide, "finer"),
        Every("bendTiming", 2, Class.SongWide, "finer"),
        Every("kickOut", 2, Class.SongWide, "finer"),
        Every("reharmonisation", 3, Class.SongWide, "finer"),
        Of("mutation", "bars", Class.SongWide, "finer"),
        Of("keyChanges", "patterns", Class.SongWide, "finer"),
        Every("keyLift", 11, Class.SongWide, "finer"),
        Every("sequence", 1, Class.SongWide, "finer"),
        Of("riff", "turnaround", Class.SongWide, "finer"),
        Every("sticking", 6, Class.SongWide, "finer"),
        Every("lineRun", 1, Class.SongWide, "finer"),
        // mix
        Of("mixFilter", "opening closing", Class.SongWide, "mix"),
        Every("strongEffect", 9, Class.SongWide, "mix"),
        Every("echo", 4, Class.SongWide, "mix"),
        Every("room", 3, Class.SongWide, "mix"),
        Every("insertion", 3, Class.SongWide, "mix"),
        Every("pan", 7, Class.SongWide, "mix"),
        Every("space", 9, Class.SongWide, "mix"),
        // form
        Every("intro", 4, Class.SongWide, "form"),
        Every("introWindow", 5, Class.SongWide, "form"),
        Every("openingAlone", 1, Class.SongWide, "form"),
        Every("openingPart", 5, Class.SongWide, "form"),
        Every("ending", 8, Class.SongWide, "form"),
        Every("formChances", 1, Class.SongWide, "form"),
        Every("form", 16, Class.SongWide, "form"),
        Every("lastRepeat", 2, Class.SongWide, "form"),
        Of("riffSection", "songs", Class.SongWide, "form"),
    ];

    /// <summary>
    ///     How many times each file under Rmg.Core names each member of the genre's choices (<see cref="GenreChoices" />) whose
    ///     options an entry names or awaits, the choice's property or the dictionary of them it is one of, as they name them
    ///     today: a new read, in a file of its own or beside an allowed one, routes through
    ///     <see cref="SongSets.Decide(Settable, int, SectionKey, int?, SetValue)" /> and is counted here with its entry, so that no
    ///     device reads a value the editor sets past its set.
    /// </summary>
    private static readonly ImmutableDictionary<string, ImmutableArray<(string File, int Times)>> Allowed = new Dictionary<string, ImmutableArray<(string File, int Times)>>
    {
        ["Alone"] = [("Composition/Sets.cs", 1), ("Composition/Texture.cs", 1)],
        ["AlternatingBass"] = [("Composition/SectionGenerator.cs", 2), ("Composition/Sets.cs", 1)],
        ["Articulation"] = [("Composition/ArticulationChoices.cs", 4), ("Composition/SongDecisions.cs", 1)],
        ["ArticulationModes"] = [("Composition/InstrumentsOverTime.cs", 1)],
        ["CallAndResponse"] = [("Composition/CallAndResponse.cs", 1)],
        ["DeceptiveCadence"] = [("Composition/SectionGenerator.cs", 1)],
        ["Doubling"] = [("Composition/LineDoubling.cs", 3), ("Composition/SectionGenerator.cs", 1), ("Composition/Sets.cs", 1)],
        ["DrumRoleMoves"] = [("Composition/DrumRoles.cs", 1)],
        ["DrumRoles"] = [("Composition/DrumRoles.cs", 6)],
        ["EnsembleHits"] = [("Composition/StopTime.cs", 1)],
        ["FeelChances"] = [("Composition/Groove.cs", 3), ("Composition/Mood.cs", 1), ("Composition/Sets.cs", 1)],
        ["Figures"] = [("Composition/Figures.cs", 1), ("Composition/Sets.cs", 2), ("Composition/SongGenerator.cs", 1), ("Composition/SongViews.cs", 1)],
        ["GhostNotes"] = [("Composition/Ghosts.cs", 1)],
        ["Ghosts"] = [("Composition/Ghosts.cs", 1), ("Composition/Mood.cs", 1)],
        ["HarmonicRhythm"] = [("Composition/HarmonicRhythm.cs", 1), ("Composition/Sets.cs", 2), ("Composition/SongGenerator.cs", 1)],
        ["HarmonyDevices"] = [("Composition/InnerLines.cs", 2), ("Composition/Reharmonisation.cs", 1), ("Composition/SectionPedals.cs", 1)],
        ["HatRollRate"] = [("Composition/HatRolls.cs", 1)],
        ["HatRolls"] = [("Composition/HatRolls.cs", 1), ("Composition/Mood.cs", 1)],
        ["Hook"] = [("Composition/SectionGenerator.cs", 2), ("Composition/Sets.cs", 1)],
        ["Instruments"] = [("Composition/InstrumentsOverTime.cs", 3), ("Composition/Mood.cs", 1), ("Composition/Sets.cs", 3), ("Composition/SongTracks.cs", 1)],
        ["KeyChanges"] = [("Composition/KeyChange.cs", 3), ("Composition/Sets.cs", 1)],
        ["Levels"] = [("Composition/VelocityLayers.cs", 1)],
        ["LineChords"] = [("Composition/LineChords.cs", 1)],
        ["Meter"] = [("Composition/Meter.cs", 1), ("Composition/SectionMeter.cs", 1), ("Composition/Sets.cs", 1)],
        ["OctaveBass"] = [("Composition/SectionGenerator.cs", 1), ("Composition/Sets.cs", 1)],
        ["PartArpeggios"] = [("Composition/Arpeggios.cs", 1), ("Composition/Sets.cs", 2), ("Composition/SongViews.cs", 2)],
        ["PartFeels"] = [("Composition/PatternGenerator.cs", 2), ("Composition/SectionGenerator.cs", 1), ("Composition/Sets.cs", 2), ("Composition/SongTracks.cs", 3)],
        ["Planing"] = [("Composition/SectionGenerator.cs", 2)],
        ["Polymeter"] = [("Composition/Polymeter.cs", 2)],
        ["PolymeterCell"] = [("Composition/Polymeter.cs", 1)],
        ["Progression"] = [("Composition/Mood.cs", 1), ("Composition/SectionGenerator.cs", 1), ("Composition/Sets.cs", 2), ("Composition/SongGenerator.cs", 1)],
        ["Push"] = [("Composition/Pushes.cs", 1)],
        ["Rests"] = [("Composition/Arrangement.cs", 1), ("Composition/Sets.cs", 1)],
        ["Rhythms"] = [("Composition/DrumRoles.cs", 3), ("Composition/GenreRhythm.cs", 1), ("Composition/Sets.cs", 3), ("Composition/SongDecisions.cs", 1), ("Composition/SongTracks.cs", 2)],
        ["Riff"] = [("Composition/Mood.cs", 1), ("Composition/SectionGenerator.cs", 4), ("Composition/Sets.cs", 1), ("Composition/SongStages.cs", 1)],
        ["Scale"] = [("Composition/ChordScales.cs", 1), ("Composition/Mood.cs", 1), ("Composition/Scales.cs", 2), ("Composition/Sets.cs", 2), ("Composition/SongGenerator.cs", 1)],
        ["SectionChanges"] = [("Composition/SectionMeter.cs", 1), ("Composition/SectionTempo.cs", 2), ("Composition/Sets.cs", 2), ("Composition/ShortBars.cs", 1), ("Composition/SongStages.cs", 1)],
        ["SectionHome"] = [("Composition/Progressions.cs", 1), ("Composition/Sets.cs", 1)],
        ["SectionKey"] = [("Composition/KeyChange.cs", 1), ("Composition/Sets.cs", 1)],
        ["SectionLength"] = [("Composition/SectionLength.cs", 1), ("Composition/Sets.cs", 2)],
        ["SectionPedal"] = [("Composition/SectionPedals.cs", 1)],
        ["SoloAnswers"] = [("Composition/SoloAnswers.cs", 1)],
        ["SoloCount"] = [("Composition/DrumSolos.cs", 1), ("Composition/Solos.cs", 1)],
        ["SoloShare"] = [("Composition/DrumSolos.cs", 1), ("Composition/Solos.cs", 1)],
        ["Soloists"] = [("Composition/Solos.cs", 1)],
        ["Solos"] = [("Composition/Solos.cs", 8)],
        ["StopTime"] = [("Composition/StopTime.cs", 2)],
        ["Sung"] = [("Composition/BarStateGenerator.cs", 1), ("Composition/SectionGenerator.cs", 2), ("Composition/Sets.cs", 1)],
        ["Texture"] = [("Composition/Sets.cs", 2), ("Composition/Texture.cs", 1)],
        ["Turnaround"] = [("Composition/SectionGenerator.cs", 1)],
        ["Vamp"] = [("Composition/SectionGenerator.cs", 1)],
        ["Voice"] = [("Composition/Arrangement.cs", 1), ("Composition/Sets.cs", 1)],
    }.ToImmutableDictionary();

    /// <summary>The files that read every choice at once, by the members that hold them all, counted as <see cref="Allowed" /> is.</summary>
    private static readonly ImmutableDictionary<string, ImmutableArray<(string File, int Times)>> AllowedWhole = new Dictionary<string, ImmutableArray<(string File, int Times)>>
    {
        ["All"] = [("Composition/Genre.cs", 2)],
        ["Devices"] = []
    }.ToImmutableDictionary();

    // every option of the genre's choices, by its choice
    private static ImmutableDictionary<string, ImmutableArray<string>> Options => GenreChoices.All.ToImmutableDictionary(x => x.Name, x => x.Options.Select(o => o.Name).ToImmutableArray());

    // the options the table classes, as "choice.option", with their rows
    private static IEnumerable<(string Name, Row Row)> Classed => Table.SelectMany(x => (x.Options ?? Options.GetValueOrDefault(x.Choice, [])).Select(o => ($"{x.Choice}.{o}", x)));

    // the options the entries name, as "choice.option", with their entries
    private static IEnumerable<(string Name, Settable Entry)> Named => SongSets.Settable.Values.SelectMany(x => x.Names.Select(n => (n, x)));

    // the entries outside the parts' choices, each a value of the section's own or of the section as a whole
    private static IEnumerable<Settable> OwnEntries => SongSets.Settable.Values.Where(x => SongSets.PartChoices.All(p => p.Name != x.Name));

    /// <summary>
    ///     Every option of the genre's choices is named by one entry or classed by one row of the table, and the table classes
    ///     the options no entry names and no other: a new choice or option fails until it is classed, an option an entry comes
    ///     to name until its row goes; every name an entry gives is an option, and every row's its choice's, at its count.
    /// </summary>
    [Test]
    public async Task Classes()
    {
        var all = Options.SelectMany(x => x.Value.Select(o => $"{x.Key}.{o}")).ToHashSet();
        var named = Named.ToArray();
        await Assert.That(named.Where(x => !all.Contains(x.Name)).Select(x => $"{x.Entry.Name} names {x.Name}")).IsEmpty();
        await Assert.That(named.GroupBy(x => x.Name).Where(x => x.Count() > 1).Select(x => $"{x.Key} by {string.Join(", ", x.Select(e => e.Entry.Name))}")).IsEmpty();
        await Assert.That(Table.Where(x => !Options.TryGetValue(x.Choice, out var options) || x.Count is { } count && count != options.Length || x.Options is { } given && given.Any(o => !options.Contains(o)))
            .Select(x => $"{x.Choice} {(x.Count is { } count ? $"of {count}" : string.Join(" ", x.Options!.Value))}")).IsEmpty().Because("a row names its choice's options, every one at the count it has");
        await Assert.That(Table.Where(x => !Reasons[x.Class].Contains(x.Reason)).Select(x => $"{x.Choice} {x.Class} {x.Reason}")).IsEmpty();
        var classed = Classed.ToArray();
        await Assert.That(classed.GroupBy(x => x.Name).Where(x => x.Count() > 1).Select(x => x.Key)).IsEmpty();
        var unnamed = all.Except(named.Select(x => x.Name)).ToHashSet();
        await Assert.That(unnamed.Except(classed.Select(x => x.Name)).Order()).IsEmpty().Because("every option no entry names is classed in the table");
        await Assert.That(classed.Select(x => x.Name).Where(x => !unnamed.Contains(x)).Order()).IsEmpty().Because("an option an entry names leaves the table");
    }

    /// <summary>
    ///     Each member of the genre's choices whose options an entry names or awaits is named only by the files the table
    ///     allows, each as many times as it counts, comment lines left out, and the members that hold every choice only by
    ///     theirs; no file of Rmg.Core takes the choices' members in unqualified: a new read fails, naming the member and the
    ///     file, until it routes through the entry's decision and is counted, and a file that reads one less fails until its
    ///     count follows.
    /// </summary>
    [Test]
    public async Task Readers()
    {
        var awaited = Classed.Where(x => x.Row.Class == Class.AwaitingEntry).Select(x => x.Name);
        var guarded = Named.Select(x => x.Name).Concat(awaited).ToHashSet();
        var members = Members.Where(x => x.Value.Any(c => c.Options.Any(o => guarded.Contains($"{c.Name}.{o.Name}")))).Select(x => x.Key).ToHashSet();
        await Assert.That(Allowed.Keys.Order()).IsEquivalentTo(members.Order()).Because("each member an entry names or awaits has its readers counted, and no other");
        var (read, unqualified) = ReadersInCore();
        await Assert.That(unqualified).IsEmpty().Because("the genre's choices are named through GenreChoices, which this test counts");
        var otherwise = Allowed.Concat(AllowedWhole).SelectMany(x =>
        {
            var times = read.GetValueOrDefault(x.Key, ImmutableDictionary<string, int>.Empty);
            return times.Keys.Union(x.Value.Select(f => f.File)).Order()
                .Where(file => times.GetValueOrDefault(file) != x.Value.Where(f => f.File == file).Sum(f => f.Times))
                .Select(file => $"GenreChoices.{x.Key} named {times.GetValueOrDefault(file)} times in {file}, allowed {x.Value.Where(f => f.File == file).Sum(f => f.Times)}");
        }).ToArray();
        await Assert.That(otherwise).IsEmpty().Because("a choice an entry names or awaits is read through its entry's decision, its read then counted with it");
    }

    /// <summary>
    ///     The genre's choices by the member of <see cref="GenreChoices" /> that names them: a choice's property, or a
    ///     dictionary of them, every choice in it, as a file naming it may read any.
    /// </summary>
    private static ImmutableDictionary<string, ImmutableArray<GenreChoice>> Members =>
        typeof(GenreChoices).GetProperties(BindingFlags.Public | BindingFlags.Static).Select(x => (x.Name, Value: x.GetValue(null))).Select(x => (x.Name, Choices: x.Value switch
            {
                GenreChoice choice => [choice],
                IDictionary dictionary when x.Value.GetType().GetGenericArguments().LastOrDefault() == typeof(GenreChoice) => dictionary.Values.Cast<GenreChoice>().ToImmutableArray(),
                _ => ImmutableArray<GenreChoice>.Empty
            }))
            .Where(x => !x.Choices.IsEmpty)
            .ToImmutableDictionary(x => x.Name, x => x.Choices);

    // how many times each file under Rmg.Core names each member of the choices and those that hold them all, by the member and
    // the file, relative to Rmg.Core, a comment's line left out; and the files that take GenreChoices in unqualified
    private static (ImmutableDictionary<string, ImmutableDictionary<string, int>> Read, ImmutableArray<string> Unqualified) ReadersInCore()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "Rmg.Core")))
            directory = directory.Parent;
        var core = Path.Combine(directory?.FullName ?? throw new InvalidOperationException("No repository above the tests."), "Rmg.Core");
        var members = Members.Keys.Concat(AllowedWhole.Keys).ToHashSet();
        var read = new Dictionary<string, Dictionary<string, int>>();
        var unqualified = new List<string>();
        foreach (var file in Directory.GetFiles(core, "*.cs", SearchOption.AllDirectories)
                     .Where(x => !x.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !x.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")))
        {
            var relative = Path.GetRelativePath(core, file).Replace(Path.DirectorySeparatorChar, '/');
            foreach (var line in File.ReadLines(file).Where(x => !x.TrimStart().StartsWith("//", StringComparison.Ordinal)))
            {
                if (Regex.IsMatch(line, @"^\s*(global\s+)?using\s+(static\s+[\w.]*GenreChoices|\w+\s*=\s*[\w.]*GenreChoices)\s*;"))
                    unqualified.Add(relative);
                foreach (Match member in Regex.Matches(line, @"GenreChoices\.([A-Z]\w*)\b"))
                    if (members.Contains(member.Groups[1].Value))
                    {
                        var times = read.TryGetValue(member.Groups[1].Value, out var files) ? files : read[member.Groups[1].Value] = [];
                        times[relative] = times.GetValueOrDefault(relative) + 1;
                    }
            }
        }
        return (read.ToImmutableDictionary(x => x.Key, x => x.Value.ToImmutableDictionary()), [..unqualified]);
    }

    /// <summary>
    ///     Every entry outside the parts' choices records what it drew and played (<see cref="TracePoints.SectionValue" />)
    ///     wherever it is drawn, in the corpus's songs and in each made edited (<see cref="FormEdits.Edit" />), whose take of one
    ///     appearance plays a variant of its section: one landing where the section is made once in each appearance's section or
    ///     variant, a switch's once for each of its options, one set for every appearance only once in each section, and one landing in the appearance or a stage once in
    ///     each appearance, a setting's or a switch's once for each option it records, the same options in every appearance, a
    ///     part's instrument where the song plays the part. RF's part entries are recorded by points of their own.
    /// </summary>
    [Test]
    public async Task EveryEntryRecorded()
    {
        var problems = new List<string>();
        var (songs, variants) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed =>
                 {
                     // the song as drawn and edited, whichever the corpus makes
                     var drawn = TestCorpus.Edited ? TestCorpus.Unedited(seed, SongOverrides.None) : TestCorpus.Get(seed);
                     return (IEnumerable<CorpusSong>)[drawn, TestCorpus.Edited ? TestCorpus.Get(seed) : TestCorpus.Get(seed, FormEdits.Edit(drawn.SongSeed, drawn.Overrides, drawn.Trace))];
                 }).SelectMany(x => x))
        {
            songs++;
            variants += song.Variants.Count;
            var values = song.Trace.Concat(song.VariantTrace).Where(x => x.Point == TracePoints.SectionValue).Select(x => (SectionValueTrace)x.Value!).ToArray();
            var roles = song.Song.TrackDefinitions.Values.Select(x => x.Role).Where(x => !song.Absent.Contains(x)).ToHashSet();
            foreach (var entry in OwnEntries)
            {
                if (entry.EveryAppearanceOnly)
                {
                    foreach (var id in song.Map.Sections.Select(x => x.SectionId).Distinct())
                        if (song.Trace.Count(x => x.Point == TracePoints.SectionValue && x.Section == id && ((SectionValueTrace)x.Value!) is { Appearance: null } value && value.Choice == entry.Name) != 1)
                            problems.Add($"seed {song.Seed}: {entry.Name} recorded otherwise than once in section {id}");
                    continue;
                }
                // the options a setting or a switch records, the song's, alike in every appearance
                string?[]? options = null;
                for (var index = 0; index < song.Map.Sections.Length; index++)
                {
                    if (entry.Landing == SetLanding.Section)
                    {
                        // a switch's every option once, any other entry once
                        string?[] made = [..song.EntriesAt(TracePoints.SectionValue, index).Select(x => (SectionValueTrace)x.Value!).Where(x => x.Choice == entry.Name).Select(x => x.Option).Order()];
                        if (!made.SequenceEqual(entry.ByOption ? entry.Options.Order().Cast<string?>() : [null]))
                            problems.Add($"seed {song.Seed}: {entry.Name} recorded otherwise than once{(entry.ByOption ? " an option" : "")} where appearance {index}'s {(song.Variants.Contains(index) ? "variant" : "section")} is made");
                        continue;
                    }
                    string?[] recorded = [..values.Where(x => x.Appearance == index && x.Choice == entry.Name).Select(x => x.Option).Order()];
                    var expected = entry.ByOption ? options ??= recorded
                        : SongSets.InstrumentPartOf(entry.Name) is { } part && !roles.Contains(part) ? []
                        : [null];
                    if (!recorded.SequenceEqual(expected) || entry.ByOption && (recorded.Length == 0 || recorded.Distinct().Count() < recorded.Length || recorded.Any(x => !entry.Options.Contains(x!))))
                        problems.Add($"seed {song.Seed}: {entry.Name} recorded in appearance {index} for {string.Join(", ", recorded.Select(x => x ?? "it"))}, not {string.Join(", ", expected.Select(x => x ?? "it"))}");
                }
            }
        }
        Console.WriteLine($"{songs} songs, {variants} variants, {problems.Count} entries not recorded where drawn");
        await Assert.That(variants).IsGreaterThan(0).Because("the edited songs' takes make variants, which record their entries too");
        await Assert.That(problems).IsEmpty().Because(string.Join("; ", problems.Take(5)));
    }

    /// <summary>
    ///     Every entry outside the parts' choices has its rule an appearance plays it otherwise by worded
    ///     (<see cref="SongGenerator.SectionValueRules" />); that each lands where it is drawn is held by where it records
    ///     (<see cref="EveryEntryRecorded" />).
    /// </summary>
    [Test]
    public async Task Landings()
    {
        await Assert.That(SongGenerator.SectionValueRules.Keys.Order()).IsEquivalentTo(OwnEntries.Select(x => x.Name).Order());
    }

    /// <summary>The table's options counted by their class and its reason, beside the entries' (<see cref="Classes" />).</summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        Console.WriteLine($"{Named.Count()} options named by {SongSets.Settable.Count} entries");
        foreach (var group in Classed.GroupBy(x => (x.Row.Class, x.Row.Reason)).OrderBy(x => x.Key.Class).ThenBy(x => Reasons[x.Key.Class].IndexOf(x.Key.Reason)))
            Console.WriteLine($"{group.Key.Class} {group.Key.Reason}: {group.Count()} options of {group.Select(x => x.Row.Choice).Distinct().Count()} choices");
        await Task.CompletedTask;
    }
}

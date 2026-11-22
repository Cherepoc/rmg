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
        Func<CorpusSong, double?>? Contrast = null,
        string? Part = null
    );

    /// <summary>How many questions a round asks at most, as a listener answers no more at a sitting.</summary>
    private const int RoundSize = 10;

    /// <summary>The questions not yet asked, in the order they are to be asked, a round from the head at a time.</summary>
    private static readonly Question[] Queue =
    [
        new("rock-ride-chorus", "A Rock song's louder sections moving the time to the ride or a crash by their energy, against the time kept where the song keeps it: which lifts the chorus better?",
            "Whether Rock's sections move their drums by their energy (drumRoleMoves 15-20-100 louder, 10-20-100 quieter), here against no section moving a drum from its song's role; heard worse, Rock's moves taken back to the songs' own.", "rock", [],
            new() { ["drumRoleMoves"] = new() { ["louder"] = 0, ["quieter"] = 0 } },
            x => FirstOf(x, Washed(x)), Places: x => [..x.Map.Sections.Where(s => Washed(x).Contains(s.SectionId)).Select(s => s.Start)]),
        new("club-breakdown-lead", "A Trance song's quieter sections handing the tune to a softer sound than its own, the saw's to the piano's, against the tune kept on its own sound: which carries the breakdown better?",
            "Whether the club presets' quieter sections switch their instruments by their energy (instrumentSwitches.quieter 15-10-100), here every quieter section switching against none; heard worse, their quieter switches taken back to the songs' own.", "trance", [],
            new() { ["instrumentSwitches"] = new() { ["quieter"] = 0 } },
            x => Softened(x) is { Length: > 0 } at ? at[0] : null, Places: Softened, WithPatch: new() { ["instrumentSwitches"] = new() { ["quieter"] = 100 } }),
        new("celtic-jig-lilt", "A Celtic song in threes lilting them, long-short-medium, against the same song on the exact grid: a jig that dances, or one that limps?",
            "Whether Celtic's threes lilt (feelChances.lilt 60-70-60, the second of three a third of a note late at the heaviest, the third a quarter as late: Groove.HeaviestLilt, LiltThird), here every song lilting against none; heard worse, the lilt lighter or Celtic's taken back to the songs' own.", "celtic", [],
            new() { ["feelChances"] = new() { ["lilt"] = 0 } },
            x => x.Swing.Lilt > 0 && Lilted(x) is { Length: > 0 } at ? at[0] : null, WithPatch: new() { ["feelChances"] = new() { ["lilt"] = 100 } }),
        new("orchestral-waltz", "An Orchestral song in 3/4 playing each bar's second beat early, a Viennese waltz's, against the same song on the beat: a waltz that sways, or one that stumbles?",
            "Whether Orchestral's bars of three beats waltz (feelChances.waltz 20-30-30, feelValues.waltz 60, the second beat a fifth of a beat early at the heaviest: Groove.HeaviestWaltz), here every song waltzing against none; heard worse, the waltz lighter or Orchestral's taken back to the songs' own.", "orchestral", [],
            new() { ["feelChances"] = new() { ["waltz"] = 0 } },
            x => x.Swing.Waltz > 0 && Waltzed(x) is { Length: > 0 } at ? at[0] : null, WithPatch: new() { ["feelChances"] = new() { ["waltz"] = 100 } }),
        new("ballad-suspension", "A Power ballad's held chords suspended, the third lifted to the fourth or lowered to the second and back, its cadence's chord a sus4 falling to the third, against the same chords held plain: a cadence that leans home, or one that dithers?",
            "Whether the seven genres naming it suspend a held chord (harmonyDevices.suspension, Power ballad 20-40-40: InnerLines.Suspend, the cadence's chord sus4 then the third at the plain end, any held chord sus2 then sus4 then the third at the wild), here every section suspending against none; heard worse, the genres' chances lowered or taken out.", "ballad", [],
            new() { ["harmonyDevices"] = new() { ["suspension"] = 0 } },
            x => Suspended(x) is { Length: > 0 } at ? at[0] : null, Places: Suspended, WithPatch: new() { ["harmonyDevices"] = new() { ["suspension"] = 100 } }),
        new("jazz-rootless", "A Jazz song's piano comping its sevenths and ninths rootless, the root left to the walking bass, against the same chords voiced with their root: a lighter, clearer comp over the bass, or chords that float without a floor?",
            "Whether the six genres naming it voice their chords of four notes or more rootless over a bass (voicing.rootless, Jazz 60-70-70 beside close and drop 2: ChordVoicing, RootlessVoicings), here every such chord rootless against none; heard worse, the genres' weights lowered or taken out.", "jazz", [],
            new() { ["voicing"] = new() { ["rootless"] = 0 } },
            x => Rootless(x) is { Length: > 0 } at ? at[0] : null, Places: Rootless, WithPatch: new() { ["voicing"] = new() { ["rootless"] = 100 } }),
        new("country-solo-walk", "A Country bass walking in quarters under a solo where the verses around it play their bass in two or on its own line, against the same solo with no walk: the band opening up under the soloist, or a bass that wanders off?",
            "Whether the bass's figure leans to the walk under a solo (Figure.SoloLean, Figures.SoloWalkOdds 16) where a genre names the walk, Country's 20-30-30 and Bluegrass's 25-40-40 (figure.bass's walk), here against Country with no walk; heard worse, the walk taken out of Country and Bluegrass.", "country", [],
            new() { ["figure.bass"] = new() { ["walk"] = 0 } },
            x => WalkingSolos(x).Select(s => (double?)s.Start).FirstOrDefault(), In: (x, span) => WalkingSolos(x).Contains(span), Places: x => [..WalkingSolos(x).Select(s => s.Start)],
            Part: "Bass"),
        new("dub-riddim", "A Dub section opening on its riddim, the drums and the bass alone for a phrase before the band comes back, against the same section opening on one of them alone or played whole: the riddim stripped bare, or a mix that has lost its band?",
            "Whether a genre's texture plays the riddim among the parts alone (Texture.Alones' riddim, alone.riddim: Dub 100 beside the drums' and the bass's 40, its texture's alone 20-30-40; Reggae, Hip-hop and Soul 100, Disco, Funk, Funk rock and Jazz-funk 60), here against Dub with no riddim; heard worse, the riddim taken out of the eight genres' pools.", "dub", [],
            new() { ["alone"] = new() { ["riddim"] = 0 } },
            x => Riddims(x).Select(s => (double?)s.Start).FirstOrDefault(), In: (x, span) => Riddims(x).Contains(span), Places: x => [..Riddims(x).Select(s => s.Start)]),
        new("latin-cascara", "A Latin section's time kept on the cáscara, the timbale shell's pattern over the clave's side, on the hi-hat, the ride or a timbale keeping time, on its shell or in a louder section its bell, against the same section keeping its own time: the salsa's pulse, or a clatter?",
            "Whether the drums keeping time play the cáscara (figure.time's cascara32 and cascara23, Latin 40-60-60 and 20-30-30, Disco 0-5-10 each: Figures' cáscara over the song's clave, on the hi-hat, the ride and a timbale keeping time (Figure.Drums), the timbale on its shell or its bell by the section's energy (Figure.Sounds)), here against Latin without it; heard worse, the cáscara taken out of the two genres' pools.", "latin", [],
            new() { ["figure.time"] = new() { ["cascara32"] = 0, ["cascara23"] = 0 } },
            x => Cascaras(x).Select(s => (double?)s.Start).FirstOrDefault(), In: (x, span) => Cascaras(x).Contains(span), Places: x => [..Cascaras(x).Select(s => s.Start)]),
        new("celtic-modal-shuttle", "A Celtic section in Mixolydian or Dorian rocking between home and the chord a whole step below, I–♭VII or i–♭VII over and over, against the same section's chords drawn by their motions: the tune's double tonic, or a loop that goes nowhere?",
            "Whether the modal shuttle plays as a genre's named loop (progression's modalShuttle, Celtic and Medieval 40-35-25, Dungeon synth 30-25-20, Doom and Black metal 25-20-15, Rock and Heavy metal 20-15-10, Nu metal 15-10-10, Symphonic metal 10-10-5: Progressions.Templates, where the section's scale makes the ♭VII, its roots kept from a borrowed mode), here every modal section shuttling against none; heard worse, the genres' weights lowered or the shuttle taken out.", "celtic", [],
            new() { ["progression"] = new() { ["modalShuttle"] = 0 } },
            x => Shuttles(x).Select(s => (double?)s.Start).FirstOrDefault(), In: (x, span) => Shuttles(x).Contains(span), Places: x => [..Shuttles(x).Select(s => s.Start)],
            WithPatch: new() { ["progression"] = new() { ["drawn"] = 0, ["modalShuttle"] = 100 } }),
        new("trance-build-stutter", "A Trance build's chords, pad or lead struck again and again over the bars before the drop, in 8ths, then 16ths, then 32nds with the snare's roll, against the same build played as written: the build winding up into the drop, or a part stuttering over it?",
            "Whether a dance genre's parts stutter over a drop's build on the snare roll's grid (articulation.tremoloBuild, Trance and Psytrance 10-20-30, House 5-10-15, Techno 5-10-20, Drum and bass 5-15-25: Articulations.Tremolo over FormLayers.BuildOf, a synth struck at the roll's step, a hand no quicker than it plays), here every part that may building into every drop against none; heard worse, the genres' chances lowered or taken out.", "trance", [],
            new() { ["articulation"] = new() { ["tremoloBuild"] = 0 } },
            x => Stuttered(x) is { Length: > 0 } at ? at[0] : null, Places: Stuttered, WithPatch: new() { ["articulation"] = new() { ["tremoloBuild"] = 100 } }),
        new("fmgame-channel-echo", "A 16-bit game's lead played again by the counter-melody on a second channel, an 8th or a dotted 8th later, quieter, in the lead's own sound, as an FM composer echoed it by hand, against the counter-melody playing a line of its own: a lead with width, or a smear?",
            "Whether a game genre's counter-melody echoes its melody (doubling.channelEcho, 16-bit game 50-60-70, Chiptune 30-40-50: LineDoubling.EchoChance, the delay the song's, an 8th at the plain end, a dotted 8th or a quarter wilder), here every section its counter-melody plays in against none, every song given a counter-melody and its lines in no octaves, which an echoed melody leaves out; heard worse, the genres' chances lowered or taken out.", "fmGame", [],
            new() { ["doubling"] = new() { ["channelEcho"] = 0, ["octaves"] = 0 }, ["parts"] = new() { ["counterMelody"] = 100 } },
            x => Echoed(x) is { Length: > 0 } at ? at[0] : null, Places: Echoed, WithPatch: new() { ["doubling"] = new() { ["channelEcho"] = 100, ["octaves"] = 0 }, ["parts"] = new() { ["counterMelody"] = 100 } }),
        new("chamber-deceptive-cadence", "A Chamber piece's phrase cadencing on V and moving to vi where home was expected, then played again to close home, against the phrase closing home the first time: a period drawn out, or one that loses its way?",
            "Whether the concert and ballad genres' cadences deceive (deceptiveCadence.sections, Chamber 20-25-25, Orchestral 20-25-25, Cinematic piano 15-25-30, Symphonic 10-15-20, Power ballad 10-15-15, Pop and Soul 5-10-10: Progressions.DeceptiveRun, the section's last pass from vi, ♭VI in minor, and that pass played again from home), here every section that cadences home deceiving against none; heard worse, the genres' chances lowered or taken out.", "chamber", [],
            new() { ["deceptiveCadence"] = new() { ["sections"] = 0 } },
            x => Deceived(x) is { Length: > 0 } at ? at[0] : null, Places: Deceived, WithPatch: new() { ["deceptiveCadence"] = new() { ["sections"] = 100 } }),
        new("jazzmetal-closing-cycle", "A Jazz metal riff of odd groups, the piano and the bass in unison, closing on the bar, 3+3+3+3+4 or 5+5+6 in a bar of 4/4 over a backbeat that keeps it, against the same riff's cycle drifting across the bar lines until its pattern starts it afresh: a folk dance's lilt over the groove, or a riff that only stumbles?",
            "Whether a genre's polymeter closes on the bar (polymeter.closes, Jazz metal 70-60-40: Polymeter.Closing, the cell as often as the fewest bars dividing its pattern's hold it twice and a closing cell the rest), here every polymetric section closing against drifting; heard worse, Jazz metal's cycles drifting as the songs' do.", "jazzMetal", [],
            new() { ["polymeter"] = new() { ["closes"] = 0 } },
            x => Closed(x) is { Length: > 0 } at ? at[0] : null, In: (x, span) => Closed(x).Contains(span.Start), Places: Closed, WithPatch: new() { ["polymeter"] = new() { ["closes"] = 100 } }),
        new("jazzmetal-voice-unison", "A Jazz metal melody on the piano sung with it in unison by a wordless voice, note for note in the piano's register, against the voice singing a counter-melody of its own: a tune carried by the voice, or a doubling that blurs the piano?",
            "Whether a genre's counter-melody sings the melody in unison (doubling.unison, Jazz metal 60-70-70: LineDoubling.UnisonChance, a voice on the line's note alone where the piano stacks a chord), here every section its counter-melody plays in against none, every song given a counter-melody and its lines in no octaves; heard worse, Jazz metal's unison lowered or taken out.", "jazzMetal", [],
            new() { ["doubling"] = new() { ["unison"] = 0, ["octaves"] = 0 }, ["parts"] = new() { ["counterMelody"] = 100 } },
            x => Sung(x) is { Length: > 0 } at ? at[0] : null, Places: Sung, Part: "Counter-melody",
            WithPatch: new() { ["doubling"] = new() { ["unison"] = 100, ["octaves"] = 0 }, ["parts"] = new() { ["counterMelody"] = 100 } })
    ];

    /// <summary>The round asked, the queue's first ten, which <c>Client/listening.json</c> holds.</summary>
    private static Question[] Round => [..Queue.Take(RoundSize)];

    /// <summary>Where each section's chords part first leaves a chord's root to the bass, in beats (<see cref="RootlessVoicings" />).</summary>
    private static double[] Rootless(CorpusSong song) =>
    [
        ..Chords.RootlessVoicingTest.ChordsNotes(song.Song).Where(x => Chords.RootlessVoicingTest.LeavesRoot(x.Value.State))
            .Select(x => (Span: song.SpanAt(x.Position), x.Position)).Where(x => x.Span is not null).GroupBy(x => x.Span!.Start).Select(x => x.Min(n => n.Position)).Order()
    ];

    /// <summary>
    ///     The appearances under a solo whose bass walks where its section's own bass does not, the walk drawn apart for the
    ///     solo, as the song plays them (<see cref="Figures.SoloWalkOdds" />).
    /// </summary>
    private static SectionSpan[] WalkingSolos(CorpusSong song)
    {
        var figures = Bass.SoloWalkTest.FiguresOf(song);
        var underSolo = Bass.SoloWalkTest.UnderSolo(song);
        var own = song.Trace.Where(x => x.Point == TracePoints.Figures).ToDictionary(x => x.Section, x => (ImmutableDictionary<FigurePlayer, string>)x.Value!);
        return
        [
            ..song.Map.Sections.Where((span, i) => underSolo.Contains(i) && figures[i].GetValueOrDefault(FigurePlayer.Bass) == "walk"
                                                   && own.GetValueOrDefault(span.SectionId)?.GetValueOrDefault(FigurePlayer.Bass) != "walk")
        ];
    }

    /// <summary>The appearances whose texture opens on the riddim, the drums and the bass alone, or plays it throughout (<see cref="Texture.Alones" />).</summary>
    private static SectionSpan[] Riddims(CorpusSong song) =>
        [..song.Map.Sections.Where(x => song.Texture(x) is { Kind: TextureKind.Alone } texture && texture.Alone.SetEquals([TrackRole.Drum, TrackRole.Bass]))];

    /// <summary>The appearances whose drums keep time on the cáscara (<see cref="Figure.Over" />).</summary>
    private static SectionSpan[] Cascaras(CorpusSong song)
    {
        var sections = song.Trace.Where(t => t.Point == TracePoints.Figures && ((ImmutableDictionary<FigurePlayer, string>)t.Value!).GetValueOrDefault(FigurePlayer.Time) is "cascara32" or "cascara23")
            .Select(t => t.Section).ToHashSet();
        return [..song.Map.Sections.Where(x => sections.Contains(x.SectionId))];
    }

    /// <summary>The appearances whose chords play the modal shuttle as named (<see cref="Progressions.Templates" />).</summary>
    private static SectionSpan[] Shuttles(CorpusSong song)
    {
        var sections = song.Trace.Where(t => t.Point == TracePoints.NamedProgression && (string?)t.Value == "modalShuttle").Select(t => t.Section).ToHashSet();
        return [..song.Map.Sections.Where(x => sections.Contains(x.SectionId))];
    }

    /// <summary>Where a song's builds into a drop are first struck on the roll's grid, in beats (<see cref="ArticulationChoice.BuildTo" />).</summary>
    private static double[] Stuttered(CorpusSong song) =>
    [
        ..song.Song.Notes!.Values.SelectMany(x => x).Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Articulation).Value.BuildTo > 0 && x.Value.State.GetStateValue(CompositionStateKinds.Picked) > 0)
            .GroupBy(x => x.Value.State.GetStateValue(CompositionStateKinds.Articulation).Value.BuildTo).Select(x => x.Min(n => n.Position)).Order()
    ];

    /// <summary>Where a song's counter-melody first echoes the melody in each stretch it echoes, in beats (<see cref="LineDoubling.EchoChance" />).</summary>
    private static double[] Echoed(CorpusSong song)
    {
        var echoed = song.Trace.Where(x => x.Point == TracePoints.LineEcho).Select(x => (((int Index, TrackRole, double))x.Value!).Index).ToHashSet();
        if (echoed.Count == 0)
            return [];
        var counter = song.Song.Notes![song.Track(TrackRole.CounterMelody)];
        return
        [
            ..song.Map.Plays.Where(x => echoed.Contains(x.Index) && !x.IsEnding).Select(x => x.Span)
                .Select(span => counter.Where(x => x.IsWithin(span.Start, span.End) && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == (int)TrackRole.Melody + 1).Select(x => (double?)x.Position).FirstOrDefault())
                .OfType<double>().Order()
        ];
    }

    /// <summary>Where a song's sections' cycles closing on the bar start, in beats, in every appearance (<see cref="Polymeter.CloseChance" />).</summary>
    private static double[] Closed(CorpusSong song) =>
    [
        ..song.Map.Plays.Where(x => !x.IsEnding && song.PolymeterPlans.TryGetValue(x.Span.SectionId, out var plan) && plan.Sixteenths % x.Span.Meter.Groups.Sum() == 0)
            .Select(x => x.Span.Start).Order()
    ];

    /// <summary>Where the counter-melody first sings the melody in unison in every appearance it does, in beats (<see cref="LineDoubling.UnisonChance" />).</summary>
    private static double[] Sung(CorpusSong song)
    {
        var sung = song.Trace.Where(x => x.Point == TracePoints.LineDoubling).Select(x => ((int Index, TrackRole Source, TrackRole Target, int Step))x.Value!)
            .Where(x => x is { Source: TrackRole.Melody, Target: TrackRole.CounterMelody, Step: 0 }).Select(x => x.Index).ToHashSet();
        if (sung.Count == 0)
            return [];
        var counter = song.Song.Notes![song.Track(TrackRole.CounterMelody)];
        return
        [
            ..song.Map.Plays.Where(x => sung.Contains(x.Index) && !x.IsEnding).Select(x => x.Span)
                .Select(span => counter.Where(x => x.IsWithin(span.Start, span.End) && x.Value.State.GetStateValue(CompositionStateKinds.Doubled) == (int)TrackRole.Melody + 1).Select(x => (double?)x.Position).FirstOrDefault())
                .OfType<double>().Order()
        ];
    }

    /// <summary>Where a song's deceptive cadences turn to the sixth, in beats, in every appearance of their sections (<see cref="Core.Composition.Progressions.DeceptiveRun" />).</summary>
    private static double[] Deceived(CorpusSong song)
    {
        var deceptive = song.Trace.Where(x => x.Point == TracePoints.DeceptiveCadence && x.Value is not null).ToDictionary(x => x.Section, x => (DeceptiveCadence)x.Value!);
        return [..song.PlayedSpans.Where(x => deceptive.ContainsKey(x.SectionId)).Select(x => x.Start + deceptive[x.SectionId].Pass * x.Meter.PatternDuration).Order()];
    }

    /// <summary>Where a song's suspended chords start, in beats (<see cref="InnerLines.Apply" />).</summary>
    private static double[] Suspended(CorpusSong song) => [..Chords.SuspensionTest.Figures(song.Song).Select(x => x.Steps[0].At)];

    /// <summary>Where a song's sections in a bar of three pulses start, in beats, which its waltz plays in (<see cref="Groove.WaltzPulse" />).</summary>
    private static double[] Waltzed(CorpusSong song) => [..song.Map.Sections.Where(s => Groove.WaltzPulse(s.Meter) is not null).Select(s => s.Start)];

    /// <summary>Where a song's sections in a meter of threes start, in beats, which its lilt plays in (<see cref="Groove.LiltNote" />).</summary>
    private static double[] Lilted(CorpusSong song) =>
        [..song.Map.Sections.Where(s => Groove.LiltNote(s.Meter, song.Swing.Period) is not null).Select(s => s.Start)];

    /// <summary>Where a song's quieter appearances play its melody on a softer sound than its own, in beats.</summary>
    private static double[] Softened(CorpusSong song)
    {
        var energies = song.Trace.Where(x => x.Point == TracePoints.SectionEnergyAgainstSong).ToDictionary(x => x.Section, x => (double)x.Value!);
        var melody = song.Song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Melody).Select(x => ((PitchInstrumentTrack)x.Value).InstrumentCode).ToArray();
        if (melody.Length == 0)
            return [];
        return
        [
            ..song.Trace.Where(x => x.Point == TracePoints.InstrumentOverTime).Select(x => ((int Index, TrackRole Role, int Program, ArticulationMode, int))x.Value!)
                .Where(x => x.Role == TrackRole.Melody && InstrumentTraits.LoudnessOf(x.Program) < InstrumentTraits.LoudnessOf(melody[0]) && energies[song.Map.Sections[x.Index].SectionId] < 0)
                .Select(x => song.Map.Sections[x.Index].Start).Order()
        ];
    }

    /// <summary>The sections that move a drum from its song's role and keep their time on the ride or a crash.</summary>
    private static HashSet<int> Washed(CorpusSong song)
    {
        var moved = SectionsOf(song, TracePoints.DrumRoles, x => ((ImmutableDictionary<int, DrumRole>)x.Value!).Count > 0);
        return SectionsOf(song, TracePoints.Kit, x => moved.Contains(x.Section) && ((SectionKit)x.Value!).Leads.TryGetValue(DrumRole.Time, out var time)
                                                    && (time == DrumDefinitions.Ride || time == DrumDefinitions.Cymbal));
    }

    /// <summary>Where a song's part of a role plays on one of those General MIDI programs, each appearance of such a section, a solo's for the soloist and none else's, in beats.</summary>
    private static double[] Played(CorpusSong song, TrackRole role, params int[] programs)
    {
        var notes = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack track && track.Role == role && programs.Contains(track.InstrumentCode))
            .SelectMany(x => x.Value).Select(x => x.Position).ToArray();
        return [..song.Map.Sections.Where(x => song.IsSolo(x) == (role == TrackRole.Solo) && notes.Any(n => n >= x.Start - 1e-9 && n < x.End - 1e-9)).Select(x => x.Start)];
    }

    /// <summary>The sections the trace finds a point in, of a track or of any.</summary>
    private static HashSet<int> SectionsOf(CorpusSong song, string point, Func<StateTraceEntry, bool>? takes = null) =>
        [..song.Trace.Where(x => x.Point == point && (takes?.Invoke(x) ?? true)).Select(x => x.Section)];

    /// <summary>Where a song first plays a section of those, in beats; none where it plays none.</summary>
    private static double? FirstOf(CorpusSong song, HashSet<int> sections) => song.Map.Sections.FirstOrDefault(x => sections.Contains(x.SectionId))?.Start;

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
        // a contrast heard from its other side, the bar before it
        if (question.Contrast?.Invoke(with) is { } other && Seconds(BarBefore(other)) < from)
            from = Seconds(BarBefore(other));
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
                var song = TestCorpus.OfSongSeed(Base62.ToSeed(written.GetProperty("seed").GetString()!)!.Value, OverridesOf(asked, false));
                var because = $"{asked.Id}, seed {written.GetProperty("seed").GetString()}";
                await Assert.That(asked.At(song)).IsNotNull().Because(because);
                var heard = Measure(asked, song, asked.At(song)!.Value).Heard;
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

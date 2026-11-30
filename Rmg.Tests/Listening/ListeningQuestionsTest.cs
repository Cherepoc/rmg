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
            x => Closed(x) is { Length: > 0 } at ? at[0] : null, Places: Closed, WithPatch: new() { ["polymeter"] = new() { ["closes"] = 100 } }),
        new("jazzmetal-voice-unison", "A Jazz metal melody on the piano sung with it in unison by a wordless voice, note for note in the piano's register, against the voice singing a counter-melody of its own: a tune carried by the voice, or a doubling that blurs the piano?",
            "Whether a genre's counter-melody sings the melody in unison (doubling.unison, Jazz metal 60-70-70: LineDoubling.UnisonChance, a voice on the line's note alone where the piano stacks a chord), here every section its counter-melody plays in against none, every song given a counter-melody and its lines in no octaves; heard worse, Jazz metal's unison lowered or taken out.", "jazzMetal", [],
            new() { ["doubling"] = new() { ["unison"] = 0, ["octaves"] = 0 }, ["parts"] = new() { ["counterMelody"] = 100 } },
            x => Sung(x) is { Length: > 0 } at ? at[0] : null, Places: Sung, Part: "Counter-melody",
            WithPatch: new() { ["doubling"] = new() { ["unison"] = 100, ["octaves"] = 0 }, ["parts"] = new() { ["counterMelody"] = 100 } }),
        new("ballad-suspension", "A Power ballad's held chords suspended, the third lifted to the fourth or lowered to the second and back, its cadence's chord a sus4 falling to the third, against the same chords held plain: a cadence that leans home, or one that dithers?",
            "Whether the seven genres naming it suspend a held chord (harmonyDevices.suspension, Power ballad 20-40-40: InnerLines.Suspend, the cadence's chord sus4 then the third at the plain end, any held chord sus2 then sus4 then the third at the wild), here every section suspending against none; heard worse, the genres' chances lowered or taken out.", "ballad", [],
            new() { ["harmonyDevices"] = new() { ["suspension"] = 0 } },
            x => Suspended(x) is { Length: > 0 } at ? at[0] : null, Places: Suspended, WithPatch: new() { ["harmonyDevices"] = new() { ["suspension"] = 100 } }),
        new("trance-build-kickout", "A Trance build into its drop played without the kick, and the bass with it, the snare's roll and the riser over no low end for its last bars until the drop's downbeat brings both back, against the same build over the kick's four on the floor: a drop that lands harder, or a build that loses its drive?",
            "Whether a dance genre's drop takes the kick out over its build (kickOut.drops, Trance 50-70-80, Psytrance 40-60-70, the other dropping genres as their lines: GrooveTreatment.KickOut over FormLayers.BuildOf, the bass leaving with it, KickOutBass), here every drop's build whose kick plays against none; heard worse, Trance's and Psytrance's chances lowered to their lines'.", "trance", [],
            new() { ["kickOut"] = new() { ["drops"] = 0 } },
            x => BuildsKickedOut(x) is { Length: > 0 } at ? at[0] : null, Places: BuildsKickedOut, Part: "Kick", WithPatch: new() { ["kickOut"] = new() { ["drops"] = 100 } }),
        new("soul-four-to-the-bar", "A Soul section's piano or organ striking its chord on every beat, four to the bar, as a Motown piano pumps under the backbeat, against the chords playing their own rhythm: a pulse that drives the groove, or chords that plod?",
            "Whether the swing and soul genres' chords play four to the bar (figure.chords fourToTheBar, Jazz 10-15-20, Soul and Blues 15-20-25, Country 5-10-10: Figures.All, a chord on every beat of any meter), here as likely as the part's own rhythm in every section against never; heard worse, the genres' weights lowered or taken out.", "soul", [],
            new() { ["figure.chords"] = new() { ["fourToTheBar"] = 0 } },
            x => Figured(x, FigurePlayer.Chords, "fourToTheBar") is { Length: > 0 } at ? at[0] : null, Places: x => Figured(x, FigurePlayer.Chords, "fourToTheBar"), Part: "Chords",
            WithPatch: new() { ["figure.chords"] = new() { ["fourToTheBar"] = 100 } }),
        new("reggae-double-skank", "A Reggae section's chop struck twice, on 2 and 4 and again the 8th after each, the double skank, against the chords playing their own skank: a busier lift under a chorus, or a chop that crowds the one drop?",
            "Whether the reggae genres' chords play the double skank (figure.chords doubleSkank, Reggae 10-20-30, Dub 10-15-20: Figures.All, the likelier the louder the section), here as likely as the part's own rhythm in every section against never; heard worse, the genres' weights lowered or taken out.", "reggae", [],
            new() { ["figure.chords"] = new() { ["doubleSkank"] = 0 } },
            x => Figured(x, FigurePlayer.Chords, "doubleSkank") is { Length: > 0 } at ? at[0] : null, Places: x => Figured(x, FigurePlayer.Chords, "doubleSkank"), Part: "Chords",
            WithPatch: new() { ["figure.chords"] = new() { ["doubleSkank"] = 100 } }),
        new("latin-dembow", "A Latin section's kit playing the dembow, the kick on every beat under the snare's 3+3+2 on the 16th before 2 and 4 and on the 2-and and 4-and, against the kit's own groove: reggaeton's pulse over the band, or a beat that fights the clave?",
            "Whether the Latin, reggae and hip-hop genres' drums play the dembow (figure.ground dembow, Latin and Reggae 0-5-15, Dub 0-5-10, Hip-hop and Trap 5-10-15: Figures.All, drawn by the kick and played by the snare, in a bar of four alone), here as likely as the part's own rhythm in every section against never; heard worse, the genres' weights lowered or taken out.", "latin", [],
            new() { ["figure.ground"] = new() { ["dembow"] = 0 } },
            x => Figured(x, FigurePlayer.Ground, "dembow") is { Length: > 0 } at ? at[0] : null, Places: x => Figured(x, FigurePlayer.Ground, "dembow"), Part: "Acoustic Snare",
            WithPatch: new() { ["figure.ground"] = new() { ["dembow"] = 100 } }),
        new("pop-strum", "A Pop section's chords strummed down, down-up, up-down-up, on 1, 2, the 2-and, the 3-and, 4 and the 4-and, against the chords playing their own rhythm: a strummed guitar's lift, or a pattern that sounds canned?",
            "Whether the songwriter genres' chords strum (figure.chords strum, Pop 10-20-25, Power ballad 10-15-20, Folk 20-30-30, Country 10-20-20, Lyrical guitar 5-10-15: Figures.All, loose as a strummer varies it, in a bar of four alone), here as likely as the part's own rhythm in every section against never; heard worse, the genres' weights lowered or taken out.", "pop", [],
            new() { ["figure.chords"] = new() { ["strum"] = 0 } },
            x => Figured(x, FigurePlayer.Chords, "strum") is { Length: > 0 } at ? at[0] : null, Places: x => Figured(x, FigurePlayer.Chords, "strum"), Part: "Chords",
            WithPatch: new() { ["figure.chords"] = new() { ["strum"] = 100 } }),
        new("medieval-drone", "A Medieval song with no bass, its pad holding the home's root and fifth under a whole section as a hurdy-gurdy's or a bagpipe's drone while the chords move over it, against the pad holding the chords: the drone the genre promises, or a fifth that muddies the changes?",
            "Whether a song with no bass holds its sections' pedals in the pad, an open fifth on the pedal's note at the bottom of its range (SectionPedals.Holders, the genres' pedals as they are: harmonyDevices.pedal and sectionPedal, Medieval's drones 60 of 100 places, Dungeon synth's 100), here every section droning against none, every song given a pad and no bass; heard worse, the pad left to its chords, the pedal the bass's alone.", "medieval", [],
            new() { ["harmonyDevices"] = new() { ["pedal"] = 0 }, ["parts"] = new() { ["bass"] = 0, ["pad"] = 100 } },
            x => PadPedals(x) is { Length: > 0 } at ? at[0] : null, Places: PadPedals, Part: "Pad",
            WithPatch: new() { ["harmonyDevices"] = new() { ["pedal"] = 100 }, ["sectionPedal"] = new() { ["home"] = 0, ["dominant"] = 0, ["drone"] = 100 }, ["parts"] = new() { ["bass"] = 0, ["pad"] = 100 } }),
        new("chamber-six-four", "A Chamber phrase's last bar of V opening on the home chord over the V's bass, the cadential six-four, the upper parts falling onto V's chord over the note the bass holds before home, against the bar on V alone: a cadence that arrives, or a bar that stalls?",
            "Whether the concert and ballad genres' cadences open on the six-four (cadentialSixFour.sections, Chamber 60-50-30, Orchestral 50-45-30, Cinematic piano 40-40-30, Symphonic 40-35-25, Power ballad 20-20-15, Soul 10-15-10: Progressions.SixFour, a pattern's last V a bar long or longer halved, the home chord's shape first, the bass holding the V's root under both halves, SectionPedals), here every such cadence against none; heard worse, the genres' chances lowered or taken out.", "chamber", [],
            new() { ["cadentialSixFour"] = new() { ["sections"] = 0 } },
            x => SixFours(x) is { Length: > 0 } at ? at[0] : null, Places: SixFours, Part: "Chords", WithPatch: new() { ["cadentialSixFour"] = new() { ["sections"] = 100 } }),
        new("country-walkup", "A Country bass walking up or down the scale on the bar's last beats into the next chord's root a third or a fourth away, G–A–B into C, against the bass leading in by one note or none: the walk-up that ties the changes together, or a run that crowds the tune?",
            "Whether Country's and Bluegrass's basses walk into their chords within a section (bassApproach.walk, Country 60-50-40, Bluegrass 70-60-45, chromaticWalk 0-10-25 each: LineFills.WalkUps, on the bar's pulses, where the bass lands on the root a third or a fourth from its note before, some 3% and 5% of their changes), here every approach a walk where it can against none; heard worse, the walk taken out or made rarer.", "country", [],
            new() { ["bassApproach"] = new() { ["walk"] = 0, ["chromaticWalk"] = 0 } },
            x => WalkUps(x) is { Length: > 0 } at ? at[0] : null, Places: WalkUps, Part: "Bass",
            WithPatch: new() { ["bassApproach"] = new() { ["scaleStep"] = 0, ["halfStepBelow"] = 0, ["halfStepAbove"] = 0, ["fifth"] = 0, ["anticipation"] = 0, ["walk"] = 100, ["chromaticWalk"] = 0 } }),
        new("jazz-backgrounds", "A Jazz solo's second chorus with the counter-melody coming in behind it, softly, holding the chords' thirds and sevenths or playing its own line, against the soloist over the rhythm section alone: a band lifting its soloist, or a part crowding it?",
            "Whether Jazz, Soul and Ska back a solo's later passes (solos.backgrounds, 20-40-50 each, the songs' own 0-10-20: Solos.Backgrounds, the riff or the counter-melody resting through the solo's first pass and coming in after it, its guide tones held at the plain end and its own line at the wild, quieter; some 12% of Jazz's later passes), here every solo of two passes or more against none; heard worse, the genres' chances lowered or taken out.", "jazz", [],
            new() { ["solos"] = new() { ["backgrounds"] = 0 } },
            x => Backgrounds(x) is { Length: > 0 } at ? at[0] : null, Places: Backgrounds, Part: "Counter-melody",
            WithPatch: new() { ["solos"] = new() { ["backgrounds"] = 100 } }),
        new("ballad-octave", "A Power ballad's last chorus sung an octave up, every note of its tune over where the earlier choruses sat, against the last chorus where they sat: the climax the song builds to, or a tune pushed too high?",
            "Whether the ballad and pop genres take the song's last louder return, its last chorus most often, up the octave (louderForms.melody, Power ballad 40-50-60, Pop and Soul and Symphonic metal 20-30-40, Country and Synthwave 15-25-35, Rock 10-20-30, the songs' own none: OctaveUp, the melody raised whole where it has room within a fifth over its part's range and its instrument's top, its unison copies with it), here every song's raised where it has room against none; heard worse, the genres' chances lowered or taken out.", "ballad", [],
            new() { ["louderForms"] = new() { ["melody"] = 0 } },
            x => OctavesUp(x) is { Length: > 0 } at ? at[0] : null, Places: OctavesUp, Part: "Melody",
            WithPatch: new() { ["louderForms"] = new() { ["melody"] = 100 } }),
        new("orchestral-pizzicato", "An Orchestral quieter section with its strings plucked, the string chords broken pizzicato and let ring and the contrabass plucked, against the same section bowed: an orchestra lightening its verse, or the strings gone thin?",
            "Whether the orchestral genres pluck their quieter sections (louderForms.pizzicato, Orchestral, Cinematic piano and Chamber 20-40-50, the songs' own none: SectionFormKind.Plucked, the chords' string ensembles on the pizzicato strings breaking the chords in 8ths or slower and let ring, a cello bass on them and a contrabass on the acoustic bass, the pad bowed on; some 27% of Orchestral's quieter sections), here every quieter section with strings to pluck against none; heard worse, the genres' chances lowered or taken out.", "orchestral", [],
            new() { ["louderForms"] = new() { ["pizzicato"] = 0 } },
            x => Pizzicati(x) is { Length: > 0 } at ? at[0] : null, Places: Pizzicati, Part: "Chords",
            WithPatch: new() { ["louderForms"] = new() { ["pizzicato"] = 100 } }),
        new("trap-triplet-flow", "A Trap melody's bar sung in triplets, three notes to a beat running against the straight hi-hats, a phrase's second or fourth bar most often, against the same bar in the melody's straight rhythm: the rapper's flow that rides the beat, or a bar that stumbles?",
            "Whether the rap genres sing a bar of a section's melody in triplets (sung.triplets, Trap 20-35-50, Hip-hop 10-20-30, the songs' own none: MelodyLayers.Triplets, one bar of the pattern a phrase's second or fourth by preference, a cycle of a beat and a third down to its thirds and fuller than the melody's other bars, in 4/4 and bars as long as whole cycles of it; 35% of Trap's sections and 24% of Hip-hop's), here every section's against none; heard worse, the genres' chances lowered or taken out.", "trap", [],
            new() { ["sung"] = new() { ["triplets"] = 0 } },
            x => TripletBars(x) is { Length: > 0 } at ? at[0] : null, Places: TripletBars, Part: "Melody",
            WithPatch: new() { ["sung"] = new() { ["triplets"] = 100 } }),
        new("techno-gate-course", "A long Techno section whose looping riff, bass and arpeggio open their gate a step each phrase, clipped blips at its start lengthening to full notes by its end, against the same section at the parts' own note lengths throughout: the loop evolving as a producer turns its decay, or a figure that only gets mushier?",
            "Whether a section's course is heard through its first reader, the loop's gate (course, Techno: flat 100-60-40, rising 0-30-40, falling 0-10-20, risingFalling 0-15-25, the songs' own flat: SectionCourses.Gate, the riff's, its twin's, the bass's and a broken chord part's notes a quarter of the way to their next at the course's lowest to the whole at its highest, a step each phrase, open in a drop's build; half of Techno's sections of two phrases or more, the bass and a broken chord part heard the most, a riff of 16ths little, as no note is cut below a 32nd), here every section rising against none; heard worse, the course taken out and its second reader, the feel (#288), not built; heard better, the feel built on it.", "techno", [],
            new() { ["course"] = new() { ["flat"] = 100, ["rising"] = 0, ["falling"] = 0, ["risingFalling"] = 0 } },
            x => Coursed(x) is { Length: > 0 } at ? at[0].Start : null, In: (x, span) => Coursed(x).Contains(span), Part: "Bass",
            WithPatch: new() { ["course"] = new() { ["flat"] = 0, ["rising"] = 100, ["falling"] = 0, ["risingFalling"] = 0 } })
    ];

    /// <summary>A song's sections' own appearances on a course, of two phrases or more, whose looping parts play gated by it, in the song's order (<see cref="SectionCourses.Gate" />).</summary>
    private static SectionSpan[] Coursed(CorpusSong song)
    {
        var coursed = song.Trace.Where(x => x.Point == TracePoints.Course && (SectionCourse)x.Value! != SectionCourse.Flat).Select(x => x.Section).ToHashSet();
        return [..song.Map.Plays.Where(x => x is { IsOwn: true, IsEnding: false } && coursed.Contains(x.Span.SectionId) && x.Span.Phrases.Count() >= 2).Select(x => x.Span)];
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

    /// <summary>Where a song's strings are plucked, each plucked section's appearance's start, in beats (<see cref="SectionFormKind.Plucked" />).</summary>
    private static double[] Pizzicati(CorpusSong song) =>
    [
        ..song.Trace.Where(x => x.Point == TracePoints.SectionForm && (SectionFormKind)x.Value! == SectionFormKind.Plucked).Select(x => x.Section)
            .SelectMany(id => song.Map.Sections.Where(x => x.SectionId == id)).Select(x => x.Start).Order()
    ];

    /// <summary>Where a song's melody goes up the octave, each raised appearance's start, in beats (<see cref="OctaveUp" />).</summary>
    private static double[] OctavesUp(CorpusSong song) =>
        [..song.Trace.Where(x => x.Point == TracePoints.OctaveUp).Select(x => ((int Index, bool Raised))x.Value!).Where(x => x.Raised).Select(x => song.Map.Sections[x.Index].Start).Order()];

    /// <summary>Where a song's counter-melody comes in behind a solo, its later passes' first, in beats (<see cref="Core.Composition.Solos.Backgrounds" />).</summary>
    private static double[] Backgrounds(CorpusSong song) =>
    [
        ..song.Trace.Where(x => x.Point == TracePoints.SoloBackground).Select(x => ((int Index, TrackRole Part, SoloBackground Kind))x.Value!)
            .Where(x => x.Part == TrackRole.CounterMelody).Select(x => song.Map.Sections[x.Index]).Select(x => x.Start + x.Meter.PatternDuration).Order()
    ];

    /// <summary>Where a song's bass walks up or down into a chord within a section, its walk's first note, in beats (<see cref="LineFills.WalkUps" />).</summary>
    private static double[] WalkUps(CorpusSong song) =>
        [..song.Trace.Where(x => x.Point == TracePoints.WalkUp).Select(x => ((double Line, double[] Positions))x.Value!).Select(x => x.Positions[0]).Order()];

    /// <summary>Where a song's cadential six-fours start, in beats, at every pass of their sections' patterns (<see cref="Core.Composition.Progressions.SixFour" />).</summary>
    private static double[] SixFours(CorpusSong song)
    {
        var sixFours = song.Trace.Where(x => x.Point == TracePoints.CadentialSixFour && x.Value is not null).ToDictionary(x => x.Section, x => (CadentialSixFour)x.Value!);
        return [..song.PlayedSpans.Where(x => sixFours.ContainsKey(x.SectionId)).SelectMany(x => sixFours[x.SectionId].In(x)).Select(x => x.Start).Order()];
    }

    /// <summary>Where the pad first holds a pedal in every section's appearance it holds one in, in beats (<see cref="SectionPedals" />).</summary>
    private static double[] PadPedals(CorpusSong song) =>
        song.Song.Notes!.GetValueOrDefault(song.Track(TrackRole.Pad)) is { } pad
            ?
            [
                ..song.Map.Plays.Where(x => !x.IsEnding).Select(x => x.Span)
                    .Select(span => pad.Where(x => x.IsWithin(span.Start, span.End) && x.Value.State.GetStateValue(CompositionStateKinds.Pedal) > 0).Select(x => (double?)x.Position).FirstOrDefault())
                    .OfType<double>().Order()
            ]
            : [];

    /// <summary>Where a song's sections whose player plays a figure start, in beats, in every appearance (<see cref="TracePoints.Figures" />).</summary>
    private static double[] Figured(CorpusSong song, FigurePlayer player, string figure)
    {
        var sections = song.Trace.Where(x => x.Point == TracePoints.Figures && ((ImmutableDictionary<FigurePlayer, string>)x.Value!).GetValueOrDefault(player) == figure).Select(x => x.Section).ToHashSet();
        return [..song.PlayedSpans.Where(x => sections.Contains(x.SectionId)).Select(x => x.Start).Distinct().Order()];
    }

    /// <summary>Where a song's builds into a drop the kick goes out for start, in beats (<see cref="TracePoints.KickOuts" />).</summary>
    private static double[] BuildsKickedOut(CorpusSong song)
    {
        var drops = song.Trace.Where(x => x.Point is TracePoints.Drop or TracePoints.FilteredDrop).Select(x => (double)x.Value!).ToArray();
        return [..((ImmutableArray<(double From, double To)>)song.Trace.Single(x => x.Point == TracePoints.KickOuts).Value!).Where(x => drops.Any(d => Math.Abs(d - x.To) < 1e-6)).Select(x => x.From).Order()];
    }

    /// <summary>The round asked, the queue's first ten, which <c>Client/listening.json</c> holds.</summary>
    private static Question[] Round => [..Queue.Take(RoundSize)];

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

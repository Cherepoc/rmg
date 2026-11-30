using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;

namespace Rmg.Tests.Genres;

/// <summary>
///     How often every preset plays each of the engine's devices, beside the songs with no genre: its harmony's colours, its
///     form's devices and its parts' expression, and the song as a whole, its solos against its sung sections, its parts'
///     instruments and its melody's notes, so that a genre playing a device its style does not use shows; a value
///     marked * the preset inherits, its choice unnamed, the songs' own. The ghost notes are measured by a ghosting bar's,
///     the groove's hold by the sections whose backbeat keeps the cycle and the phase its role gives it in every bar, at
///     the section's time feel, which a genre whose backbeat lies elsewhere by design reads low however it holds, and the
///     drum pieces by how many a song draws and a few of those the genres weigh apart.
/// </summary>
public sealed class GenreDevicesReportTest
{
    private const int Count = 32;

    /// <summary>A song's share of each device, by its name.</summary>
    internal static Dictionary<string, double> Measure(CorpusSong song)
    {
        double Sections(string point, Func<object?, bool> plays) =>
            song.Trace.Where(x => x.Point == point).Select(x => plays(x.Value) ? 1.0 : 0).DefaultIfEmpty(double.NaN).Average();
        // a section's own harmony, as it plays: a looping section plays the first section's, whatever it drew
        var looping = song.Trace.Where(x => x.Point == TracePoints.Loop && (bool)x.Value!).Select(x => x.Section).ToHashSet();
        double Harmony(string point, Func<object?, bool> plays) =>
            song.Trace.Where(x => x.Point == point && !looping.Contains(x.Section)).Select(x => plays(x.Value) ? 1.0 : 0).DefaultIfEmpty(double.NaN).Average();
        // and a progression as it plays, which a vamp or planing replaces after its turnaround and passing chords are drawn
        var replaced = song.Trace.Where(x => x.Point == TracePoints.Vamp && (bool)x.Value! || x.Point == TracePoints.Planing && x.Value is not null).Select(x => x.Section).ToHashSet();
        double Progression(string point, Func<object?, bool> plays) =>
            song.Trace.Where(x => x.Point == point && !looping.Contains(x.Section) && !replaced.Contains(x.Section)).Select(x => plays(x.Value) ? 1.0 : 0).DefaultIfEmpty(double.NaN).Average();
        var scales = song.Trace.Where(x => x.Point == TracePoints.ChordScales).SelectMany(x => (ImmutableArray<ChordScale>)x.Value!).ToArray();
        double Chords(ChordScaleKind kind) => scales.Length > 0 ? scales.Count(x => x.Kind == kind) / (double)scales.Length : double.NaN;
        var chordNotes = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Chords))?.ToArray() ?? [];
        var chords = chordNotes.Where(x => x.Value.Pitches.Length >= 3).ToArray();
        var lines = new[] { song.Track(TrackRole.Melody), song.Track(TrackRole.CounterMelody), song.Track(TrackRole.Riff), song.Track(TrackRole.Solo) }
            .SelectMany(x => song.Song.Notes!.GetValueOrDefault(x) ?? EventTimeline.Create<RealizedNote>(0, [])).ToArray();
        double Lines(Func<RealizedNote, bool> plays) => lines.Length > 0 ? lines.Count(x => plays(x.Value)) / (double)lines.Length : double.NaN;
        // the line parts' notes as they are placed, those leaning on a tension and those landing on one
        var devices = song.Trace.Where(x => x.Point == TracePoints.LineDevices).Select(x => ((int Leans, int Tense, int Notes))x.Value!).ToArray();
        double Placed(Func<(int Leans, int Tense, int Notes), int> plays) => devices.Sum(x => x.Notes) is var all and > 0 ? devices.Sum(plays) / (double)all : double.NaN;
        var bassNotes = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Bass))?.ToArray() ?? [];
        var padNotes = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Pad))?.ToArray() ?? [];
        var lifts = song.Trace.Count(x => x.Point == TracePoints.LiftCue);
        var sections = song.Song.Map!.Sections.ToArray();
        var polymeters = (System.Collections.IDictionary)song.Trace.Single(x => x.Point == TracePoints.Polymeter).Value!;
        var tempos = (ImmutableArray<double>)song.Trace.Single(x => x.Point == TracePoints.SectionTempo).Value!;
        var meter = (Meter)song.Trace.Single(x => x.Point == TracePoints.Meter).Value!;
        // the song as a whole: its parts' instruments, the melody's, and the melody's notes a bar where it plays and no solo does
        int? Program(TrackRole role) => song.Song.TrackDefinitions.Values.FirstOrDefault(x => x.Role == role) is PitchInstrumentTrack p ? p.InstrumentCode : null;
        var programs = song.Song.TrackDefinitions.Values.OfType<PitchInstrumentTrack>().Where(x => song.Song.Notes!.GetValueOrDefault(song.Track(x.Role))?.Count > 0).Select(x => x.InstrumentCode).ToArray();
        var pitchedSolos = song.Solos.Values.Where(x => !x.IsDrumSolo).ToArray();
        var melodyNotes = song.Song.Notes!.GetValueOrDefault(song.Track(TrackRole.Melody));
        var sung = sections.Select((span, i) => (span, i)).Where(x => !song.Solos.ContainsKey(x.i))
            .Select(x => (melodyNotes?.Count(n => n.IsWithin(x.span.Start, x.span.End)) ?? 0) / (x.span.Duration / x.span.Meter.BarDuration)).Where(x => x > 0).ToArray();
        var form = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
        // a verse over the intro's riff, which loops the intro's lines as the riff section's device, not the loop's: in a song on
        // a riff section alone, its intro played again, a loop of an intro that plays once the loop's
        var intro = form.Roles.Where(x => x.Value == SectionRole.Intro).Select(x => (int?)x.Key).SingleOrDefault();
        var onRiff = intro is { } riffId && form.SectionIds.Count(x => x == riffId) > 1;
        var overRiff = song.Trace.Where(x => onRiff && x.Point == TracePoints.LinesFrom && (int)x.Value! == intro && form.Roles.GetValueOrDefault(x.Section) == SectionRole.Verse).Select(x => x.Section).ToHashSet();
        var verseCount = form.Roles.Count(x => x.Value == SectionRole.Verse);
        // the drums' notes by the sound struck, of those a sound's family plays
        var drumNotes = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PercussionInstrumentTrack).SelectMany(x => x.Value).Select(x => x.Value.Pitches[0]).ToArray();
        double Struck(int[] family, int sound) => drumNotes.Count(family.Contains) is var all and > 0 ? drumNotes.Count(x => x == sound) / (double)all : double.NaN;
        // the line notes that vibrate, and those bent
        var vibrating = lines.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Vibrato) > 0 || x.Value.State.GetStateValue(CompositionStateKinds.WideVibrato) != 0).ToArray();
        var bent = lines.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Bend) is > 0 and var kind && kind != (int)BendKind.Slide).ToArray();
        var echoed = song.Song.Notes!.Values.SelectMany(x => x).Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Echo) > 0).ToArray();
        var pans = (ImmutableDictionary<int, double>)song.Trace.Single(x => x.Point == TracePoints.Panning).Value!;
        // as heard, through the render's curve, in MIDI steps, as the idioms report measures them
        var drumVelocities = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PercussionInstrumentTrack).SelectMany(x => x.Value).Select(x => 127 * Render.GetMidiVelocity(x.Value)).ToArray();
        // the riff's restarts within a section, where its pattern starts again, and those it turns round into
        var restarts = song.Song.Map!.Plays.Where(x => !x.IsEnding && !polymeters.Contains(x.Span.SectionId)).Sum(x => Math.Max(0, (int)Math.Round(x.Span.Duration / x.Span.Meter.PatternDuration) - 1));
        var drumSolos = song.Trace.Where(x => x.Point == TracePoints.DrumSolo).Select(x => (DrumSolo)x.Value!).ToArray();
        var feet = song.Trace.Where(x => x.Point == TracePoints.DrumSoloFeet).Select(x => (((int, SoloFeet Feet))x.Value!).Feet).ToArray();
        double Feet(SoloFeet pattern) => feet.Length > 0 ? feet.Average(x => x == pattern ? 1.0 : 0) : double.NaN;
        var soloists = song.Trace.Where(x => x.Point == TracePoints.Soloist).Select(x => (((TrackRole, Soloist Soloist))x.Value!).Soloist).ToArray();
        double Soloists(Func<Soloist, bool> plays) => soloists.Length > 0 ? soloists.Average(x => plays(x) ? 1.0 : 0) : double.NaN;
        // a piano's chords held a beat or longer, which its part rolls or strikes together
        var held = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack).SelectMany(x => x.Value.Where(n =>
            n.Value.Pitches.Length >= 3 && n.Value.Duration >= 1 - 1e-9
            && InstrumentsOverTime.ProgramOf(n.Value.State, ((PitchInstrumentTrack)song.Song.TrackDefinitions[x.Key]).InstrumentCode) is >= 0 and <= 7)).ToArray();
        // the appearances a part tremolo-picks in, and builds out of, and the steps it picks at
        var tremolos = song.Trace.Where(x => x.Point == TracePoints.Tremolo).Select(x => ((int Appearance, double Step))x.Value!).ToArray();
        var appearances = song.Song.Map!.Plays.Count(x => !x.IsEnding);
        // the snare's notes, those a flam or a drag plays before
        var snareNotes = DrumGroups.SnareHeads.SelectMany(x => song.Song.Notes!.GetValueOrDefault(x) ?? EventTimeline.Create<RealizedNote>(0, [])).ToArray();
        var kits = song.Trace.Where(x => x.Point == TracePoints.Kit).Select(x => (SectionKit)x.Value!).ToArray();
        var riffNotes = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Riff));
        var guitars = new[] { TrackRole.Riff, TrackRole.Rhythm }.SelectMany(x => song.Song.Notes!.GetValueOrDefault(song.Track(x)) ?? EventTimeline.Create<RealizedNote>(0, [])).ToArray();
        // the melody's sections by their bars' patterns, each section's scheme once
        var melodySchemes = song.Trace.Where(x => x.Point == TracePoints.BarPattern && x.Track == song.Track(TrackRole.Melody)).GroupBy(x => x.Section)
            .Select(x => (PhraseScheme)x.First().Value!).Where(x => x.Letters.Distinct().Count() > 1).ToArray();
        var hatRolls = song.Trace.Where(x => x.Point == TracePoints.HatRolls).SelectMany(x => (ImmutableArray<(double From, double To, int Rate)>)x.Value!).ToArray();
        var filled = song.Trace.Count(x => x.Point == TracePoints.FillDecision && ((FillDecision)x.Value!).Span > 0);
        var several = song.Solos.Values.Where(x => x.Soloists.Length > 1).ToArray();
        var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
        // a note's state as the realizer reads it, its chord's shape its track's
        StateMap Heard(int track, TimelineItem<RealizedNote> note) => song.HeardAt(track, note.Position) ?? note.Value.State;
        int[] Classes(int track, TimelineItem<RealizedNote> note) => [..Realizer.GetChordNotes(Heard(track, note)).Classes];
        // the broken chords' notes, by the colour their figure lays on them, and the sections each part breaks its chords in
        var broken = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack).SelectMany(x => x.Value)
            .Where(x => (ArpeggioPattern)x.Value.State.GetStateValue(CompositionStateKinds.Arpeggio).Value is not (ArpeggioPattern.None or ArpeggioPattern.Roll)).ToArray();
        double Broken(Func<RealizedNote, bool> plays) => broken.Length > 0 ? broken.Count(x => plays(x.Value)) / (double)broken.Length : double.NaN;
        static ChordColour ColourOf(RealizedNote note) => (ChordColour)note.State.GetStateValue(CompositionStateKinds.Colour).Value;
        static PartArticulation Articulates(RealizedNote note) => note.State.GetStateValue(CompositionStateKinds.Articulation).Value.Articulates;
        var arpeggiated = song.Trace.Where(x => x.Point == TracePoints.Arpeggio && (ArpeggioPattern)x.Value! is not (ArpeggioPattern.None or ArpeggioPattern.Roll)).Select(x => (x.Track, x.Section)).ToHashSet();
        var pulsed = song.Trace.Where(x => x.Point == TracePoints.BrokenPulse).Select(x => (x.Track, x.Section)).ToHashSet();
        // the key changes by the device leading into them
        var keyChanges = ((ImmutableArray<KeyChange>)song.Trace.Single(x => x.Point == TracePoints.KeyChange).Value!).Length;
        var preparations = ((ImmutableArray<(double Change, ImmutableArray<double> Chords, KeyChange.Device Device)>)song.Trace.Single(x => x.Point == TracePoints.KeyPreparation).Value!)
            .Select(x => x.Device).ToArray();
        double Prepared(KeyChange.Device device) => keyChanges > 0 ? preparations.Count(x => x == device) / (double)keyChanges : double.NaN;
        // a calm section's leads on a driven guitar, the melody's and the counter-melody's, by whether they turned clean there
        var calmIds = song.Trace.Where(x => x.Point == TracePoints.SectionForm && (SectionFormKind)x.Value! == SectionFormKind.Calm).Select(x => x.Section).ToHashSet();
        var drivenLeads = song.Song.TrackDefinitions.Where(x => x.Value is PitchInstrumentTrack { Role: TrackRole.Melody or TrackRole.CounterMelody } part
                                                                && InstrumentTraits.Has(part.InstrumentCode, InstrumentTrait.Driven) && song.Song.Notes!.ContainsKey(x.Key)).ToArray();
        var calmLeads = sections.Where(x => calmIds.Contains(x.SectionId)).SelectMany(span => drivenLeads
                .Select(x => song.Song.Notes![x.Key].Where(n => span.IsWithin(n.Position) && n.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0)
                    .Select(n => InstrumentsOverTime.ProgramOf(n.Value.State, ((PitchInstrumentTrack)x.Value).InstrumentCode)).ToArray()))
            .Where(x => x.Length > 0).ToArray();
        var hooked = song.Trace.Where(x => x.Point == TracePoints.MelodyHook && (bool)x.Value!).Select(x => x.Section).ToHashSet();
        var echoGaps = song.Trace.Where(x => x.Point == TracePoints.EchoGaps).Select(x => ((double Weighed, double Leaned))x.Value!).ToArray();
        var variants = song.Trace.Where(x => x.Point == TracePoints.InstrumentOverTime).Select(x => ((int, TrackRole, int, ArticulationMode Mode, int))x.Value!).ToArray();
        // a pitched solo's notes on a change of chord, by whether they land on its chord
        var chordChanges = song.ChordChanges;
        var onChanges = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack)
            .SelectMany(x => x.Value.Where(n => n.Value.State.GetStateValue(CompositionStateKinds.LineSolo) == 1 && n.Value.Pitches.Length == 1
                                                && chordChanges.Any(c => Math.Abs(c - n.Position) < 1e-6)).Select(n => (Track: x.Key, Note: n))).ToArray();
        // a song's sections by their roles' lengths, a chorus shorter than its verse
        var lengths = song.Trace.Where(x => x.Point == TracePoints.SectionLength).GroupBy(x => x.Section).ToDictionary(x => x.Key, x => (int)x.First().Value!);
        int? Shortest(SectionRole role) => form.Roles.Where(x => x.Value == role && lengths.ContainsKey(x.Key)).Select(x => (int?)lengths[x.Key]).Min();
        var band = song.Trace.Single(x => x.Point == TracePoints.TempoBand).Value as TempoBand?;
        var rests = song.Trace.Where(x => x.Point == TracePoints.Arrangement).Select(x => (ImmutableHashSet<TrackRole>)x.Value!).ToArray();
        double Resting(TrackRole part) => rests.Length > 0 ? rests.Average(x => x.Contains(part) ? 1.0 : 0) : double.NaN;
        var schemes = song.Trace.Where(x => x.Point == TracePoints.PhraseScheme).Select(x => (PhraseScheme)x.Value!).ToArray();
        var opening = song.Trace.Single(x => x.Point == TracePoints.OpeningAlone).Value as TrackRole?;
        double Lowest(TrackRole role) => song.Song.Notes!.GetValueOrDefault(song.Track(role)) is { Count: > 0 } played ? played.Average(x => x.Value.Pitches.Min()) : double.NaN;
        // the bass by its notes at the song's changes of chord and the one before each (CorpusSong.BassAtChanges)
        var bassChanges = song.BassAtChanges;
        var ledChanges = bassChanges.Where(x => x.Before is not null).ToArray();
        // the song's effects, a strong one's share of the songs playing one, and an effect as the song's notes play it
        var effects = (SongEffects)song.Trace.Single(x => x.Point == TracePoints.SongEffects).Value!;
        var expression = (SongExpression)song.Trace.Single(x => x.Point == TracePoints.SongExpression).Value!;
        double Strong(StrongEffect effect) => effects.Strong == StrongEffect.None ? double.NaN : effects.Strong == effect ? 1 : 0;
        // the pitched soloists, whose patterns a drummer's solo plays none of
        var pitchedSoloists = song.Soloists.Where(x => x.Key != TrackRole.Drum).Select(x => x.Value).ToArray();
        double Pitched(Func<Soloist, bool> plays) => pitchedSoloists.Length > 0 ? pitchedSoloists.Average(x => plays(x) ? 1.0 : 0) : double.NaN;
        // every section's feel, a section's traced only where it changes the song's
        var songFeel = (int)song.Trace.Single(x => x.Point == TracePoints.Feel && x.Track == StateTrace.SongTrack).Value!;
        var feels = song.Trace.Where(x => x.Point == TracePoints.Feel && x.Track == SectionGenerator.SectionTrace).GroupBy(x => x.Section).ToDictionary(x => x.Key, x => (int)x.First().Value!);
        // the drums marking the form, their sections where they play, and the backbeat's offset from the beat as heard, in
        // milliseconds, its notes off the beat, a fill's on the kick's time and stop time's on it left out
        var drumHits = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PercussionInstrumentTrack).SelectMany(x => x.Value).ToArray();
        var marked = ((System.Collections.ICollection)song.Trace.Single(x => x.Point == TracePoints.DrumMarks).Value!).Count > 0
            ? sections.Where(span => drumHits.Any(n => span.IsWithin(n.Position))).ToArray()
            : [];
        var backbeat = song.Song.TrackDefinitions.Where(x => x.Value is PercussionInstrumentTrack d && DrumRoles.Of(d.StateMap) == DrumRole.Backbeat && song.Song.Notes!.ContainsKey(x.Key))
            .SelectMany(x => song.Song.Notes![x.Key]).Select(n => 1000 * n.Value.State.GetStateValue(CompositionStateKinds.TimingOffset)
                                                                  / Meter.BeatsPerSecond(common.GetEffectiveStateMapAt(n.Position).GetStateValue(StateKinds.Tempo))).ToArray();
        // the ghosting bars and the ghosts they play (Ghosts)
        var ghosting = song.Trace.SingleOrDefault(x => x.Point == TracePoints.GhostNotes)?.Value is { } ghosted ? ((int Bars, int Notes))ghosted : (Bars: 0, Notes: 0);
        // every section's bars as it first plays them, the backbeat's drum by its rhythm settings: holding its groove where
        // every bar not in a tuplet plays its cycle and its phase as given, at the section's time feel (BackbeatReportTest)
        var timeFeels = song.Trace.Where(x => x.Point == TracePoints.TimeFeel).GroupBy(x => x.Section).ToDictionary(x => x.Key, x => (int)x.First().Value!);
        var backbeatPart = DrumRoles.Parts[DrumRole.Backbeat];
        var holding = song.Trace.Where(x => x.Point == TracePoints.BarPattern && song.Song.TrackDefinitions[x.Track] is PercussionInstrumentTrack drum && song.Song.Notes!.ContainsKey(x.Track)
                                         && (((ImmutableDictionary<int, DrumRole>?)song.Trace.FirstOrDefault(e => e.Point == TracePoints.DrumRoles && e.Section == x.Section)?.Value)
                                             ?.TryGetValue(x.Track, out var moved) == true ? moved : DrumRoles.Of(drum.StateMap)) == DrumRole.Backbeat
                                         && Feels.Of(x.StateMap) == 0)
            .GroupBy(x => x.Section)
            .Select(x => x.All(bar => bar.StateMap.GetStateValue(CompositionStateKinds.Rhythm.Period.Power) + bar.StateMap.GetStateValue(CompositionStateKinds.TimeStep)
                                      == backbeatPart.PeriodPower + timeFeels.GetValueOrDefault(x.Key)
                                      && bar.StateMap.GetStateValue(CompositionStateKinds.Rhythm.Phase.Rank) == backbeatPart.PhaseRank)
                ? 1.0
                : 0)
            .ToArray();
        var pieces = song.Song.Draws!.DrumPieces;
        var melodySpans = sections.Select(span => melodyNotes?.Where(n => span.IsWithin(n.Position)).Select(n => n.Value.Pitches[0]).ToArray() ?? []).Where(x => x.Length > 1).ToArray();
        return new Dictionary<string, double>
        {
            ["chords applied dominants"] = Chords(ChordScaleKind.Applied),
            ["chords borrowed"] = Chords(ChordScaleKind.Borrowed),
            ["chords in a scale of their own"] = Chords(ChordScaleKind.Own),
            ["chords of four notes or more"] = chords.Length > 0 ? chords.Count(x => x.Value.Pitches.Select(p => p % 12).Distinct().Count() >= 4) / (double)chords.Length : double.NaN,
            ["chords parts arpeggiated"] = Sections(TracePoints.Arpeggio, x => (ArpeggioPattern)x! != ArpeggioPattern.None),
            ["sections with a passing chord"] = Progression(TracePoints.HarmonicRhythm, x => ((HarmonicRhythm)x!).Passing.Length > 0),
            ["sections turned around"] = Progression(TracePoints.Turnaround, x => (((bool, bool Changes))x!).Changes),
            ["sections planing"] = Harmony(TracePoints.Planing, x => x is not null),
            ["sections with an inner line"] = sections.Length > 0
                ? sections.Average(span => chordNotes.Any(n => span.IsWithin(n.Position) && n.Value.State.GetStateValue(CompositionStateKinds.InnerLine) > 0) ? 1.0 : 0)
                : double.NaN,
            ["sections suspending a chord"] = sections.Length > 0
                ? sections.Average(span => chordNotes.Any(n => span.IsWithin(n.Position) && n.Value.State.GetStateValue(CompositionStateKinds.Suspension) > 0) ? 1.0 : 0)
                : double.NaN,
            // the chords part's chords as it voices them, those leaving their root to the bass (RootlessVoicingTest)
            ["chords voiced rootless"] = Rmg.Tests.Chords.RootlessVoicingTest.ChordsNotes(song.Song).Where(x => Rmg.Tests.Chords.RootlessVoicingTest.IsPlainChord(x.Value.State)).ToArray() is { Length: > 0 } voiced
                ? voiced.Count(x => Rmg.Tests.Chords.RootlessVoicingTest.LeavesRoot(x.Value.State)) / (double)voiced.Length
                : double.NaN,
            ["sections over a pedal"] = sections.Length > 0 ? sections.Average(span => bassNotes.Concat(padNotes).Any(n => span.IsWithin(n.Position) && n.Value.State.GetStateValue(CompositionStateKinds.Pedal) > 0) ? 1.0 : 0) : double.NaN,
            // the pad holding it where the song has no bass (SectionPedals)
            ["sections over the pad's pedal"] = sections.Length > 0 ? sections.Average(span => padNotes.Any(n => span.IsWithin(n.Position) && n.Value.State.GetStateValue(CompositionStateKinds.Pedal) > 0) ? 1.0 : 0) : double.NaN,
            ["songs reharmonising"] = song.Trace.Single(x => x.Point == TracePoints.Reharmonisation).Value is null ? 0 : 1,
            ["songs changing key"] = keyChanges == 0 ? 0 : 1,
            ["sections in a key of their own"] = Sections(TracePoints.SectionKey, x => (int)x! != 0),
            ["key changes led into by a chain"] = Prepared(KeyChange.Device.Chain),
            ["key changes led into by a pivot"] = Prepared(KeyChange.Device.Pivot),
            ["key changes led into over a pedal"] = Prepared(KeyChange.Device.Pedal),
            ["key changes led into by a sequence"] = Prepared(KeyChange.Device.Sequence),
            ["broken sections in a steady pulse"] = arpeggiated.Count > 0 ? arpeggiated.Count(pulsed.Contains) / (double)arpeggiated.Count : double.NaN,
            ["broken notes with an added ninth"] = Broken(x => ColourOf(x) == ChordColour.AddedNinth),
            ["broken notes with held tones"] = Broken(x => ColourOf(x) is ChordColour.Held or ChordColour.HeldDark),
            ["broken notes let ring"] = Broken(x => Articulates(x).HasFlag(PartArticulation.LetsRing)),
            ["chords parts' notes struck as stabs"] = chordNotes.Length > 0 ? chordNotes.Count(x => Articulates(x.Value).HasFlag(PartArticulation.Stabs)) / (double)chordNotes.Length : double.NaN,
            ["chords parts' notes cycled"] = chordNotes.Length > 0 ? chordNotes.Count(x => x.Value.State.GetStateValue(CompositionStateKinds.Cycled) > 0) / (double)chordNotes.Length : double.NaN,
            ["riff, rhythm and bass notes muting their 16ths"] = guitars.Concat(bassNotes) is var chained && chained.Any()
                ? chained.Count(x => Articulates(x.Value).HasFlag(PartArticulation.DeadNotes)) / (double)chained.Count()
                : double.NaN,
            // of every pitched part's sections, as the trace records only those that switch or articulate
            ["parts' sections in an articulation variant"] = song.Song.TrackDefinitions.Values.Count(x => x is PitchInstrumentTrack) * sections.Length is var partSections and > 0
                ? variants.Count(x => x.Mode != ArticulationMode.None) / (double)partSections
                : double.NaN,
            ["sections in stop time"] = Sections(TracePoints.StopTime, x => ((System.Collections.Immutable.ImmutableArray<double>)x!).Length > 0),
            ["sections pushing"] = Sections(TracePoints.Push, x => (bool)x!),
            ["lifts dropped"] = lifts > 0 ? song.Trace.Count(x => x.Point is TracePoints.Drop or TracePoints.FilteredDrop) / (double)lifts : double.NaN,
            ["lifts slid into"] = lifts > 0 ? song.Trace.Count(x => x.Point == TracePoints.SurfDrop) / (double)lifts : double.NaN,
            ["songs drawn to stop"] = (bool)song.Trace.Single(x => x.Point == TracePoints.Stops).Value! ? 1 : 0,
            ["songs that stop"] = song.Trace.Any(x => x.Point is TracePoints.StopTime or TracePoints.EnsembleHits && ((ImmutableArray<double>)x.Value!).Length > 0) ? 1 : 0,
            ["songs on a riff section"] = onRiff ? 1 : 0,
            ["verses over the intro's riff"] = verseCount > 0 ? overRiff.Count / (double)verseCount : double.NaN,
            // as drawn, a last bar cut short as long as its section's others
            ["sections of 16 bars or more"] = song.Song.Map!.Sections.Average(x => x.Duration + x.Cut >= 16 * x.Meter.BarDuration - 1e-9 ? 1.0 : 0),
            ["sections of 32 bars"] = song.Song.Map!.Sections.Average(x => x.Duration + x.Cut >= 32 * x.Meter.BarDuration - 1e-9 ? 1.0 : 0),
            ["appearances building or thinning"] = song.Trace.Where(x => x.Point == TracePoints.Texture)
                .Select(x => ((int, TextureKind Kind, ImmutableArray<ImmutableHashSet<TrackRole>>, ImmutableHashSet<TrackRole>))x.Value!).Average(x => x.Kind is TextureKind.Build or TextureKind.Thin ? 1.0 : 0),
            // of a song that has its melody, which a song leaving it out rests in every verse, the verses the voice's draw leaves
            // without it as they play, not an ordinary rest of a verse's melody
            ["verses without a melody"] = !song.Absent.Contains(TrackRole.Melody) && song.Trace.Where(x => x.Point == TracePoints.SongForm).Select(x => (SongStructure)x.Value!).Single() is var structure
                && song.Song.Map!.Sections.Select((span, i) => (span, i)).Where(x => structure.Roles.GetValueOrDefault(x.span.SectionId) == SectionRole.Verse).ToArray() is { Length: > 0 } verses
                && song.Trace.Where(x => x.Point == TracePoints.Voice).Select(x => (int)x.Value!).ToHashSet() is var voiceless
                ? verses.Average(x => voiceless.Contains(x.i) ? 1.0 : 0)
                : double.NaN,
            ["songs with a solo"] = song.Solos.Count > 0 ? 1 : 0,
            ["sections after the first soloed"] = sections.Length > 1 ? song.Solos.Count / (double)(sections.Length - 1) : double.NaN,
            ["songs soloing more than singing"] = song.Solos.Count > sections.Length - song.Solos.Count ? 1 : 0,
            ["solos on the melody's instrument"] = pitchedSolos.Length > 0 ? pitchedSolos.Average(x => Program(x.Soloists[0]) == Program(TrackRole.Melody) ? 1.0 : 0) : double.NaN,
            ["songs of one instrument on 3 parts"] = programs.GroupBy(x => x).Any(x => x.Count() >= 3) ? 1 : 0,
            ["melody notes a bar where it plays"] = sung.Length > 0 ? sung.Average() : double.NaN,
            ["songs with a bridge"] = form.Roles.Values.Contains(SectionRole.Bridge) ? 1 : 0,
            ["songs with a chorus"] = form.Roles.Values.Contains(SectionRole.Chorus) ? 1 : 0,
            ["sections ghosting"] = Sections(TracePoints.Ghosts, x => (bool)x!),
            ["ghost notes a ghosting bar"] = ghosting.Bars > 0 ? ghosting.Notes / (double)ghosting.Bars : double.NaN,
            // the sections whose backbeat keeps the rank its role gives it, as the genre's hold leans every layer's moves away
            // from (RhythmicUnconventionality.HoldOf), so that a genre whose backbeat lies elsewhere by design, Reggae's and
            // Dub's one-drop, Djent's and Trap's half time, reads low however it holds
            ["sections whose backbeat holds its groove"] = holding.Length > 0 ? holding.Average() : double.NaN,
            ["drum pieces a song"] = pieces.Length,
            ["songs with a ride"] = pieces.Contains("ride") ? 1 : 0,
            ["songs with a tambourine"] = pieces.Contains("tambourine") ? 1 : 0,
            ["songs with a clap"] = pieces.Contains("clap") ? 1 : 0,
            ["songs with a conga"] = pieces.Contains("conga") ? 1 : 0,
            ["sections whose groove mutates"] = Sections(TracePoints.Mutations, x => (((int, int Made))x!).Made > 0),
            ["sections with a figure"] = Sections(TracePoints.Figures, x => ((System.Collections.ICollection)x!).Count > 0),
            ["sections in half or double time"] = Sections(TracePoints.TimeFeel, x => (int)x! != 0),
            ["snare notes on the cross-stick"] = Struck([DrumSounds.CrossStick, 38, 40], DrumSounds.CrossStick),
            ["hi-hat notes by the foot"] = Struck([DrumSounds.ClosedHiHat, DrumSounds.PedalHiHat, DrumSounds.OpenHiHat], DrumSounds.PedalHiHat),
            ["hi-hat notes open"] = Struck([DrumSounds.ClosedHiHat, DrumSounds.PedalHiHat, DrumSounds.OpenHiHat], DrumSounds.OpenHiHat),
            ["cymbal notes on the china"] = Struck([DrumSounds.CrashCymbal1, 51, DrumSounds.China, DrumSounds.RideBell, DrumSounds.Splash, 57, 59], DrumSounds.China),
            ["songs whose drums mark the form"] = ((System.Collections.ICollection)song.Trace.Single(x => x.Point == TracePoints.DrumMarks).Value!).Count > 0 ? 1 : 0,
            ["songs swung"] = song.Swing.Delay > 0 ? 1 : 0,
            ["songs swung in 16ths"] = song.Swing.Delay > 0 && song.Swing.Period < 1 ? 1 : 0,
            ["songs lilting"] = song.Swing.Lilt > 0 ? 1 : 0,
            ["songs waltzing"] = song.Swing.Waltz > 0 ? 1 : 0,
            ["sections heavy, their clean guitars driven"] = Sections(TracePoints.SectionForm, x => (SectionFormKind)x! == SectionFormKind.Heavy),
            ["sections calm, their driven guitars acoustic"] = Sections(TracePoints.SectionForm, x => (SectionFormKind)x! == SectionFormKind.Calm),
            ["sections plucked, their strings pizzicato"] = Sections(TracePoints.SectionForm, x => (SectionFormKind)x! == SectionFormKind.Plucked),
            ["calm sections' driven leads turned clean"] = calmLeads.Length > 0 ? calmLeads.Average(x => x.All(SectionForm.CalmPrograms.Contains) ? 1.0 : 0) : double.NaN,
            ["last choruses up the octave"] = Enumerable.Range(0, song.Map.Sections.Length).LastOrDefault(x => form.Roles.GetValueOrDefault(song.Map.Sections[x].SectionId) == SectionRole.Chorus, -1) is var lastChorus and >= 0
                ? song.Trace.Any(x => x.Point == TracePoints.OctaveUp && ((int Index, bool Raised))x.Value! == (lastChorus, true)) ? 1 : 0
                : double.NaN,
            ["hooked sections moving their repeats"] = hooked.Count > 0
                ? song.Trace.Where(x => x.Point == TracePoints.MelodyHookMoves && hooked.Contains(x.Section)).Select(x => (bool)x.Value! ? 1.0 : 0).DefaultIfEmpty(double.NaN).Average()
                : double.NaN,
            ["echoing parts' notes echoing clear"] = echoGaps.Length > 0 ? echoGaps.Average(x => x.Leaned) : double.NaN,
            ["line notes bent or slid"] = Lines(x => x.State.GetStateValue(CompositionStateKinds.Bend) > 0),
            ["bass's changes of pitch slid into"] = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Bass))?.ToArray() is { Length: > 1 } bass
                && bass.Skip(1).Where((x, i) => x.Value.Pitches[0] != bass[i].Value.Pitches[0]).ToArray() is { Length: > 0 } changes
                ? changes.Count(x => x.Value.State.GetStateValue(CompositionStateKinds.Bend) == (int)BendKind.Slide) / (double)changes.Length
                : double.NaN,
            ["line notes with a vibrato"] = Lines(x => x.State.GetStateValue(CompositionStateKinds.Vibrato) > 0 || x.State.GetStateValue(CompositionStateKinds.WideVibrato) != 0),
            ["line vibratos wide"] = vibrating.Length > 0 ? vibrating.Count(x => x.Value.State.GetStateValue(CompositionStateKinds.WideVibrato) > 0) / (double)vibrating.Length : double.NaN,
            ["line vibratos dipping"] = vibrating.Length > 0 ? vibrating.Count(x => x.Value.State.GetStateValue(CompositionStateKinds.WideVibrato) < 0) / (double)vibrating.Length : double.NaN,
            ["line bends held late"] = bent.Length > 0 ? bent.Count(x => x.Value.State.GetStateValue(CompositionStateKinds.Bend) == (int)BendKind.LateBend) / (double)bent.Length : double.NaN,
            ["echoes a cascade"] = echoed.Length > 0 ? echoed.Average(x => x.Value.State.GetStateValue(CompositionStateKinds.EchoOnce) > 0 ? 1.0 : 0) : double.NaN,
            ["pitched parts' pan spread"] = pans.Count > 1 ? pans.Values.Max() - pans.Values.Min() : double.NaN,
            ["drums' loudness over the melody's"] = drumVelocities.Length > 0 && melodyNotes?.Count > 0 ? drumVelocities.Average() - melodyNotes.Average(x => 127 * Render.GetMidiVelocity(x.Value)) : double.NaN,
            ["melody's mean pitch"] = melodyNotes?.Count > 0 ? melodyNotes.Average(x => x.Value.Pitches[0]) : double.NaN,
            ["riff's mean lowest pitch"] = Lowest(TrackRole.Riff),
            ["rhythm part's mean lowest pitch"] = Lowest(TrackRole.Rhythm),
            ["bass's mean lowest pitch"] = Lowest(TrackRole.Bass),
            ["melody's range a section, semitones"] = melodySpans.Length > 0 ? melodySpans.Average(x => x.Max() - x.Min()) : double.NaN,
            ["bass's changes led into by a step"] = ledChanges.Length > 0 ? ledChanges.Count(x => Math.Abs(x.Pitch - x.Before!.Value) is 1 or 2) / (double)ledChanges.Length : double.NaN,
            ["bass's changes led into by a half step"] = ledChanges.Length > 0 ? ledChanges.Count(x => Math.Abs(x.Pitch - x.Before!.Value) == 1) / (double)ledChanges.Length : double.NaN,
            ["bass's changes walked into"] = bassChanges.Length > 0 ? song.Trace.Count(x => x.Point == TracePoints.WalkUp) / (double)bassChanges.Length : double.NaN,
            ["bass's changes landing on the root"] = bassChanges.Length > 0 ? bassChanges.Count(x => (x.Pitch - x.Chord.Root).Mod(12) == 0) / (double)bassChanges.Length : double.NaN,
            ["choruses shorter than their verse"] = Shortest(SectionRole.Chorus) is { } chorus && Shortest(SectionRole.Verse) is { } verse ? chorus < verse ? 1 : 0 : double.NaN,
            ["songs in a tempo range's slow third"] = band is { } slow ? slow == TempoBand.Slow ? 1 : 0 : double.NaN,
            ["songs in a tempo range's fast third"] = band is { } fast ? fast == TempoBand.Fast ? 1 : 0 : double.NaN,
            ["appearances resting the drums"] = Resting(TrackRole.Drum),
            ["appearances resting the bass"] = Resting(TrackRole.Bass),
            ["appearances resting the chords"] = Resting(TrackRole.Chords),
            ["sections on one bar four times"] = schemes.Length > 0 ? schemes.Average(x => x.Letters.Distinct().Count() == 1 ? 1.0 : 0) : double.NaN,
            ["sections of bars all new"] = schemes.Length > 0 ? schemes.Average(x => x.Letters.Distinct().Count() == x.Letters.Length ? 1.0 : 0) : double.NaN,
            ["songs opening alone on the drums"] = opening is { } first ? first == TrackRole.Drum ? 1 : 0 : double.NaN,
            ["songs opening alone on the bass"] = opening is { } opener ? opener == TrackRole.Bass ? 1 : 0 : double.NaN,
            ["line notes slurred"] = Lines(x => x.State.GetStateValue(CompositionStateKinds.Legato) > 0),
            ["sections polymetric"] = sections.Average(x => polymeters.Contains(x.SectionId) ? 1.0 : 0),
            ["appearances at a tempo of their own"] = tempos.Average(x => Math.Abs(x - 1) > 1e-9 ? 1.0 : 0),
            ["sections in a meter of their own"] = sections.Average(x => x.Meter.HasSameBar(meter) ? 0 : 1.0),
            ["sections the solo part answers"] = Sections(TracePoints.SoloAnswers, x => (((int, bool Answers))x!).Answers),
            ["lines in octaves"] = Sections(TracePoints.Octave, x => (((int, TrackRole, double, bool InOctaves))x!).InOctaves),
            ["sections harmonising the melody"] = sections.Length == 0 ? double.NaN
                : song.Trace.Where(x => x.Point == TracePoints.LineDoubling).Count(x => (((int, TrackRole Source, TrackRole, int Step))x.Value!) is { Source: TrackRole.Melody, Step: not 0 }) / (double)sections.Length,
            ["sections singing the melody in unison"] = sections.Length == 0 ? double.NaN
                : song.Trace.Where(x => x.Point == TracePoints.LineDoubling).Count(x => (((int, TrackRole Source, TrackRole, int Step))x.Value!) is { Source: TrackRole.Melody, Step: 0 }) / (double)sections.Length,
            ["songs repeating the last section"] = (bool)song.Trace.Single(x => x.Point == TracePoints.LastRepeat).Value! ? 1 : 0,
            // of every pitched part's sections, those it plays in an instrument switched to (the trace's, a pinch's harmonics and a form's guitar apart)
            ["parts' sections switched"] = song.Song.TrackDefinitions.Values.Count(x => x is PitchInstrumentTrack) * sections.Length is var parts and > 0
                ? song.Trace.Count(x => x.Point == TracePoints.InstrumentOverTime && song.Song.TrackDefinitions[x.Track] is PitchInstrumentTrack part
                                        && (((int, TrackRole, int Program, ArticulationMode, int))x.Value!).Program != part.InstrumentCode) / (double)parts
                : double.NaN,
            ["songs with a strong effect"] = effects.Strong != StrongEffect.None ? 1 : 0,
            ["songs with a strong effect a tremolo"] = Strong(StrongEffect.Tremolo),
            ["songs with a strong effect an echo"] = Strong(StrongEffect.Echo),
            ["songs with a strong effect a sweep"] = Strong(StrongEffect.Sweep),
            ["songs with a strong effect a pump"] = Strong(StrongEffect.Pump),
            ["songs with a strong effect a wobble"] = Strong(StrongEffect.Wobble),
            ["songs with a strong effect a squelch"] = Strong(StrongEffect.Squelch),
            ["songs with a strong effect an opening filter"] = Strong(StrongEffect.Opening),
            ["songs with a strong effect a gate"] = Strong(StrongEffect.Gate),
            ["songs with a chorus"] = effects.Chorus ? 1 : 0,
            ["songs swelling"] = effects.Swell ? 1 : 0,
            // the song's tone, tape, pinches and dive as it draws them
            ["songs toned"] = expression.Tone ? 1 : 0,
            ["songs off a tape"] = expression.Tape ? 1 : 0,
            ["songs pinching"] = expression.Pinches ? 1 : 0,
            ["songs diving"] = expression.Dives ? 1 : 0,
            ["pitched soloists bending"] = Pitched(x => x.Bends),
            ["held piano chords rolled"] = held.Length > 0 ? held.Count(x => x.Value.State.GetStateValue(CompositionStateKinds.Strum) > 0) / (double)held.Length : double.NaN,
            ["reverb sent"] = song.Song.Notes!.Values.SelectMany(x => x).Select(x => x.Value.State.GetStateValue(CompositionStateKinds.Reverb) - 1.0).Where(x => x >= 0).DefaultIfEmpty(double.NaN).Average(),
            ["sections with the riff in power chords"] = Sections(TracePoints.RiffPowerChords, x => (bool)x!),
            ["sections whose riff chugs"] = Sections(TracePoints.Chugs, x => (bool)x!),
            ["sections whose riff drones"] = Sections(TracePoints.Drone, x => (bool)x!),
            ["sections with an octave bass"] = Sections(TracePoints.OctaveBass, x => (bool)x!),
            ["sections with an alternating bass"] = Sections(TracePoints.AlternatingBass, x => (bool)x!),
            ["sections with a melody hook"] = Sections(TracePoints.MelodyHook, x => (bool)x!),
            ["sections calling and answered"] = Sections(TracePoints.CallAndResponse, x => (bool)x!),
            ["songs ornamenting their lines"] = ((ImmutableArray<Ornament>)song.Trace.Single(x => x.Point == TracePoints.Ornaments).Value!).IsEmpty ? 0 : 1,
            ["parts' sections in a scale of their own"] = Sections(TracePoints.LineScale, x => (LineScale)x! != LineScale.Section),
            ["sections harmonising in three voices"] = sections.Length == 0 ? double.NaN : song.Trace.Count(x => x.Point == TracePoints.BlockHarmony) / (double)sections.Length,
            ["line notes leaning"] = Placed(x => x.Leans),
            ["line notes on a tension"] = Placed(x => x.Tense),
            ["melody notes stacked"] = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Melody))?.ToArray() is { Length: > 0 } melody
                ? melody.Count(x => x.Value.State.GetStateValue(CompositionStateKinds.LineVoices) > 1) / (double)melody.Length
                : double.NaN,
            ["sections vamping"] = Harmony(TracePoints.Vamp, x => (bool)x!),
            ["sections looping"] = song.Trace.Where(x => x.Point == TracePoints.Loop && !overRiff.Contains(x.Section)).Select(x => (bool)x.Value! ? 1.0 : 0).DefaultIfEmpty(double.NaN).Average(),
            ["sections raising the cadence"] = Sections(TracePoints.CadenceRaise, x => (((int?, bool Raised))x!).Raised),
            ["sections deceiving the cadence"] = Sections(TracePoints.DeceptiveCadence, x => x is not null),
            ["sections opening the cadence on the six-four"] = Sections(TracePoints.CadentialSixFour, x => x is not null),
            ["sections at home off the tonic"] = Harmony(TracePoints.SectionHome, x => (int)x! != 0),
            ["sections changing chords every two bars"] = Harmony(TracePoints.HarmonicRhythm, x => ((HarmonicRhythm)x!).Bars >= 2),
            ["songs opening on the hook"] = song.Song.Map!.Intro.Kind == IntroKind.Hook ? 1 : 0,
            ["songs opening on one part"] = song.Trace.Single(x => x.Point == TracePoints.OpeningAlone).Value is not null ? 1 : 0,
            ["songs counted in"] = song.Song.Map!.Intro.Kind == IntroKind.CountIn ? 1 : 0,
            ["songs ending on a button"] = song.Song.Map!.Ending.Kind == EndingKind.Button ? 1 : 0,
            ["songs ringing out"] = song.Song.Map!.Ending.Kind == EndingKind.RingOut ? 1 : 0,
            ["songs fading"] = song.Song.Map!.Ending.Kind == EndingKind.Fade ? 1 : 0,
            ["songs stripped at the end"] = song.Song.Map!.Ending.Kind == EndingKind.Strip ? 1 : 0,
            ["songs ending on a stop"] = song.Song.Map!.Ending.Kind == EndingKind.Stop ? 1 : 0,
            ["songs ending big"] = song.Song.Map!.Ending.Kind == EndingKind.Big ? 1 : 0,
            ["songs ending open"] = song.Song.Map!.Ending.Kind == EndingKind.Open ? 1 : 0,
            ["songs held open at the start"] = song.Trace.Any(x => x.Point == TracePoints.SilentStart) ? 1 : 0,
            ["sections broken down"] = Sections(TracePoints.Breakdown, x => (bool)x!),
            ["sections cut short"] = sections.Length > 0 ? sections.Average(x => x.Cut > 1e-9 ? 1.0 : 0) : double.NaN,
            ["sections in phrases of three or six"] = sections.Length > 0 ? sections.Average(x => x.Meter.PhraseBars != Meter.DefaultPhraseBars ? 1.0 : 0) : double.NaN,
            ["drops filtered"] = song.Trace.Count(x => x.Point is TracePoints.Drop or TracePoints.FilteredDrop) is var drops and > 0
                ? song.Trace.Count(x => x.Point == TracePoints.FilteredDrop) / (double)drops
                : double.NaN,
            ["appearances of one part alone"] = song.Trace.Where(x => x.Point == TracePoints.Texture)
                .Select(x => ((int, TextureKind Kind, ImmutableArray<ImmutableHashSet<TrackRole>>, ImmutableHashSet<TrackRole>))x.Value!).Average(x => x.Kind == TextureKind.Alone ? 1.0 : 0),
            // opening, closing or dipping, the filtered drops the drops' own (drops filtered)
            ["songs whose mix is filtered"] = (MixFilterPlan)song.Trace.Single(x => x.Point == TracePoints.MixFilter).Value! is var plan
                && (plan.Opening || plan.Closing || !plan.Dips.IsEmpty) ? 1 : 0,
            ["songs in a genre's room"] = song.Song.Draws!.Room is null ? 0 : 1,
            ["songs with an insertion effect"] = song.Song.Draws!.Insertion is null ? 0 : 1,
            ["songs with a drum solo"] = song.Solos.Values.Any(x => x.IsDrumSolo) ? 1 : 0,
            ["solos trading with the drums"] = song.Solos.Count > 0 ? song.Solos.Values.Average(x => x.TradesWithDrums ? 1.0 : 0) : double.NaN,
            ["pitched solos of their own"] = pitchedSolos.Length > 0 ? pitchedSolos.Average(x => x.IsOwn ? 1.0 : 0) : double.NaN,
            ["solos on the melody rolling round it"] = pitchedSolos.Where(x => !x.IsOwn).ToArray() is { Length: > 0 } onMelody ? onMelody.Average(x => x.Rolls ? 1.0 : 0) : double.NaN,
            ["pitched solos of two passes or more backed"] = song.Solos.Where(x => !x.Value.IsDrumSolo && song.Map.Sections[x.Key] is var span && span.Duration + span.Cut > 1.5 * span.Meter.PatternDuration).Select(x => x.Key).ToArray() is { Length: > 0 } passes
                ? passes.Average(x => song.Trace.Any(t => t.Point == TracePoints.SoloBackground && (((int Index, TrackRole, SoloBackground))t.Value!).Index == x) ? 1.0 : 0)
                : double.NaN,
            ["solos played together, twinned or shared"] = song.Solos.Count > 0 ? song.Solos.Values.Average(x => x.Soloists.Length > 1 && x.Mode == SoloMode.Together ? 1.0 : 0) : double.NaN,
            ["pitched solos of several soloists"] = pitchedSolos.Length > 0 ? pitchedSolos.Average(x => x.Soloists.Length > 1 ? 1.0 : 0) : double.NaN,
            ["soloists leaving space"] = Soloists(x => x.Spacious),
            ["soloists riffing"] = Soloists(x => x.Riffs),
            ["pitched soloists playing their own figures"] = Pitched(x => x.OwnFigures),
            ["pitched soloists repeating a run's figure"] = Pitched(x => x.Repeats),
            ["pitched soloists settling after held notes"] = Pitched(x => x.Settles),
            ["solos' notes on a change on its chord"] = onChanges.Length > 0
                ? onChanges.Count(x => Classes(x.Track, x.Note).Contains(x.Note.Value.Pitches[0].Mod(12))) / (double)onChanges.Length
                : double.NaN,
            ["drum solo runs off single strokes"] = drumSolos.SelectMany(x => x.Stickings).ToArray() is { Length: > 0 } stickings ? stickings.Average(x => x != Sticking.Singles ? 1.0 : 0) : double.NaN,
            // a drum solo taken by a hand-percussion player, alone or among the kit's drummer, the kit's drummer the first player
            ["drum solos a percussion player takes"] = drumSolos.Length > 0 ? drumSolos.Average(x => x.Soloists.Any(i => i != 0) ? 1.0 : 0) : double.NaN,
            ["drum solos whose feet keep time"] = song.Trace.Where(x => x.Point == TracePoints.DrumSolo).Select(x => ((DrumSolo)x.Value!).Feet ? 1.0 : 0).DefaultIfEmpty(double.NaN).Average(),
            // of the drum solos whose feet keep time, the pattern they keep it with
            ["drum solos' feet on the groove's kick"] = Feet(SoloFeet.Groove),
            ["drum solos' feet on the hi-hat's pedal"] = Feet(SoloFeet.HatFoot),
            ["drum solos' feet on a double kick"] = Feet(SoloFeet.DoubleKick),
            ["drum solos' feet on the bossa's kick"] = Feet(SoloFeet.Bossa),
            ["pitched solos twinned"] = pitchedSolos.Length > 0 ? song.Trace.Count(x => x.Point == TracePoints.SoloTwin) / (double)pitchedSolos.Length : double.NaN,
            ["sections struck in ensemble hits"] = Sections(TracePoints.EnsembleHits, x => !((ImmutableArray<double>)x!).IsEmpty),
            ["phrase lines kicked out"] = song.Trace.Count(x => x.Point == TracePoints.FillDecision) is var lines2 and > 0
                ? (song.Trace.SingleOrDefault(x => x.Point == TracePoints.KickOuts)?.Value is ImmutableArray<(double, double)> kickOuts ? kickOuts.Length : 0) / (double)lines2
                : double.NaN,
            // of the drops whose build has a bar, those whose last, the roll's 32nds, the kick leaves out (GrooveTreatment.KickOut over FormLayers.BuildOf)
            ["drops whose last build bar has no kick"] = song.Trace.Where(x => x.Point is TracePoints.Drop or TracePoints.FilteredDrop)
                .Select(x => FormLayers.RollBars(song.Song.Map!, (double)x.Value! - song.Song.Map!.BarBefore((double)x.Value!))).Where(x => !x.IsEmpty).ToArray() is { Length: > 0 } builds
                ? builds.Average(x => song.Song.Notes!.Where(n => DrumGroups.Kick.Tracks.Contains(n.Key)).Any(n => n.Value.Any(k => k.IsWithin(x[^1].Start, x[^1].End))) ? 0 : 1.0)
                : double.NaN,
            ["bars with a hat roll"] = sections.Sum(x => x.Bars.Count()) is var bars and > 0
                ? hatRolls.Length / (double)bars
                : double.NaN,
            ["sections the twin leads"] = Sections(TracePoints.TwinLead, x => (bool)x!),
            ["sections the counter-melody imitates"] = sections.Length == 0 ? double.NaN : song.Trace.Count(x => x.Point == TracePoints.Imitation) / (double)sections.Length,
            ["sections the counter-melody echoes"] = sections.Length == 0 ? double.NaN : song.Trace.Count(x => x.Point == TracePoints.LineEcho) / (double)sections.Length,
            ["changes of section run into"] = song.Song.Map!.Sections.Length > 1
                ? song.Trace.Count(x => x.Point == TracePoints.LineFill && x.Track == song.Track(TrackRole.CounterMelody) && ((ValueTuple<double, double[]>)x.Value!).Item2.Length == LineFills.RunNotes)
                  / (double)(song.Song.Map!.Sections.Length - 1)
                : double.NaN,
            ["sections sung in 8ths"] = Sections(TracePoints.SungEighths, x => (bool)x!),
            ["sections with a bar in triplets"] = Sections(TracePoints.TripletFlow, x => x is not null),
            ["sections on a course, their loops gated"] = Sections(TracePoints.Course, x => (SectionCourse)x! != SectionCourse.Flat),
            ["sections whose bass walks a boogie"] = Sections(TracePoints.Boogie, x => (bool)x!),
            ["sections whose riff is a hook"] = Sections(TracePoints.RiffHook, x => (bool)x!),
            ["riff restarts turned round into"] = restarts > 0 ? song.Trace.Count(x => x.Point == TracePoints.LineFill && x.Track == song.Track(TrackRole.Riff)) / (double)restarts : double.NaN,
            ["sections whose bass doubles the riff"] = sections.Length == 0 ? double.NaN
                : song.Trace.Where(x => x.Point == TracePoints.LineDoubling).Count(x => (((int, TrackRole Source, TrackRole Target, int))x.Value!) is { Source: TrackRole.Riff, Target: TrackRole.Bass }) / (double)sections.Length,
            ["songs building their last chorus"] = (bool)song.Trace.Single(x => x.Point == TracePoints.BreakdownChorus).Value! ? 1 : 0,
            ["songs pinning a part to its figure"] = ((System.Collections.ICollection)song.Trace.Single(x => x.Point == TracePoints.PinnedDrums).Value!).Count > 0 ? 1 : 0,
            ["phrase lines filled"] = song.Trace.Where(x => x.Point == TracePoints.FillDecision).Select(x => ((FillDecision)x.Value!).Span > 0 ? 1.0 : 0).DefaultIfEmpty(double.NaN).Average(),
            ["appearances a part tremolo-picks"] = appearances > 0 ? tremolos.Select(x => x.Appearance).Distinct().Count() / (double)appearances : double.NaN,
            ["tremolos faster than 16ths"] = tremolos.Length > 0 ? tremolos.Average(x => x.Step < 0.25 - 1e-9 ? 1.0 : 0) : double.NaN,
            ["appearances a part picks faster into"] = appearances > 0 ? song.Trace.Where(x => x.Point == TracePoints.TremoloBuild).Select(x => (int)x.Value!).Distinct().Count() / (double)appearances : double.NaN,
            ["songs ending on a cadenza"] = song.Song.Map!.Ending.Kind == EndingKind.Cadenza ? 1 : 0,
            ["intros of entries over bars of their own"] = song.Song.Map!.Intro.Kind == IntroKind.Entries ? song.Song.Map!.Intro.Window.IsBefore ? 1 : 0 : double.NaN,
            // by its appearances, a walk under a solo among them (Figures.SoloWalkOdds)
            ["appearances whose bass walks"] = Bass.SoloWalkTest.FiguresOf(song).Select(x => x.GetValueOrDefault(FigurePlayer.Bass) == "walk" ? 1.0 : 0).DefaultIfEmpty(double.NaN).Average(),
            ["sections on a named progression"] = Harmony(TracePoints.NamedProgression, x => x is not null),
            ["songs breathing"] = (bool)song.Trace.Single(x => x.Point == TracePoints.Rubato).Value! ? 1 : 0,
            ["songs whose energy follows the mood"] = (double)song.Trace.Single(x => x.Point == TracePoints.MoodEnergy).Value! != 0 ? 1 : 0,
            ["fills keeping their feet"] = filled > 0 ? song.Trace.Count(x => x.Point == TracePoints.FillFeet) / (double)filled : double.NaN,
            ["sections moving a drum's role"] = Sections(TracePoints.DrumRoles, x => ((System.Collections.ICollection)x!).Count > 0),
            ["marking songs' section starts struck"] = marked.Length > 0 ? marked.Average(span => drumHits.Any(n => Math.Abs(n.Position - span.Start) < 1e-6) ? 1.0 : 0) : double.NaN,
            ["backbeat's lateness, ms"] = backbeat.Length > 0 ? backbeat.Where(x => x != 0).DefaultIfEmpty(0).Average() : double.NaN,
            ["sections keeping time on a tom"] = kits.Length > 0 ? kits.Average(x => x.Leads.GetValueOrDefault(DrumRole.Time) == DrumDefinitions.Tom ? 1.0 : 0) : double.NaN,
            ["snare notes flammed or dragged"] = snareNotes.Length > 0 ? snareNotes.Average(x => x.Value.State.GetStateValue(CompositionStateKinds.Ornament).IsDefaultOrEmpty ? 0 : 1.0) : double.NaN,
            ["hat rolls' strokes a beat"] = hatRolls.Length > 0 ? hatRolls.Average(x => x.Rate) : double.NaN,
            ["polymeters closing on the bar"] = polymeters.Count > 0
                ? song.Song.Map!.Sections.Where(x => polymeters.Contains(x.SectionId)).DistinctBy(x => x.SectionId).Average(x => ((Polymeter.Plan)polymeters[x.SectionId]!).Sixteenths % x.Meter.Groups.Sum() == 0 ? 1.0 : 0)
                : double.NaN,
            ["polymeters' cells in 16ths"] = polymeters.Count > 0 ? polymeters.Values.Cast<Polymeter.Plan>().SelectMany(x => x.Cells).Average() : double.NaN,
            // every section's feel, its own where it changes the song's, else the song's
            ["sections in a tuplet or a grouping"] = sections.Average(x => feels.GetValueOrDefault(x.SectionId, songFeel) != Feels.Straight ? 1.0 : 0),
            ["songs leaving their time"] = (bool)song.Trace.Single(x => x.Point == TracePoints.TimeChanges).Value! ? 1 : 0,
            ["songs without a kit"] = (DrumSetup)song.Trace.Single(x => x.Point == TracePoints.DrumSetup).Value! == DrumSetup.Percussion ? 1 : 0,
            ["soloists' chance of a pickup"] = soloists.Length > 0 ? soloists.Average(x => x.PickupChance) : double.NaN,
            ["soloists' chance of a chromatic approach"] = soloists.Length > 0 ? soloists.Average(x => x.ChromaticChance) : double.NaN,
            ["solos of several played together"] = several.Length > 0 ? several.Average(x => x.Mode == SoloMode.Together ? 1.0 : 0) : double.NaN,
            ["drum solos over the band's hits"] = song.Solos.Values.Where(x => x.IsDrumSolo).Select(x => x.HitEvery > 0 ? 1.0 : 0).DefaultIfEmpty(double.NaN).Average(),
            ["sections the riff lands on a chord at"] = riffNotes is { Count: > 0 } && sections.Select(x => riffNotes.Where(n => x.IsWithin(n.Position)).Take(1).ToArray()).Where(x => x.Length > 0).ToArray() is { Length: > 0 } starts
                ? starts.Average(x => x[0].Value.State.GetStateValue(CompositionStateKinds.LineVoices) > 1 ? 1.0 : 0)
                : double.NaN,
            ["melody sections borrowing a letter's rhythm"] = melodySchemes.Length > 0 ? melodySchemes.Average(x => x.Borrowed.IsEmpty ? 0 : 1.0) : double.NaN,
            ["riff's sections in a scale of their own"] = song.Trace.Where(x => x.Point == TracePoints.LineScale && x.Track == song.Track(TrackRole.Riff))
                .Select(x => (LineScale)x.Value! != LineScale.Section ? 1.0 : 0).DefaultIfEmpty(double.NaN).Average(),
            ["guitars' lowest pitch"] = guitars.Length > 0 ? guitars.Min(x => x.Value.Pitches.Min()) : double.NaN,
            ["gliding bass's changes slid into"] = song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Bass))?.ToArray() is { Length: > 1 } glided
                && glided.Skip(1).Where((x, i) => x.Value.Pitches[0] != glided[i].Value.Pitches[0]).ToArray() is { Length: > 0 } moves
                && moves.Count(x => x.Value.State.GetStateValue(CompositionStateKinds.Bend) == (int)BendKind.Slide) is var slid and > 0
                ? slid / (double)moves.Length
                : double.NaN,
            ["unconventionality"] = song.Song.Draws!.Unconventionality.Base
        };
    }

    /// <summary>The genre choice each measure is a genre's by, which a preset that does not name it inherits; none for a measure of no choice.</summary>
    private static readonly Dictionary<string, string> ChoiceOf = new()
    {
        ["chords applied dominants"] = "chordScales", ["chords borrowed"] = "chordScales", ["chords in a scale of their own"] = "chordScales",
        ["chords of four notes or more"] = "chordShape", ["chords parts arpeggiated"] = "arpeggio", ["sections with a passing chord"] = "passingChords",
        ["sections turned around"] = "turnaround", ["sections planing"] = "planing", ["sections with an inner line"] = "harmonyDevices",
        ["sections over a pedal"] = "harmonyDevices", ["sections over the pad's pedal"] = "sectionPedal", ["sections suspending a chord"] = "harmonyDevices", ["chords voiced rootless"] = "voicing", ["songs reharmonising"] = "harmonyDevices", ["songs changing key"] = "keyChanges",
        ["sections in a key of their own"] = "keyChanges", ["broken notes with an added ninth"] = "colour", ["broken notes with held tones"] = "colour",
        ["broken notes let ring"] = "articulation", ["chords parts' notes struck as stabs"] = "articulation", ["chords parts' notes cycled"] = "articulation",
        ["riff, rhythm and bass notes muting their 16ths"] = "articulation", ["parts' sections in an articulation variant"] = "articulationModes",
        ["songs drawn to stop"] = "stops", ["calm sections' driven leads turned clean"] = "louderForms", ["last choruses up the octave"] = "louderForms", ["sections plucked, their strings pizzicato"] = "louderForms", ["hooked sections moving their repeats"] = "hook",
        ["echoing parts' notes echoing clear"] = "echo", ["riff's mean lowest pitch"] = "register", ["rhythm part's mean lowest pitch"] = "register",
        ["bass's mean lowest pitch"] = "register", ["melody's range a section, semitones"] = "melodyRange", ["bass's changes led into by a step"] = "bass", ["bass's changes led into by a half step"] = "bass",
        ["bass's changes walked into"] = "bassApproach", ["bass's changes landing on the root"] = "bassLanding", ["choruses shorter than their verse"] = "roleLength",
        ["songs in a tempo range's slow third"] = "tempoBand", ["songs in a tempo range's fast third"] = "tempoBand",
        ["appearances resting the drums"] = "rests", ["appearances resting the bass"] = "rests", ["appearances resting the chords"] = "rests",
        ["sections on one bar four times"] = "phraseScheme", ["sections of bars all new"] = "phraseScheme",
        ["songs opening alone on the drums"] = "openingPart", ["songs opening alone on the bass"] = "openingPart",
        ["sections in stop time"] = "stopTime", ["sections pushing"] = "push", ["lifts dropped"] = "drop", ["sections of 16 bars or more"] = "sectionLength",
        ["lifts slid into"] = "surfDrop", ["songs that stop"] = "stops", ["songs on a riff section"] = "riffSection", ["verses over the intro's riff"] = "riffSection",
        ["snare notes on the cross-stick"] = "drumStrokes", ["hi-hat notes by the foot"] = "drumStrokes", ["hi-hat notes open"] = "drumSounds", ["cymbal notes on the china"] = "drumSounds",
        ["line vibratos wide"] = "vibratoWidth", ["line vibratos dipping"] = "vibratoWidth", ["line bends held late"] = "bendTiming", ["echoes a cascade"] = "echo",
        ["pitched parts' pan spread"] = "pan", ["drums' loudness over the melody's"] = "levels", ["melody's mean pitch"] = "register",
        ["pitched solos of several soloists"] = "soloCount", ["soloists leaving space"] = "soloStyle",
        ["soloists riffing"] = "soloStyle", ["solos' notes on a change on its chord"] = "soloLanding",
        ["drum solo runs off single strokes"] = "sticking", ["sections whose riff is a hook"] = "riff", ["riff restarts turned round into"] = "riff",
        ["sections whose bass doubles the riff"] = "doubling",
        ["sections of 32 bars"] = "sectionLength", ["appearances building or thinning"] = "texture", ["verses without a melody"] = "voice",
        ["songs with a solo"] = "solos", ["sections after the first soloed"] = "solos", ["songs soloing more than singing"] = "solos",
        ["solos on the melody's instrument"] = "instrument", ["songs of one instrument on 3 parts"] = "instrument", ["melody notes a bar where it plays"] = "rhythm.melody",
        ["songs with a bridge"] = "form", ["songs with a chorus"] = "form", ["sections ghosting"] = "ghosts", ["ghost notes a ghosting bar"] = "ghostNotes", ["sections whose backbeat holds its groove"] = "grooveHold",
        ["drum pieces a song"] = "drumPieces", ["songs with a ride"] = "drumPieces", ["songs with a tambourine"] = "drumPieces", ["songs with a clap"] = "drumPieces", ["songs with a conga"] = "drumPieces",
        ["sections whose groove mutates"] = "mutation",
        ["sections in half or double time"] = "feelChances", ["songs whose drums mark the form"] = "drumJob",
        ["songs swung"] = "feelChances", ["songs swung in 16ths"] = "feelValues", ["songs lilting"] = "feelChances", ["songs waltzing"] = "feelChances",
        ["sections heavy, their clean guitars driven"] = "louderForms", ["sections calm, their driven guitars acoustic"] = "louderForms",
        ["line notes bent or slid"] = "effects", ["bass's changes of pitch slid into"] = "glide",
        ["line notes with a vibrato"] = "effects", ["line notes slurred"] = "articulation", ["sections polymetric"] = "polymeter",
        ["appearances at a tempo of their own"] = "sectionChanges", ["sections in a meter of their own"] = "sectionChanges",
        ["sections the solo part answers"] = "soloAnswers", ["lines in octaves"] = "doubling", ["sections harmonising the melody"] = "doubling",
        ["songs repeating the last section"] = "lastRepeat", ["parts' sections switched"] = "instrumentSwitches", ["songs with a strong effect"] = "strongEffect",
        ["songs with a strong effect a tremolo"] = "strongEffect", ["songs with a strong effect an echo"] = "strongEffect", ["songs with a strong effect a sweep"] = "strongEffect",
        ["songs with a strong effect a pump"] = "strongEffect", ["songs with a strong effect a wobble"] = "strongEffect", ["songs with a strong effect a squelch"] = "strongEffect",
        ["songs with a strong effect an opening filter"] = "strongEffect", ["songs with a strong effect a gate"] = "strongEffect", ["songs with a chorus"] = "effects", ["songs swelling"] = "effects",
        ["songs toned"] = "effects", ["songs off a tape"] = "effects", ["songs pinching"] = "effects", ["songs diving"] = "effects", ["pitched soloists bending"] = "effects",
        ["held piano chords rolled"] = "articulation", ["reverb sent"] = "space",
        ["sections with the riff in power chords"] = "riff", ["sections whose riff chugs"] = "riff", ["sections whose riff drones"] = "riff",
        ["sections with an octave bass"] = "octaveBass", ["sections with an alternating bass"] = "alternatingBass", ["sections with a melody hook"] = "hook",
        ["sections calling and answered"] = "callAndResponse", ["songs ornamenting their lines"] = "ornaments", ["parts' sections in a scale of their own"] = "lineScale",
        ["sections harmonising in three voices"] = "doubling", ["line notes leaning"] = "appoggiatura",
        ["line notes on a tension"] = "tension", ["sections vamping"] = "vamp", ["sections looping"] = "loop", ["sections raising the cadence"] = "cadenceRaise", ["sections deceiving the cadence"] = "deceptiveCadence", ["sections opening the cadence on the six-four"] = "cadentialSixFour",
        ["sections at home off the tonic"] = "sectionHome", ["sections changing chords every two bars"] = "harmonicRhythm",
        ["songs opening on the hook"] = "intro", ["songs opening on one part"] = "openingAlone", ["songs counted in"] = "intro",
        ["songs ending on a button"] = "ending", ["songs ringing out"] = "ending", ["songs fading"] = "ending", ["songs stripped at the end"] = "ending",
        ["songs ending on a stop"] = "ending", ["songs ending big"] = "ending", ["songs ending open"] = "ending",
        ["sections broken down"] = "breakdown", ["sections cut short"] = "sectionChanges", ["sections in phrases of three or six"] = "phraseBars",
        ["drops filtered"] = "dropKind", ["appearances of one part alone"] = "alone", ["songs whose mix is filtered"] = "mixFilter",
        ["songs in a genre's room"] = "room", ["songs with an insertion effect"] = "insertion", ["songs with a drum solo"] = "soloists",
        ["solos trading with the drums"] = "solos", ["solos played together, twinned or shared"] = "solos", ["phrase lines filled"] = "fills",
        ["pitched solos of their own"] = "solos", ["solos on the melody rolling round it"] = "solos", ["pitched solos of two passes or more backed"] = "solos", ["pitched soloists playing their own figures"] = "soloPatterns",
        ["pitched soloists repeating a run's figure"] = "soloPatterns", ["pitched soloists settling after held notes"] = "soloPatterns",
        ["sections with a figure"] = "figure", ["sections struck in ensemble hits"] = "ensembleHits", ["phrase lines kicked out"] = "kickOut", ["drops whose last build bar has no kick"] = "kickOut",
        ["bars with a hat roll"] = "hatRolls", ["sections the twin leads"] = "doubling", ["sections the counter-melody imitates"] = "doubling", ["sections the counter-melody echoes"] = "doubling", ["sections singing the melody in unison"] = "doubling",
        ["changes of section run into"] = "lineRun", ["sections sung in 8ths"] = "sung", ["sections with a bar in triplets"] = "sung", ["sections on a course, their loops gated"] = "course", ["sections whose bass walks a boogie"] = "alternatingBass",
        ["songs building their last chorus"] = "lastRepeat", ["songs pinning a part to its figure"] = "pins",
        ["appearances a part tremolo-picks"] = "articulation", ["tremolos faster than 16ths"] = "tremoloSpeed", ["appearances a part picks faster into"] = "articulation",
        ["songs ending on a cadenza"] = "ending", ["intros of entries over bars of their own"] = "introWindow", ["appearances whose bass walks"] = "figure",
        ["sections on a named progression"] = "progression", ["songs breathing"] = "rubato", ["songs whose energy follows the mood"] = "moodEnergy",
        ["fills keeping their feet"] = "fillFeet", ["sections moving a drum's role"] = "drumRoleMoves", ["marking songs' section starts struck"] = "marks", ["backbeat's lateness, ms"] = "pocket", ["sections keeping time on a tom"] = "kit", ["snare notes flammed or dragged"] = "rudiments",
        ["hat rolls' strokes a beat"] = "hatRollRate", ["polymeters' cells in 16ths"] = "polymeterCell", ["polymeters closing on the bar"] = "polymeter", ["sections in a tuplet or a grouping"] = "feel",
        ["songs leaving their time"] = "timeChanges", ["songs without a kit"] = "drumSetup", ["soloists' chance of a pickup"] = "soloStyle",
        ["soloists' chance of a chromatic approach"] = "soloStyle", ["solos of several played together"] = "soloShare", ["drum solos over the band's hits"] = "solos", ["drum solos' feet on the groove's kick"] = "drumSoloFeet", ["drum solos' feet on the hi-hat's pedal"] = "drumSoloFeet",
        ["drum solos' feet on a double kick"] = "drumSoloFeet", ["drum solos' feet on the bossa's kick"] = "drumSoloFeet", ["pitched solos twinned"] = "solos",
        ["sections the riff lands on a chord at"] = "lineChords", ["melody sections borrowing a letter's rhythm"] = "sequence",
        ["riff's sections in a scale of their own"] = "riffScale", ["guitars' lowest pitch"] = "tuning", ["gliding bass's changes slid into"] = "glideRate"
    };

    /// <summary>The measures that are no genre choice's, which every preset plays as its songs draw.</summary>
    private static readonly HashSet<string> NoChoice =
    [
        "unconventionality", "melody notes stacked", "broken sections in a steady pulse", "key changes led into by a chain", "key changes led into by a pivot",
        "key changes led into over a pedal", "key changes led into by a sequence",
        // a silent start the song's rule, whatever its genre; the feet keeping a drum solo's time a fixed coin (DrumSolos.FeetKeepTime),
        // the pattern they keep it with the genre's (drumSoloFeet); a percussion player's share of a drum solo the groove facet's (DrumSolos.KitShare)
        "songs held open at the start", "drum solos whose feet keep time", "drum solos a percussion player takes"
    ];

    /// <summary>
    ///     Whether a preset names the choice a measure is by: a choice's own name, or a family's, the figures' of every
    ///     player (<c>figure.*</c>).
    /// </summary>
    private static bool Names(GenrePresets.Preset preset, string choice) => preset.Choices.Keys.Any(x => x == choice || x.StartsWith(choice + "."));

    /// <summary>The measures that are numbers rather than shares.</summary>
    private static readonly HashSet<string> Numbers =
    [
        "reverb sent", "unconventionality", "melody notes a bar where it plays", "pitched parts' pan spread", "drums' loudness over the melody's", "melody's mean pitch",
        "riff's mean lowest pitch", "rhythm part's mean lowest pitch", "bass's mean lowest pitch", "melody's range a section, semitones", "hat rolls' strokes a beat", "polymeters' cells in 16ths", "soloists' chance of a pickup",
        "soloists' chance of a chromatic approach", "guitars' lowest pitch", "backbeat's lateness, ms", "ghost notes a ghosting bar", "drum pieces a song"
    ];

    /// <summary>
    ///     The device and idiom reports measure a song of every preset and of none, which the review and listening read,
    ///     and every measure's choice is one of the genre's choices.
    /// </summary>
    [Test]
    public async Task TheReports_MeasureASongOfEveryPreset_EachMeasureByAChoiceThereIs()
    {
        Genre?[] genres = [null, ..GenrePresets.All.Select(GenrePresets.Genre)];
        var songs = TestCorpus.InParallel(Enumerable.Range(0, genres.Length), i => TestCorpus.Get(0, new SongOverrides(Genre: genres[i])));
        // every song measured without failing, the idioms' measures too, each a dictionary of the same keys
        var measures = songs.Select(Measure).ToArray();
        var idioms = songs.Select(GenreIdiomsReportTest.Measure).ToArray();
        // and every idiom's target a preset's, of a measure there is, so that a name changed drops none unseen
        foreach (var (preset, targets) in GenreIdiomsReportTest.Targets)
        {
            await Assert.That(GenrePresets.All.Any(x => x.Id == preset)).IsTrue().Because(preset);
            foreach (var target in targets)
                await Assert.That(idioms[0].ContainsKey(target.Measure)).IsTrue().Because($"{preset}: {target.Measure}");
        }
        foreach (var (measure, choice) in ChoiceOf)
        {
            await Assert.That(measures[0].ContainsKey(measure)).IsTrue().Because(measure);
            await Assert.That(GenreChoices.All.Any(x => x.Name == choice || x.Name.StartsWith(choice + "."))).IsTrue().Because($"{measure}: {choice}");
        }
        // and the other way: every measure is a choice's, or none's
        foreach (var measure in measures[0].Keys)
            await Assert.That(ChoiceOf.ContainsKey(measure) || NoChoice.Contains(measure)).IsTrue().Because(measure);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var columns = new List<(string Name, Dictionary<string, double>[] Songs)>
        {
            ("none", TestCorpus.InParallel(Enumerable.Range(0, Count), seed => Measure(TestCorpus.Get(seed))))
        };
        columns.AddRange(GenrePresets.All.Select(preset =>
            (preset.Name + "|" + preset.Id, TestCorpus.InParallel(Enumerable.Range(0, Count), seed => Measure(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(preset))))))));

        bool Inherits(string column, string measure) =>
            column.Split('|') is [_, var id] && ChoiceOf.TryGetValue(measure, out var choice) && !Names(GenrePresets.All.Single(x => x.Id == id), choice);
        // the labels as wide as the longest, and a space, which the review's ledger reads the cells after
        var width = columns[0].Songs[0].Keys.Max(x => x.Length) + 1;
        Console.WriteLine("".PadRight(width) + string.Join("", columns.Select(x => $"{x.Name.Split('|')[0],11}")));
        foreach (var measure in columns[0].Songs[0].Keys)
            Console.WriteLine(measure.PadRight(width) + string.Join("", columns.Select(c =>
                (c.Songs.Select(x => x[measure]).Where(double.IsFinite).DefaultIfEmpty(double.NaN).Average() is var value && Numbers.Contains(measure)
                    ? $"{value:0.00}"
                    : $"{value:P0}") + (Inherits(c.Name, measure) ? "*" : " ") is var cell ? $"{cell,11}" : "")));

        await Task.CompletedTask;
    }
}

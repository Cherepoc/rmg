using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     Stop time and ensemble hits, a stage of the song after it is put together (<see cref="SongStages" />): the band
///     striking together and resting between, under the lines, on a stopped bar's first beat, or on the ground's notes, a
///     kit's kick or a percussion band's conga, in a section's last bar before a louder one.
/// </summary>
internal static class StopTime
{
    /// <summary>What stop time keeps out of: a calling verse, its call and its answer, and a drop's build roll.</summary>
    internal const Hold KeepsOutOf = Hold.Call | Hold.Answer | Hold.Build;

    /// <summary>
    ///     The chance a section of a song that stops plays its appearances' first phrase in stop time, by its form facet: never in the plainest
    ///     songs, now and then past them; a genre's where it names it, the blues' and rock's.
    /// </summary>
    public static ByConvention Chance { get; } = new(0, 0.06, 0.06);

    /// <summary>
    ///     The chance a song stops at all, its sections then drawing stop time and ensemble hits, by its form facet: never in
    ///     the plainest songs, and as often in the wildest as in a middling one, as a band stops in one place or two as a
    ///     feature rather than in section after section (<see cref="GenreChoices.Stops" />).
    /// </summary>
    public static ByConvention SongChance { get; } = new(0, 0.5, 0.5);

    /// <summary>
    ///     The chance a stop-time section's later appearance stops again, its first always stopping: no more apt in a wild song
    ///     than a plain one, a stop being a feature in one place or two; a genre's where it names it, every verse of the blues'.
    /// </summary>
    public static ByConvention ReturnChance { get; } = new(0.3, 0.3, 0.3);

    /// <summary>Whether the song stops at all, from a sequence of its own (<see cref="SongChance" />).</summary>
    internal static bool Stops(SongDecisions song) =>
        song.Stream(SongStream.Stops).TestProbability(SongChance.At(song.Facets[Facet.Form], song.Genre.Chance(GenreChoices.Stops, "songs")));

    /// <summary>How a section's energy leans the chance, through its odds: a quiet section the likelier, a verse more than a chorus.</summary>
    public const double EnergyLean = -1;

    /// <summary>
    ///     The chance a section strikes its last bar before a louder one in ensemble hits, by its form facet: never in the
    ///     plainest songs, now and then past them, as stop time; a genre's where it names it, a funk or a horn band's.
    /// </summary>
    public static ByConvention HitsChance { get; } = new(0, 0.06, 0.06);

    /// <summary>How long a stop-time hit is held at most, in beats.</summary>
    public const double Hit = 1;

    /// <summary>
    ///     How much of a stopped bar's rest, after its hit, the lines must sound through to carry it alone; less, and the
    ///     drum keeping time plays on through the bar.
    /// </summary>
    public const double CarriedShare = 0.5;

    /// <summary>
    ///     Where the song plays in stop time: a stop-time section's first appearance's first phrase, and a later one's by its
    ///     chance, from a sequence of its own for each, but a solo's; its start, end and bar.
    /// </summary>
    /// <remarks>
    ///     Each appearance stops as the editor sets it (<see cref="SongSets.Stops" />), in place of what it drew, its section's
    ///     draw and its return's and the song's, in a song that stops or not, every draw made all the same; but where a solo
    ///     plays, its texture thins its first phrase or an intro builds it, the rule recorded, unset as its texture would be
    ///     with no value set it; recorded with what it drew, once for each appearance; and the phrases it would stop in with
    ///     none set, which the stages deciding by them unset read (<see cref="SongDecisions.Stopping" />).
    /// </remarks>
    internal static ((double Start, double End, double BarDuration)[] Phrases, (double Start, double End, double BarDuration)[] Unset, ImmutableArray<SectionValueTrace> Values) Phrases(SongDecisions song)
    {
        // in a song that stops at all, every section drawn all the same
        var stops = Stops(song);
        var stopping = song.Variants.ToDictionary(variant => variant, variant =>
        {
            var section = song.SectionOf(variant);
            var chance = section.EnergyTilt
                .Chance(Chance.At(section.Facets[Facet.Form], song.Genre.Chance(GenreChoices.StopTime, "sections")), EnergyLean);
            return song.Stream(SongStream.StopTime, variant).TestProbability(chance) && stops;
        });
        // but the first section where an intro brings the band in part by part over it, whose parts not in yet would leave
        // its hits to none
        var intro = song.Form.Map.Intro;
        var built = intro.Kind == IntroKind.Entries && !intro.Window.IsBefore ? song.Form.Map.Sections[0] : null;
        // a later appearance by its chance, drawn for every one
        var sections = song.Form.Map.Sections;
        bool[] again = [..sections.Select((_, i) => song.AppearanceStream(SongStream.StopReturns, i)
            .TestProbability(ReturnChance.At(song.SectionAt(i).Facets[Facet.Form], song.Genre.Chance(GenreChoices.StopTime, "returns"))))];
        bool Stopped(int index) => stopping[song.VariantAt(index)] && (again[index] || song.Form.Map.TimesBefore(index) == 0);
        // and but in a solo, whose soloists play over the band as loud as it was measured, as a push leaves a solo be, and an
        // appearance whose texture leaves parts out of its first phrase, building or opening on one part alone, as the
        // section an intro builds is left; the solos as drawn, which no value set moves
        bool Thinned(int index, bool unset) => (unset ? song.Sections[index].Unset?.Texture ?? song.Sections[index].TextureKind : song.Sections[index].TextureKind)
            is TextureKind.Build or TextureKind.Alone;
        ImmutableArray<SectionValueTrace> values =
        [
            ..sections.Select((x, i) => song.Sets.At(song.AppearancesAt[i]).Switch(SongSets.Stops, "stopTime", x.SectionId, song.KeyOf(x.SectionId), i, Stopped(i),
                (on, unset) => on && (x == built || song.Solos.ContainsKey(i) || Thinned(i, unset)) ? (false, StageRule.Requires) : (on, null)))
        ];
        (double Start, double End, double BarDuration)[] At(Func<SectionValueTrace, SetValue> value) =>
            [..sections.Where((_, i) => value(values[i]).Value == 1).Select(x => (x.Start, Math.Min(x.End, x.Start + x.Meter.PhraseDuration), x.Meter.BarDuration))];
        return (At(x => x.Used), At(x => x.Drawn), values);
    }

    /// <summary>
    ///     Where the band strikes its hits under a drum solo over them, its whole section, a hit every bar or every second
    ///     (<see cref="SoloPlan.HitEvery" />), the drums soloing between, as stop time is played but the solo its carrier;
    ///     only where the drum solos played it (<see cref="Hold.DrumSolo" />), none where they are left out, the drums keeping
    ///     the groove there.
    /// </summary>
    internal static (double Start, double End, double BarDuration)[] SoloHits(SongDecisions song, Holds holds) => song.StopTimeSkipped ? [] :
    [
        ..song.Solos.Where(x => x.Value is { IsDrumSolo: true, HitEvery: > 0 }).Select(x => (Span: song.Form.Map.Sections[x.Key], Plan: x.Value))
            .Where(x => holds.Meets(Hold.DrumSolo, x.Span.Start, x.Span.End))
            .Select(x => (x.Span.Start, x.Span.End, x.Plan.HitStep(x.Span)))
    ];

    /// <summary>
    ///     Where the band strikes ensemble hits: a section's last bar before a louder section, its start, end and bar, but
    ///     where a drop silences or filters it, stop time plays it, a solo plays, an intro brings the band in over it or the
    ///     song ends; a section's decision, from
    ///     a sequence of its own, drawn for every section.
    /// </summary>
    /// <remarks>
    ///     Each section strikes them as the editor sets its variant (<see cref="SongSets.EnsembleHits" />), in place of what it
    ///     drew, its draw and the song's, in a song that stops or not, every draw made all the same, recorded with what it drew,
    ///     once for each variant; none where every appearance of it goes into no louder section, the last, a solo's, a built
    ///     one's, a drop's or one stop time plays the bar of, the rule recorded, unset as stop time would play with no value set;
    ///     and, where only some do, those kept out each by its rule, told rather than recorded; and the bars it would strike with
    ///     none set, which the stages deciding by them unset read (<see cref="SongDecisions.Hitting" />).
    /// </remarks>
    internal static ((double Start, double End, double BarDuration)[] Bars, (double Start, double End, double BarDuration)[] Unset, ImmutableDictionary<SectionVariant, HeldDevice> Values) HitBars(SongDecisions song)
    {
        // in a song that stops at all, every section drawn all the same
        var stops = Stops(song);
        var sections = song.Form.Map.Sections;
        // nor the first section where an intro brings the band in part by part over it, as stop time leaves it
        var intro = song.Form.Map.Intro;
        var built = intro.Kind == IntroKind.Entries && !intro.Window.IsBefore ? 0 : -1;
        // the bar an appearance strikes, its last, where it goes into a louder section, by its place, as stop time plays or
        // would with none set; none where it does not
        (double Start, double End, double BarDuration)? BarOf(int index, bool unset)
        {
            var span = sections[index];
            var bar = span.Bar(span.BarCount - 1);
            return index + 1 < sections.Length && !song.Solos.ContainsKey(index) && index != built && song.LiftsInto(index) && !song.DropsInto(index)
                   && !(unset ? song.Stopping.Unset : song.Stopping.Phrases).Any(s => s.Start < bar.End - 1e-9 && s.End > bar.Start + 1e-9)
                ? (bar.Start, bar.End, span.Meter.BarDuration)
                : null;
        }
        var bars = Enumerable.Range(0, sections.Length).Select(i => BarOf(i, false)).ToArray();
        var unsetBars = Enumerable.Range(0, sections.Length).Select(i => BarOf(i, true)).ToArray();
        var values = song.Variants.ToImmutableDictionary(variant => variant, variant =>
        {
            var drawn = song.Stream(SongStream.EnsembleHits, variant)
                .TestProbability(HitsChance.At(song.SectionOf(variant).Facets[Facet.Form], song.Genre.Chance(GenreChoices.EnsembleHits, "sections"))) && stops;
            int[] own = [..Enumerable.Range(0, sections.Length).Where(i => song.VariantAt(i) == variant)];
            // none where no appearance of it strikes its bar
            bool Refused(bool unset) => own.Length > 0 && own.All(i => (unset ? unsetBars : bars)[i] is null);
            using (song.Recording(variant))
                return new HeldDevice(song.SetsOf(variant).Switch(SongSets.EnsembleHits, "hits", variant.Id, song.KeyOf(variant.Id), null, drawn,
                        (x, unset) => x && Refused(unset) ? (false, StageRule.Requires) : (x, null)),
                    Refused(false) ? ImmutableDictionary<int, StageRule>.Empty : own.Where(i => bars[i] is null).ToImmutableDictionary(i => i, _ => StageRule.Requires));
        });
        (double Start, double End, double BarDuration)[] At(Func<SectionValueTrace, SetValue> value, (double Start, double End, double BarDuration)?[] of) =>
            [..Enumerable.Range(0, sections.Length).Where(i => value(values[song.VariantAt(i)].Value).Value == 1 && of[i] is not null).Select(i => of[i]!.Value)];
        return (At(x => x.Used, bars), At(x => x.Drawn, unsetBars), values);
    }

    /// <summary>
    ///     Stop time: a section's appearances' first phrase, now and then, its band hitting the bar's first beat and resting
    ///     the rest of the bar, a hit held a beat at most, under the lines, the melody's, the counter-melody's and a solo's,
    ///     which go on. A section's decision, from a sequence of its own. A stopped bar is always carried by a part that
    ///     goes on through it: the lines, where they sound through half its rest at least; else the drums keeping time,
    ///     which play on through it; a phrase with a bar neither carries is not stopped, the band playing it as it was. The
    ///     drums play the phrase's last half bar as they have it, a fill there as heavy as a section's leading the band back.
    ///     Ensemble hits alike, a bar of them its band striking the ground's notes there together, the drums
    ///     whatever falls on one; a bar of more than half its 8ths' hits, which leave no rests, not struck. At every hit, stop
    ///     time's, a bar of hits' or a drum solo's, each pitched part but the lines strikes its note sounding there, or one
    ///     just after it, every part letting go of it together.
    /// </summary>
    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        // whether the song stops, as it drew or as a set opens it, as a section's ghosts and pushes are recorded as they play
        var opened = Stops(song) || song.Stopping.Values.Any(x => x.Used.Value == 1) || song.Hitting.Values.Values.Any(x => x.Plays);
        StateTrace.RecordSong(TracePoints.Stops, $"{opened}", opened);
        // but in a calling verse, whose answer stop time would cut to a hit a bar
        var holds = draft.Holds(song);
        // and no hits in a section running a polymeter, whose cycle runs to its end
        var hitBars = song.EnsembleHits.Where(x => !holds.Meets(KeepsOutOf | Hold.Polymeter, x.Start, x.End)).ToImmutableArray();
        var drawn = song.StopTime.Where(x => !holds.Meets(KeepsOutOf, x.Start, x.End)).Concat(hitBars).ToImmutableArray();
        // and a drum solo's hits, the solo carrying them, which are not the song's stop time
        var soloHits = SoloHits(song, holds);
        var phrases = drawn.Concat(soloHits).ToImmutableArray();
        // where a section plays in stop time, as it is played: the starts of its appearances' phrases stopped, a phrase drawn
        // that nothing carries not; recorded as an appearance's own where it is its variant (StateTraceEntry.Appearance)
        void Record(Func<(double Start, double End, double BarDuration), bool> played)
        {
            foreach (var variant in song.Variants)
            {
                using var recording = song.Recording(variant);
                var id = variant.Id;
                SectionSpan[] own = [..song.Form.Map.Sections.Where((_, index) => song.VariantAt(index) == variant)];
                ImmutableArray<double> stops = [..drawn.Where(p => own.Any(x => Math.Abs(p.Start - x.Start) < 1e-9) && played(p)).Select(p => p.Start)];
                StateTrace.RecordSection(TracePoints.StopTime, SectionGenerator.SectionTrace, id, string.Join(", ", stops), stops);
                ImmutableArray<double> struck = [..hitBars.Where(p => own.Any(x => x.IsWithin(p.Start)) && played(p)).Select(p => p.Start)];
                StateTrace.RecordSection(TracePoints.EnsembleHits, SectionGenerator.SectionTrace, id, string.Join(", ", struck), struck);
            }
        }

        if (phrases.Length == 0)
        {
            Record(_ => false);
            StateTrace.RecordSong(TracePoints.StruckBars, "", ImmutableArray<(double Start, double End, ImmutableArray<double> Hits)>.Empty);
            return draft;
        }

        var notes = SongStages.NotesOf(draft);
        // every bar's hits, its first beat's in stop time, the ground's notes in a bar of ensemble hits, a kit's kick or a
        // percussion band's conga
        var grounds = song.Tracks.DrumsOf(DrumRole.Ground).Where(notes.ContainsKey).ToArray();
        var hitStarts = hitBars.Select(x => Math.Round(x.Start, 6)).ToHashSet();
        // the bar's hits up to its end, a short bar's (ShortBars) before the next section's first beat
        double[] HitsOf(double at, double end) => hitStarts.Contains(Math.Round(at, 6))
            ? [..grounds.SelectMany(k => notes[k]).Where(x => x.IsWithin(at, end)).Select(x => x.Position).Distinct().Order()]
            : [at];
        var lines = notes.Where(x => song.Tracks.Definitions[x.Key].Role.Sings()).SelectMany(x => x.Value).ToArray();
        var times = song.Tracks.DrumsOf(DrumRole.Time).Where(notes.ContainsKey).ToHashSet();
        // every stopped bar's carrier: the lines, or the drums keeping time; a phrase with a bar neither carries played as it
        // was, stop time being the phrase's device
        var carriers = new Dictionary<double, Carrier>();
        foreach (var bar in soloHits.SelectMany(Bars))
            carriers[Math.Round(bar.Start, 6)] = Carrier.Solo;
        foreach (var phrase in drawn)
        {
            var bars = new List<(double At, Carrier Carrier)>();
            foreach (var (at, to) in Bars(phrase))
            {
                var from = at + Hit;
                // a bar of hits that leave no rests between them, or of none, not struck
                var hits = HitsOf(at, to);
                if (hits.Length == 0 || hits.Length > EighthsOf(to - at) / 2)
                {
                    bars.Add((at, Carrier.None));
                    continue;
                }

                bars.Add((at, Covered(lines.Where(x => x.Position < to - 1e-9 && x.Position + x.Value.Duration > from + 1e-9)
                                   .Select(x => (Math.Max(from, x.Position), Math.Min(to, x.Position + x.Value.Duration)))) >= CarriedShare * (to - from) - 1e-9
                    ? Carrier.Lines
                    : times.Any(t => notes[t].Any(x => x.Position > at + 1e-6 && x.Position < to - 1e-9)) ? Carrier.Time : Carrier.None));
            }

            var carried = bars.All(x => x.Carrier != Carrier.None);
            foreach (var (at, carrier) in bars)
                carriers[Math.Round(at, 6)] = carried ? carrier : Carrier.None;
        }

        Record(p => carriers[Math.Round(p.Start, 6)] != Carrier.None);
        // every bar struck, stop time's, a bar of hits' or a drum solo's, with its hits, as a test reads them
        if (StateTrace.IsRunning)
        {
            ImmutableArray<(double Start, double End, ImmutableArray<double> Hits)> struckBars =
                [..phrases.SelectMany(Bars).Where(b => carriers[Math.Round(b.Start, 6)] != Carrier.None).Select(b => (b.Start, b.End, HitsOf(b.Start, b.End).ToImmutableArray()))];
            StateTrace.RecordSong(TracePoints.StruckBars, $"{struckBars.Length} bars", struckBars);
        }

        // where a note falls in a struck bar, a bar a part plays through left out: its bar's start and hits, and whether it
        // falls on one of them
        (bool In, double At, double[] Hits, bool OnAHit) Place(double position, int track)
        {
            foreach (var (start, end, bar) in phrases)
                if (Span.Within(position, start, end))
                {
                    var at = start + Math.Floor((position - start + 1e-6) / bar) * bar;
                    var carrier = carriers[Math.Round(at, 6)];
                    if (carrier == Carrier.None || carrier == Carrier.Time && times.Contains(track) || carrier == Carrier.Solo && song.Tracks.Definitions[track].Role == TrackRole.Drum)
                        return (false, 0, [], false);
                    var hits = HitsOf(at, Math.Min(end, at + bar));
                    return (true, at, hits, hits.Any(x => Math.Abs(x - position) < 2e-6));
                }

            return (false, 0, [], false);
        }

        // the drums' fills out of it, from a fill's start to its line, which go on as a drummer fills into the next
        // section, a drum never heard otherwise landing there, and the bass walking with them in a phrase's last half bar
        // and the last half bar of every phrase, the drums leading the band back in, with the fill its line draws there
        var lastHalves = phrases.Select(x => (From: x.End - song.Form.Map.BarBefore(x.End) / 2, To: x.End)).ToArray();
        bool InAFill(double position) => holds.At(Hold.Fill, position) || lastHalves.Any(x => Span.Within(position, x.From, x.To));

        // where the chords change, which a hit strikes the chord of
        var chordChanges = draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).ToArray();
        // the song's loudness at a place, the lift's swell into the next section among it, which a hit struck there carries
        double Loudness(double at) => draft.Timeline.CommonStateTimelineMap.GetEffectiveStateMapAt(at).GetStateValue(StateKinds.Velocity);
        // whether a bass sounds at a place, which a chord leaves its root to (RootlessVoicings)
        var bassSounds = draft.Timeline.CommonStateTimelineMap.GetStateTimeline(CompositionStateKinds.BassSounds);
        bool BassSounds(double at) => bassSounds.GetEffectiveValueAt(at) > 0;
        var result = notes.ToBuilder();
        foreach (var (track, timeline) in notes)
        {
            var role = song.Tracks.Definitions[track].Role;
            if (role.Sings())
                continue;
            // the drums filling, and the bass walking with them, but in a bar of ensemble hits, where it strikes every hit with
            // the band, as a horn band's bass does, the drums alone filling, but where its own walk runs into the next chord
            var walks = role == TrackRole.Bass
                ? timeline.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Walk) > 0).Select(x => (From: x.Position, To: x.Position + x.Value.Duration)).ToArray()
                : [];
            bool InAHitBar(double position) => hitBars.Any(b => Span.Within(position, b.Start, b.End));
            bool Fills(double position) => role == TrackRole.Drum && InAFill(position)
                                           || role == TrackRole.Bass && (InAHitBar(position) ? walks.Any(x => Span.Within(position, x.From, x.To)) : InAFill(position));
            // a pitched part's every hit in a struck bar, stop time's, a bar of ensemble hits or a drum solo's, the note it sounds
            // there, or its last before, struck, of the chord there, never one the chord changed since, and where it sounds none,
            // its first within a hit's length after, before the next hit, of the same chord and not one it plays on through
            // (Fills), so that a part whose note starts before the beat or just after it strikes it with the band, a late
            // entry left out; as loud as the song is there, at the accent its own rhythm gives the hit's place, as the drums'
            // own notes there play theirs (BeatAccent.RestrikeAt); a chord leaving its root to the bass only where the bass
            // sounds at the hit, as a held chord's is (GatedChords.Hold), so that a hit the bass sits out, a fill's kick-out
            // taking it, strikes a voicing keeping its root
            TimelineItem<RealizedNote>? NoteAt(double at, double next, double barStart)
            {
                var change = chordChanges.LastOrDefault(c => c <= at + 1e-6);
                var voiced = timeline.Where(x => !Realizer.LeavesRoot(role, x.Value.State) || BassSounds(at));
                var before = voiced.Where(x => x.Position <= at + 1e-6 && x.Position >= change - 1e-9
                                               && (x.Position >= barStart - 1e-9 || x.Position + x.Value.Duration > barStart + 1e-6)).Select(x => (TimelineItem<RealizedNote>?)x).LastOrDefault();
                return before ?? voiced.Where(x => x.Position > at + 1e-6 && x.Position < Math.Min(next, at + Hit) - 1e-6 && !Fills(x.Position)
                                                   && !chordChanges.Any(c => c > at + 1e-6 && c <= x.Position + 1e-6))
                    .Select(x => (TimelineItem<RealizedNote>?)x).FirstOrDefault();
            }

            IEnumerable<(double At, double Next, double BarStart)> HitsIn((double Start, double End) bar)
            {
                var hits = HitsOf(bar.Start, bar.End);
                return hits.Select((at, i) => (at, i + 1 < hits.Length ? hits[i + 1] : bar.End, bar.Start));
            }

            var struck = role == TrackRole.Drum ? [] : phrases.SelectMany(b => Bars(b).SelectMany(HitsIn))
                .Where(x => Place(x.At, track).In && !Fills(x.At))
                .Select(x => (x.At, x.Next, Note: NoteAt(x.At, x.Next, x.BarStart)))
                .Where(x => x.Note is not null)
                // let go of together, every part's note a hit's length, or to the next hit or the bar's end, never over the next
                // bar's chord; struck open, a scratch's dead stroke or a soloist's ghost at a hit rung with the band
                .Select(x => (Note: BeatAccent.RestrikeAt(x.Note!.Value.Value with { State = x.Note!.Value.Value.State.Except([CompositionStateKinds.PalmMute]) }, song.Form.Map.PlaceOf(x.At).Meter, song.Form.Map.PlaceOf(x.At).Beat), x.At, x.Next, From: x.Note.Value.Position))
                .Select(x => (x.Note with { Duration = Math.Min(Hit, x.Next - x.At) })
                    .WithVelocity(x.Note.Velocity + Loudness(x.At) - Loudness(x.From)).ToTimelineItem(x.At)).ToArray();
            // a note held into a struck phrase, stop time's, a bar of hits or a drum solo's, ending at its first hit
            double? HeldInto(TimelineItem<RealizedNote> note) => role == TrackRole.Drum ? null : phrases
                .Where(b => note.Position < b.Start - 1e-9 && note.Position + note.Value.Duration > b.Start + 1e-6 && Place(b.Start, track).In && !Fills(b.Start))
                .Select(b => (double?)b.Start).FirstOrDefault();
            // a struck bar's own notes given up for those struck, the drums' but on a hit
            result[track] = EventTimeline.Create(timeline.Duration, timeline
                .Where(note => Place(note.Position, track) is not { In: true } place || place.OnAHit && role == TrackRole.Drum || Fills(note.Position))
                .Select(note => Place(note.Position, track).In && !Fills(note.Position)
                    ? (note.Value with { Duration = Math.Min(note.Value.Duration, Hit) }).ToTimelineItem(note.Position)
                    : HeldInto(note) is { } cut ? (note.Value with { Duration = cut - note.Position }).ToTimelineItem(note.Position) : note)
                .Concat(struck)
                .OrderBy(x => x.Position));
        }

        return draft with { Notes = result.ToImmutable(), Stopped = [..phrases.Where(p => carriers[Math.Round(p.Start, 6)] != Carrier.None)] };
    }

    /// <summary>A struck phrase's bars, each its start and end, its last cut at the phrase's end.</summary>
    private static IEnumerable<(double Start, double End)> Bars((double Start, double End, double BarDuration) phrase)
    {
        for (var at = phrase.Start; at < phrase.End - 1e-9; at += phrase.BarDuration)
            yield return (at, Math.Min(phrase.End, at + phrase.BarDuration));
    }

    /// <summary>How many 8ths a bar lasts.</summary>
    private static int EighthsOf(double bar) => (int)Math.Round(bar * 2);

    /// <summary>What goes on through a stopped bar.</summary>
    private enum Carrier
    {
        /// <summary>Nothing, so the phrase is not stopped.</summary>
        None,

        /// <summary>The lines, sounding through half its rest at least.</summary>
        Lines,

        /// <summary>The drums keeping time, playing on through it.</summary>
        Time,

        /// <summary>A drum solo, its drums every one playing on through it.</summary>
        Solo
    }

    /// <summary>How long a set of spans covers, their overlaps once.</summary>
    private static double Covered(IEnumerable<(double From, double To)> spans)
    {
        var (total, reached) = (0.0, double.NegativeInfinity);
        foreach (var (from, to) in spans.OrderBy(x => x.Item1))
        {
            total += Math.Max(0, to - Math.Max(from, reached));
            reached = Math.Max(reached, to);
        }

        return total;
    }
}

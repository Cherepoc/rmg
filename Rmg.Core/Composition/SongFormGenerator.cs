using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     The form of a song around its sections: how it starts and how it ends. It sees the sections before they are put
///     one after another, so it can put bars before and after them, and it tells the fills where the lines are that
///     they mark. An intro puts the first section's drums or a count-in before it, or leaves tracks out of its first
///     phrase, to come in after it. The ending plays the home bar of the last section, whose home is the song's tonic:
///     every track's first note of it, moved to the downbeat and held, the bass on the root and the melody's last note on
///     it too. It decides the form before the sections are generated, and puts the song together after.
/// </summary>
internal sealed class SongFormGenerator
{
    private readonly IGenerationContext _context;

    // the sequence an intro's entries are drawn from, apart from the rest of the form
    private readonly IGenerationContext _introContext;

    // the sequence whether a lift is built to and dropped at is drawn from (FormLayers.Drop)
    private readonly IGenerationContext _dropContext;

    // a drop's kind, silent or filtered, from a sequence of its own
    private readonly IGenerationContext _dropKindContext;

    // whether a build rolls on the snare, from a sequence of its own (FormLayers.BuildRoll)
    private readonly IGenerationContext _buildRollContext;

    // the sequence whether the song opens on one part alone, and which, is drawn from (FormLayers.OpeningAlone)
    private readonly IGenerationContext _openingContext;

    // the genre whose intros and endings the song's are drawn among, where it names them
    private readonly Genre _genre;

    private readonly RhythmicUnconventionality _songRhythm;

    // what every track plays, by its number, so that the form can bring in or leave out the drums or the bass
    private readonly IReadOnlyDictionary<int, TrackRole> _roles;

    // whether the song has drums, which a landing on the final chord plays
    private readonly bool _hasDrums;

    // whether its drums keep time, which a count-in and an intro's entries need, drums that only mark the form playing
    // in its sections alone (DrumMarks)
    private readonly bool _drumsKeepTime;

    // the sequence another intro is drawn from where the song has no chorus for its hook to quote (WithoutHook)
    private readonly IGenerationContext _hookContext;

    // the parts the song plays, one of which it may open on alone
    private readonly IReadOnlySet<TrackRole> _playing;

    // the takes the song is given, which a drop's draws at a line take as the section it leads into has them, by its key
    private readonly SongTakes _takes;
    private readonly Func<int, SectionKey> _keyOf;

    public SongFormGenerator(
        IGenerationContext context,
        IGenerationContext introContext,
        IGenerationContext dropContext,
        IGenerationContext dropKindContext,
        IGenerationContext buildRollContext,
        IGenerationContext openingContext,
        Genre genre,
        RhythmicUnconventionality songRhythm,
        IReadOnlyDictionary<int, TrackRole> roles,
        bool hasDrums,
        bool drumsKeepTime,
        IGenerationContext hookContext,
        IReadOnlySet<TrackRole> playing,
        SongTakes takes,
        Func<int, SectionKey> keyOf
    )
    {
        _context = context;
        _introContext = introContext;
        _dropContext = dropContext;
        _dropKindContext = dropKindContext;
        _buildRollContext = buildRollContext;
        _openingContext = openingContext;
        _genre = genre;
        _songRhythm = songRhythm;
        _roles = roles;
        _hasDrums = hasDrums;
        _drumsKeepTime = hasDrums && drumsKeepTime;
        _hookContext = hookContext;
        _playing = playing;
        _takes = takes;
        _keyOf = keyOf;
    }

    /// <summary>A plan whose hook has no chorus to quote with another of the genre's intros, from a sequence of its own, a count-in where the drums keep time, half of one now and then.</summary>
    public FormPlan WithoutHook(FormPlan plan)
    {
        ImmutableArray<Weighted<IntroKind>> others = [..FormLayers.WeighIntros(_songRhythm.Value, _genre).Where(x => x.Value != IntroKind.Hook && (x.Value != IntroKind.CountIn || _drumsKeepTime))];
        var intro = others.IsEmpty ? IntroKind.Cold : _hookContext.Pick(others);
        // a count-in taken in the hook's place clicking its last two beats as one drawn so would
        return plan with { Intro = intro, HalfCountIn = _hookContext.TestProbability(FormLayers.HalfCountInChance) && intro == IntroKind.CountIn };
    }

    /// <summary>
    ///     What the song's form will be, decided before its sections: its intro and ending, and how they play. The song's
    ///     last section then leads home to the tonic, where the ending lands.
    /// </summary>
    /// <param name="sectionIds">The sections in the song's order.</param>
    public FormPlan Plan(IReadOnlyList<int> sectionIds)
    {
        var intro = _context.Pick(FormLayers.WeighIntros(_songRhythm.Value, _genre));
        var ending = _context.Pick(FormLayers.WeighEndings(_songRhythm.Value, _genre));
        // the entries' window and a count-in's half drawn whatever the intro, so that the draws after them are as many
        var window = _introContext.Pick(FormLayers.WeighWindows(_songRhythm.Value, _genre));
        var halfCountIn = _context.TestProbability(FormLayers.HalfCountInChance) && intro == IntroKind.CountIn;
        // a song without drums that keep time has nobody to count it in, so it starts cold, drawn as it would be all the same
        if (intro == IntroKind.CountIn && !_drumsKeepTime)
            (intro, halfCountIn) = (IntroKind.Cold, false);
        // or one part alone opening it, the band coming in after it, a genre's, from a sequence of its own, over the
        // window drawn for the entries or one of its own: among the parts the song plays, the drums where they keep time
        TrackRole? first = null;
        if (_openingContext.TestProbability(FormLayers.OpeningAlone.At(_songRhythm.Value, _genre.Chance(GenreChoices.OpeningAlone, "songs"))))
        {
            ImmutableArray<Weighted<TrackRole>> parts = [..ByConvention.Weigh(FormLayers.OpeningParts, _songRhythm.Value, _genre.Pool<TrackRole>(GenreChoices.OpeningPart))
                .Where(x => _playing.Contains(x.Value) && (x.Value != TrackRole.Drum || _drumsKeepTime))];
            first = parts.IsEmpty ? null : _openingContext.Pick(parts);
        }

        if (first is not null)
            (intro, window, halfCountIn) = (IntroKind.Entries, intro == IntroKind.Entries ? window : _openingContext.Pick(FormLayers.WeighWindows(_songRhythm.Value, _genre)), false);

        double held = 0, stop = 0;
        double ringOutBars = 0;
        var slowsDown = false;
        if (FormLayers.HasFinalChord(ending))
        {
            // a ringing ending's bars, which the last section's meter makes beats once its sections are drawn
            if (FormLayers.HoldsFinalChord(ending))
                ringOutBars = _context.Pick(FormLayers.RingOutLengths);
            else
                held = FormLayers.ButtonLength;
            if (ending == EndingKind.Stop)
                stop = _context.Pick(FormLayers.StopLengths);
            // a cadenza's run in free time always, slowing as it goes
            slowsDown = FormLayers.HoldsFinalChord(ending) && _context.TestProbability(FormLayers.RitardandoChance) || ending == EndingKind.Cadenza;
        }

        return new FormPlan(intro, window, halfCountIn, first, ending, held, ringOutBars, stop, slowsDown, sectionIds[^1]);
    }

    /// <summary>
    ///     The chorus a hook intro quotes: the song's first, in the first section's bar, where neither a chorus nor an
    ///     intro opens the song; none where it has no such chorus, and the song starts cold.
    /// </summary>
    internal static int? HookOf(IReadOnlyList<int> sectionIds, IReadOnlyDictionary<int, SectionRole> roles, IReadOnlyDictionary<int, Meter> meters)
    {
        if (roles[sectionIds[0]] is SectionRole.Chorus or SectionRole.Intro)
            return null;
        var chorus = sectionIds.Cast<int?>().FirstOrDefault(x => roles[x!.Value] == SectionRole.Chorus);
        return chorus is { } id && meters[id].HasSameBar(meters[sectionIds[0]]) ? id : null;
    }

    /// <summary>
    ///     How long the intro planned plays before the first section, in beats, which a length given takes in: an intro of
    ///     entries in bars of its own, a count-in's bar, or the chorus's first phrase; none for one that starts with it.
    /// </summary>
    /// <param name="first">The first section's meter.</param>
    /// <param name="hook">The meter of the chorus a hook intro quotes; none for another intro.</param>
    internal static double IntroDuration(FormPlan plan, Meter first, Meter? hook) => plan.Intro switch
    {
        IntroKind.Entries when plan.Window.IsBefore => plan.Window.FittedTo(first, 1).Bars * first.BarDuration,
        IntroKind.CountIn => first.BarDuration,
        IntroKind.Hook => (hook ?? throw new ArgumentNullException(nameof(hook))).PhraseDuration,
        _ => 0
    };

    /// <summary>
    ///     A line with the notes of a hook intro at the pitches the chorus it quotes plays them at, as its line placed over
    ///     the song has them afresh, but its last, which leads into the first section; as it is in a song of another intro.
    /// </summary>
    /// <param name="chorus">Where the chorus the intro quotes starts.</param>
    internal static TrackEventStateTimelineMap<StateMap> QuoteHook(TrackEventStateTimelineMap<StateMap> song, int track, SongMap map, double chorus)
    {
        if (map.Intro.Kind != IntroKind.Hook || !song.TrackTimelineMap.TryGetValue(track, out var line))
            return song;
        var notes = line.EventTimeline;
        var origin = map.Origin;
        var heard = notes.Where(x => x.Position > chorus - 1e-9 && x.Position < chorus + origin - 1e-9).ToDictionary(x => Math.Round(x.Position - chorus, 6), x => x.Value);
        var last = notes.Where(x => x.Position < origin - 1e-9).Select(x => x.Position).DefaultIfEmpty(0).Max();
        var quoted = EventTimeline.Create(notes.Duration, notes.Select(x =>
            x.Position < last - 1e-9 && heard.TryGetValue(Math.Round(x.Position, 6), out var played)
                ? x.Value.With(StateKinds.ScaleStep, played.GetStateValue(StateKinds.ScaleStep)).With(StateKinds.Alteration, played.GetStateValue(StateKinds.Alteration)).ToTimelineItem(x.Position)
                : x));
        return song.MapTrackEvents(new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>> { [track] = _ => quoted });
    }

    /// <summary>A section's timeline cut short, its notes after the cut left out and a note held past it held to it.</summary>
    private static TrackEventStateTimelineMap<StateMap> CutShort(TrackEventStateTimelineMap<StateMap> timeline, double duration) =>
        timeline.Trim(duration).MapTrackEvents(timeline.TrackTimelineMap.Keys.ToDictionary(x => x, _ => (Func<EventTimeline<StateMap>, EventTimeline<StateMap>>)(notes =>
            EventTimeline.Create(notes.Duration, notes.Select(x => x.Value.GetStateValue(StateKinds.HeldDuration) is var held && x.Position + held > duration + 1e-9
                ? x.Value.With(StateKinds.HeldDuration, duration - x.Position).ToTimelineItem(x.Position)
                : x)))));

    /// <summary>
    ///     The song put together as planned: the intro's bars, the sections and the ending's bars one after another,
    ///     where each is, what the form changes once they are, the tempo, and the lines the fills mark.
    /// </summary>
    /// <param name="sectionIds">The sections in the song's order.</param>
    /// <param name="appearances">Each appearance's key, in the song's order, its streams' (<see cref="SongMap.Appearances" />).</param>
    /// <param name="identities">Each appearance by what it is, in the song's order, as its takes are read (<see cref="SongTakes.At" />).</param>
    /// <param name="sections">Every section in the song's order, as generated.</param>
    /// <param name="shortBars">The sections whose last bar is cut short wherever they play but at the song's end (<see cref="ShortBars" />).</param>
    /// <param name="hook">The chorus a hook intro quotes, by its section's id (<see cref="HookOf" />); none for another intro.</param>
    /// <param name="riffFirst">Whether the intro plays its riff first, as a later section plays its lines (<see cref="SongDecisions" />).</param>
    public SongAssembly Assemble(FormPlan plan, IReadOnlyList<int> sectionIds, ImmutableArray<long> appearances, ImmutableArray<Appearance> identities, IReadOnlyList<GeneratedSection> sections, IReadOnlySet<int> shortBars, int? hook, bool riffFirst)
    {
        // the meter the song starts in, its first section's, which its intro plays in, and the one it ends in
        var meter = sections[0].Meter;
        var last = sections[^1].Meter;
        var first = sections[0];
        plan = plan with { Window = plan.Window.FittedTo(first.Meter, first.Plays) };
        // the chorus a hook intro quotes, its first appearance (HookOf)
        if (plan.Intro == IntroKind.Hook && hook is null)
            throw new InvalidOperationException("A hook intro was planned for a song without a chorus to quote.");
        var quoted = hook is { } chorus ? sectionIds.Select((x, i) => (Id: x, Index: i)).First(x => x.Id == chorus).Index : 0;
        // an intro of entries before the first section plays its first bars, the parts cleared until they come in
        var windowDuration = plan.Window.Bars * meter.BarDuration;
        var introBlock = plan.Intro switch
        {
            IntroKind.Entries when plan.Window.IsBefore => first.Timeline.Trim(windowDuration),
            IntroKind.CountIn => CreateCountIn(first, plan.HalfCountIn, _roles),
            IntroKind.Hook => sections[quoted].Timeline.Trim(sections[quoted].Meter.PhraseDuration),
            _ => null
        };
        ImmutableArray<IntroEntry> entries = plan.Intro == IntroKind.Entries ? DrawEntries(first, plan.Window, plan.First, riffFirst) : [];

        // the first section starts after the intro's bars, and the ending after the last
        var origin = introBlock?.Duration ?? 0;
        var spans = ImmutableArray.CreateBuilder<SectionSpan>();
        var timelines = new List<TrackEventStateTimelineMap<StateMap>>();
        var start = origin;
        for (var index = 0; index < sections.Count; index++)
        {
            var (id, section) = (sectionIds[index], sections[index]);
            // its last bar cut short before the next section, its notes there with it, a note held past it to its end; but
            // the song's last, and its first where an intro's entries come in over its bars
            var countsBars = index == 0 && plan.Intro == IntroKind.Entries && !plan.Window.IsBefore;
            var cut = shortBars.Contains(id) && index < sections.Count - 1 && !countsBars ? ShortBars.Cut(section.Meter) : 0;
            var timeline = cut > 0 ? CutShort(section.Timeline, section.Timeline.Duration - cut) : section.Timeline;
            spans.Add(new SectionSpan(id, start, timeline.Duration, section.Meter, cut));
            timelines.Add(timeline);
            start += timeline.Duration;
        }

        // the final chord's length in beats, a ringing ending's in the last section's bars
        var held = plan.RingOutBars > 0 ? plan.RingOutBars * last.BarDuration : plan.Held;
        var end = start;
        var endingDuration = plan.Ending switch
        {
            _ when !FormLayers.HasFinalChord(plan.Ending) => 0,
            // a big ending's held chord, and a cadenza's, and its last hit's bar
            EndingKind.Big or EndingKind.Cadenza => held + last.BarDuration,
            // a bar of the last section's meter at least, as the final chord's block is
            _ => Math.Max(held, last.BarDuration)
        };
        var map = new SongMap(
            meter,
            new IntroSpan(plan.Intro, origin, plan.Window, entries, plan.Intro == IntroKind.Hook ? quoted : 0),
            spans.ToImmutable(),
            new EndingSpan(plan.Ending, end, endingDuration, held, plan.Stop, plan.SlowsDown),
            appearances
        );
        StateTrace.RecordSong(TracePoints.SongEnds, $"{plan.Intro} {origin:F2}, {plan.Ending} {endingDuration:F2}", SongEnds.Of(map));

        var blocks = ImmutableArray.CreateBuilder<TrackEventStateTimelineMap<StateMap>>();
        if (introBlock is not null)
            blocks.Add(introBlock);
        blocks.AddRange(timelines);

        ImmutableArray<FillSection> fillSections =
        [
            ..map.Sections.Zip(sections, (span, section) => new FillSection(span.SectionId, span.Duration, section.Rhythm, section.Facets, section.Groove, section.Energy, section.IsPercussionOnly, section.HasDrums, section.Solo is { IsDrumSolo: true }, span.Meter, section.DrumsFrom))
        ];
        var edits = new TimelineEdits(_context, meter, map);
        var lines = FillGenerator.GetSectionLines(fillSections, origin).ToBuilder();
        var songState = StateTimelineMap.Create(end);

        switch (plan.Intro)
        {
            // the drums land where the first section starts, but in a first section whose drums rest
            case IntroKind.CountIn when fillSections[0].HasDrums && fillSections[0].DrumsFrom == 0:
                lines.Insert(0, new FillLine(origin, fillSections[0], fillSections[0], 0, HasFill: false));
                break;
            // the hook's drums fill into the first section, as the chorus's would into the section after it
            case IntroKind.Hook when fillSections[0].HasDrums && fillSections[0].DrumsFrom == 0:
                lines.Insert(0, new FillLine(origin, fillSections[quoted], fillSections[0], 0));
                break;
            case IntroKind.Entries:
            {
                // every part left out of its window until it comes in, and the parts left come in at its end, the
                // drums with a fill and a landing
                var windowStart = plan.Window.IsBefore ? 0 : origin;
                var windowEnd = windowStart + windowDuration;
                foreach (var entry in entries.Where(x => x.Entry > 0))
                foreach (var track in entry.Tracks)
                    edits.Clear(track, windowStart, windowStart + entry.Entry);

                // where the first section's drums play, the drums with a fill and a landing at the window's end; in one
                // whose drums rest, the parts simply come in; a fill in the second half of the bar at most where one part opens the song alone for a bar, which it has
                // to itself until then, as a fill stopping drums that open alone would otherwise leave the bar silent
                if (fillSections[0].HasDrums)
                {
                    // the line the window ends on, at the next section's start where the window is the first section
                    // whole, the drums landing as they land into it, on percussion where its drums are percussion alone;
                    // none where its drums rest there, which no line leads into, as the parts simply come in
                    var room = plan.First is not null && windowDuration <= first.Meter.BarDuration + 1e-9 ? first.Meter.BarDuration / 2 : double.PositiveInfinity;
                    var windowLine = lines.Select((x, i) => (x, i)).FirstOrDefault(x => x.x.Position.IsEqualToByEpsilon(windowEnd), (null!, -1)).i;
                    if (windowLine >= 0)
                        lines[windowLine] = lines[windowLine] with { Weight = 0, HasFill = true, IsLandingForced = true, Room = room };
                    else if (windowEnd < origin + fillSections[0].Duration - 1e-9)
                        lines.Insert(lines.Count(x => x.Position < windowEnd), new FillLine(windowEnd, fillSections[0], fillSections[0], 0, IsLandingForced: true, Room: room));
                }

                break;
            }
        }

        if (FormLayers.HasFinalChord(plan.Ending))
        {
            // a big ending's held chord, then its last hit, a button's; or a cadenza's hold, then its last chord, held its
            // bar by the whole band, as the run it slows into resolves rather than stops
            var (big, cadenza) = (plan.Ending == EndingKind.Big, plan.Ending == EndingKind.Cadenza);
            blocks.Add(cadenza
                ? CreateCadenza(sections[^1], sections.Take(sections.Count - 1), held, _roles)
                : CreateEnding(sections[^1], sections.Take(sections.Count - 1), held, big ? held : endingDuration, _roles));
            if (big || cadenza)
                blocks.Add(CreateEnding(sections[^1], sections.Take(sections.Count - 1), cadenza ? last.BarDuration : FormLayers.ButtonLength, last.BarDuration, _roles));

            if (plan.Ending == EndingKind.Stop)
            {
                // the band stops before the line, every part of it, a soloist too, and the drums land on it with the rest; a
                // pitched part kept silent there once its notes are decided, as a held note struck again at a change would sound
                var stop = end - plan.Stop;
                foreach (var (track, role) in _roles)
                    edits.Rest(track, role, stop, end);
            }

            // the drums land on the final chord, where the song has them, but a cadenza's, which they leave to the melody, on
            // its hit after it, unfilled
            if (_hasDrums)
                lines.Add(cadenza
                    ? new FillLine(end + held, fillSections[^1], fillSections[^1], 0, false, IsLandingForced: true)
                    : new FillLine(end, fillSections[^1], fillSections[^1], 0, plan.Ending != EndingKind.Stop, IsLandingForced: true)
                );

            // a big ending's roll over the held chord, round the toms from the highest, the kick and a crash on every beat,
            // louder as it goes, and the drums landing on its last hit with the band
            if (big && _hasDrums)
            {
                var played = sections.SelectMany(x => x.Timeline.TrackTimelineMap.Keys).ToHashSet();
                var (toms, crash, kick) = (DrumGroups.GetTrackNumber(DrumDefinitions.Tom), DrumGroups.GetTrackNumber(DrumDefinitions.Cymbal),
                    DrumGroups.Kick.Tracks.FirstOrDefault(played.Contains, -1));
                var steps = (int)Math.Round(held / FormLayers.BigRollStep);
                for (var step = 1; step < steps; step++)
                {
                    var (position, velocity) = (end + step * FormLayers.BigRollStep, FormLayers.BuildRollFrom + (FormLayers.BuildRollTo - FormLayers.BuildRollFrom) * step / steps);
                    if (played.Contains(toms))
                        edits.Hit(toms, position, velocity, DrumDefinitions.Tom.Sounds.Length - (step - 1) % DrumDefinitions.Tom.Sounds.Length, sectionIds[^1], HitKind.Build);
                    if (step % (int)Math.Round(1 / FormLayers.BigRollStep) != 0)
                        continue;
                    if (played.Contains(crash))
                        edits.Hit(crash, position, velocity, 1, sectionIds[^1], HitKind.Build);
                    if (kick >= 0)
                        edits.Hit(kick, position, velocity, 0, sectionIds[^1], HitKind.Build);
                }

                lines.Add(new FillLine(end + held, fillSections[^1], fillSections[^1], 0, false, IsLandingForced: true));
            }

            // the bar before a ringing chord slowing, or a cadenza's run over its hold into its hit
            if (plan.SlowsDown)
                songState = songState.MergeWith(cadenza ? CreateRitardando(end + held, end + held, held) : CreateRitardando(end, end + held, last.BarDuration));
        }

        // the start of the last two plays of the last section's pattern, as the map has them, an appearance before the last
        // cut short among them
        var lastTwo = map.Sections.SelectMany(x => x.Patterns.Select(p => p.Start)).TakeLast(2).First();
        // a fading song plays its last section once more, as the song plans it, and fades out over it, over two plays of
        // its pattern at least, a section of one play's pattern played twice
        if (plan.Ending == EndingKind.Fade)
        {
            var fadeStart = Math.Min(spans[^1].Start, lastTwo);
            songState = songState.MergeWith(CreateFade(fadeStart, end));
        }

        // a stripped song plays its last section once more and its pitched parts leave one by one over its last two patterns,
        // the appearances it adds for it covering them, each at a bar in an order drawn, those heard in the last appearance,
        // a soloist too, every track of a part together, a riff's twin with it, the drums alone in the last bars; where the drums rest there, the
        // last part standing leading out
        if (plan.Ending == EndingKind.Strip)
        {
            var stripStart = lastTwo;
            var final = sections[^1];
            // the solo part, whose notes are played later over the melody's, heard where the melody is
            bool Heard(TrackRole role) => role == TrackRole.Solo ? _roles.Values.Contains(role) && Heard(TrackRole.Melody) : !final.Resting.Contains(role) && final.HasNotes(role);
            // each part's place in the order from a draw of its own, so that a part resting there leaves the others' places
            var order = _context.GenerateSeed();
            TrackRole[] parts = [.._roles.Values.Select(x => x.Source()).Where(x => x != TrackRole.Drum && Heard(x)).Distinct().OrderBy(x => new GenerationContext(Seeds.Derive(order, (long)x)).GenerateDouble())];
            var leaving = Heard(TrackRole.Drum) ? parts.Length : Math.Max(0, parts.Length - 1);
            // on the bar lines of the appearances it covers, a short bar's among them
            double[] barLines = [..map.Sections.Where(x => x.End > stripStart + 1e-9).SelectMany(x => Enumerable.Range(0, x.BarCount).Select(b => x.Bar(b).Start)).Where(x => Span.Within(x, stripStart, end))];
            for (var i = 0; i < leaving; i++)
            {
                var exit = barLines[(i + 1) * barLines.Length / (leaving + 1)];
                foreach (var (track, role) in _roles.Where(x => x.Value.Source() == parts[i]))
                    edits.Rest(track, role, exit, end);
            }
        }

        // a lift the drums announce built to and dropped at, now and then, a genre's: the band out for the bar before it, the
        // lines that walk into the section with it, but for the drums' fill into it, and the drums landing on it
        var drop = FormLayers.Drop.At(_songRhythm.Value, _genre.Chance(GenreChoices.Drop, "lifts"));
        var tracks = sections.SelectMany(x => x.Timeline.TrackTimelineMap.Keys).ToHashSet();
        // the snare a build rolls on: the song's electric or acoustic snare, or its clap
        var snare = FormLayers.BuildRollDrums.Select(DrumGroups.GetTrackNumber).FirstOrDefault(tracks.Contains, -1);
        var drops = new HashSet<double>();
        var builds = new List<(double From, double To)>();
        var filtered = new HashSet<double>();
        var kinds = ByConvention.Weigh(FormLayers.DropKinds, _songRhythm.Value, _genre.Pool<DropKind>(GenreChoices.DropKind));
        // every line's drop and its kind from sequences of its own, by its place, drawn before any line is passed over, so
        // that whether another line may drop leaves them as they were
        var (dropSeed, kindSeed, rollSeed) = (_dropContext.GenerateSeed(), _dropKindContext.GenerateSeed(), _buildRollContext.GenerateSeed());
        var roll = FormLayers.BuildRoll.At(_songRhythm.Value, _genre.Chance(GenreChoices.Drop, "rolls"));
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var place = map.PlaceKey(line.Position);
            // as a take of the section the line leads into has them
            GenerationContext Taken(ulong seed, SongStream stream) => new(_takes.ApplyAt(Seeds.Derive(seed, place), stream, map, _keyOf, identities, line.Position, null));
            var dropping = Taken(dropSeed, SongStream.Drops).TestProbability(drop);
            var kind = Taken(kindSeed, SongStream.DropKind).Pick(kinds);
            var rolls = snare >= 0 && Taken(rollSeed, SongStream.BuildRoll).TestProbability(roll);
            if (!line.Lifts || line.Position >= end || !dropping)
                continue;
            // but where the band does not come back on it, the section's first bar leaving every pitched part out, as a
            // texture building it up does
            var landing = map.Sections.Select((x, index) => (x, index)).FirstOrDefault(x => Math.Abs(x.x.Start - line.Position) < 1e-9);
            if (landing.x is { } next && !timelines[landing.index].TrackTimelineMap.Any(x => _roles.TryGetValue(x.Key, out var role) && role != TrackRole.Drum
                    && x.Value.EventTimeline.Any(n => n.Position < next.Meter.BarDuration - 1e-9)))
                continue;
            // the band silent over the bar before it, the bar there is, a short last bar's (ShortBars), or playing on,
            // filtered (MixFilter)
            var gap = line.Position - map.BarBefore(line.Position);
            // the drums' hits kept for their fill, every other part, a soloist's too, kept out of it once the lines walk
            // into the section
            foreach (var (track, role) in _roles.Where(_ => kind == DropKind.Silent))
                edits.Rest(track, role, gap, line.Position);

            // the build: the song's snare rolling over the bars before the silent one, where it rolls, its notes twice as
            // fast each bar and louder as it goes, within the section
            var bar = line.Ending.Meter.BarDuration;
            var (rollFrom, _) = FormLayers.BuildOf(map, line.Position, bar);
            // each bar of the roll at its own rate, every hit counted
            // the snare rolling into the drop whether the drums played the bars before it or not, as a dance track's build
            // brings the drums back over a breakdown
            if (rolls)
                builds.Add((rollFrom, gap));
            if (rolls)
                foreach (var (barStart, barEnd, step) in FormLayers.RollBars(map, gap))
                for (var hit = 0; barStart + hit * step < barEnd - 1e-9; hit++)
                {
                    var position = barStart + hit * step;
                    var share = (position - rollFrom) / (gap - rollFrom);
                    edits.Hit(snare, position, FormLayers.BuildRollFrom + (FormLayers.BuildRollTo - FormLayers.BuildRollFrom) * share, 0, line.Ending.SectionId, HitKind.Build);
                }

            // the drums landing on it, and its build, which a kick-out at it spans
            lines[i] = line with { IsLandingForced = true, Build = rollFrom };
            drops.Add(line.Position);
            if (kind == DropKind.Filtered)
                filtered.Add(line.Position);
            StateTrace.RecordSection(kind == DropKind.Silent ? TracePoints.Drop : TracePoints.FilteredDrop, FillGenerator.DrumsTrace, line.Next.SectionId,
                $"into {line.Position}", line.Position);
        }

        // the band grows louder into a louder section, over the phrase before a drop, at every change of section whether
        // the drums mark it or not, a hook intro's into the first among them
        List<(double Position, FillSection Ending, FillSection Next)> changes = [..map.Sections.Skip(1).Select((x, i) => (x.Start, fillSections[i], fillSections[i + 1]))];
        if (plan.Intro == IntroKind.Hook)
            changes.Insert(0, (origin, fillSections[quoted], fillSections[0]));
        songState = songState.MergeWith(CreateLifts(changes, end, drops, Math.Pow(FormLayers.GenreLiftReach, _genre.Shift(GenreChoices.Dynamics, "lift")), map.BarBefore, map.Sections[0].Start));

        return new SongAssembly(map, blocks.ToImmutable(), lines.ToImmutable(), edits, songState, [..drops.Order()], [..filtered.Order()], [..builds]);
    }

    /// <summary>
    ///     When the parts of the band come in, over an intro's window: those that play in it, in an order drawn part by
    ///     part, each likelier as <see cref="FormLayers.IntroParts" /> weighs it, leaned by the song's rhythm, a part its
    ///     rhythm gives no weight, as the plainest rhythm gives the unconventional ones, after the rest; a drawn
    ///     number of them, at least one and one fewer than all, come in over the window, spread evenly from its start by its
    ///     bars, or by its patterns in a window of the section whole, and the rest together at its end, so that the window
    ///     never plays the whole band.
    /// </summary>
    /// <param name="riffFirst">Whether the riff comes in first after the part the song opens on alone, an intro's a verse plays over.</param>
    internal ImmutableArray<IntroEntry> DrawEntries(GeneratedSection first, IntroWindow window, TrackRole? opening, bool riffFirst)
    {
        var windowDuration = window.Bars * first.Meter.BarDuration;
        // but drums that only mark the form, which play in the sections alone
        var parts = first.Timeline.TrackTimelineMap
            .Where(x => x.Value.EventTimeline.Any(note => note.Position < windowDuration) && (_drumsKeepTime || _roles[x.Key] != TrackRole.Drum))
            .GroupBy(x => GetPart(x.Key, first))
            .ToDictionary(x => x.Key, x => x.Select(y => y.Key).Order().ToImmutableArray());
        var listed = FormLayers.IntroParts.ToDictionary(x => x.Part);
        foreach (var part in parts.Keys.Where(x => !listed.ContainsKey(x)))
            throw new InvalidOperationException($"The intro has no weight for the part {part}.");
        // a window no part plays in, as where a song's only part rests at first, has none to bring in
        if (parts.Count == 0)
            return [];

        // every part that plays comes in: those the rhythm weighs first, then those it gives none, by their own weights
        var playing = FormLayers.IntroParts.Where(x => parts.ContainsKey(x.Part)).ToArray();
        var weighed = playing.Where(x => RhythmicUnconventionality.WeightEnds(x.Weight, x.Lean).At(_songRhythm.Value) > 0).ToArray();
        // in an order by weight, each part's place from a draw of its own, so that a part resting in the window leaves the
        // others' places as they were
        var (orderSeed, countSeed) = (_introContext.GenerateSeed(), _introContext.GenerateSeed());
        double Key(Weighted<IntroPart> x) =>
            Math.Pow(new GenerationContext(Seeds.Derive(orderSeed, (long)x.Value.Role * 16 + (x.Value.DrumRole is { } drum ? (long)drum + 1 : 0))).GenerateDouble(), 1 / x.Weight);
        List<IntroPart> order =
        [
            ..(weighed.Length == 0 ? [] : ByConvention.Weigh(weighed.Select(x => (x.Part, RhythmicUnconventionality.WeightEnds(x.Weight, x.Lean))), _songRhythm.Value)).OrderByDescending(Key).Select(x => x.Value),
            ..playing.Except(weighed).Select(x => new Weighted<IntroPart>(x.Weight, x.Part)).OrderByDescending(Key).Select(x => x.Value)
        ];
        // the part the song opens on alone first, the drums' every one, then a riff a verse plays again, the rest in the order
        // drawn
        var alone = order.Where(x => x.Role == opening).ToArray();
        var riff = riffFirst ? order.Where(x => x.Role == TrackRole.Riff).Except(alone).ToArray() : [];
        order = [..alone, ..riff, ..order.Except(alone).Except(riff)];

        var inWindow = order.Count <= 1 ? order.Count : Generators.Int(1, order.Count)(new GenerationContext(countSeed));
        // a part a pattern over the whole section, or a phrase where it plays its pattern fewer times than parts come in, or
        // a bar where it has fewer phrases than that too
        var (unit, units) = window.Whole
            ? first.Plays >= inWindow ? (first.Meter.PatternDuration, first.Plays)
            : first.Plays * first.Meter.Phrases >= inWindow ? (first.Meter.PhraseDuration, first.Plays * first.Meter.Phrases)
            : (first.Meter.BarDuration, first.Plays * first.Meter.PatternBarCount)
            : (first.Meter.BarDuration, window.Bars);
        return
        [
            ..order.Select((part, i) => new IntroEntry(
                    part,
                    parts[part],
                    // a part opening the song alone for a bar at least
                    Math.Max(i < inWindow ? Math.Floor(i * units / (double)inWindow) * unit : windowDuration,
                        alone.Length > 0 && part.Role != opening ? first.Meter.BarDuration : 0)
                )
            )
        ];
    }

    /// <summary>
    ///     The part of the band a track plays: its role, and a drum's role in the section, a drum bound to a lead its
    ///     lead's, as it plays on the lead's beats and comes in with it.
    /// </summary>
    private IntroPart GetPart(int track, GeneratedSection section)
    {
        if (section.Bindings.TryGetValue(track, out var lead))
            track = lead;
        var role = _roles[track];
        return role == TrackRole.Drum ? new IntroPart(role, section.DrumRoles[track]) : new IntroPart(role);
    }

    /// <summary>
    ///     A bar of clicks on the meter's pulses, or on its second half of them, over the first section's drum state: on the hi-hat's pedal,
    ///     or where the song has no hi-hat, on another dry sound it has (<see cref="FormLayers.CountInSounds" />).
    /// </summary>
    private static TrackEventStateTimelineMap<StateMap> CreateCountIn(
        GeneratedSection first,
        bool isHalf,
        IReadOnlyDictionary<int, TrackRole> roles
    )
    {
        var bar = first.Timeline.Trim(first.Meter.BarDuration);
        // or on the first sound of the song's first drum, such as a percussion song's with none of them
        var (drum, sound) = FormLayers.CountInSounds.FirstOrDefault(x => bar.TrackTimelineMap.ContainsKey(DrumGroups.GetTrackNumber(x.Drum)));
        if (drum is null)
        {
            drum = DrumGroups.GetDrum(bar.TrackTimelineMap.Keys.Where(x => roles[x] == TrackRole.Drum).Min());
            sound = drum.Sounds[0].Code;
        }
        var clickTrack = DrumGroups.GetTrackNumber(drum);
        var pulses = first.Meter.Pulses;
        var click = StateMap.FromStates(
            [
                StateKinds.Velocity.CreateState(FormLayers.CountInVelocity),
                StateKinds.ArticulationIndex.CreateState(drum.GetArticulationIndex(sound))
            ]
        );
        var tracks = bar.TrackTimelineMap
            .Where(x => roles[x.Key] == TrackRole.Drum)
            .Select(x => new KeyValuePair<int, EventStateTimelineMap<StateMap>>(
                    x.Key,
                    x.Value.WithEvents(
                        EventTimeline.Create(
                            first.Meter.BarDuration,
                            // half a bar of clicks where the bar has four pulses or more, since one alone counts nothing in
                            x.Key == clickTrack ? pulses.Skip(isHalf && pulses.Length >= 4 ? pulses.Length / 2 : 0).Select(pulse => click.ToTimelineItem(pulse)) : []
                        )
                    )
                )
            );
        return TrackEventStateTimelineMap.Create(first.Meter.BarDuration, tracks, bar.CommonStateTimelineMap);
    }

    /// <summary>
    ///     A line's note that ends the song, asked to land on its chord's root, which the line places nearest the note
    ///     before (<see cref="LinePattern.Place" />), going on from it rather than starting a phrase afresh, and no pickup,
    ///     though the note it is made of led into a chord, as it has none after it to lead into.
    /// </summary>
    internal static TimelineItem<StateMap> LandOnRoot(TimelineItem<StateMap> note)
    {
        return note.Value
            .With(CompositionStateKinds.LineLanding, (int)ChordArrival.Root)
            .With(CompositionStateKinds.LinePhraseStart, (int)PhraseStart.None)
            .With(CompositionStateKinds.LinePickup, 0)
            .ToTimelineItem(note.Position);
    }

    /// <summary>
    ///     The final chord's arpeggio: struck whole, a broken chord's too, as the band hits it together, and held as long by every
    ///     part, in place of the hold its note had, a pad's to the next change or a phrase's last note's, which would add to it.
    /// </summary>
    private static readonly LayerValue<int> StruckWhole = new(StateDepths.Note, (int)ArpeggioPattern.None);

    /// <summary>A part's notes in the sections before, the latest first: those of the last it played in, from its last.</summary>
    /// <param name="before">The sections before, the latest first.</param>
    private static IEnumerable<TimelineItem<StateMap>> NotesBefore(IEnumerable<GeneratedSection> before, int track) =>
        before.SelectMany(section => section.Timeline.TrackTimelineMap.TryGetValue(track, out var timeline) ? timeline.EventTimeline.Reverse() : []);

    /// <summary>
    ///     The ending's bars: the home bar of the song's last section, every pitched track's first note of it moved to
    ///     the downbeat and held, or its first of the section if it rests in that bar, or its last before the section if
    ///     it rests in all of it, the melody's as its last note, on the root; the drums' state with no notes, for the
    ///     fills to land on; and the bass on the chord's root. The chord the section's home, its first bar's where that is
    ///     its home, as a drawn first chord always is, and the home plain where it starts elsewhere, as chords the editor
    ///     sets it may (<see cref="SongSets.Chords" />).
    /// </summary>
    /// <param name="length">How long the chord is held, in beats.</param>
    /// <param name="duration">How long the ending is, in beats.</param>
    /// <param name="earlierSections">The sections before the last, in the song's order.</param>
    /// <param name="roles">What every track plays, by its number.</param>
    internal static TrackEventStateTimelineMap<StateMap> CreateEnding(
        GeneratedSection lastSection,
        IEnumerable<GeneratedSection> earlierSections,
        double length,
        double duration,
        IReadOnlyDictionary<int, TrackRole> roles
    )
    {
        var homeBar = lastSection.Timeline.Trim(lastSection.Meter.BarDuration);
        // the home bar's chord where it is the home, its own colour, move and scale with it, else the home in the section's
        // scale, unmoved
        var homeCommon = homeBar.CommonStateTimelineMap.GetEffectiveStateMapAt(0).GetStateValue(StateKinds.ChordRoot) == 0
            ? homeBar.CommonStateTimelineMap
            : homeBar.CommonStateTimelineMap.Except([StateKinds.ChordRoot, StateKinds.ChordShift, StateKinds.ScaleAlterations]);
        // every track plays the home bar's chord as its earliest note has it, the downbeat's, whichever note it takes its
        // own state from; where no part plays in the home bar, the home chord as the song last played it, a section's
        // before, rather than the shapes the parts last played, a cadence's among them
        GeneratedSection[] before = [..earlierSections.Reverse()];
        var homeShape = new[] { lastSection }.Concat(before)
            .Select(section => section.Timeline.Trim(section.Meter.BarDuration).TrackTimelineMap
                .Where(x => roles[x.Key] != TrackRole.Drum && x.Value.EventTimeline.Count > 0)
                .OrderBy(x => x.Value.EventTimeline[0].Position)
                .Select(x => x.Value.EventTimeline[0].Value.Subset(StateKinds.ChordShape))
                .FirstOrDefault())
            .FirstOrDefault(x => x is not null) ?? StateMap.Default;
        // every track the song plays, one the last section rests in on the state of the last section it played in
        var tracks = roles.Keys.Select(track => (Key: track, Value: homeBar.TrackTimelineMap.GetValueOrDefault(track)
                                                                ?? before.FirstOrDefault(x => x.Timeline.TrackTimelineMap.ContainsKey(track))?.Timeline.TrackTimelineMap[track]
                                                                    .Trim(lastSection.Meter.BarDuration)))
            .Where(x => x.Value is not null)
            .Select(x =>
            {
                // a track that rests in the home bar plays its first note of the section, or, if it rests all of it,
                // its last note of the sections before, over the home bar's root
                var template = x.Value!.EventTimeline.Where(_ => homeBar.TrackTimelineMap.ContainsKey(x.Key))
                    .Concat(lastSection.Timeline.TrackTimelineMap.TryGetValue(x.Key, out var own) ? own.EventTimeline : [])
                    .Concat(NotesBefore(before, x.Key));
                var notes = roles[x.Key] == TrackRole.Drum
                    ? []
                    : template.Take(1)
                        // on the home chord itself
                        .Select(note => BeatAccent.RestrikeStrongest(note.Value.OnShapeOf(homeShape))
                            .With(CompositionStateKinds.Arpeggio, StruckWhole)
                            .With(StateKinds.HeldDuration, length)
                            .ToTimelineItem(0)
                        )
                        .Select(LandOnRoot);
                return new KeyValuePair<int, EventStateTimelineMap<StateMap>>(
                    x.Key,
                    EventStateTimelineMap.Create(lastSection.Meter.BarDuration, EventTimeline.Create(lastSection.Meter.BarDuration, notes), x.Value.StateTimelineMap)
                );
            }
        );
        // the song's state the home bar's, and past it, where the ending is longer, the home chord's that every part holds,
        // so that a note there, as an imitation entering a bar late, plays over it
        var bar = lastSection.Meter.BarDuration;
        var common = duration > bar + 1e-9
            ? new[] { homeCommon, homeCommon.GetEffectiveStateMapAt(0).ToStateTimelineMap(duration - bar) }.Unroll()
            : homeCommon;
        return TrackEventStateTimelineMap.Merge(
            [
                TrackEventStateTimelineMap.Create(common.Duration, tracks, common),
                TrackEventStateTimelineMap.Create<StateMap>(duration)
            ]
        );
    }

    /// <summary>
    ///     A cadenza's hold: the last chord of the song's last section held for its length by every pitched part the song
    ///     plays, each its last note struck once, whole, its last before the section where it rests all of it, the bass on
    ///     the chord's root; the drums' state with no notes,
    ///     as they leave it; and the melody running over it alone, over the chord as the parts hold it, a note every 8th from its last, the section's or, where it
    ///     rests all of it, the sections' before, each a note of
    ///     its own, its key by its place in the run, that goes on from the one before by a step, a chord's note on the beat and
    ///     its scale's between, going on the way the line goes, aiming along an arch from where the melody aimed to the
    ///     far edge of its range and back, as the line places it (<see cref="LinePattern.Place" />), so that the run sweeps
    ///     through the chord across the range and back into the hit's home chord. The chord's state is the section's at its last change, held throughout.
    /// </summary>
    /// <param name="length">How long the hold is, in beats.</param>
    /// <param name="roles">What every track plays, by its number.</param>
    internal static TrackEventStateTimelineMap<StateMap> CreateCadenza(GeneratedSection lastSection, IEnumerable<GeneratedSection> earlierSections, double length, IReadOnlyDictionary<int, TrackRole> roles)
    {
        GeneratedSection[] before = [..earlierSections.Reverse()];
        var timeline = lastSection.Timeline;
        var changes = timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.ChordChange);
        var lastChord = changes.Count > 0 ? changes.Last().Position : 0;
        var common = timeline.CommonStateTimelineMap.GetEffectiveStateMapAt(lastChord).ToStateTimelineMap(length);
        // the held chord's shape, as the parts that hold it play it from the last change, which the melody's run takes, its
        // last note perhaps over the chord before or a section's before; its own where none plays it
        var shape = timeline.TrackTimelineMap.Where(x => roles[x.Key] is not (TrackRole.Drum or TrackRole.Melody))
            .SelectMany(x => x.Value.EventTimeline.Where(n => n.Position >= lastChord - 1e-9)).OrderBy(x => x.Position)
            .Select(x => x.Value.Subset(StateKinds.ChordShape)).FirstOrDefault();
        // and where no part plays it, as the band rests under a drum solo, the shape the band last played, a section's
        // before, every part coming back for the chord in that one shape
        if (shape is null)
            shape = before.Select(section => section.Timeline.TrackTimelineMap.Where(x => roles[x.Key] is not (TrackRole.Drum or TrackRole.Melody) && x.Value.EventTimeline.Count > 0)
                    .Select(x => x.Value.EventTimeline[^1]).OrderByDescending(x => x.Position).Select(x => x.Value.Subset(StateKinds.ChordShape)).FirstOrDefault())
                .FirstOrDefault(x => x is not null);
        // the 8ths of the hold, the pulses of its meter strong, the bars counted on from the hold's start, a dotted quarter's
        // in 6/8, the 8ths between them weak, as the melody's line ranks them
        var (weak, count) = (MelodyLayers.Line.StrongestWeakRank + 1, (int)Math.Round(length * 2));
        var meter = lastSection.Meter;
        bool OnPulse(int i) => meter.Pulses.Any(p => Math.Abs((i * 0.5).Mod(meter.BarDuration) - p) < 1e-6);
        // how far the run moves where its note aims, an arch from where the melody aimed, its note's aim and its layers' added,
        // to the far edge of its range, the top from below its middle and the bottom from above it, and back
        double Arch(double aimed, int i) => ((aimed > 0 ? -1 : 1) * MelodyLayers.Line.RangeWidth / 2.0 - aimed) * Math.Sin(Math.PI * (i + 1) / (count + 1));
        var tracks = timeline.TrackTimelineMap
            .Where(x => roles[x.Key] != TrackRole.Drum)
            .Select(x =>
            {
                // the part's last note in the section, sounding at its end, or its last before it where it rests all of it,
                // as an ending brings every part back for its chord (CreateEnding), the melody running from it
                var played = x.Value.EventTimeline.Concat(NotesBefore(before, x.Key).Take(1)).ToArray();
                var last = played.Length > 0 ? (x.Value.EventTimeline.Count > 0 ? x.Value.EventTimeline[^1] : played[^1]) : default;
                // where the melody aimed as it last played, its note's aim and its part's and the section's under it, which add
                var aimed = played.Length == 0 ? 0
                    : last.Value.GetStateValue(CompositionStateKinds.LineRegister) + x.Value.StateTimelineMap.GetEffectiveStateMapAt(lastChord).GetStateValue(CompositionStateKinds.LineRegister)
                      + timeline.CommonStateTimelineMap.GetEffectiveStateMapAt(lastChord).GetStateValue(CompositionStateKinds.LineRegister);
                IEnumerable<TimelineItem<StateMap>> notes = played.Length == 0 ? []
                    : roles[x.Key] == TrackRole.Melody
                        ? Enumerable.Range(0, count).Select(i => BeatAccent.Restrike(shape is null ? last.Value : last.Value.OnShapeOf(shape), OnPulse(i) ? 0 : weak, weak)
                            .With(StateKinds.HeldDuration, 0)
                            .With(CompositionStateKinds.LineStep, 1)
                            // going on the way the line goes, a run sweeping until its range turns it
                            .With(CompositionStateKinds.LineTurn, 0.0)
                            .With(CompositionStateKinds.LineRegister, last.Value.GetStateValue(CompositionStateKinds.LineRegister) + Arch(aimed, i))
                            .With(CompositionStateKinds.NoteKey, Seeds.Key(last.Value.GetStateValue(CompositionStateKinds.NoteKey), i + 1))
                            .With(CompositionStateKinds.LineLanding, (int)ChordArrival.Free)
                            .With(CompositionStateKinds.LinePhraseStart, (int)PhraseStart.None)
                            .With(CompositionStateKinds.LinePickup, 0)
                            .ToTimelineItem(i * 0.5))
                        // every part's held note the held chord's shape, as the melody's run takes it, its last note perhaps
                        // struck over the chord before
                        // struck on the hold's downbeat, its strongest beat
                        : [LandOnRoot(BeatAccent.RestrikeStrongest(shape is null ? last.Value : last.Value.OnShapeOf(shape)).With(StateKinds.HeldDuration, length)
                            .With(CompositionStateKinds.Arpeggio, StruckWhole).ToTimelineItem(0))];
                // the part's own state as it plays at the last chord, held throughout
                return new KeyValuePair<int, EventStateTimelineMap<StateMap>>(x.Key,
                    EventStateTimelineMap.Create(length, EventTimeline.Create(length, notes), x.Value.StateTimelineMap.GetEffectiveStateMapAt(lastChord).ToStateTimelineMap(length)));
            });
        return TrackEventStateTimelineMap.Create(length, tracks, common);
    }

    /// <summary>
    ///     The lifts into the louder sections: the band's loudness rising over the bar before a change of section, from
    ///     as loud as it plays to louder by how much more energy the next section has, as far as the ending section's rhythm
    ///     follows its energy, a step every <see cref="FormLayers.FadeStep" />, the next section then as loud as it plays.
    /// </summary>
    /// <param name="bars">How many bars a lift swells over, a genre's, where no drop builds to it.</param>
    /// <param name="barBefore">How long the bar before a position is, a short last bar's (<see cref="SongMap.BarBefore" />).</param>
    /// <param name="changes">The changes of section, in order: where each is, the section it ends and the one it leads into.</param>
    /// <param name="origin">Where the first section starts, which a lift into the second never reaches back past, into an intro's bars; a hook intro's lift into it from the intro.</param>
    private static StateTimelineMap CreateLifts(IReadOnlyList<(double Position, FillSection Ending, FillSection Next)> changes, double end, IReadOnlySet<double> drops, double bars,
        Func<double, double> barBefore, double origin)
    {
        var items = new List<TimelineItem<double>>();
        for (var i = 0; i < changes.Count; i++)
        {
            var (position, ending, next) = changes[i];
            var lift = ending.LiftInto(next);
            if (position >= end || lift <= 0)
                continue;

            // over the last bar of the section it ends, or the phrase before a drop, within the section
            // the last bar as long as it is, a short one's, and whole bars before it
            var reach = drops.Contains(position) ? FormLayers.BuildBars : bars;
            var length = reach >= 1 ? barBefore(position) + (reach - 1) * ending.Meter.BarDuration : reach * barBefore(position);
            // within the section it ends: the change before's, the first section's start, or a hook intro's, which leads into it
            var start = Math.Max(position - length, i > 0 ? changes[i - 1].Position : position > origin + 1e-9 ? origin : 0);
            var count = (int)Math.Round((position - start) / FormLayers.FadeStep);
            items.AddRange(Enumerable.Range(1, count).Select(j => (FormLayers.LiftVelocity * lift * j / count).ToTimelineItem(start + j * FormLayers.FadeStep - FormLayers.FadeStep)));
            items.Add(0.0.ToTimelineItem(position));
            StateTrace.RecordSong(TracePoints.Lift, $"{lift:F2} into {position}", (position, lift));
        }

        IStateTimeline velocity = StateTimeline.Create(end, StateKinds.Velocity, items.OrderBy(x => x.Position)).WithLayer("Lift");
        return new[] { velocity }.ToStateTimelineMap(end);
    }

    /// <summary>The band fading out from the start given to the end, a step every <see cref="FormLayers.FadeStep" />, to silence.</summary>
    private static StateTimelineMap CreateFade(double start, double end)
    {
        var count = (int)Math.Round((end - start) / FormLayers.FadeStep);
        IStateTimeline fade = StateTimeline.Create(
                end,
                StateKinds.Fade,
                Enumerable.Range(0, count).Select(i => (1 - i / (double)count).ToTimelineItem(start + i * FormLayers.FadeStep))
            )
            .WithLayer("Ending");
        return new[] { fade }.ToStateTimelineMap(end);
    }

    /// <summary>The tempo slowing over the bar before the ending, in its steps over the bar whatever its meter, and staying slow to the end.</summary>
    private static StateTimelineMap CreateRitardando(double line, double end, double bar)
    {
        IStateTimeline ritardando = StateTimeline.Create(end, StateKinds.Tempo, FormLayers.RitardandoSteps(line, bar)).WithLayer("Ending");
        return new[] { ritardando }.ToStateTimelineMap(end);
    }
}

/// <summary>What a song's form will be, decided before its sections.</summary>
/// <param name="Window">Where the band comes in part by part, for an intro of entries.</param>
/// <param name="HalfCountIn">Whether a count-in clicks only the last two beats.</param>
/// <param name="First">The part the song opens on alone, the band coming in after it; none for a song opening otherwise.</param>
/// <param name="Held">How long a button's final chord is held, in beats; 0 for a ringing ending's and an ending with none, open or fading.</param>
/// <param name="RingOutBars">How many bars a ringing ending's final chord is held, in the last section's meter; 0 for any other ending.</param>
/// <param name="Stop">How long the band is silent before a stopped ending's chord, in beats.</param>
/// <param name="SlowsDown">Whether the bar before a ringing ending slows down.</param>
/// <param name="TonicHomeSectionId">The section whose home is the song's tonic, the last, which leads home to the ending.</param>
internal sealed record FormPlan(
    IntroKind Intro,
    IntroWindow Window,
    bool HalfCountIn,
    TrackRole? First,
    EndingKind Ending,
    double Held,
    double RingOutBars,
    double Stop,
    bool SlowsDown,
    int TonicHomeSectionId
);

/// <summary>A song put together: where its parts are, its blocks to put one after another, and what the form adds.</summary>
/// <param name="Blocks">The intro, if it has bars of its own, the sections, and the ending, if it has bars of its own.</param>
/// <param name="Lines">The lines the fills mark, in the song's order.</param>
/// <param name="Edits">What the form changes once the blocks are put one after another, such as the bars an intro leaves out.</param>
/// <param name="SongState">How the song's state changes over it, over its own, such as the tempo slowing before an ending, or the band fading out.</param>
/// <param name="Drops">Where a lift drops, the band silent for the bar before it, in the song's order (<see cref="FormLayers.Drop" />).</param>
/// <param name="FilteredDrops">The drops whose bar before the band plays on through the whole mix filtered, rather than silent (<see cref="FormLayers.DropKinds" />).</param>
/// <param name="Builds">Where the snare rolls into a drop, which the stages that play around a fill keep out of (<see cref="Hold.Build" />).</param>
internal sealed record SongAssembly(
    SongMap Map,
    ImmutableArray<TrackEventStateTimelineMap<StateMap>> Blocks,
    ImmutableArray<FillLine> Lines,
    TimelineEdits Edits,
    StateTimelineMap SongState,
    ImmutableArray<double> Drops,
    ImmutableArray<double> FilteredDrops,
    ImmutableArray<(double From, double To)> Builds
);

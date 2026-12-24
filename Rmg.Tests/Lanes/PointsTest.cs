using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Lanes;

/// <summary>
///     The song's lanes given points (<c>plans/track-editor/daw.md</c> §5, step E3a1): a lane's point list in an appearance a set
///     (<see cref="SetKind.Points" />), landed as one more layer of its kind after the stage that makes it, "Song points" for the
///     tempo and the fade and "Mix points" for the mix filter, clamped to the lane's domain; each song starting as no set has it
///     (<see cref="TestCorpus.Unset" />).
/// </summary>
public sealed class PointsTest
{
    internal static SongStructure FormOf(CorpusSong song) => (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

    /// <summary>An appearance's identity, by its place among the song's sections, as its trace records it.</summary>
    internal static Appearance AppearanceAt(CorpusSong song, int index)
    {
        var (ordinal, copy) = ((ImmutableArray<(int Ordinal, int Copy)>)song.Trace.Single(x => x.Point == TracePoints.AppearanceIdentities).Value!)[index];
        return new Appearance(ordinal, copy);
    }

    /// <summary>A lane's point list in an appearance, by its place, its own or its section's for every appearance.</summary>
    internal static Set List(CorpusSong song, int index, string lane, string points, bool own = true) =>
        new(FormOf(song).KeyOf(song.Map.Sections[index].SectionId), LaneEntries.ChoicePrefix + lane, points, null) { Appearance = own ? AppearanceAt(song, index) : null };

    /// <summary>The song made again with the sets given beside its own.</summary>
    internal static CorpusSong With(CorpusSong song, params Set[] sets) => TestCorpus.Get(song.Seed, song.Overrides with { Sets = [..song.Overrides.Sets ?? [], ..sets] });

    private static StateTimeline<double> Played(CorpusSong song, StateKind<double> kind) => song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(kind);

    /// <summary>A kind's value as the song plays it over its value as made without its points, at a place: the factor a multiplicative lane's points come to there.</summary>
    private static double Factor(CorpusSong song, StateKind<double> kind, double at) =>
        Played(song, kind).GetEffectiveValueAt(at) / ((StateTimeline<double>)song.Song.Unadjusted[kind]).GetEffectiveValueAt(at);

    /// <summary>The songs whose middle appearance is long enough to hold the points tested, with its place.</summary>
    internal static IEnumerable<(CorpusSong Song, int Index)> Middles(int count) =>
        TestCorpus.Stream(count).Select(TestCorpus.Unset).Select(x => (x, x.Map.Sections.Length / 2)).Where(x => x.x.Map.Sections[x.Item2].BarCount >= 4);

    /// <summary>
    ///     A song given a list of each lane that takes points is made, its view served, the lanes adjusted served as they would
    ///     play without them too, its sections drawn as they were, as points land after the notes' variants; one given none
    ///     serves no such steps.
    /// </summary>
    [Test]
    public async Task AListOfEachLane_IsMadeAndServed_ItsSectionsDrawnAsTheyWere()
    {
        ImmutableArray<string> taking = [..LaneEntries.All.Where(x => x.Adjustment is not null).Select(x => x.Name)];
        await Assert.That(taking).IsEquivalentTo(["tempo", "swing", "fade", "mixFilter", "velocity", "timing", "tone", "pump", "vibrato", "tremolo", "filterDepth", "autoPan", "reverb", "chorus"]);
        foreach (var (song, index) in Middles(8))
        {
            // and each of the parts' lanes on the bass, the drums' velocity and timing
            ImmutableArray<Set> parts =
            [
                ..taking.Select(LaneEntries.Of).Where(x => x.Owner == LaneOwner.Part).Select(x => List(song, index, $"{x.Name}.bass", "1:1:+1 2:1:-1g")),
                List(song, index, "velocity.drum", "1:1:+0.5"), List(song, index, "timing.drum", "1:1:-20")
            ];
            var given = With(song, [List(song, index, "tempo", "1:1:1.1 2:1:0.9g"), List(song, index, "fade", "1:1:0.5"), List(song, index, "mixFilter", "1:1:+0.5 3:1:-0.25"), ..parts]);
            var lanes = SongViews.Make(given.Song, given.Rendered, given.Trace, given.VariantTrace).Lanes;
            // the song's lanes' unadjusted steps served; a part's are its notes' (E3b1)
            foreach (var name in taking.Where(x => LaneEntries.Of(x).Owner == LaneOwner.Song && x != "swing"))
                await Assert.That(lanes.Single(x => x.Name == name).Unadjusted).IsNotNull().Because($"seed {song.Seed}, {name}");
            await Assert.That(SongViews.Make(song.Song, song.Rendered, song.Trace, song.VariantTrace).Lanes.All(x => x.Unadjusted is null)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(given.Variants.SetEquals(song.Variants)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(given.Song.Edits!.NotApplied.Where(x => x.Choice is not { } choice || !SongSets.IsPoints(choice) || LaneEntries.OfChoice(choice)!.Value.Part is null))
                .IsEquivalentTo(song.Song.Edits!.NotApplied).Because($"seed {song.Seed}");
            // and each part's list applied, or not with the reason its notes give
            await Assert.That(given.Song.Edits!.NotApplied.Where(x => x.Choice is { } choice && SongSets.IsPoints(choice) && LaneEntries.OfChoice(choice)!.Value.Part is not null)
                    .Select(x => (x.Choice, x.Reason)))
                .IsEquivalentTo(Expected(given, index, parts)).Because($"seed {song.Seed}");
        }
    }

    /// <summary>
    ///     The part lists of an appearance, each from its start, that no note of their part takes, with the reason, as the notes the
    ///     points land on give it: a part the song leaves out, one that plays nothing there, a lane whose kind plays on none of its notes, every note one of
    ///     the band's hits for the timing, its line the source's for a line lane, played twice for the auto-pan.
    /// </summary>
    private static IEnumerable<(string?, string)> Expected(CorpusSong song, int index, IEnumerable<Set> lists)
    {
        SongDraft? draft = null;
        SongGenerator.GenerateSong(song.SongSeed, song.Overrides, ImmutableHashSet<string>.Empty, (stage, made) => draft = stage == "Expression" ? made : draft, CancellationToken.None);
        var span = song.Map.Sections[index];
        var role = FormOf(song).Roles[span.SectionId];
        var where = role == SectionRole.Free ? "its section" : $"the {SongDescriptions.RoleName(role).ToLowerInvariant()}";
        foreach (var list in lists)
        {
            var (lane, part) = (LaneEntries.OfChoice(list.Choice)!.Value.Entry, LaneEntries.OfChoice(list.Choice)!.Value.Part!.Value);
            var name = SongDescriptions.PartName(part);
            var tracks = song.Song.TrackDefinitions.Where(x => x.Value.Role == part && draft!.Notes!.ContainsKey(x.Key)).ToArray();
            var all = tracks.SelectMany(x => draft!.Notes![x.Key]).ToArray();
            if (song.Absent.Contains(part))
            {
                yield return (list.Choice, $"the song has no {name}");
                continue;
            }
            if (all.Length == 0)
                continue;
            var inSpan = all.Where(x => x.IsWithin(span.Start, span.End)).ToArray();
            var doubled = inSpan.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Doubled) > 0).ToArray();
            var source = doubled.Length == 0 ? "" : SongDescriptions.PartName((TrackRole)(doubled[0].Value.State.GetStateValue(CompositionStateKinds.Doubled) - 1));
            string? reason = inSpan.Length == 0 ? $"the {name} plays no note in {where}"
                : lane.Follows == LaneFollows.Line && doubled.Length == inSpan.Length ? $"the {name} doubles the {source} in {where}; its notes follow the {source}'s"
                : lane.Plays == LanePlays.OffDefault && inSpan.All(x => x.Value.State.GetState(lane.Kind).IsDefault) ? $"no {lane.Label.ToLowerInvariant()} plays in {where}"
                : lane.SparesHits && inSpan.All(x => song.InStopTimeOrHits(x.Position)) ? $"every note of the {name} in {where} is one of the band's hits, which keep their place"
                : lane.NotForDoubled && tracks[0].Value is PitchInstrumentTrack twice && DoubleTracking.PlaysTwice(part, twice.InstrumentCode, all.Select(x => x.Value))
                    ? $"the {name} is played twice, from side to side, which sweeps no pan"
                    : null;
            if (reason is not null)
                yield return (list.Choice, reason);
        }
    }

    /// <summary>
    ///     A tempo ×1.1 over an appearance plays it 1/1.1 as long in seconds and as long in beats, the rest of the song as it
    ///     was; and the stages after the points read it as played, the fills among them.
    /// </summary>
    [Test]
    public async Task ATempoPoint_PlaysItsAppearanceFaster_AndTheStagesAfterReadIt()
    {
        var beforeFills = SongStages.All[SongStages.All.Select(x => x.Name).ToList().IndexOf("Fills") - 1].Name;
        foreach (var (song, index) in Middles(16))
        {
            var list = List(song, index, "tempo", "1:1:1.1");
            var given = With(song, list);
            var (span, unset) = (given.Map.Sections[index], song.Map.Sections[index]);
            await Assert.That((span.Start, span.Duration)).IsEqualTo((unset.Start, unset.Duration)).Because($"seed {song.Seed}");
            double Seconds(CorpusSong made, double from, double to) => made.Rendered.SecondsAt(to) - made.Rendered.SecondsAt(from);
            await Assert.That(Seconds(given, span.Start, span.End) * 1.1).IsEqualTo(Seconds(song, span.Start, span.End)).Within(1e-6).Because($"seed {song.Seed}");
            await Assert.That(Seconds(given, 0, span.Start)).IsEqualTo(Seconds(song, 0, span.Start)).Within(1e-6).Because($"seed {song.Seed}");
            await Assert.That(Seconds(given, span.End, given.Map.Duration)).IsEqualTo(Seconds(song, span.End, song.Map.Duration)).Within(1e-6).Because($"seed {song.Seed}");

            // the tempo the fills read, as the stage before them hands it on
            StateTimeline<double>? read = null;
            SongGenerator.GenerateSong(given.SongSeed, given.Overrides, ImmutableHashSet<string>.Empty,
                (stage, draft) => read = stage == beforeFills ? draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo) : read, CancellationToken.None);
            foreach (var at in new[] { span.Start, (span.Start + span.End) / 2, span.End - 1e-3 })
                await Assert.That(read!.GetEffectiveValueAt(at)).IsEqualTo(Played(given, StateKinds.Tempo).GetEffectiveValueAt(at)).Because($"seed {song.Seed}, at {at}");
        }
    }

    /// <summary>
    ///     A glide reaches its point in 16ths from the appearance's start, or from the point before, a straight line on its
    ///     lane's axis, a factor's even ratios; a point without g holds to the next, and the appearance's end.
    /// </summary>
    [Test]
    public async Task AGlide_StepsBy16thsFromThePointBefore_AndAPointWithoutGHolds()
    {
        foreach (var (song, index) in Middles(8))
        {
            var given = With(song, List(song, index, "tempo", "2:1:1.2g 3:1:0.9 4:1:1.1g"));
            var span = given.Map.Sections[index];
            var bar = span.Meter.BarDuration;
            double Factor(double at) => PointsTest.Factor(given, StateKinds.Tempo, at);
            await Assert.That(Factor(span.Start)).IsEqualTo(1).Within(1e-9).Because($"seed {song.Seed}");
            // from the start, unadjusted, to 1.2 at bar 2, a step each 16th, held between them
            for (var at = span.Start + 0.25; at < span.Start + bar - 1e-9; at += 0.25)
            {
                var expected = Math.Pow(1.2, (at - span.Start) / bar);
                await Assert.That(Factor(at)).IsEqualTo(expected).Within(1e-9).Because($"seed {song.Seed}, at {at}");
                await Assert.That(Factor(at + 0.2)).IsEqualTo(expected).Within(1e-9).Because($"seed {song.Seed}, after {at}");
            }
            await Assert.That(Factor(span.Start + bar)).IsEqualTo(1.2).Within(1e-9).Because($"seed {song.Seed}");
            // held to bar 3, which steps down at once, and glides from there to bar 4
            await Assert.That(Factor(span.Start + 2 * bar - 1e-3)).IsEqualTo(1.2).Within(1e-9).Because($"seed {song.Seed}");
            await Assert.That(Factor(span.Start + 2 * bar)).IsEqualTo(0.9).Within(1e-9).Because($"seed {song.Seed}");
            await Assert.That(Factor(span.Start + 2 * bar + 0.25)).IsEqualTo(0.9 * Math.Pow(1.1 / 0.9, 0.25 / bar)).Within(1e-9).Because($"seed {song.Seed}");
            await Assert.That(Factor(span.Start + 3 * bar)).IsEqualTo(1.1).Within(1e-9).Because($"seed {song.Seed}");
            await Assert.That(Factor(span.End - 1e-3)).IsEqualTo(1.1).Within(1e-9).Because($"seed {song.Seed}");
            await Assert.That(Factor(span.End)).IsEqualTo(1).Within(1e-9).Because($"seed {song.Seed}");
        }
    }

    /// <summary>A glide on a lane that adds its adjustment, the mix filter's, takes even steps from the point before.</summary>
    [Test]
    public async Task AGlideOnAnAddedLane_TakesEvenSteps()
    {
        var glided = 0;
        foreach (var (song, index) in Middles(16).Where(x => Played(x.Song, CompositionStateKinds.MixClosed).IsDefault))
        {
            var given = With(song, List(song, index, "mixFilter", "1:1:+0.2 2:1:+0.6g"));
            var span = given.Map.Sections[index];
            var bar = span.Meter.BarDuration;
            var played = Played(given, CompositionStateKinds.MixClosed);
            for (var at = span.Start; at < span.Start + bar - 1e-9; at += 0.25)
                await Assert.That(played.GetEffectiveValueAt(at + 0.1)).IsEqualTo(0.2 + 0.4 * (at - span.Start) / bar).Within(1e-9).Because($"seed {song.Seed}, at {at}");
            await Assert.That(played.GetEffectiveValueAt(span.Start + bar)).IsEqualTo(0.6).Within(1e-9).Because($"seed {song.Seed}");
            glided++;
        }
        await Assert.That(glided).IsGreaterThan(4);
    }

    /// <summary>
    ///     A list follows its appearance by its identity where the form is reordered, plays there alone, and never holds past it;
    ///     a list for every appearance of a section plays in each, an appearance's own replacing it there.
    /// </summary>
    [Test]
    public async Task AList_FollowsItsAppearance_AndAnAppearancesOwnReplacesItsSections()
    {
        var (reordered, every) = (0, 0);
        // the plain songs, as an edited one's form is given already
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Unedited(seed, SongOverrides.None)))
        {
            var form = FormOf(song);
            var ids = song.Map.Sections.Select(x => x.SectionId).ToArray();
            if (ids.Select((id, i) => (id, i)).FirstOrDefault(x => ids.Take(x.i).Contains(x.id)) is not { i: > 0 } second || song.Overrides.Form is not null)
                continue;
            // the section's second appearance moved to the front
            var moved = TestCorpus.Get(song.Seed, song.Overrides with
            {
                Form = new GivenForm(form, [new FormPlace(second.i, 0), ..Enumerable.Range(0, form.SectionIds.Length).Where(x => x != second.i).Select(x => new FormPlace(x, 0))]),
                Sets = [List(song, second.i, "tempo", "1:1:1.1")]
            });
            var at = Enumerable.Range(0, moved.Map.Sections.Length).Single(x => moved.Map.Sections[x].SectionId == second.id && AppearanceAt(moved, x) == AppearanceAt(song, second.i));
            await Assert.That(at).IsEqualTo(0).Because($"seed {song.Seed}");
            for (var index = 0; index < moved.Map.Sections.Length; index++)
            {
                var span = moved.Map.Sections[index];
                foreach (var place in new[] { span.Start, (span.Start + span.End) / 2, span.End - 1e-3 })
                    await Assert.That(Factor(moved, StateKinds.Tempo, place)).IsEqualTo(index == at ? 1.1 : 1).Within(1e-9).Because($"seed {song.Seed}, appearance {index}");
            }
            reordered++;

            // every appearance's, and the second's own in its place
            var both = TestCorpus.Unedited(song.Seed, song.Overrides with { Sets = [List(song, second.i, "tempo", "1:1:1.1", own: false), List(song, second.i, "tempo", "1:1:0.9")] });
            for (var index = 0; index < both.Map.Sections.Length; index++)
            {
                var span = both.Map.Sections[index];
                var expected = index == second.i ? 0.9 : span.SectionId == second.id ? 1.1 : 1;
                await Assert.That(Factor(both, StateKinds.Tempo, (span.Start + span.End) / 2)).IsEqualTo(expected).Within(1e-9).Because($"seed {song.Seed}, appearance {index}");
            }
            every++;
        }
        Console.WriteLine($"{reordered} songs reordered, {every} with a list for every appearance");
        await Assert.That(reordered).IsGreaterThan(4);
    }

    /// <summary>
    ///     Of a list of 3 points, one past its appearance's end is not applied, said on the list in the song's edits, and the
    ///     other two play; a list of a part the song leaves out is not applied, with its reason, where the song is decided.
    /// </summary>
    [Test]
    public async Task APointPastItsAppearancesEnd_IsNotApplied_TheOthersPlay_AndAListOfAPartLeftOutIsNot()
    {
        foreach (var (song, index) in Middles(8))
        {
            var span = song.Map.Sections[index];
            var list = List(song, index, "tempo", $"1:1:1.1 2:1:1.2 {span.BarCount + 1}:1:0.8");
            var given = With(song, list);
            var role = SongDescriptions.RoleName(FormOf(song).Roles[span.SectionId]).ToLowerInvariant();
            var reason = FormOf(song).Roles[span.SectionId] == SectionRole.Free ? "1 of 3 points past its section's end" : $"1 of 3 points past the {role}'s end";
            await Assert.That(given.Song.Edits!.NotApplied.Except(song.Song.Edits!.NotApplied).Select(x => (x.Edit, x.Reason, x.Section, x.Choice, x.Appearance)))
                .IsEquivalentTo([("set", reason, (long?)list.Section.Value, (string?)list.Choice, list.Appearance)]).Because($"seed {song.Seed}");
            await Assert.That(Factor(given, StateKinds.Tempo, span.Start)).IsEqualTo(1.1).Within(1e-9).Because($"seed {song.Seed}");
            await Assert.That(Factor(given, StateKinds.Tempo, span.End - 1e-3)).IsEqualTo(1.2).Within(1e-9).Because($"seed {song.Seed}");
        }

        // a point past its bar's end in 4/4, the next bar's first beat beside it played; and one a meter edit leaves past its bar
        var (fours, threes) = (0, 0);
        foreach (var (song, index) in Middles(16).Where(x => Math.Abs(x.Song.Map.Sections[x.Index].Meter.BarDuration - 4) < 1e-9))
        {
            var span = song.Map.Sections[index];
            var where = FormOf(song).Roles[span.SectionId] == SectionRole.Free ? "in its section" : $"in the {SongDescriptions.RoleName(FormOf(song).Roles[span.SectionId]).ToLowerInvariant()}";
            var list = List(song, index, "tempo", "1:5:1.1 2:1:1.2");
            var given = With(song, list);
            await Assert.That(given.Song.Edits!.NotApplied.Except(song.Song.Edits!.NotApplied).Select(x => x.Reason)).IsEquivalentTo([$"1 of 2 points past its bar's end {where}"]).Because($"seed {song.Seed}");
            await Assert.That(Factor(given, StateKinds.Tempo, span.Start + 4 - 1e-3)).IsEqualTo(1).Within(1e-9).Because($"seed {song.Seed}");
            await Assert.That(Factor(given, StateKinds.Tempo, span.Start + 4)).IsEqualTo(1.2).Within(1e-9).Because($"seed {song.Seed}");
            fours++;

            var held = List(song, index, "tempo", "3:4:1.1");
            await Assert.That(With(song, held).Song.Edits!.NotApplied.Except(song.Song.Edits!.NotApplied)).IsEmpty().Because($"seed {song.Seed}");
            var meter = new Set(FormOf(song).KeyOf(span.SectionId), SongSets.Meter.Name, "3/4", null);
            var (metered, both) = (With(song, meter), With(song, meter, held));
            if (Math.Abs(both.Map.Sections[index].Meter.BarDuration - 3) > 1e-9 || both.Map.Sections[index].BarCount < 3)
                continue;
            await Assert.That(both.Song.Edits!.NotApplied.Except(metered.Song.Edits!.NotApplied).Select(x => x.Reason)).IsEquivalentTo([$"1 of 1 points past its bar's end {where}"]).Because($"seed {song.Seed}");
            threes++;
        }
        Console.WriteLine($"{fours} appearances in 4/4 given a point past their bar, {threes} of them past it in 3/4");
        await Assert.That(fours).IsGreaterThan(2);
        await Assert.That(threes).IsGreaterThan(0);

        // a list for every appearance names the ones it is short in
        var every = 0;
        foreach (var song in TestCorpus.Stream(16).Select(TestCorpus.Unset))
        {
            var form = FormOf(song);
            if (song.Map.Sections.Select((x, i) => (x.SectionId, i)).GroupBy(x => x.SectionId).FirstOrDefault(x => x.Count() >= 2 && form.Roles[x.Key] != SectionRole.Free) is not { } repeated)
                continue;
            var spans = repeated.Select(x => song.Map.Sections[x.i]).ToArray();
            var list = List(song, repeated.First().i, "tempo", $"1:1:1.1 {spans.Max(x => x.BarCount) + 1}:1:0.8", own: false);
            var name = SongDescriptions.RoleName(form.Roles[repeated.Key]).ToLowerInvariant();
            string[] ordinals = ["1st", "2nd", "3rd", "4th", "5th", "6th"];
            var given = With(song, list);
            await Assert.That(given.Song.Edits!.NotApplied.Except(song.Song.Edits!.NotApplied).Select(x => x.Reason))
                .IsEquivalentTo([string.Join("; ", spans.Select((_, i) => $"1 of 2 points past the {ordinals[i]} {name}'s end"))]).Because($"seed {song.Seed}");
            every++;
        }
        await Assert.That(every).IsGreaterThan(2);

        // a part's list, which takes points with the notes' landing, decided where the song is: not applied as its part is not
        var absent = TestCorpus.Stream(16).Select(TestCorpus.Unset).First(x => x.Absent.Any(p => p != TrackRole.RiffTwin));
        var part = absent.Absent.First(x => x != TrackRole.RiffTwin);
        var velocity = List(absent, 0, $"velocity.{GenreChoices.Name(part.ToString())}", "1:1:+0.3");
        var decided = SongDecisions.Draw(absent.SongSeed, absent.Overrides with { Sets = [velocity] }, false, CancellationToken.None);
        await Assert.That(decided.Edits.NotApplied.Select(x => (x.Reason, x.Choice, x.Part)))
            .Contains(($"the song has no {SongDescriptions.PartName(part)}", (string?)velocity.Choice, (string?)GenreChoices.Name(part.ToString())));
    }

    /// <summary>
    ///     A layer of points clamped to its lane's domain: a fade where the value as made is 0 stays 0, one doubled past 1 comes to
    ///     1, and one within its domain is adjusted as given.
    /// </summary>
    [Test]
    public async Task AFadeWhereTheValueIs0_Stays0_AndOneAdjustedPastItsDomain_IsClamped()
    {
        var made = StateTimeline.Create(12, StateKinds.Fade, [0.4.ToTimelineItem(0), 0.0.ToTimelineItem(4), 0.8.ToTimelineItem(8)]);
        var layer = LanePoints.Layer(StateKinds.Fade, made, [(0, 2.0), (12, 1.0)], LaneEntries.Of("fade").Domain!.Value, 12);
        var played = StateTimeline.Merge([made, layer]);
        await Assert.That(played.GetEffectiveValueAt(1)).IsEqualTo(0.8).Within(1e-12);
        await Assert.That(played.GetEffectiveValueAt(5)).IsEqualTo(0);
        await Assert.That(played.GetEffectiveValueAt(9)).IsEqualTo(1).Within(1e-12);
        // and an adjustment that changes nothing writes nothing
        await Assert.That(LanePoints.Layer(StateKinds.Fade, made, [(0, 1.0), (12, 1.0)], (0, 1), 12).Count).IsEqualTo(0);
    }

    /// <summary>
    ///     A mix filter point where the song draws none closes the mix there and nowhere else; one where a filtered drop closes it
    ///     all the way comes to it, never past.
    /// </summary>
    [Test]
    public async Task AMixFilterPoint_ClosesTheMixThereAlone_AndIsClampedInAFilteredDrop()
    {
        var plain = 0;
        foreach (var (song, index) in Middles(16).Where(x => Played(x.Song, CompositionStateKinds.MixClosed).IsDefault))
        {
            var given = With(song, List(song, index, "mixFilter", "1:1:+0.5"));
            var span = given.Map.Sections[index];
            await Assert.That(Played(given, CompositionStateKinds.MixClosed).Select(x => (x.Position, x.Value))).IsEquivalentTo([(span.Start, 0.5), (span.End, 0.0)]).Because($"seed {song.Seed}");
            plain++;
        }
        await Assert.That(plain).IsGreaterThan(4);

        var (dropped, clamped) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("techno"))))))
        foreach (var drop in song.Trace.Where(x => x.Point == TracePoints.FilteredDrop).Select(x => (double)x.Value!).Take(1))
        {
            var index = Enumerable.Range(0, song.Map.Sections.Length).Single(x => Math.Abs(song.Map.Sections[x].End - drop) < 1e-9);
            var span = song.Map.Sections[index];
            var given = With(song, List(song, index, "mixFilter", $"{span.BarCount}:1:+0.5"));
            var (made, played) = (Played(song, CompositionStateKinds.MixClosed), Played(given, CompositionStateKinds.MixClosed));
            foreach (var at in made.Positions.Where(x => x >= span.LastBar - 1e-9 && x < span.End - 1e-9))
            {
                await Assert.That(played.GetEffectiveValueAt(at)).IsEqualTo(Math.Min(1, made.GetEffectiveValueAt(at) + 0.5)).Within(1e-9).Because($"seed {song.Seed}, at {at}");
                clamped += made.GetEffectiveValueAt(at) > 0.5 ? 1 : 0;
            }
            await Assert.That(played.All(x => x.Value <= 1)).IsTrue().Because($"seed {song.Seed}");
            dropped++;
        }
        Console.WriteLine($"{plain} songs' mixes closed by a point, {dropped} filtered drops given one, {clamped} of their steps clamped");
        await Assert.That(dropped).IsGreaterThan(0);
        await Assert.That(clamped).IsGreaterThan(0);
    }

    /// <summary>The checks of a point list: each refusal, a drums' reverb list and two points at one place among them, and the lists that are some.</summary>
    [Test]
    public async Task APointList_IsChecked_EachRefusalSaid()
    {
        var chorus = new SectionKey(~(long)SectionRole.Chorus);
        void Check(string lane, string? points, double? value = null) => new SongOverrides(Sets: [new Set(chorus, LaneEntries.ChoicePrefix + lane, points, value)]).Check();
        foreach (var (lane, points, refusal) in new (string, string?, string)[]
                 {
                     ("sparkle", "1:1:1.1", "is no lane"),
                     ("legato.melody", "1:1:1", "read-only"),
                     ("tempo.bass", "1:1:1.1", "is not a lane of the bass"),
                     ("velocity", "1:1:+0.3", "is not a lane of the song"),
                     ("reverb.drum", "1:1:+10", "is not a lane of the drums"),
                     ("velocity.bass", "1:1:+1.5", "adjust it from -1 to 1"),
                     ("timing.melody", "1:1:+60", "adjust it from -50 to 50"),
                     ("velocity.riffTwin", "1:1:+0.3", "velocity.riffTwin takes no points: it follows the riff's."),
                     ("timing.riffTwin", "1:1:+20", "timing.riffTwin takes no points: it follows the riff's."),
                     ("swing.bass", "1:1:+0.1", "is not a lane of the bass"),
                     ("swing", "1:1:+0.3", "adjust it from -0.25 to 0.25"),
                     ("tempo", null, "by its option alone"),
                     ("tempo", "", "by its option alone"),
                     ("tempo", "-1:1:1.1", "by its option alone"),
                     ("tempo", "0:1:1.1", "by its option alone"),
                     ("tempo", "1:0.5:1.1", "by its option alone"),
                     ("tempo", "one:1:1.1", "by its option alone"),
                     ("tempo", "1:1:+1.1", "by its option alone"),
                     ("tempo", "1:1:1.1  2:1:1.1", "by its option alone"),
                     ("tempo", "1:1:2.5", "adjust it from 0.5 to 2"),
                     ("tempo", "1:1:0.4", "adjust it from 0.5 to 2"),
                     ("mixFilter", "1:1:+1.5", "adjust it from -1 to 1"),
                     ("tempo", "1:1:1.1 1:1:0.9g", "one point at a place")
                 })
            await Assert.That(() => Check(lane, points)).Throws<ArgumentException>().WithMessageContaining(refusal).Because($"{lane} {points}");
        await Assert.That(() => Check("tempo", "1:1:1.1", 1)).Throws<ArgumentException>();
        // one list at an address, its points whatever they are
        await Assert.That(() => new SongOverrides(Sets: [new Set(chorus, "lane.tempo", "1:1:1.1", null), new Set(chorus, "lane.tempo", "2:1:1.1", null)]).Check()).Throws<ArgumentException>();

        Check("tempo", "1:1:1.1 3:2.25:0.9g");
        Check("fade", "4:1:0.5g");
        Check("swing", "1:1:-0.05 3:1:+0.1g");
        Check("mixFilter", "1:1:+0.5 2:1:-0.25 3:1:0g");
        Check("velocity.bass", "1:1:+0.3 2:1:-0.3g");
        Check("timing.drum", "1:1:-20");
        Check("reverb.riffTwin", "1:1:+64");
        new SongOverrides(Sets: [new Set(chorus, "lane.tempo", "1:1:1.1", null), new Set(chorus, "lane.tempo", "2:1:1.1", null) { Appearance = new Appearance(1, 0) }]).Check();
        await Assert.That(SongSets.PointsOf("1:1:1.1 3:2.25:0.9g", false)!.Value).IsEquivalentTo([new LanePoint(1, 1, 1.1, false), new LanePoint(3, 2.25, 0.9, true)]);
    }

    /// <summary>The hook intro played as a song made with its points: its quote left out where a tempo point moves its chorus's tempo, said on the list, and not where one holds it.</summary>
    private static (Song Song, HookQuote? Hook) Hooked(int seed, SongOverrides overrides)
    {
        HookQuote? hook = null;
        var song = SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), overrides, ImmutableHashSet<string>.Empty, (stage, draft) => hook = stage == "Hook intro" ? draft.Hook : hook,
            CancellationToken.None);
        return (song, hook);
    }

    /// <summary>
    ///     A tempo point that moves the tempo in the chorus's stretch a hook intro quotes leaves the intro out, said on the list;
    ///     one that holds the tempo still writes nothing there, and the intro quotes the chorus as it did; one held at another
    ///     tempo leaves it out, as the chorus no longer starts at the intro's; and the chorus's fade and mix filter points, which
    ///     the intro does not quote, are said on their lists.
    /// </summary>
    [Test]
    public async Task ATempoPointMovingTheHooksChorus_LeavesTheIntroOut_AndOneHoldingItDoesNot()
    {
        var overrides = new SongOverrides(Genre: GenrePresets.With("trap", GenreChoices.Intro, ("hook", 1)));
        var hooked = 0;
        foreach (var seed in Enumerable.Range(0, 32))
        {
            var (song, hook) = Hooked(seed, overrides);
            var map = song.Map!;
            if (hook is not { Quotes: true } || map.Origin - map.Meter.BarDuration < 1.5)
                continue;
            var chorus = map.Sections[hook.Chorus];
            var structure = (SongStructure)TestCorpus.Get(seed, overrides).Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
            Set List(string points) => new(structure.KeyOf(chorus.SectionId), "lane.tempo", points, null);

            var (moved, movedHook) = Hooked(seed, overrides with { Sets = [List("1:2:1.1")] });
            await Assert.That(movedHook!.Quotes).IsFalse().Because($"seed {seed}");
            await Assert.That(moved.Edits!.Overridden.Where(x => x.Choice == "lane.tempo").Select(x => x.Rule))
                .IsEquivalentTo(["the hook intro is left out: the tempo moves in the chorus's first bars"]).Because($"seed {seed}");

            var (held, heldHook) = Hooked(seed, overrides with { Sets = [List("1:1:1 1:3:1")] });
            await Assert.That(heldHook!.Quotes).IsTrue().Because($"seed {seed}");
            await Assert.That(held.Edits!.Overridden.Any(x => x.Choice == "lane.tempo")).IsFalse().Because($"seed {seed}");
            await Assert.That(held.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo).Select(x => (x.Position, x.Value)))
                .IsEquivalentTo(song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo).Select(x => (x.Position, x.Value)), CollectionOrdering.Matching)
                .Because($"seed {seed}");
            // a tempo held still from the stretch's start, but not the intro's: the chorus no longer starts at its tempo
            var (faster, fasterHook) = Hooked(seed, overrides with { Sets = [List("1:1:1.1")] });
            await Assert.That(fasterHook!.Quotes).IsFalse().Because($"seed {seed}");
            await Assert.That(faster.Edits!.Overridden.Where(x => x.Choice == "lane.tempo").Select(x => x.Rule))
                .IsEquivalentTo(["the hook intro is left out: the chorus starts at another tempo than the intro"]).Because($"seed {seed}");

            // the chorus's fade and mix filter points, which the intro does not quote, said on their lists
            Set Lane(string lane, string points) => new(structure.KeyOf(chorus.SectionId), LaneEntries.ChoicePrefix + lane, points, null);
            var (faded, fadedHook) = Hooked(seed, overrides with { Sets = [Lane("fade", "1:1:0.5"), Lane("mixFilter", "1:1:+0.5")] });
            await Assert.That(fadedHook!.Quotes).IsTrue().Because($"seed {seed}");
            await Assert.That(faded.Edits!.Overridden.Where(x => x.Choice!.StartsWith(LaneEntries.ChoicePrefix)).Select(x => (x.Choice, x.Rule)))
                .IsEquivalentTo([("lane.fade", "the hook intro does not play the chorus's fade points"), ("lane.mixFilter", "the hook intro does not play the chorus's mix filter points")])
                .Because($"seed {seed}");
            if (++hooked == 3)
                break;
        }
        await Assert.That(hooked).IsGreaterThan(0);
    }

    /// <summary>
    ///     A list in the first and the last appearance leaves the tempo and the fade before the first and after the last as they
    ///     were: the intro and the ending take lists of their own (<see cref="BracketPointsTest" />); but an intro of entries'
    ///     window, which plays as the first section, its list (<see cref="BracketPointsTest.AnIntroOfEntries_PlaysTheFirstSectionsList_AndAListInItsIntroIsNot" />).
    /// </summary>
    [Test]
    public async Task TheFirstAndTheLastAppearancesLists_LeaveTheIntroAndTheEndingAsTheyWere()
    {
        var (intros, endings) = (0, 0);
        foreach (var song in TestCorpus.Stream(16).Select(TestCorpus.Unset))
        {
            var last = song.Map.Sections.Length - 1;
            var given = With(song, List(song, 0, "tempo", "1:1:1.2"), List(song, last, "tempo", "1:1:0.8"), List(song, 0, "fade", "1:1:0.5"), List(song, last, "fade", "1:1:0.5"));
            foreach (var kind in new[] { StateKinds.Tempo, StateKinds.Fade })
            {
                if (song.Map.Window is null)
                    await Assert.That(Played(given, kind).Where(x => x.Position < song.Map.Origin - 1e-9).Select(x => (x.Position, x.Value)))
                        .IsEquivalentTo(Played(song, kind).Where(x => x.Position < song.Map.Origin - 1e-9).Select(x => (x.Position, x.Value)), CollectionOrdering.Matching).Because($"seed {song.Seed}");
                foreach (var at in Played(song, kind).Positions.Append(song.Map.Ending.Start).Where(x => x >= song.Map.Ending.Start - 1e-9))
                    await Assert.That(Played(given, kind).GetEffectiveValueAt(at)).IsEqualTo(Played(song, kind).GetEffectiveValueAt(at)).Because($"seed {song.Seed}, {kind.Name} at {at}");
            }
            intros += song.Map.Origin > 1e-9 && song.Map.Window is null ? 1 : 0;
            endings += song.Map.Ending.Duration > 1e-9 ? 1 : 0;
        }
        Console.WriteLine($"{intros} of 16 songs with an intro of its own, {endings} with an ending");
        await Assert.That(intros).IsGreaterThan(0);
        await Assert.That(endings).IsGreaterThan(0);
    }

    /// <summary>
    ///     A rule: no stage after a landing changes the kinds it lands, the song's timeline as the landing left it to the last
    ///     stage, so that what a point adjusts plays as adjusted; over songs given a list of each lane, the rare stages after a
    ///     landing among them.
    /// </summary>
    [Test]
    public async Task NoStageAfterALanding_WritesItsKinds()
    {
        var landings = new Dictionary<string, ImmutableArray<IStateKind>>
        {
            ["Song points"] = [..LaneEntries.All.Where(x => x.Landing == LaneLanding.Song).Select(x => x.Kind)],
            ["Mix points"] = [..LaneEntries.All.Where(x => x.Landing == LaneLanding.Mix).Select(x => x.Kind)]
        };
        // and the notes' kinds, on the notes the stages after keep: the same track, onset and pitches before and after, a stage's
        // own notes, a hook intro's quote, a silent start's restrike and a riser, out, as the intro's are before the first section
        ImmutableArray<IStateKind> noteKinds = [..LaneEntries.All.Where(x => x.Landing == LaneLanding.Notes).Select(x => x.Kind)];
        var problems = new List<string>();
        // the songs as drawn, and songs where the rare stages after a landing play: a hook intro, a filtered drop and its riser,
        // a drum solo, a polymeter
        IEnumerable<(CorpusSong Song, int Index)> Forced(SongOverrides overrides) =>
            TestCorpus.Streamed(Enumerable.Range(0, 8), seed => TestCorpus.Unset(TestCorpus.Get(seed, overrides))).Select(x => (x, x.Map.Sections.Length / 2))
                .Where(x => x.x.Map.Sections[x.Item2].BarCount >= 4);
        var songs = Middles(16)
            .Concat(Forced(new SongOverrides(Swing: 0.6)))
            .Concat(Forced(new SongOverrides(Genre: GenrePresets.With("trap", GenreChoices.Intro, ("hook", 1)))))
            .Concat(Forced(new SongOverrides(Genre: GenrePresets.Genre("techno"))))
            .Concat(Forced(new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Form, 1), (Facet.Melody, 1), (Facet.Fills, 1)),
                Genre: GenrePresets.With("rock", GenreChoices.Solos, ("sections", 1), ("hits", 1)))))
            .Concat(Forced(new SongOverrides(Genre: TestCorpus.Always(GenreChoices.Polymeter, "sections"))));
        var ran = new Dictionary<string, int> { ["Hook intro"] = 0, ["Filtered drops"] = 0, ["Risers"] = 0, ["Drum solos"] = 0, ["Polymeter"] = 0 };
        foreach (var (song, index) in songs)
        {
            var part = song.Song.TrackDefinitions.Values.Select(x => x.Role).FirstOrDefault(x => x is TrackRole.Bass or TrackRole.Melody or TrackRole.Chords, TrackRole.Drum);
            var given = With(song, [List(song, index, "tempo", "1:1:1.1 3:1:0.9g"), List(song, index, "fade", "1:1:0.5"), List(song, index, "mixFilter", "1:1:+0.5"), List(song, index, "swing", "1:1:-0.1 3:1:+0.1g"),
                ..LaneEntries.All.Where(x => x.Landing == LaneLanding.Notes && !x.NotFor.Contains(part)).Select(x => List(song, index, $"{x.Name}.{GenreChoices.Name(part.ToString())}", "1:1:+1 2:1:-1g"))]);
            var landed = new Dictionary<IStateKind, string>();
            Dictionary<string, string>? kept = null;
            // each note's key and its notes' kinds, of the notes alone at their key from the first section on
            Dictionary<string, string> Kept(SongDraft draft) => draft.Notes!.SelectMany(t => t.Value.Where(n => n.Position >= song.Map.Origin - 1e-9)
                    .Select(n => (Key: $"{t.Key} {n.Position:R} {string.Join(",", n.Value.Pitches)}", Kinds: $"{n.Value.Velocity:R} {string.Join(" ", noteKinds.Select(k => n.Value.State.GetState(k).Value))}")))
                .GroupBy(x => x.Key).Where(x => x.Count() == 1).ToDictionary(x => x.Key, x => x.Single().Kinds);
            var notes = 0;
            string Items(SongDraft draft, IStateKind kind) =>
                string.Join(";", draft.Timeline.CommonStateTimelineMap.StateTimelines.Where(x => x.StateKind == kind).SelectMany(x => x.Positions.Select(p => $"{p:R}={x.GetEffectiveStateAt(p).Value}")));
            SongGenerator.GenerateSong(given.SongSeed, given.Overrides, ImmutableHashSet<string>.Empty, (stage, draft) =>
            {
                foreach (var (kind, items) in landed)
                    if (Items(draft, kind) != items)
                        problems.Add($"seed {song.Seed}: {stage} writes {kind.Name} after its landing");
                if (landings.TryGetValue(stage, out var kinds))
                    foreach (var kind in kinds)
                        landed[kind] = Items(draft, kind);
                if (kept is not null)
                {
                    var now = Kept(draft);
                    foreach (var (key, values) in kept)
                        if (now.TryGetValue(key, out var after) && after != values)
                            problems.Add($"seed {song.Seed}: {stage} writes a note's points' kinds after their landing, at {key}");
                    kept = now;
                }
                if (stage == "Points")
                    kept = Kept(draft);
                var count = draft.Notes?.Sum(x => x.Value.Count) ?? 0;
                ran["Hook intro"] += stage == "Hook intro" && draft.Hook is { Quotes: true } ? 1 : 0;
                ran["Risers"] += stage == "Risers" && count > notes ? 1 : 0;
                notes = count;
            }, CancellationToken.None);
            bool Traced(string point) => given.Trace.Any(x => x.Point == point && x.Value is not System.Collections.ICollection { Count: 0 });
            ran["Filtered drops"] += Traced(TracePoints.FilteredDrop) ? 1 : 0;
            ran["Drum solos"] += Traced(TracePoints.DrumSolo) ? 1 : 0;
            ran["Polymeter"] += Traced(TracePoints.Polymeter) ? 1 : 0;
            await Assert.That(landed.Count).IsEqualTo(landings.Values.Sum(x => x.Length));
            await Assert.That(kept).IsNotNull();
        }
        Console.WriteLine(string.Join(", ", ran.Select(x => $"{x.Key} in {x.Value} songs")));
        foreach (var (stage, count) in ran)
            await Assert.That(count).IsGreaterThan(0).Because($"{stage} plays in none of the songs");
        await Assert.That(problems).IsEmpty().Because(string.Join("; ", problems.Distinct().Take(5)));
    }
}

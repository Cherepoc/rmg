using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using static Rmg.Tests.Lanes.PointsTest;

namespace Rmg.Tests.Lanes;

/// <summary>
///     The lanes' points in the brackets (<c>plans/track-editor/daw.md</c> §5, step E3d): a list's place the intro before the first
///     section or the ending's final chord after the last, in place of an appearance (<see cref="Set.Bracket" />), placed and landed
///     as an appearance's, the ending's on what its notes carry; a fade's tail its appearances'; an intro of entries the first
///     section's; a bracket the song does not play, and the hook intro's tempo and parts, which it plays as its chorus, not
///     applied, with why.
/// </summary>
public sealed class BracketPointsTest
{
    /// <summary>A lane's point list in a bracket.</summary>
    private static Set In(Bracket bracket, string lane, string points) => new(default, LaneEntries.ChoicePrefix + lane, points, null) { Bracket = bracket };

    /// <summary>The songs of a genre given an intro or an ending, as no set has them.</summary>
    private static IEnumerable<CorpusSong> Songs(string genre, GenreChoice choice, string option, int count) =>
        TestCorpus.Streamed(Enumerable.Range(0, count), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.With(genre, choice, (option, 1))))));

    private static StateTimeline<double> Played(CorpusSong song, StateKind<double> kind) => song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(kind);

    /// <summary>The lists of a song left out, by their choices, with their reasons, brackets and counts.</summary>
    private static IEnumerable<(string? Choice, string Reason, string? Bracket, long? Section, int? Points)> Left(CorpusSong song) =>
        song.Song.Edits!.NotApplied.Where(x => x.Choice is { } choice && SongSets.IsPoints(choice)).Select(x => (x.Choice, x.Reason, x.Bracket, x.Section, x.Points));

    /// <summary>
    ///     A tempo point in a count-in plays the count-in slower, by its factor in seconds, and the song after it as it was; a list
    ///     at a count-in in a cold song is not applied, said on its bracket, every one of its points.
    /// </summary>
    [Test]
    public async Task ATempoPointInACountIn_PlaysIt_AndAListAtTheIntroOfAColdSongIsNot()
    {
        var counted = 0;
        foreach (var song in Songs("rock", GenreChoices.Intro, "countIn", 8))
        {
            var origin = song.Map.Origin;
            if (song.Map.Intro.Kind != IntroKind.CountIn || origin < 1e-9)
                continue;
            var given = With(song, In(Bracket.Intro, "tempo", "1:1:0.8"));
            double Seconds(CorpusSong made, double from, double to) => made.Rendered.SecondsAt(to) - made.Rendered.SecondsAt(from);
            await Assert.That(Seconds(given, 0, origin) * 0.8).IsEqualTo(Seconds(song, 0, origin)).Within(1e-6).Because($"seed {song.Seed}");
            await Assert.That(Seconds(given, origin, given.Map.Duration)).IsEqualTo(Seconds(song, origin, song.Map.Duration)).Within(1e-6).Because($"seed {song.Seed}");
            await Assert.That(Left(given)).IsEmpty().Because($"seed {song.Seed}");
            counted++;
        }
        await Assert.That(counted).IsGreaterThan(0);

        var cold = 0;
        foreach (var song in Songs("rock", GenreChoices.Intro, "cold", 8))
        {
            if (song.Map.Intro.Kind != IntroKind.Cold)
                continue;
            await Assert.That(song.Map.Origin).IsEqualTo(0);
            var given = With(song, In(Bracket.Intro, "tempo", "1:1:0.8 1:3:0.9"), In(Bracket.Intro, "velocity.bass", "1:1:+0.5"));
            await Assert.That(Left(given)).IsEquivalentTo([
                ("lane.tempo", "the song has no intro now", "intro", (long?)null, (int?)2), ("lane.velocity.bass", "the song has no intro now", "intro", null, 1)
            ]).Because($"seed {song.Seed}");
            await Assert.That(Played(given, StateKinds.Tempo).Select(x => (x.Position, x.Value))).IsEquivalentTo(Played(song, StateKinds.Tempo).Select(x => (x.Position, x.Value)), CollectionOrdering.Matching)
                .Because($"seed {song.Seed}");
            cold++;
        }
        await Assert.That(cold).IsGreaterThan(0);
    }

    /// <summary>
    ///     A fade point at the ending's final chord softens it there and nowhere before, and a tempo point there plays on the song's
    ///     own ritardando, the two multiplied, the user's slowing what the song slowed further.
    /// </summary>
    [Test]
    public async Task AFadePointAtTheEndingsFinalChord_PlaysThere_AndATempoPointOnTheRitardando()
    {
        var (ended, slowed) = (0, 0);
        foreach (var song in Songs("rock", GenreChoices.Ending, "ringOut", 8))
        {
            var ending = song.Map.Ending;
            if (ending.Duration < 1e-9)
                continue;
            var given = With(song, In(Bracket.Ending, "fade", "1:1:0.5"), In(Bracket.Ending, "tempo", "1:1:0.9"));
            await Assert.That(Left(given)).IsEmpty().Because($"seed {song.Seed}");
            foreach (var (kind, factor) in new[] { (StateKinds.Fade, 0.5), (StateKinds.Tempo, 0.9) })
            {
                var made = (StateTimeline<double>)given.Song.Unadjusted[kind];
                foreach (var at in new[] { ending.Start, ending.Start + ending.Duration / 2 })
                    await Assert.That(Played(given, kind).GetEffectiveValueAt(at)).IsEqualTo(made.GetEffectiveValueAt(at) * factor).Within(1e-9).Because($"seed {song.Seed}, {kind.Name}");
                foreach (var at in Played(song, kind).Positions.Append(ending.Start - 1e-3).Where(x => x < ending.Start - 1e-9))
                    await Assert.That(Played(given, kind).GetEffectiveValueAt(at)).IsEqualTo(Played(song, kind).GetEffectiveValueAt(at)).Because($"seed {song.Seed}, {kind.Name} at {at}");
            }
            // the song's own ritardando into the chord, kept under the point
            if (ending.SlowsDown)
            {
                await Assert.That(Played(song, StateKinds.Tempo).GetEffectiveValueAt(ending.Start)).IsLessThan(Played(song, StateKinds.Tempo).GetEffectiveValueAt(song.Map.Sections[^1].Start));
                slowed++;
            }
            ended++;
        }
        Console.WriteLine($"{ended} endings, {slowed} slowing into them");
        await Assert.That(ended).IsGreaterThan(0);
    }

    /// <summary>
    ///     The ending's notes play its own list of a lane on top of the sound their part's last notes carry into it from the last
    ///     appearance's list, a +10 reverb on a +40 a +50, the bass's and the chords'; and its line lanes, the velocity, which the
    ///     last appearance's list never reaches. A list whose first point comes after the chord is struck leaves the chord as it
    ///     carries, and is said not applied.
    /// </summary>
    [Test]
    [Arguments(TrackRole.Bass)]
    [Arguments(TrackRole.Chords)]
    public async Task TheEndingsOwnList_AddsToWhatItsNotesCarry_AndItsVelocityTakesOne(TrackRole part)
    {
        var (carried, raised, late) = (0, 0, 0);
        var name = SongSets.NameOfPart(part);
        foreach (var song in Songs("rock", GenreChoices.Ending, "ringOut", 8))
        {
            var (ending, last) = (song.Map.Ending, song.Map.Sections.Length - 1);
            var tracks = song.Song.TrackDefinitions.Where(x => x.Value.Role == part).Select(x => x.Key).ToArray();
            if (ending.Duration < 1e-9 || !tracks.Any(x => song.Song.Notes!.TryGetValue(x, out var notes) && notes.Any(n => n.Position >= ending.Start - 1e-9)))
                continue;
            var (lowest, highest) = LaneEntries.Of("reverb").Domain!.Value;
            // each final chord's note as Expression made it, before the points, and as they played it
            async Task Played(CorpusSong given, double adjustment, bool velocity)
            {
                (SongDraft? Before, SongDraft? After) seen = (null, null);
                SongGenerator.GenerateSong(given.SongSeed, given.Overrides, ImmutableHashSet<string>.Empty, (stage, draft) =>
                {
                    seen.Before = stage == "Expression" ? draft : seen.Before;
                    seen.After = stage == "Points" ? draft : seen.After;
                }, CancellationToken.None);
                // a track whose last note before the ending is in the last appearance, which carries its list
                var section = song.Map.Sections[^1];
                foreach (var track in tracks.Where(x => seen.Before!.Notes!.TryGetValue(x, out var notes) && notes.LastOrDefault(n => n.Position < ending.Start - 1e-9).Position >= section.Start - 1e-9))
                    for (var i = 0; i < seen.Before!.Notes![track].Count; i++)
                    {
                        var (made, played) = (seen.Before.Notes[track][i], seen.After!.Notes![track][i]);
                        if (made.Position < ending.Start - 1e-9 || made.Value.State.GetStateValue(CompositionStateKinds.Doubled) > 0)
                            continue;
                        var reverb = made.Value.State.GetStateValue(CompositionStateKinds.Reverb);
                        await Assert.That(played.Value.State.GetStateValue(CompositionStateKinds.Reverb))
                            .IsEqualTo((int)Math.Round(Math.Clamp(reverb + adjustment, Math.Min(lowest, reverb), Math.Max(highest, reverb)))).Because($"seed {song.Seed}, track {track} at {made.Position}");
                        await Assert.That(played.Value.Velocity).IsEqualTo(velocity ? Math.Min(Math.Max(3, made.Value.Velocity), made.Value.Velocity + 0.3) : made.Value.Velocity).Within(1e-12)
                            .Because($"seed {song.Seed}, track {track} at {made.Position}");
                        raised += velocity ? 1 : 0;
                        late += velocity ? 0 : 1;
                    }
            }

            await Played(With(song, List(song, last, $"reverb.{name}", "1:1:+40"), In(Bracket.Ending, $"reverb.{name}", "1:1:+10"), In(Bracket.Ending, $"velocity.{name}", "1:1:+0.3")), 50, true);
            // a list from after the chord is struck: the chord as it carries the last appearance's, the list said not applied
            var after = With(song, List(song, last, $"reverb.{name}", "1:1:+40"), In(Bracket.Ending, $"reverb.{name}", "1:3:+10"));
            await Played(after, 40, false);
            await Assert.That(Left(after).Single(x => x.Choice == $"lane.reverb.{name}" && x.Bracket == "ending")).IsEqualTo(($"lane.reverb.{name}", $"the {SongDescriptions.PartName(part)} plays no note in the ending from the list's first point on",
                "ending", (long?)null, (int?)1)).Because($"seed {song.Seed}");
            carried++;
        }
        Console.WriteLine($"{carried} songs, {raised} notes of the final chord, {late} under a list after it");
        await Assert.That(raised).IsGreaterThan(0);
    }

    /// <summary>
    ///     An intro of entries plays as the first section: the first section's list lands over its window before it too, its bars
    ///     the section's first; and a list in the intro of such a song is not applied, its points the first section's.
    /// </summary>
    [Test]
    public async Task AnIntroOfEntries_PlaysTheFirstSectionsList_AndAListInItsIntroIsNot()
    {
        var windowed = 0;
        foreach (var song in Songs("rock", GenreChoices.Intro, "entries", 24))
        {
            if (song.Map.Intro.Kind != IntroKind.Entries)
                continue;
            var given = With(song, List(song, 0, "tempo", "1:1:0.8"), In(Bracket.Intro, "fade", "1:1:0.5"));
            await Assert.That(Left(given)).IsEquivalentTo([("lane.fade", "the intro plays as the first section: its points are its", "intro", (long?)null, (int?)1)])
                .Because($"seed {song.Seed}");
            var made = (StateTimeline<double>)given.Song.Unadjusted[StateKinds.Tempo];
            await Assert.That(Played(given, StateKinds.Tempo).GetEffectiveValueAt(song.Map.Origin)).IsEqualTo(made.GetEffectiveValueAt(song.Map.Origin) * 0.8).Within(1e-9).Because($"seed {song.Seed}");
            if (song.Map.Window is null)
                continue;
            await Assert.That(Played(given, StateKinds.Tempo).GetEffectiveValueAt(0)).IsEqualTo(made.GetEffectiveValueAt(0) * 0.8).Within(1e-9).Because($"seed {song.Seed}");
            windowed++;
        }
        Console.WriteLine($"{windowed} intros of entries with a window before the first section");
        await Assert.That(windowed).IsGreaterThan(0);
    }

    /// <summary>
    ///     A point in a fade's tail, the last section played again as it fades, is its appearance's, and plays there; a list in the
    ///     ending of a fading song, which plays no final chord, is not applied.
    /// </summary>
    [Test]
    public async Task APointInAFadesTail_IsItsAppearances_AndTheEndingOfAFadeTakesNone()
    {
        var faded = 0;
        foreach (var song in Songs("rock", GenreChoices.Ending, "fade", 4))
        {
            if (song.Map.Ending.Kind != EndingKind.Fade)
                continue;
            var tail = song.Map.Sections.Length - 1;
            var span = song.Map.Sections[tail];
            await Assert.That(song.Map.Ending.Duration).IsEqualTo(0);
            var given = With(song, List(song, tail, "tempo", "1:1:0.9"), In(Bracket.Ending, "fade", "1:1:0.5"));
            await Assert.That(Left(given)).IsEquivalentTo([("lane.fade", "the song has no final chord now", "ending", (long?)null, (int?)1)]).Because($"seed {song.Seed}");
            var made = (StateTimeline<double>)given.Song.Unadjusted[StateKinds.Tempo];
            await Assert.That(Played(given, StateKinds.Tempo).GetEffectiveValueAt(span.Start)).IsEqualTo(made.GetEffectiveValueAt(span.Start) * 0.9).Within(1e-9).Because($"seed {song.Seed}");
            await Assert.That(Played(given, StateKinds.Fade).Select(x => (x.Position, x.Value))).IsEquivalentTo(Played(song, StateKinds.Fade).Select(x => (x.Position, x.Value)), CollectionOrdering.Matching)
                .Because($"seed {song.Seed}");
            faded++;
        }
        await Assert.That(faded).IsGreaterThan(0);
    }

    /// <summary>
    ///     A tempo point in a hook intro is not applied, the intro playing its chorus's tempo, and the quote stays; nor a part's list,
    ///     the intro playing its chorus's notes; its fade point plays there.
    /// </summary>
    [Test]
    public async Task ATempoPointInAHookIntro_IsNotApplied_AndTheQuoteStays()
    {
        var hooked = 0;
        var overrides = new SongOverrides(Genre: GenrePresets.With("trap", GenreChoices.Intro, ("hook", 1)));
        foreach (var seed in Enumerable.Range(0, 32))
        {
            HookQuote? Quote(SongOverrides given)
            {
                HookQuote? hook = null;
                SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), given, ImmutableHashSet<string>.Empty, (stage, draft) => hook = stage == "Hook intro" ? draft.Hook : hook, CancellationToken.None);
                return hook;
            }
            var song = TestCorpus.Unset(TestCorpus.Get(seed, overrides));
            if (Quote(overrides) is not { Quotes: true })
                continue;
            var given = With(song, In(Bracket.Intro, "tempo", "1:1:0.8 2:1:1.2"), In(Bracket.Intro, "velocity.bass", "1:1:+0.5"), In(Bracket.Intro, "fade", "1:1:0.5"));
            await Assert.That(Quote(given.Overrides)!.Quotes).IsTrue().Because($"seed {seed}");
            await Assert.That(Left(given)).IsEquivalentTo([
                ("lane.tempo", "the hook intro plays its chorus's tempo", "intro", (long?)null, (int?)2), ("lane.velocity.bass", "the hook intro plays its chorus's", "intro", null, 1)
            ]).Because($"seed {seed}");
            await Assert.That(Played(given, StateKinds.Tempo).Select(x => (x.Position, x.Value))).IsEquivalentTo(Played(song, StateKinds.Tempo).Select(x => (x.Position, x.Value)), CollectionOrdering.Matching)
                .Because($"seed {seed}");
            await Assert.That(Played(given, StateKinds.Fade).GetEffectiveValueAt(0)).IsEqualTo(Played(song, StateKinds.Fade).GetEffectiveValueAt(0) * 0.5).Within(1e-9).Because($"seed {seed}");
            await Assert.That(Played(given, StateKinds.Fade).GetEffectiveValueAt(given.Map.Origin)).IsEqualTo(Played(song, StateKinds.Fade).GetEffectiveValueAt(song.Map.Origin))
                .Because($"seed {seed}");
            if (++hooked == 2)
                break;
        }
        await Assert.That(hooked).IsGreaterThan(0);
    }

    /// <summary>
    ///     The checks of a list in a bracket: one naming a section or an appearance too, a bracket on a set that is no point list,
    ///     and two lists of a lane in one bracket, refused; a lane's list in each bracket and in an appearance some.
    /// </summary>
    [Test]
    public async Task AListInABracket_IsChecked()
    {
        var chorus = new SectionKey(~(long)SectionRole.Chorus);
        void Check(params Set[] sets) => new SongOverrides(Sets: [..sets]).Check();
        await Assert.That(() => Check(In(Bracket.Intro, "tempo", "1:1:0.8") with { Section = chorus })).Throws<ArgumentException>().WithMessageContaining("names no section");
        await Assert.That(() => Check(In(Bracket.Ending, "tempo", "1:1:0.8") with { Appearance = new Appearance(0, 0) })).Throws<ArgumentException>().WithMessageContaining("names no section");
        await Assert.That(() => Check(new Set(chorus, "rhythm.bass", "speed", 1) { Bracket = Bracket.Intro })).Throws<ArgumentException>().WithMessageContaining("never a bracket");
        await Assert.That(() => Check(In(Bracket.Intro, "tempo", "1:1:0.8"), In(Bracket.Intro, "tempo", "2:1:0.8"))).Throws<ArgumentException>().WithMessageContaining("lane.tempo is given one list in the intro");
        await Assert.That(() => Check(In(Bracket.Intro, "tempo", "1:1:3"))).Throws<ArgumentException>().WithMessageContaining("adjust it from 0.5 to 2");
        Check(In(Bracket.Intro, "tempo", "1:1:0.8"), In(Bracket.Ending, "tempo", "1:1:0.8"), new Set(chorus, "lane.tempo", "1:1:0.8", null), In(Bracket.Ending, "velocity.bass", "1:1:+0.3"));
    }
}

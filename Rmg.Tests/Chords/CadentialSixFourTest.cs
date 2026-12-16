using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Chords;

/// <summary>
///     The cadential six-four (<see cref="Core.Composition.Progressions.SixFour" />): a section's pattern ending on a V a bar
///     long or longer, its first half the home chord over the V's bass and its second the V; the rule that every six-four
///     resolves to its V over the same bass, and how often the genres that name it play it.
/// </summary>
public sealed class CadentialSixFourTest
{
    private const int SongCount = 64;

    /// <summary>The genres that name it.</summary>
    private static readonly string[] Named = ["chamber", "orchestral", "filmPiano", "symphonic", "ballad", "soul"];

    /// <summary>
    ///     Every six-four as the song plays it, at every pass of its section's pattern that reaches it: its chord a fifth below
    ///     the V's after it, in one key, and the bass's note where each starts, the first it strikes or the one it sounds there,
    ///     the same pitch class, the V's root, but where the section's own pedal or a key change's holds another note under
    ///     it, or the bass solos; a pass cut before its V the six-four's bass alone. One a key change's chain or pivot takes as
    ///     one chord, by the chords the key change traces, holds no six-four's pedal, its bass under it pedalled only by a
    ///     section's or a key change's own. In middling
    ///     songs and the plainest, which play it every time where it is named so, in songs with a bass alone.
    /// </summary>
    [Test]
    public async Task EverySixFour_ResolvesToItsV_OverTheSameBass()
    {
        var always = TestCorpus.Always(GenreChoices.CadentialSixFour, "sections");
        var (played, taken, cut, struck, silent, held, chordsOnHome, chordsStruck) = (0, 0, 0, 0, 0, 0, 0, 0);
        var wrong = new List<string>();
        foreach (var (slice, overrides) in new[] { ("middling", new SongOverrides(Genre: always)), ("plainest", new SongOverrides(Base: 0, Genre: always)) })
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, slice == "plainest" ? SongCount / 4 : SongCount), seed => TestCorpus.Get(seed, overrides)))
        {
            var notes = song.Song.Notes!;
            var bass = song.Song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Bass).Select(x => x.Key).Cast<int?>().SingleOrDefault();
            var chordsTrack = song.Song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Chords).Select(x => x.Key).ToArray();
            // the pedals that hold a note of their own: a section's on its home, as each appearance plays it, and a key change's
            // on the new key's dominant
            var chains = (ImmutableArray<(double Change, ImmutableArray<double> Chords, KeyChange.Device Device)>)song.Trace.Single(x => x.Point == TracePoints.KeyPreparation).Value!;
            var keyPedals = chains.Where(x => x.Device == KeyChange.Device.Pedal).Select(x => (From: x.Chords[0], To: x.Change)).ToArray();
            // the chords a key change's chain, pivot or sequence moves into its new key, a six-four with its V as one chord
            var moved = chains.Where(x => x.Device != KeyChange.Device.Pedal).SelectMany(x => x.Chords).ToArray();
            // each played stretch's as the appearance it plays as has it, its own variant's or its section's
            foreach (var (index, span) in song.Map.Plays.Where(x => !x.IsEnding).Select(x => (x.Index, x.Span)))
            {
                if (song.EntryAt(TracePoints.CadentialSixFour, index)?.Value is not CadentialSixFour sixFour)
                    continue;
                // a song with no bass plays none
                await Assert.That(bass).IsNotNull().Because($"{slice} seed {song.Seed}");
                var track = bass!.Value;
                var sectionPedal = (PedalPlace?)song.EntryAt(TracePoints.SectionPedal, index)?.Value;
                foreach (var (six, five, end) in sixFour.In(span))
                {
                    var because = $"{slice} seed {song.Seed}, section {span.SectionId} at {six}, span {span.Start}-{span.End} {sixFour}";
                    var keyPedal = keyPedals.Any(x => x.From < end - 1e-6 && x.To > six + 1e-6);
                    var ownPedal = sectionPedal is PedalPlace.Home or PedalPlace.Drone || keyPedal;
                    // the chords as the parts play them, their sections' homes and keys among their state
                    var sixState = StateAt(song.Song, six);
                    var sixChord = Realizer.GetChord(sixState);
                    var key = sixState.GetStateValue(StateKinds.KeyOffset);
                    var sixBass = BassAt(notes[track], six, five);
                    if (moved.Any(x => Math.Abs(x - six) < 1e-6))
                    {
                        // taken by a key change's chain or pivot as one chord, no six-four's pedal under it, but a section's own or a
                        // key change's
                        taken++;
                        if (sectionPedal is null && !keyPedal && notes[track].Any(x => x.IsWithin(six, end) && x.Value.State.GetStateValue(CompositionStateKinds.Pedal) > 0))
                            wrong.Add($"{because}: a pedal under a six-four a key change takes");
                        continue;
                    }

                    played++;
                    if (five < end - 1e-6)
                    {
                        var state = StateAt(song.Song, five);
                        await Assert.That((Realizer.GetChord(state).RootIndex - sixChord.RootIndex).Mod(7)).IsEqualTo(4).Because(because);
                        await Assert.That(key).IsEqualTo(state.GetStateValue(StateKinds.KeyOffset)).Because(because);
                    }
                    else
                        cut++;

                    // the chords' notes over the six-four on the home chord's root, the fourth above the bass, but an inner line's
                    // step and a push of the V
                    foreach (var note in chordsTrack.SelectMany(x => notes[x]).Where(x => x.IsWithin(six, five - Pushes.Early) && x.Value.State.GetStateValue(CompositionStateKinds.InnerLine) == 0))
                    {
                        chordsStruck++;
                        chordsOnHome += note.Value.Pitches.Any(x => x.Mod(12) == sixChord.Chord.GetPitch(0).Mod(12)) ? 1 : 0;
                    }

                    if (sixBass is not { } under)
                    {
                        silent++;
                        continue;
                    }

                    struck++;
                    // the V's root, the home chord's fifth
                    var root = sixChord.Chord.GetPitch(4).Mod(12);
                    if (!ownPedal && under.Mod(12) != root)
                        wrong.Add($"{because}: the bass {under} under the six-four, the V's root {root}");
                    if (five < end - 1e-6 && BassAt(notes[track], five, end) is { } fiveBass)
                    {
                        held += under == fiveBass ? 1 : 0;
                        if (under.Mod(12) != fiveBass.Mod(12))
                            wrong.Add($"{because}: the bass {under} then {fiveBass}");
                    }
                }
            }
        }

        Console.WriteLine($"{played} six-fours played, {cut} of them cut before their V, and {taken} taken by a key change's chain; the bass under {struck}, on the very note into the V {held}, " +
                          $"silent under {silent} ({silent / (double)Math.Max(1, played):P0}), {wrong.Count} wrong; the chords' notes over them on the home's root {chordsOnHome} of {chordsStruck}");
        Console.WriteLine(string.Join("\n", wrong.Take(20)));
        await Assert.That(wrong).IsEmpty();
        await Assert.That(played).IsGreaterThan(SongCount);
        // the bass sounding under most, resting under a few, its line's rest or a section's first time without it (seen 88% and 91% at
        // offsets 0 and a million, 30 November 2026)
        await Assert.That(struck).IsGreaterThan(played * 8 / 10);
    }

    /// <summary>The state of the song's chords at a place, as a pitched part plays it: its section's home and its key among it.</summary>
    private static StateMap StateAt(Song song, double position)
    {
        var track = song.TrackEventStateTimelineMap.TrackTimelineMap.First(x => song.TrackDefinitions[x.Key] is PitchInstrumentTrack).Value;
        return StateMap.Aggregate([track.GetEffectiveStateMapAt(position), song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetEffectiveStateMapAt(position)]);
    }

    /// <summary>
    ///     The bass's note where a chord starts, its lowest pitch: the first it strikes from the change, a note's pocket early
    ///     among them but one that ends there, before the chord ends, but a push of the next chord an 8th early, or where it
    ///     strikes none the one it sounds there from before, its own push among them; none where it sounds none, or where it
    ///     solos, a soloist's line in place of its own (<see cref="CompositionStateKinds.LineSolo" />).
    /// </summary>
    private static int? BassAt(EventTimeline<RealizedNote> notes, double from, double to)
    {
        const double pocket = 0.1;
        var note = notes.FirstOrDefault(x => x.IsWithin(from - pocket, to - Pushes.Early) && x.Position + x.Value.Duration > from + pocket) is { Value: not null } struck ? struck
            : notes.LastOrDefault(x => x.Position < from && x.Position + x.Value.Duration > from + pocket);
        return note.Value is { } value && value.State.GetStateValue(CompositionStateKinds.LineSolo) == 0 ? value.Pitches.Min() : null;
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var genre in Named)
        {
            Measure(genre, GenrePresets.Genre(genre));
            Measure($"{genre} without it", Without(genre));
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     A genre's sections whose cadence opens on the six-four, of all of them; and its closing cadences heard on one, of the
    ///     passes whose last chord is V a fifth above their first: the chord before it the home, the bass under it on the V's
    ///     root, by the chords and the notes as the song plays them.
    /// </summary>
    private static (double Sections, double Heard) Measure(string label, Genre genre)
    {
        var (sections, sixFours, cadences, heard) = (0, 0, 0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        {
            foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.CadentialSixFour))
            {
                sections++;
                sixFours += entry.Value is null ? 0 : 1;
            }

            var bass = song.Song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Bass).Select(x => x.Key).Cast<int?>().SingleOrDefault();
            var changes = song.ChordChanges;
            foreach (var span in song.PlayedSpans)
            foreach (var pass in span.Patterns.Where(x => x.End - x.Start >= span.Meter.PatternDuration - 1e-6))
            {
                var inPass = changes.Where(x => x >= pass.Start - 1e-6 && x < pass.End - 1e-6).ToArray();
                if (inPass.Length < 3)
                    continue;
                var (first, before, last) = (Realizer.GetChord(StateAt(song.Song, inPass[0])), Realizer.GetChord(StateAt(song.Song, inPass[^2])), Realizer.GetChord(StateAt(song.Song, inPass[^1])));
                if ((last.RootIndex - first.RootIndex).Mod(7) != 4)
                    continue;
                cadences++;
                heard += (before.RootIndex - first.RootIndex).Mod(7) == 0 && bass is { } track && BassAt(song.Song.Notes![track], inPass[^2], inPass[^1]) is { } under
                                                                       && under.Mod(12) == last.Chord.GetPitch(0).Mod(12)
                    ? 1
                    : 0;
            }
        }

        var (share, heardShare) = (sixFours / (double)Math.Max(1, sections), heard / (double)Math.Max(1, cadences));
        Console.WriteLine($"{label}: {sections} sections, {share:P0} opening their cadence on the six-four; I6/4–V heard at {heardShare:P0} of {cadences} passes closing on V");
        return (share, heardShare);
    }

    /// <summary>The genre without the cadential six-four, the songs' own never: the same songs with it out.</summary>
    private static Genre Without(string id)
    {
        var on = GenrePresets.Genre(id);
        return on with { Choices = on.Choices.Remove(GenreChoices.CadentialSixFour.Name) };
    }

    /// <summary>
    ///     A calibration: the concert genres' sections open their cadence on the six-four often, and it is heard more often
    ///     than in the same songs without it (the targets in <see cref="Report" />).
    /// </summary>
    [Test]
    [Arguments("chamber")]
    [Arguments("orchestral")]
    public async Task TheSixFour_PlaysInItsGenres(string genre)
    {
        var (sections, heard) = Measure(genre, GenrePresets.Genre(genre));
        var (_, without) = Measure($"{genre} without it", Without(genre));
        // seen 18% of Chamber's sections and 10% of Orchestral's, 64 songs each (30 November 2026)
        await Assert.That(sections).IsGreaterThan(0.03).Because(genre);
        // seen I6/4–V at 11% and 19% of their passes closing on V, against none and 2% without it
        await Assert.That(heard).IsGreaterThan(without).Because(genre);
    }
}

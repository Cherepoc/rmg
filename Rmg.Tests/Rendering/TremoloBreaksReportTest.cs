using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Rendering;

/// <summary>
///     Where a picked run breaks off, the owner hearing Surf's fast picking interrupted (12 December 2026): inside a part's
///     picking, a rest between two picked strokes, or a note between picked ones left as it is, too short to pick or
///     bent, ornamented, palm-muted or soloed (<see cref="Articulations.Tremolo" />); over a genre's songs as they are and
///     the same songs carrying their picking through its rests (<c>articulation.tremoloThrough</c>).
/// </summary>
public sealed class TremoloBreaksReportTest
{
    private const int SongCount = 64;

    /// <summary>How far apart, in beats, a note and the picked strokes either side of it are taken to be one run.</summary>
    private const double Run = 4;

    /// <summary>
    ///     Each genre's breaks a minute, by kind (measured over 64 on 12 December 2026, Surf as it was: rests under a beat 14.4 a
    ///     minute, of a beat or more 8.7, notes under a third of a beat 28.2, under half a beat 6.1; carried through, 0.4, 5.2,
    ///     27.6 and 4.6).
    /// </summary>
    [Test]
    [Explicit]
    [Arguments("surf", false)]
    [Arguments("surf", true)]
    [Arguments("blackMetal", true)]
    [Arguments("postRock", false)]
    [Arguments("postRock", true)]
    public async Task Report(string genre, bool through)
    {
        var overrides = new SongOverrides(Genre: GenrePresets.With(genre, GenreChoices.Articulation,
            [..GenrePresets.Genre(genre).Choices[GenreChoices.Articulation.Name].Where(x => x.Key != "tremoloThrough").Select(x => (x.Key, x.Value.Tuned)), ("tremoloThrough", through ? 1 : 0)]));
        var breaks = new Dictionary<string, int>();
        var (picked, minutes) = (0, 0.0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, SongCount), seed => TestCorpus.Get(seed, overrides)))
        {
            minutes += song.Rendered.SecondsAt(song.Song.Duration) / 60;
            foreach (var (track, timeline) in song.Song.Notes!)
            {
                if (song.Song.TrackDefinitions[track] is not PitchInstrumentTrack)
                    continue;
                var notes = timeline.ToArray();
                bool Picks(int i) => notes[i].Value.State.GetStateValue(CompositionStateKinds.Articulation).Value.TremoloStep > 0;
                bool IsPicked(int i) => notes[i].Value.State.GetStateValue(CompositionStateKinds.Picked) > 0;
                void Break(string kind) => breaks[kind] = breaks.GetValueOrDefault(kind) + 1;
                for (var i = 1; i < notes.Length - 1; i++)
                {
                    if (!Picks(i))
                        continue;
                    if (IsPicked(i))
                    {
                        picked++;
                        var rest = notes[i + 1].Position - (notes[i].Position + notes[i].Value.Duration);
                        if (Picks(i + 1) && IsPicked(i + 1) && rest > 0.2 && rest < Run)
                            Break(rest >= 1 ? "rests of a beat or more" : "rests under a beat");
                        continue;
                    }

                    // a note left as it is between picked strokes of its run
                    if (!Enumerable.Range(0, i).Reverse().TakeWhile(k => notes[i].Position - notes[k].Position < Run).Any(IsPicked)
                        || !Enumerable.Range(i + 1, notes.Length - i - 1).TakeWhile(k => notes[k].Position - notes[i].Position < Run).Any(IsPicked))
                        continue;
                    var state = notes[i].Value.State;
                    Break(!state.GetStateValue(CompositionStateKinds.Ornament).IsDefaultOrEmpty ? "ornamented"
                        : state.GetStateValue(CompositionStateKinds.Bend) != 0 ? "bent"
                        : state.GetStateValue(CompositionStateKinds.PalmMute) > 0 ? "palm-muted"
                        : state.GetStateValue(CompositionStateKinds.LineSolo) != 0 ? "soloed"
                        : notes[i].Value.Duration < 1 / 3.0 ? "notes under a third of a beat"
                        : notes[i].Value.Duration < 0.5 ? "notes under half a beat"
                        : "notes of half a beat or more, too short for the step");
                }
            }
        }

        Console.WriteLine($"{genre}, {(through ? "carried through" : "not carried through")}: {picked} picked strokes in {minutes:F0} minutes; breaks a minute: " +
                          string.Join(", ", breaks.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / minutes:F2}")));
        await Assert.That(picked).IsGreaterThan(0);
    }
}

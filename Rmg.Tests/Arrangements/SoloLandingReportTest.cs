using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Tests.Arrangements;

/// <summary>
///     How a soloist's landing is heard (<see cref="Soloist.LandingChances" />), "a run's note on a chord change leaps onto
///     the chord's nearest note": at the chord changes inside a pitched solo, the share where the soloist's note sounding
///     just after the change is a note of the chord there, with every soloist landing and with none.
/// </summary>
public sealed class SoloLandingReportTest
{
    private static Genre Landing(double chance) => new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
        .Add(GenreChoices.Solos.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("sections", new ByConvention(1, 1, 1)))
        .Add(GenreChoices.SoloLanding.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("runs", new ByConvention(chance, chance, chance))));

    /// <summary>
    ///     A song's changes inside its pitched solos, by each soloist: those with a note struck on the change, one of them a
    ///     note of the chord, one held across the change, and none sounding; and the landings the trace records.
    /// </summary>
    private static (int Changes, int Struck, int OnChord, int Held, int Silent, int Landings) Measure(CorpusSong song)
    {
        var (changes, struck, onChord, held, silent) = (0, 0, 0, 0, 0);
        var notes = song.Song.Notes!;
        foreach (var (index, plan) in song.Solos.Where(x => !x.Value.IsDrumSolo))
        {
            var span = song.Map.Sections[index];
            foreach (var role in plan.Soloists.Where(x => x != TrackRole.Drum && !song.Absent.Contains(x)))
            {
                var line = notes.GetValueOrDefault(song.Track(role))?.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) != 0).ToArray() ?? [];
                foreach (var change in song.ChordChanges.Where(x => x > span.Start + 1e-6 && x < span.End - 1e-6))
                {
                    changes++;
                    var sounding = line.Where(x => x.Position <= change + 1e-6 && x.Position + x.Value.Duration > change + 1e-6).ToArray();
                    if (sounding.Length == 0)
                        silent++;
                    else if (sounding[^1] is var at && at.Position < change - 1e-6)
                        held++;
                    else
                    {
                        struck++;
                        onChord += Realizer.GetChordNotes(at.Value.State).Classes.Contains(((at.Value.Pitches[0] % 12) + 12) % 12) ? 1 : 0;
                    }
                }
            }
        }

        return (changes, struck, onChord, held, silent, song.Trace.Count(x => x.Point == TracePoints.SoloLanding));
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var songs = TestCorpus.InParallel(Enumerable.Range(0, 256), seed => (On: Measure(TestCorpus.Get(seed, new SongOverrides(Genre: Landing(1)))), Off: Measure(TestCorpus.Get(seed, new SongOverrides(Genre: Landing(0))))));
        foreach (var (name, m) in new[] { ("landing always", songs.Select(x => x.On).ToArray()), ("landing never", songs.Select(x => x.Off).ToArray()) })
        {
            var (changes, struck, onChord) = (m.Sum(x => x.Changes), m.Sum(x => x.Struck), m.Sum(x => x.OnChord));
            Console.WriteLine($"{name}: {m.Count(x => x.Changes > 0)} of {m.Length} songs with a pitched solo's change, {changes} changes (soloist by soloist), a note struck on {struck} ({struck / (double)Math.Max(1, changes):P1}), "
                              + $"of them on the chord {onChord} ({onChord / (double)Math.Max(1, struck):P1}; {onChord / (double)Math.Max(1, changes):P1} of all changes); held across {m.Sum(x => x.Held)}, silent {m.Sum(x => x.Silent)}; landings traced {m.Sum(x => x.Landings)}");
        }

        await Task.CompletedTask;
    }
}

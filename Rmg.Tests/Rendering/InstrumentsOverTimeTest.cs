using Rmg.Core;
using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;

namespace Rmg.Tests.Rendering;

public sealed class InstrumentsOverTimeTest
{
    private static SongOverrides Sound(double sound) => new(Facets: TestCorpus.FacetsOf((Facet.Sound, sound)));

    private static (int Index, TrackRole Role, int Program, ArticulationMode Mode, int Variant)[] Changes(CorpusSong song) =>
        [..song.Trace.Where(x => x.Point == TracePoints.InstrumentOverTime).Select(x => ((int, TrackRole, int, ArticulationMode, int))x.Value!)];

    [Test]
    public async Task ThePlainestSongs_KeepEveryPartsInstrument_AndTheWildest_ChangeThem()
    {
        foreach (var seed in Enumerable.Range(0, 4))
        {
            var plain = TestCorpus.Get(seed, Sound(0));
            await Assert.That(Changes(plain)).IsEmpty();
            // but where a part plays in another's sound, as a twin lead does, which is the arrangement's and not the sound's
            var soundsAs = plain.Song.Notes!.Where(x => x.Value.Any(n => n.Value.State.GetStateValue(CompositionStateKinds.SoundsAs) > 0))
                .Select(x => plain.Song.TrackDefinitions[x.Key].Role).ToHashSet();
            await Assert.That(plain.Rendered.Tracks.All(x => x.ProgramChanges.IsEmpty || soundsAs.Contains(x.Role))).IsTrue();

            var wild = TestCorpus.Get(seed, Sound(1));
            await Assert.That(wild.Rendered.Tracks.Any(x => !x.ProgramChanges.IsEmpty)).IsTrue();
        }
    }

    /// <summary>
    ///     Every channel's events as the file plays them, in order, each its tick, its status and its data bytes, a running
    ///     status's spelled out; the meta and system events left out.
    /// </summary>
    private static List<(long Tick, int Status, byte[] Data)> ChannelEvents(byte[] file)
    {
        var events = new List<(long, int, byte[])>();
        var at = 14;
        while (at + 8 <= file.Length)
        {
            var length = file[at + 4] << 24 | file[at + 5] << 16 | file[at + 6] << 8 | file[at + 7];
            var (i, end, tick, status) = (at + 8, at + 8 + length, 0L, 0);
            int Variable()
            {
                var value = 0;
                byte b;
                do
                    value = value << 7 | (b = file[i++]) & 0x7F;
                while ((b & 0x80) != 0);
                return value;
            }

            while (i < end)
            {
                tick += Variable();
                if (file[i] >= 0x80)
                    status = file[i++];
                // a meta event's type, then its length and its bytes; a system exclusive message's length and its bytes
                if (status == 0xFF)
                    i++;
                if (status is 0xFF or 0xF0 or 0xF7)
                {
                    var skipped = Variable();
                    i += skipped;
                }
                else
                {
                    var size = (status & 0xF0) is 0xC0 or 0xD0 ? 1 : 2;
                    events.Add((tick, status, file[i..(i + size)]));
                    i += size;
                }
            }

            at = end;
        }

        return events;
    }

    /// <summary>
    ///     A change of instrument written before the notes it plays: every note a part's track strikes in the file sounds on
    ///     the instrument its place has, the track's first or its latest change at or before the note; and a given
    ///     instrument holds throughout.
    /// </summary>
    [Test]
    public async Task AChangeOfInstrument_IsWrittenBeforeItsNote_AndAGivenInstrument_HoldsThroughout()
    {
        var (changing, notes) = (0, 0);
        var wrong = new List<string>();
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 8), seed => TestCorpus.Get(seed, Sound(1))))
        {
            using var stream = new MemoryStream();
            song.Rendered.Write(stream, null);
            var events = ChannelEvents(stream.ToArray());
            var channels = song.Rendered.GetPartChannels();
            foreach (var track in song.Rendered.Tracks.Where(x => !x.ProgramChanges.IsEmpty && !x.IsDouble && !x.IsRiser && !x.IsPercussionInstrument))
            {
                changing++;
                var channel = channels[track.Role];
                // the instrument a note's place has, by the tick its note-on is written at and its key
                var intended = track.NoteTimeline.GroupBy(x => ((long)Math.Round(Math.Max(0, x.Position + x.Value.Shift) * 480), x.Value.Offset))
                    .ToDictionary(x => x.Key, x => x.Select(n => track.ProgramChanges.LastOrDefault(c => c.Position <= n.Position + 1e-9, (0, track.PitchInstrumentCode)).Program).ToHashSet());
                var program = -1;
                foreach (var (tick, status, data) in events.Where(x => (x.Status & 0x0F) == channel))
                    if ((status & 0xF0) == 0xC0)
                        program = data[0];
                    else if ((status & 0xF0) == 0x90 && data[1] > 0 && intended.TryGetValue((tick, data[0]), out var programs))
                    {
                        notes++;
                        if (!programs.Contains(program))
                            wrong.Add($"seed {song.Seed}, {track.Role} at tick {tick}, key {data[0]}: on {program}, not {string.Join(" or ", programs)}");
                    }
            }
        }

        Console.WriteLine($"{notes} notes of {changing} parts changing their instrument, {wrong.Count} on another instrument");
        await Assert.That(wrong).IsEmpty();
        await Assert.That(changing).IsGreaterThan(0);
        await Assert.That(notes).IsGreaterThan(100);

        var first = TestCorpus.Get(1, Sound(1));
        var role = first.Rendered.Tracks.First(x => !x.ProgramChanges.IsEmpty).Role;
        var given = Render.RenderSong(first.Song, SongMix.None with { Parts = ImmutableDictionary<TrackRole, PartMix>.Empty.Add(role, new PartMix(5, 1, null)) });
        await Assert.That(given.Tracks.Single(x => x.Role == role).ProgramChanges).IsEmpty();
    }

    [Test]
    public async Task AGuitarArticulates_OnItsOwnRig_ACleanOneMutedAndADrivenOneInHarmonics_NeverTheOther()
    {
        int[] clean = [26, 27, 28], driven = [29, 30, 31];
        var articulated = TestCorpus.InParallel(Enumerable.Range(0, 128), seed => Changes(TestCorpus.Get(seed, Sound(1)))).SelectMany(x => x)
            .Where(x => x.Mode != ArticulationMode.None && (clean.Contains(x.Program) || driven.Contains(x.Program))).ToArray();

        Console.WriteLine($"{articulated.Length} guitar parts articulated");
        // seen 26 to 54 over 128 songs at four offsets, 4 to 14 of 64 songs articulating
        await Assert.That(articulated.Length).IsGreaterThan(10);
        foreach (var (_, role, program, _, variant) in articulated)
            await Assert.That((clean.Contains(program) ? clean : driven).Contains(variant)).IsTrue().Because($"{role} {program} to {variant}");
    }

    /// <summary>The share of a song's switches that keep to the instrument's family.</summary>
    private static (int Kept, int Switches) Kept(CorpusSong song)
    {
        var switches = Changes(song).Where(x => x.Program != ((PitchInstrumentTrack)song.Song.TrackDefinitions.Values.First(d => d.Role == x.Role)).InstrumentCode).ToArray();
        return (switches.Count(x => InstrumentsOverTime.FamilyOf(((PitchInstrumentTrack)song.Song.TrackDefinitions.Values.First(d => d.Role == x.Role)).InstrumentCode).Contains(x.Program)), switches.Length);
    }

    [Test]
    public async Task ASwitch_KeepsToTheFamily_ThePlainerTheOftener()
    {
        (int, int) Share(double sound) => TestCorpus.InParallel(Enumerable.Range(0, 128), seed => Kept(TestCorpus.Get(seed, Sound(sound)))).Aggregate((0, 0), (a, x) => (a.Item1 + x.Kept, a.Item2 + x.Switches));
        var (middleKept, middle) = Share(0.6);
        var (wildKept, wild) = Share(1);

        Console.WriteLine($"switches keeping to the family: {middleKept / (double)middle:P1} of {middle} at 0.6, {wildKept / (double)wild:P1} of {wild} at the wild end");
        await Assert.That(middle).IsGreaterThan(20);
        await Assert.That(wild).IsGreaterThan(0);
        // measured over 128 songs 49% to 71% at 0.6 against 29% to 32% at the wild end, at offsets 0, a million, 716000000
        // and 816000000 (over 64, 75 switches at 0.6 at 716000000 fell under the bound)
        await Assert.That(middleKept / (double)middle).IsGreaterThan(wildKept / (double)wild + 0.15);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var songs = TestCorpus.Range(256);
        foreach (var band in songs.GroupBy(x => Math.Clamp((int)(x.Unconventionality[Facet.Sound] * 5), 0, 4)).OrderBy(x => x.Key))
        {
            var changes = band.SelectMany(Changes).ToArray();
            Console.WriteLine($"  sound {band.Key}/5, {band.Count()} songs: songs changing {band.Count(x => Changes(x).Length > 0) / (double)band.Count():P0}; articulated {changes.Count(x => x.Mode != ArticulationMode.None)}, by bars {changes.Count(x => x.Mode == ArticulationMode.Bars)}, on accents {changes.Count(x => x.Mode == ArticulationMode.Accents)}");
        }
        await Task.CompletedTask;
    }
}

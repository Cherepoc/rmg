using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Rendering;

/// <summary>The effect a song plays one part through (<see cref="Insertions" />), written as Roland GS messages.</summary>
public sealed class InsertionTest
{
    /// <summary>The written song's GS messages, each its address and its data.</summary>
    private static List<byte[]> GsMessages(RenderedSong song)
    {
        using var stream = new MemoryStream();
        song.Write(stream, null);
        var bytes = stream.ToArray();
        var messages = new List<byte[]>();
        for (var i = 0; i + 4 < bytes.Length; i++)
            if (bytes[i] == 0x41 && bytes[i + 1] == 0x10 && bytes[i + 2] == 0x42 && bytes[i + 3] == 0x12)
            {
                var end = Array.IndexOf(bytes, (byte)0xf7, i);
                // the address's and the data's sum and its checksum a multiple of 128
                messages.Add(bytes[(i + 4)..(end - 1)]);
                if (bytes[(i + 4)..end].Sum(x => x) % 128 != 0)
                    throw new InvalidOperationException("A GS message's checksum is wrong.");
            }

        return messages;
    }

    [Test]
    public async Task AFunkSongsWah_IsOnAGuitarOrAClavinetComping_EveryChannelOfItsPartAssigned()
    {
        var played = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 128), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("funk")))))
        {
            var messages = GsMessages(song.Rendered);
            if (song.Song.Draws!.Insertion is not { } insertion)
            {
                await Assert.That(messages.Any(x => x[0] == 0x40 && x[1] == 0x03)).IsFalse();
                continue;
            }

            played++;
            var part = (PitchInstrumentTrack)song.Song.TrackDefinitions.Values.Single(x => x.Role == insertion.Part);
            await Assert.That(Insertions.Suits(insertion.Kind, part.Role, part.InstrumentCode)).IsTrue();
            var (msb, lsb) = Insertions.TypeOf(insertion.Kind);
            await Assert.That(messages.Any(x => x is [0x40, 0x03, 0x00, var m, var l] && m == msb && l == lsb)).IsTrue();
            var assigned = messages.Where(x => x is [0x40, _, 0x22, 1]).Count();
            await Assert.That(assigned).IsEqualTo(song.Rendered.Tracks.Count(x => x.Role.Source() == insertion.Part && !x.IsRiser));
        }

        // a quarter of Funk's songs at least, 32 of 128, against the mechanism breaking (measured: 51 at offset 0, 55 at a million)
        Console.WriteLine($"Funk's wah in {played} of 128 songs");
        await Assert.That(played).IsGreaterThan(32);
        // and a song in the middle of the sound plays none, its type unset and no part assigned, as every kind weighs 0 there
        var middling = new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Sound, 0.5)));
        foreach (var seed in Enumerable.Range(0, 8))
            await Assert.That(GsMessages(TestCorpus.Get(seed, middling).Rendered).Where(x => x is [0x40, 0x03, 0x00, ..] or [0x40, _, 0x22, ..])).IsEmpty();
    }

    /// <summary>
    ///     An insertion is an unconventional thing the songs' own pool plays never at the sound facet's plain end and every
    ///     time at its wild end, the wildest song drawing no none.
    /// </summary>
    [Test]
    public async Task TheSongsInsertion_IsNeverAtThePlainEnd_AndEveryTimeAtTheWild()
    {
        await Assert.That(ByConvention.Weigh(Insertions.Kinds, 0).Select(x => x.Value)).IsEquivalentTo([InsertionKind.None]);
        await Assert.That(ByConvention.Weigh(Insertions.Kinds, 1).Select(x => x.Value)).DoesNotContain(InsertionKind.None);
    }

    /// <summary>
    ///     A song's effect is on its part's channel all through, so that every instrument the part plays suits it, a calm
    ///     section's acoustic guitar or a switch's too: Funk rock's and Rock's wahs, which a quieter section's guitars meet.
    /// </summary>
    [Test]
    [Arguments("funkRock")]
    [Arguments("rock")]
    public async Task AnInsertion_SuitsEveryInstrumentItsPartPlays(string genre)
    {
        var played = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 128), seed => TestCorpus.Unchosen(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre))))))
        {
            if (song.Song.Draws!.Insertion is not { } insertion)
                continue;
            played++;
            foreach (var (track, definition) in song.Song.TrackDefinitions.Where(x => x.Value is PitchInstrumentTrack && x.Value.Role == insertion.Part))
            foreach (var note in song.Song.Notes!.GetValueOrDefault(track)?.Where(x => !Risers.IsRiser(x.Value.State)) ?? [])
            {
                var program = InstrumentsOverTime.ProgramOf(note.Value.State, ((PitchInstrumentTrack)definition).InstrumentCode);
                await Assert.That(Insertions.Suits(insertion.Kind, insertion.Part, program)).IsTrue().Because($"seed {song.Seed} at {note.Position}, program {program}");
            }
        }

        Console.WriteLine($"{genre}: an insertion in {played} of 128 songs");
        await Assert.That(played).IsGreaterThan(8);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var genre in new[] { "", "funk", "disco", "synthwave", "soul", "rock" })
        {
            var songs = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => genre == "" ? TestCorpus.Get(seed) : TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre))));
            var kinds = songs.Select(x => x.Song.Draws!.Insertion).Where(x => x is not null).Select(x => x!.Value).ToArray();
            Console.WriteLine($"{(genre == "" ? "drawn" : genre)}: " + string.Join(", ", kinds.GroupBy(x => (x.Kind, x.Part)).OrderByDescending(x => x.Count()).Select(x => $"{x.Key.Kind} on {x.Key.Part} {x.Count() / (double)songs.Length:P0}")));
        }

        await Task.CompletedTask;
    }
}

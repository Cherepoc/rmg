using System.Security.Cryptography;
using System.Text;
using Rmg.Core.Versions;

namespace Rmg.Tests.SongGenerators;

/// <summary>A fingerprint of the corpus, to show that a change leaves the songs as they were.</summary>
public sealed class CorpusFingerprintTest
{
    /// <summary>The songs' fingerprint, which the deploy compares with the file VERSION.</summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        Console.WriteLine($"Corpus fingerprint: {SongFingerprint.Compute(SongFingerprint.CorpusSize, Rmg.WebApi.Genres.GenrePresetFile.Genres())}");
        await Task.CompletedTask;
    }

    /// <summary>The corpus's notes but the melody's, to show that a change to the melody alone leaves the rest.</summary>
    [Test]
    [Explicit]
    public async Task ReportWithoutMelody()
    {
        var text = new StringBuilder();
        foreach (var song in TestCorpus.Stream(SongFingerprint.CorpusSize))
        foreach (var (track, notes) in song.Song.Notes!.Where(x => x.Key != song.Track(TrackRole.Melody)))
        foreach (var note in notes)
            text.Append($"{track} {note.Position:R} {note.Value.Velocity:R} {note.Value.Duration:R} {string.Join(",", note.Value.Pitches)};");

        // the corpus's songs as the tests take them, moved by their offset, which the label names
        Console.WriteLine($"Corpus fingerprint without the melody, at offset {TestCorpus.Offset}: {Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())))[..16]}");
        await Task.CompletedTask;
    }
}

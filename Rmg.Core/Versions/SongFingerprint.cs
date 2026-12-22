using System.Collections.Immutable;
using System.Security.Cryptography;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;

namespace Rmg.Core.Versions;

/// <summary>
///     A fingerprint of the songs: a hash of the MIDI files of the corpus's seeds, written with no label, and of a few of
///     them played with values supplied (<see cref="Overrides" />) and in every genre given, so that it changes when the
///     songs do, their notes, tempo or fades, those of a song with a facet at an end, a tempo, a mood or a genre given too, and only
///     then, a genre at a mood given among them. A refactor keeps it where the right code keeps it, and a change that moves draws changes it on purpose; the
///     deploy bumps the songs' version when it changes (<see cref="SongsVersion" />), and when the page's genres do.
/// </summary>
public static class SongFingerprint
{
    /// <summary>How many seeds, from 0, the corpus has, which the deploy and the corpus report hash.</summary>
    public const int CorpusSize = 256;

    /// <summary>How many seeds, from 0, are played with each of the values supplied.</summary>
    public const int OverrideSeeds = 8;

    /// <summary>How many songs are played edited, a form edit, a take of one appearance, a take of another kind, a value set a section and now and then a lane's point list drawn on each (<see cref="FormEdits.Edit" />), seed by seed from 0, each in a genre after the last.</summary>
    public const int EditedSongCount = 64;

    /// <summary>How many seeds, from 0, are played in each genre.</summary>
    public const int GenreSeeds = 4;

    /// <summary>The values supplied a few seeds are played with: the ends, facets at them, and a value of each kind given.</summary>
    private static readonly SongOverrides[] Overrides =
    [
        new(Base: 0),
        new(Base: 1),
        new(Facets: ImmutableDictionary<Facet, double>.Empty.Add(Facet.Form, 1).Add(Facet.Melody, 1)),
        new(Facets: ImmutableDictionary<Facet, double>.Empty.Add(Facet.Groove, 0).Add(Facet.Sound, 1)),
        new(Tempo: 1.4),
        new(MeterOption: 3),
        new(Key: 5),
        new(Swing: 0.6),
        new(Length: 120),
        new(DrumSetup: DrumSetup.Percussion),
        new(DrumPieces: ["kick", "conga", "tambourine"]),
        new(Parts: ImmutableDictionary<Songs.TrackRole, bool>.Empty.Add(Songs.TrackRole.Pad, false).Add(Songs.TrackRole.Solo, true)),
        new(Scale: Scales.Dorian, Meter: Meter.Options[2].Meter),
        new(Darkness: -1, Intensity: 1),
        new(Darkness: 1, Intensity: -1)
    ];

    /// <summary>The fingerprint of the songs of seeds 0 to <paramref name="count" /> - 1 and of <paramref name="genres" />' songs, as 16 hex digits.</summary>
    public static string Compute(int count, IReadOnlyList<(string Id, Genre Genre)> genres)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        // generated side by side, hashed in the seeds' order, and then the songs of values supplied
        foreach (var file in Enumerable.Range(0, count).AsParallel().AsOrdered().Select(seed => Write(seed, SongOverrides.None)))
            hash.AppendData(file);
        foreach (var (_, file) in OverriddenSongs())
            hash.AppendData(file);
        foreach (var (_, file) in GenreSongs(genres))
            hash.AppendData(file);

        return Convert.ToHexString(hash.GetHashAndReset())[..16];
    }

    /// <summary>
    ///     The fingerprint of the edited songs alone (<see cref="EditedSongs" />), as 16 hex digits, which the songs' version
    ///     does not hash: the deploy keeps it beside it (<see cref="SongsVersion.Edited" />), so that a page tells an edited
    ///     link whose takes may sound otherwise since it was made from one whose songs do.
    /// </summary>
    public static string ComputeEdited(IReadOnlyList<(string Id, Genre Genre)> genres)
    {
        ArgumentOutOfRangeException.ThrowIfZero(genres.Count);

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var (_, file) in EditedSongs(genres))
            hash.AppendData(file);
        return Convert.ToHexString(hash.GetHashAndReset())[..16];
    }

    /// <summary>
    ///     Each song's hash of seeds 0 to <paramref name="count" /> - 1, a line a seed, "seed hash", then of each genre's
    ///     songs, "genre/seed hash", and then of the songs of values supplied, "overrides/index/seed hash", every song the
    ///     fingerprint hashes, so that two builds' lists compared count the songs a change changed; and last the edited songs,
    ///     "edited/genre/seed hash", which the songs' version does not hash, but a change to them is counted.
    /// </summary>
    public static IEnumerable<string> ComputeBySong(int count, IReadOnlyList<(string Id, Genre Genre)> genres) =>
        Enumerable.Range(0, count).AsParallel().AsOrdered().Select(seed => $"{seed} {Hash(Write(seed, SongOverrides.None))}").ToList()
            .Concat(GenreSongs(genres).Select(x => $"{x.Name} {Hash(x.File)}"))
            .Concat(OverriddenSongs().Select(x => $"{x.Name} {Hash(x.File)}"))
            .Concat(EditedSongs(genres).Select(x => $"{x.Name} {Hash(x.File)}"));

    /// <summary>
    ///     The edited songs: seeds 0 to <see cref="EditedSongCount" /> - 1, each in the genres in turn, a form edit, takes, a
    ///     value set and point lists drawn on it, as the editor's user might make them, named "edited/genre/seed", in order; none where no genre is given.
    /// </summary>
    private static IEnumerable<(string Name, byte[] File)> EditedSongs(IReadOnlyList<(string Id, Genre Genre)> genres) =>
        Enumerable.Range(0, genres.Count == 0 ? 0 : EditedSongCount).AsParallel().AsOrdered().Select(seed =>
        {
            var (id, genre) = genres[seed % genres.Count];
            var overrides = new SongOverrides(Genre: genre);
            using (var trace = StateTrace.Start(explains: false))
            {
                SongGenerator.GenerateSong((ulong)seed, overrides);
                overrides = FormEdits.Edit((ulong)seed, overrides, [..trace.Entries]);
            }
            return (Name: $"edited/{id}/{seed}", File: Write(seed, overrides));
        });

    private static string Hash(byte[] file) => Convert.ToHexString(SHA256.HashData(file))[..16];

    /// <summary>Each of the values supplied played on seeds 0 to <see cref="OverrideSeeds" /> - 1, named "overrides/index/seed", in order.</summary>
    private static IEnumerable<(string Name, byte[] File)> OverriddenSongs() =>
        Overrides.SelectMany((x, i) => Enumerable.Range(0, OverrideSeeds).Select(seed => (Name: $"overrides/{i}/{seed}", Seed: seed, Overrides: x))).AsParallel().AsOrdered()
            .Select(x => (x.Name, Write(x.Seed, x.Overrides)));

    /// <summary>The moods a genre's first song is played at as well: its darkness's ends and its middle, given, which the page gives a genre.</summary>
    private static readonly double[] GenreDarknesses = [-1, 0, 1];

    /// <summary>
    ///     Each genre's songs of seeds 0 to <see cref="GenreSeeds" /> - 1, named "genre/seed", and its first song at each of
    ///     <see cref="GenreDarknesses" />, named "genre/darkness/value/0", so that a mood given past a genre's span is hashed,
    ///     in order.
    /// </summary>
    private static IEnumerable<(string Name, byte[] File)> GenreSongs(IReadOnlyList<(string Id, Genre Genre)> genres) =>
        genres.SelectMany(x => Enumerable.Range(0, GenreSeeds).Select(seed => (Name: $"{x.Id}/{seed}", x.Genre, Seed: seed, Darkness: (double?)null))
                .Concat(GenreDarknesses.Select(darkness => (Name: $"{x.Id}/darkness/{darkness}/0", x.Genre, Seed: 0, Darkness: (double?)darkness)))).AsParallel().AsOrdered()
            .Select(x => (x.Name, Write(x.Seed, new SongOverrides(Genre: x.Genre, Darkness: x.Darkness))));

    /// <summary>A song's MIDI file as the fingerprint hashes it, without the build's label.</summary>
    private static byte[] Write(int seed, SongOverrides overrides)
    {
        using var stream = new MemoryStream();
        Render.RenderSong(SongGenerator.GenerateSong((ulong)seed, overrides)).Write(stream, null);
        return stream.ToArray();
    }
}

namespace Rmg.Core.Songs;

public static class SongFile
{
    /// <returns>The file name a song with <paramref name="songSeed" /> is stored and downloaded under.</returns>
    public static string GetName(ulong songSeed)
    {
        return $"song-{Base62.FromSeed(songSeed)}.mid";
    }

    /// <returns>
    ///     The file name a song with <paramref name="songSeed" /> made in the preset <paramref name="preset" /> is stored
    ///     under, which is another song than the seed's own.
    /// </returns>
    public static string GetName(ulong songSeed, string preset)
    {
        return $"song-{Base62.FromSeed(songSeed)}-{preset}.mid";
    }
}

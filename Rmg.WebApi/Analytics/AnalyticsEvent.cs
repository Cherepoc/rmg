using Rmg.WebApi.Songs;

namespace Rmg.WebApi.Analytics;

/// <summary>
///     What the page reports. The names are a closed set, and every event carries at most the fields of
///     <see cref="EventRequest" />, so a public endpoint can only ever write shapes this server already knows.
/// </summary>
public static class EventNames
{
    public const string PageOpen = "page_open";
    public const string SongGenerated = "song_generated";
    public const string SongFailed = "song_failed";
    public const string SoundFontReady = "soundfont_ready";
    public const string SoundFontFailed = "soundfont_failed";
    public const string AudioReady = "audio_ready";
    public const string Played = "play";
    public const string Listened = "listened";
    public const string MixChanged = "mix_changed";
    public const string DownloadedMidi = "download_mid";
    public const string ExportedMp3 = "export_mp3";
    public const string Shared = "shared";

    /// <summary>A genre was chosen, its detail the preset's id, "own" for one made here, "any" for Any genre, or "none".</summary>
    public const string GenreChosen = "genre_chosen";

    /// <summary>
    ///     A song's rating changed, its detail the change, "from>to", each "up", "down" or "none": a like is "none>up", a
    ///     like turned into a dislike "up>down" and taken back "down>none".
    /// </summary>
    public const string Rated = "rated";

    /// <summary>
    ///     A verdict of the listening mode on a song heard with a device and without, its detail the question's id and
    ///     the verdict, "gate:with", the song with it better, "without", "same" or "unsure".
    /// </summary>
    public const string Verdict = "verdict";

    /// <summary>Every name an event may have.</summary>
    public static IReadOnlySet<string> All { get; } = new HashSet<string>
    {
        PageOpen, SongGenerated, SongFailed, SoundFontReady, SoundFontFailed, AudioReady,
        Played, Listened, MixChanged, DownloadedMidi, ExportedMp3, Shared, Rated, GenreChosen, Verdict
    };

    public static bool IsKnown(string? name)
    {
        return name is not null && All.Contains(name);
    }

    /// <summary>The events a visitor tells on purpose, a rating and a verdict, rather than its page by itself; the caps count the two apart.</summary>
    public static IReadOnlyList<string> Deliberate { get; } = [Rated, Verdict];

    /// <summary>Whether a visitor tells it on purpose (<see cref="Deliberate" />).</summary>
    public static bool IsDeliberate(string? name) => name is not null && Deliberate.Contains(name);

    /// <summary>The deliberate events as an SQL list, for a query that counts them apart.</summary>
    public static string DeliberateSql { get; } = string.Join(", ", Deliberate.Select(x => $"'{x}'"));
}

/// <param name="Name">One of <see cref="EventNames" />. Anything else is refused.</param>
/// <param name="Ms">How long something took, in milliseconds.</param>
/// <param name="Bytes">How large something was.</param>
/// <param name="Seconds">How long something was listened to.</param>
/// <param name="Seed">
///     The song it was about, in letters and digits (<see cref="Rmg.Core.Base62" />), all 64 of its bits, which a number
///     in JSON could not carry; the only thing here that identifies anything.
/// </param>
/// <param name="Detail">One short word of context: where a soundfont came from, which control was moved.</param>
/// <param name="Version">
///     The songs' version the song was made by (<c>X-Song-Version</c>), which a seed needs to name a song: the same
///     seed is another song in another version.
/// </param>
/// <param name="Settings">
///     What the song was heard with (<see cref="SongSettings" />): its unconventionality, which a given one names the
///     song by, and its mix. Anything that does not read as settings is dropped, and the event kept.
/// </param>
/// <param name="Genre">
///     The genre the song was made in: a preset's id, such as "rock", or the key the server keeps another genre by
///     (<see cref="Genres.GenreStore" />), letters and digits both; none for a song in no genre. Anything else is dropped.
/// </param>
public sealed record EventRequest(
    string? Name,
    long? Ms = null,
    long? Bytes = null,
    double? Seconds = null,
    string? Seed = null,
    string? Detail = null,
    string? Version = null,
    string? Settings = null,
    string? Genre = null
);

/// <summary>An event as it is kept: the request, with the day and the visitor it came from, the seed as its 64 bits.</summary>
public sealed record StoredEvent(
    DateTimeOffset At,
    string Day,
    string Visitor,
    string Name,
    long? Ms,
    long? Bytes,
    double? Seconds,
    long? Seed,
    string? Detail,
    string? Version,
    SongSettings? Settings,
    string? Genre
);

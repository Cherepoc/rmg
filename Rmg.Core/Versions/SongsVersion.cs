using System.Reflection;
using System.Text.RegularExpressions;

namespace Rmg.Core.Versions;

/// <summary>
///     RMG's version as it is heard: a number, such as 0.5.001, that goes up when the songs change, so that a seed
///     listened to or rated is known by the songs it was heard as. It is read from the file VERSION at build, beside
///     the songs' fingerprint it stands for (<see cref="SongFingerprint" />), which the deploy compares to bump the
///     number; the seeds stay free to change from one number to the next.
/// </summary>
public static partial class SongsVersion
{
    private static readonly Assembly Assembly = typeof(SongsVersion).Assembly;

    /// <summary>The number, as major.minor.patch, the patch in three digits at least.</summary>
    public static string Number { get; } = ReadNumber();

    /// <summary>
    ///     The edited songs' fingerprint the number stands beside (<see cref="SongFingerprint.ComputeEdited" />), 16 hex digits,
    ///     read from the file VERSION at build, which the deploy keeps: what an edited link names with the number, as the edited
    ///     songs may change while the songs do not.
    /// </summary>
    public static string Edited { get; } = ReadEdited();

    /// <summary>The commit RMG is built from, as the build stamps it, or null where it was built outside git.</summary>
    public static string? Commit { get; } = ReadCommit();

    /// <summary>What a song's MIDI file says it is: the number, the commit and the seed.</summary>
    public static string Label(ulong seed)
    {
        var name = Base62.FromSeed(seed);
        return Commit is null ? $"RMG {Number}, seed {name}" : $"RMG {Number} ({Commit[..Math.Min(7, Commit.Length)]}), seed {name}";
    }

    /// <summary>What a song of a genre's MIDI file says it is: the number, the commit, the seed and the genre, as a link names it, since the seed alone names another song.</summary>
    /// <param name="genre">The genre as a link names it: a preset's name, or a genre's key the server keeps it by.</param>
    public static string Label(ulong seed, string genre) => $"{Label(seed)}, genre {genre}";

    /// <summary>
    ///     Whether a text is a number of the version's form, in ASCII digits and nine at most a part, and written as the
    ///     version writes it, no part led by a zero but the patch's padding to three, so that one number has one spelling.
    /// </summary>
    public static bool IsNumber(string? text)
    {
        return text is not null && NumberPattern().IsMatch(text);
    }

    /// <summary>
    ///     Whether a text is a version the analytics accept: a number of the form, and none after this one, which no page
    ///     this server served can have heard.
    /// </summary>
    public static bool IsHeard(string? text) => IsNumber(text) && Compare(text!, Number) <= 0;

    /// <summary>Two numbers by their parts, so that 0.5.1000 comes after 0.5.999, where text would put it before; a text not of the form first.</summary>
    public static int Compare(string first, string second)
    {
        static long[] Parts(string text) => IsNumber(text) ? [..text.Split('.').Select(long.Parse)] : [];
        var (a, b) = (Parts(first), Parts(second));
        if (a.Length == 0 || b.Length == 0)
            return a.Length.CompareTo(b.Length);
        return a.Zip(b, (x, y) => x.CompareTo(y)).FirstOrDefault(x => x != 0);
    }

    private static string ReadNumber()
    {
        var number = Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().SingleOrDefault(x => x.Key == nameof(SongsVersion))?.Value;
        if (!IsNumber(number))
            throw new InvalidOperationException($"The build stamped no songs' version of the form 0.5.000 from the file VERSION, but '{number}'.");

        return number!;
    }

    private static string ReadEdited()
    {
        var edited = Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().SingleOrDefault(x => x.Key == nameof(Edited))?.Value;
        if (edited is null || !EditedPattern().IsMatch(edited))
            throw new InvalidOperationException($"The build stamped no edited songs' fingerprint of 16 hex digits from the file VERSION, but '{edited}'.");

        return edited;
    }

    private static string? ReadCommit()
    {
        var informational = Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        var plus = informational?.IndexOf('+') ?? -1;
        return plus < 0 ? null : informational![(plus + 1)..];
    }

    [GeneratedRegex(@"^[0-9A-F]{16}\z")]
    private static partial Regex EditedPattern();

    [GeneratedRegex(@"^(?:0|[1-9][0-9]{0,8})\.(?:0|[1-9][0-9]{0,8})\.(?:[0-9]{3}|[1-9][0-9]{3,8})\z")]
    private static partial Regex NumberPattern();
}

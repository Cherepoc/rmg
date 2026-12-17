using Rmg.Core;
using Rmg.Core.Probabilities;
using System.Globalization;

namespace Rmg;

/// <summary>What the command line asks for other than songs.</summary>
public enum CliCommand
{
    Generate,
    Help,

    /// <summary>RMG's songs' version and commit.</summary>
    Version,

    /// <summary>The songs' fingerprint, which the deploy compares with the file VERSION.</summary>
    Fingerprint,

    /// <summary>Each corpus song's hash by its seed, so that two builds' lists compared count the songs a change changed.</summary>
    FingerprintSongs,

    /// <summary>The edited songs' fingerprint, which the deploy keeps in the file VERSION beside the songs'.</summary>
    FingerprintEdited
}

public sealed record CliParseResult(CliOptions? Options, string? Error, CliCommand Command)
{
    public static CliParseResult Help { get; } = new(null, null, CliCommand.Help);

    public bool ShowHelp => Command == CliCommand.Help;

    public static CliParseResult Success(CliOptions options)
    {
        return new CliParseResult(options, null, CliCommand.Generate);
    }

    public static CliParseResult Failure(string error)
    {
        return new CliParseResult(null, error, CliCommand.Generate);
    }
}

public static class CliOptionsParser
{
    public const string DefaultOutputDirectory = "songs";
    public const int DefaultCount = 1;

    public const string Usage = """
        Usage: rmg [options]

        Options:
          -o, --output <dir>   Directory to write the songs to (default: ./songs)
          -n, --count <n>      Number of songs to generate, at least 1 (default: 1)
          -s, --seed <seed>    Seed of the randomizer that provides a seed for every song, in letters
                               and digits as the page writes seeds (default: random, printed so the
                               run can be repeated)
          -g, --genre <id>     The page's preset the songs are made in, by its id, such as rock or
                               ballad (default: none, the songs' own)
          --version            Print RMG's songs' version and commit
          --fingerprint        Print the fingerprint of the songs of the corpus's seeds, which changes
                               when the songs do
          --fingerprint-songs  Print each corpus song's hash by its seed, two builds' lists compared
                               counting the songs a change changed
          --fingerprint-edited Print the fingerprint of the edited songs, which changes when an edited
                               song's takes do
          -h, --help           Show this help
        """;

    /// <param name="args">Command line arguments.</param>
    /// <param name="defaultSeedFactory">Provides the seed when none is passed. Random by default.</param>
    public static CliParseResult Parse(string[] args, Func<ulong>? defaultSeedFactory = null)
    {
        var outputDirectory = DefaultOutputDirectory;
        var count = DefaultCount;
        ulong? seed = null;
        string? genre = null;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg is "-h" or "--help" or "-?")
                return CliParseResult.Help;
            if (arg == "--version")
                return new CliParseResult(null, null, CliCommand.Version);
            if (arg == "--fingerprint")
                return new CliParseResult(null, null, CliCommand.Fingerprint);
            if (arg == "--fingerprint-songs")
                return new CliParseResult(null, null, CliCommand.FingerprintSongs);
            if (arg == "--fingerprint-edited")
                return new CliParseResult(null, null, CliCommand.FingerprintEdited);

            var name = arg;
            string? inlineValue = null;
            if (arg.StartsWith("--", StringComparison.Ordinal) && arg.IndexOf('=') is var equalsIndex and > 0)
            {
                name = arg[..equalsIndex];
                inlineValue = arg[(equalsIndex + 1)..];
            }

            switch (name)
            {
                case "-o" or "--output":
                    if (!TryReadValue(args, ref i, name, inlineValue, out var outputValue, out var outputError))
                        return CliParseResult.Failure(outputError);
                    if (string.IsNullOrWhiteSpace(outputValue))
                        return CliParseResult.Failure($"Option '{name}' must not be empty.");
                    outputDirectory = outputValue;
                    break;

                case "-n" or "--count":
                    if (!TryReadInt(args, ref i, name, inlineValue, out var countValue, out var countError))
                        return CliParseResult.Failure(countError);
                    if (countValue < 1)
                        return CliParseResult.Failure($"Option '{name}' must be at least 1.");
                    count = countValue;
                    break;

                case "-s" or "--seed":
                    if (!TryReadValue(args, ref i, name, inlineValue, out var seedText, out var seedError))
                        return CliParseResult.Failure(seedError);
                    if (Base62.ToSeed(seedText) is not { } seedValue)
                        return CliParseResult.Failure($"'{seedText}' is not a seed for '{name}'. A seed is up to {Base62.SeedLength} letters and digits.");
                    seed = seedValue;
                    break;

                case "-g" or "--genre":
                    if (!TryReadValue(args, ref i, name, inlineValue, out var genreText, out var genreError))
                        return CliParseResult.Failure(genreError);
                    if (Rmg.WebApi.Genres.GenrePresetFile.All.All(x => x.Id != genreText))
                        return CliParseResult.Failure($"'{genreText}' is no preset for '{name}'. The presets: {string.Join(", ", Rmg.WebApi.Genres.GenrePresetFile.All.Select(x => x.Id))}.");
                    genre = genreText;
                    break;

                default:
                    return CliParseResult.Failure(
                        arg.StartsWith('-')
                            ? $"Unknown option '{arg}'."
                            : $"Unexpected argument '{arg}'."
                    );
            }
        }

        seed ??= (defaultSeedFactory ?? Seeds.Random)();
        return CliParseResult.Success(new CliOptions(outputDirectory, count, seed.Value, genre));
    }

    private static bool TryReadValue(
        string[] args,
        ref int index,
        string name,
        string? inlineValue,
        out string value,
        out string error
    )
    {
        error = string.Empty;
        if (inlineValue is not null)
        {
            value = inlineValue;
            return true;
        }

        // the next argument is always the value, whatever it starts with, a dash too
        if (index + 1 < args.Length)
        {
            value = args[++index];
            return true;
        }

        value = string.Empty;
        error = $"Option '{name}' requires a value.";
        return false;
    }

    private static bool TryReadInt(
        string[] args,
        ref int index,
        string name,
        string? inlineValue,
        out int value,
        out string error
    )
    {
        value = 0;
        if (!TryReadValue(args, ref index, name, inlineValue, out var text, out error))
            return false;

        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            return true;

        error = $"Invalid value '{text}' for '{name}': expected a 32-bit integer.";
        return false;
    }
}

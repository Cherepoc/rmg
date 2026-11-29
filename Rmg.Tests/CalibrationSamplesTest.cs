using System.Text.RegularExpressions;

namespace Rmg.Tests;

/// <summary>
///     The tests that print what they measure and draw fewer than 64 songs, read from the tests' sources: a calibration
///     among them measures too few (CLAUDE.md), a rule that prints a count alone does not.
/// </summary>
public sealed class CalibrationSamplesTest
{
    [Test]
    [Explicit]
    public async Task Report()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "Rmg.Tests")))
            directory = directory.Parent;
        var tests = Path.Combine(directory?.FullName ?? throw new InvalidOperationException("No repository above the tests."), "Rmg.Tests");
        foreach (var file in Directory.GetFiles(tests, "*.cs", SearchOption.AllDirectories).Where(x => !x.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")))
        {
            var source = File.ReadAllText(file);
            // the file's constants, which a count may name
            var constants = Regex.Matches(source, @"const int (\w+) = (\d+);").DistinctBy(x => x.Groups[1].Value).ToDictionary(x => x.Groups[1].Value, x => int.Parse(x.Groups[2].Value));
            // its attributes, each a bracket's to its own close, an array among its arguments
            foreach (Match test in Regex.Matches(source, @"((?:\s*\[(?:[^\[\]]|\[[^\]]*\])+\]\s*)+)public async Task (\w+)\("))
            {
                if (!test.Groups[1].Value.Contains("[Test") || test.Groups[1].Value.Contains("Explicit"))
                    continue;
                // the method's body, to its closing brace
                var (start, depth, end) = (source.IndexOf('{', test.Index + test.Length), 0, 0);
                if (start < 0)
                    continue;
                for (end = start; end < source.Length; end++)
                    if (source[end] == '{') depth++;
                    else if (source[end] == '}' && --depth == 0) break;
                var body = source[start..end];
                // its songs counted in its body, or where none is, in the class's helpers and fields it draws them through
                var counts = Counts(body, constants);
                var helper = counts.Length == 0;
                if (helper)
                    counts = Counts(source, constants);
                if (!body.Contains("Console.WriteLine") || counts.Length == 0)
                    continue;
                var name = $"{Path.GetRelativePath(tests, file)}: {test.Groups[2].Value}";
                if (counts.All(x => x is null))
                    Console.WriteLine($"{name}, its count not literal{(helper ? ", in a helper" : "")}");
                else if (counts.Max() < 64)
                    Console.WriteLine($"{name}, {counts.Max()} songs{(helper ? ", in a helper" : "")}");
            }
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     The song counts a source draws: a range of seeds from 0, the corpus's range or its stream, or a corpus measured,
    ///     each a number, a constant of the file's or a product of them; none for a count it cannot reckon, a variable's.
    /// </summary>
    private static int?[] Counts(string source, IReadOnlyDictionary<string, int> constants) =>
        Regex.Matches(source, @"(?:Enumerable\.Range\(0,\s*|TestCorpus\.Range\(|TestCorpus\.Stream\(|TestCorpus\.Measure\()([\w\s*]+?)\s*[),]")
            .Select(x => x.Groups[1].Value.Split('*', StringSplitOptions.TrimEntries)
                .Aggregate((int?)1, (product, term) => int.TryParse(term, out var number) ? product * number : constants.TryGetValue(term, out var constant) ? product * constant : null))
            .ToArray();
}

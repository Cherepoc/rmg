using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Text.Json;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;

namespace Rmg.Tests.Genres;

/// <summary>The page's presets (<c>Rmg.WebApi/Client/genres.json</c>), as the page sends them, every amount a whole percent, or three of them.</summary>
internal static class GenrePresets
{
    internal sealed record Preset(string Id, string Name, string Description, Dictionary<string, Dictionary<string, JsonElement>> Choices);

    public static IReadOnlyList<Preset> All { get; } = Read();

    private static IReadOnlyList<Preset> Read() => [..Rmg.WebApi.Genres.GenrePresetFile.All.Select(x => new Preset(x.Id, x.Name, x.Description, x.Choices))];

    /// <summary>A preset's genre, as a request reads it (<see cref="Rmg.WebApi.Songs.GenerateSongRequest.Genre" />); what is wrong with it fails.</summary>
    public static Genre Genre(Preset preset) => All.Any(x => ReferenceEquals(x, preset)) ? Genres.GetOrAdd(preset, Read) : Read(preset);

    public static Genre Genre(string id) => Genre(All.Single(x => x.Id == id));

    private static Genre Read(Preset preset) =>
        Rmg.WebApi.Genres.GenrePresetFile.Genre(new Rmg.WebApi.Genres.GenrePreset(preset.Id, preset.Name, preset.Description, preset.Choices));

    // each preset's genre as it is read once and shared, as it is immutable, so that its songs are known by it (IdOf); a
    // preset changed (Without), its id the same, read afresh every time and known as none
    private static readonly ConcurrentDictionary<Preset, Genre> Genres = new(ReferenceEqualityComparer.Instance);

    /// <summary>The preset whose genre it is, as <see cref="Genre(Preset)" /> read it, the very one; none for any other genre, however alike.</summary>
    public static string? IdOf(Genre genre) => Genres.FirstOrDefault(x => ReferenceEquals(x.Value, genre)).Key?.Id;

    /// <summary>A preset with one of its choices set to the options given, each at its chance at every end, the choice's others not played.</summary>
    public static Genre With(string id, GenreChoice choice, params (string Option, double Chance)[] options)
    {
        var genre = Genre(id);
        return Checked(genre with { Choices = genre.Choices.SetItem(choice.Name, options.ToImmutableDictionary(x => x.Option, x => new ByConvention(x.Chance, x.Chance, x.Chance))) });
    }

    /// <summary>A preset with several of its choices set, each to the options given at their amounts at every end, the choices' others not played.</summary>
    public static Genre With(string id, params (GenreChoice Choice, (string Option, double Chance)[] Options)[] choices)
    {
        var genre = Genre(id);
        return Checked(genre with { Choices = choices.Aggregate(genre.Choices, (all, x) => all.SetItem(x.Choice.Name, x.Options.ToImmutableDictionary(o => o.Option, o => new ByConvention(o.Chance, o.Chance, o.Chance)))) });
    }

    /// <summary>A preset with an option added to one of its choices, played always at every end, the choice's own options as they are.</summary>
    public static Genre Adding(string id, GenreChoice choice, string option)
    {
        var genre = Genre(id);
        var own = genre.Choices.GetValueOrDefault(choice.Name, ImmutableDictionary<string, ByConvention>.Empty);
        return Checked(genre with { Choices = genre.Choices.SetItem(choice.Name, own.SetItem(option, new ByConvention(1, 1, 1))) });
    }

    /// <summary>
    ///     A genre a test builds, as it is, failing where it names a choice or an option the genres have not, as a request's
    ///     would (<see cref="Rmg.Core.Composition.Genre.Read" />): a name mistyped, or renamed since, would otherwise leave the
    ///     device as the songs have it, or switch it off, and a rule of its absence pass with nothing tested.
    /// </summary>
    public static Genre Checked(Genre genre)
    {
        foreach (var (name, options) in genre.Choices)
        {
            var choice = GenreChoices.All.FirstOrDefault(x => x.Name == name) ?? throw new InvalidOperationException($"{name} is not a choice a genre may name.");
            if (options.Keys.FirstOrDefault(x => choice.Options.All(o => o.Name != x)) is { } unknown)
                throw new InvalidOperationException($"{unknown} is not an option of {name}.");
        }

        return genre;
    }

    /// <summary>A preset without one of its choices, which its songs then take at the songs' own amounts: the same songs with its device as the songs have it.</summary>
    public static Genre Without(string id, string choice)
    {
        var preset = All.Single(x => x.Id == id);
        return Genre(preset with { Choices = preset.Choices.Where(x => x.Key != choice).ToDictionary() });
    }
}

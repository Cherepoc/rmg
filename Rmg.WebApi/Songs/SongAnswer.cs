using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Rmg.Core.Songs;

namespace Rmg.WebApi.Songs;

/// <summary>
///     A song as the page's map asks for it, in one JSON answer: what the headers of the MIDI answer carry, the file itself
///     and the song's view (<see cref="SongView" />).
/// </summary>
/// <param name="Seed">The seed, in Base62, as <c>X-Song-Seed</c>.</param>
/// <param name="Version">The songs' version, as <c>X-Song-Version</c>.</param>
/// <param name="GenreKey">The key its genre is kept by, as <c>X-Genre-Key</c>; none for a song of no genre, or one not kept.</param>
/// <param name="Report">What it drew or was given, as <c>X-Song-Settings</c>.</param>
/// <param name="Midi">The MIDI file, in base64.</param>
public sealed record SongAnswer(string Seed, string Version, string? GenreKey, SongReport Report, string Midi, SongViewResponse View);

/// <summary>A song's view (<see cref="SongView" />) as the page reads it: its roles and kinds by name, as the report names its parts and sections, and its lanes.</summary>
public sealed record SongViewResponse(
    FormResponse Form,
    SpanResponse Intro,
    ImmutableArray<AppearanceResponse> Appearances,
    SpanResponse Ending,
    ImmutableArray<double> Bars,
    double Seconds,
    double PlaysLean,
    bool HasTarget,
    SongEdits Edits,
    ImmutableDictionary<string, ImmutableDictionary<string, double>> Rhythms,
    ImmutableDictionary<string, ImmutableArray<string>> GenreOptions,
    ImmutableArray<LaneResponse> Lanes
)
{
    public static SongViewResponse Of(SongView view) => new(
        new FormResponse([..view.Form.SectionIds], view.Form.Roles.OrderBy(x => x.Key).ToImmutableDictionary(x => x.Key.ToString(), x => Name(x.Value)), view.Form.Pass),
        new SpanResponse(Name(view.Intro.Kind), view.Intro.Start, view.Intro.End),
        [
            ..view.Appearances.Select(x => new AppearanceResponse(x.Section, x.Id, Name(x.Role), x.Ordinal, x.Copy, x.Start, x.End, x.FirstBar, x.BarCount, x.Energy, x.Passes,
                [..x.Plays.Select(Name)], x.Letters.ToImmutableDictionary(l => Name(l.Key), l => l.Value), x.Chosen, x.Values, x.Fill, x.Offers))
        ],
        new SpanResponse(Name(view.Ending.Kind), view.Ending.Start, view.Ending.End),
        view.Bars,
        view.Seconds,
        view.PlaysLean,
        view.HasTarget,
        view.Edits,
        view.Rhythms,
        view.GenreOptions,
        [..view.Lanes.Select(x => new LaneResponse(x.Name, x.Part is { } part ? Name(part) : null, x.Steps, x.ReadOnly, x.Unadjusted, x.Intro, x.Ending, x.Pairs, x.NoPairs, x.Range))]
    );

    private static string Name<T>(T value) where T : notnull
    {
        var name = value.ToString()!;
        return char.ToLowerInvariant(name[0]) + name[1..];
    }
}

/// <summary>A song's form as it was drawn: its sections' ids in its order, each id's role, and a cycle's pass, which the page echoes back as given.</summary>
public sealed record FormResponse(ImmutableArray<int> SectionIds, ImmutableDictionary<string, string> Roles, int Pass);

/// <summary>An intro or an ending: its kind, and where it plays, in seconds.</summary>
public sealed record SpanResponse(string Kind, double Start, double End);

/// <summary>An appearance of a section (<see cref="AppearanceView" />), its role and its parts by name, the drums' fill into it, and what each option of a value set it would do there.</summary>
public sealed record AppearanceResponse(
    long Section,
    int Id,
    string Role,
    int Ordinal,
    int Copy,
    double Start,
    double End,
    int FirstBar,
    int BarCount,
    double Energy,
    int Passes,
    ImmutableArray<string> Plays,
    ImmutableDictionary<string, ImmutableArray<int>> Letters,
    ImmutableDictionary<string, string> Chosen,
    ImmutableDictionary<string, SectionValueView> Values,
    FillView? Fill,
    AppearanceOffers Offers
);

/// <summary>A lane as the song plays it (<see cref="Rmg.Core.Composition.LaneView" />), its part by name as the appearances' parts are, none for the song's.</summary>
/// <param name="Name">The lane's, as the options' lanes name it (<see cref="LaneOption" />).</param>
/// <param name="Steps">Each step, <c>[seconds, value]</c>, the velocity's <c>[seconds, MIDI, sum]</c>.</param>
/// <param name="ReadOnly">Why it takes no points in this song beyond its entry's reason; none else.</param>
/// <param name="Unadjusted">Where the song's points change it, its steps as it would play without them; left out elsewhere, as most lanes have none.</param>
/// <param name="Intro">Why a list of it in the intro plays nowhere in this song; left out where it plays.</param>
/// <param name="Ending">Why a list of it in the ending plays nowhere in this song; left out where it plays.</param>
/// <param name="Pairs">The swing's: where each swung pair starts in a bar, in quarters from its start, of the intro, each appearance and the ending; left out for any other lane.</param>
/// <param name="NoPairs">The swing's: why a list of it plays nowhere in an appearance whose pairs are none; left out where every one has some.</param>
/// <param name="Range">The swing's: how much a point may adjust it and its domain in this song, in place of its option's; left out for any other lane.</param>
public sealed record LaneResponse(string Name, string? Part, ImmutableArray<ImmutableArray<double>> Steps, string? ReadOnly,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ImmutableArray<ImmutableArray<double>>? Unadjusted,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Intro,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Ending,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ImmutableArray<ImmutableArray<double>>? Pairs,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? NoPairs,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Rmg.Core.Composition.LaneRange? Range);

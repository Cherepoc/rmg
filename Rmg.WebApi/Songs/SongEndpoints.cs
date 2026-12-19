using System.Collections.Immutable;
using System.Diagnostics;
using System.Text.Json;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Core.Versions;
using Rmg.WebApi.Analytics;

namespace Rmg.WebApi.Songs;

public static class SongEndpoints
{
    /// <param name="isListening">Whether a song may be asked for with stages left out (<see cref="ServerSettings.IsListening" />).</param>
    /// <param name="isEditing">Whether a song may be asked for as JSON with its view, for the page's map (<see cref="ServerSettings.IsEditing" />).</param>
    public static void MapSongs(this IEndpointRouteBuilder routes, bool isListening, bool isEditing)
    {
        routes.MapPost("/api/songs/generate", (HttpContext context, SongQueue queue, SongLog log, Genres.GenreStore genres, ILoggerFactory loggers, GenerateSongRequest? request) =>
            GenerateSong(context, queue, log, genres, loggers.CreateLogger(typeof(SongEndpoints)), request, isListening, isEditing));

        routes.MapGet("/api/songs/options", () => Results.Ok(Options()));

        // what the page shows as RMG's version, and whether it offers its map
        routes.MapGet("/api/version", () => Results.Ok(new VersionResponse(SongsVersion.Number, SongsVersion.Edited, SongsVersion.Commit, isEditing)));
    }

    /// <summary>
    ///     What a song may be given: its tempos, in beats a minute, and its lengths, in seconds, by their steps, its meters, its
    ///     drum pieces and its scales, in the order a request names them by; every entry a section may be set, each its kind,
    ///     its options, its range and its rows' words: the values of a section's own in the order its head lists them, who
    ///     plays, each part's instrument, its role's own listed first, each part's rhythm, feel, figure and arpeggio, and the
    ///     devices of its lines, its drums and its band, each with its group and its part; and the General MIDI instruments as
    ///     a part's instrument names them, by their programs.
    /// </summary>
    internal static SongOptions Options() => new(
        [..Enumerable.Range(0, TempoScale.Steps).Select(x => TempoScale.Multiplier(x) * Meter.BaseTempo)],
        [..Enumerable.Range(0, LengthScale.Steps).Select(LengthScale.Seconds)],
        [..Meter.Options.Select(x => Meter.NameOf(x.Meter))],
        DrumPieces.All,
        [..Scales.All.Select(x => x.Name)],
        // and every part's instrument, by its name, the parts' own entries and the devices, in the registry's order
        [
            ..SongSets.SectionValues.Append(SongSets.Plays).Concat(SongSets.Instruments.Values.OrderBy(x => x.Name, StringComparer.Ordinal)).Concat(SongSets.PartEntries)
                .Concat(SongSets.Devices).Select(SectionValueOption.Of)
        ],
        [..GeneralMidi.Programs.Select(GenreChoices.Name)]
    );

    /// <summary>
    ///     Writes a song as a MIDI file. What it is made of is reported in the headers, since the body is the file
    ///     itself. A song waits its turn (<see cref="SongQueue" />), and one turned away is told to ask again in a moment.
    ///     How long it waited and took, and how it ended, is kept (<see cref="SongLog" />) once its turn is given back, so
    ///     that no core waits on the disk, and its genre kept then too, before the file is written, which its label names
    ///     (<see cref="SongsVersion.Label(ulong, string)" />).
    /// </summary>
    /// <param name="isEditing">
    ///     Whether a song asked for as JSON (<c>Accept: application/json</c>) is answered so, with its view
    ///     (<see cref="SongAnswer" />); a server that does not edit answers the MIDI file whatever is asked.
    /// </param>
    internal static async Task<IResult> GenerateSong(HttpContext context, SongQueue queue, SongLog log, Genres.GenreStore genres, ILogger logger, GenerateSongRequest? request,
        bool isListening, bool isEditing)
    {
        request ??= new GenerateSongRequest();

        if (!request.TryRead(out var seed, out var overrides, out var mix, out var error) || !request.TryReadSkip(out var skipped, out error))
            return Results.BadRequest(new ErrorResponse(error!));
        if (!skipped.IsEmpty && !isListening)
            return Results.BadRequest(new ErrorResponse("This server makes songs whole: stages are left out only where it listens."));
        if (request.IsEdited && !isEditing)
            return Results.BadRequest(new ErrorResponse("This server makes songs as they are drawn: a song is edited only where it edits."));

        var arrived = Stopwatch.GetTimestamp();
        var (running, waiting) = queue.Load;
        long waited;
        long? made = null, rendered = null;
        int? unconventionality = null, notes = null;
        void Record(SongOutcome outcome) => log.Write(new SongMeasurement(
            DateTimeOffset.UtcNow, outcome, waited, made, rendered, running, waiting, SongsVersion.Number, unconventionality, notes));

        SongQueue.Turn turn;
        try
        {
            turn = await queue.Enter(SongQueue.ClientOf(context.Connection.RemoteIpAddress), context.RequestAborted);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            waited = Milliseconds(arrived);
            Record(SongOutcome.CancelledWaiting);
            throw;
        }

        waited = Milliseconds(arrived);
        if (turn.Refusal is { } refusal)
        {
            Record(refusal == SongQueue.Refusal.Client ? SongOutcome.RefusedClient : SongOutcome.RefusedFull);
            return Refused(context, refusal);
        }

        var songSeed = seed ?? Seeds.Random();

        IResult result = Results.Empty;
        SongOutcome ended;
        RenderedSong? renderedSong = null;
        SongReport? report = null;
        SongView? view = null;
        // the map's song is viewed from the trace its making records, its explains off, as only it asks for one
        var isViewed = isEditing && context.Request.GetTypedHeaders().Accept.Any(x => x.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase));
        using (turn)
        {
            try
            {
                // a song nobody waits for any more is given up, its core going to the next
                var started = Stopwatch.GetTimestamp();
                using var trace = isViewed ? StateTrace.Start(explains: false) : null;
                var song = SongGenerator.GenerateSong(songSeed, overrides, skipped, context.RequestAborted);
                made = Milliseconds(started);
                notes = song.Notes?.Values.Sum(x => x.Count);

                started = Stopwatch.GetTimestamp();
                renderedSong = Render.RenderSong(song, mix, context.RequestAborted);
                report = SongReport.Of(song, renderedSong, overrides);
                if (trace is not null)
                    view = SongViews.Make(song, renderedSong, trace.Entries, trace.VariantEntries);
                rendered = Milliseconds(started);
                unconventionality = report.Unconventionality.Value;

                ended = SongOutcome.Made;
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                ended = SongOutcome.CancelledMaking;
                result = Results.Empty;
            }
            catch (Exception ex)
            {
                // kept with what the song was given, so that it can be made again; the client told which song, not why
                ended = SongOutcome.Failed;
                logger.LogError(ex, "Song {Seed} failed, given {Overrides}, leaving out {Skipped}", Base62.FromSeed(songSeed), overrides, string.Join(", ", skipped));
                result = Results.Problem($"Song {Base62.FromSeed(songSeed)} could not be made.", statusCode: 500);
            }
        }

        // the genre kept once the song is made and its core given back, so that a link to the song carries it by its key;
        // a store that fails leaves the song as it is, linked without it
        string? genreKey = null;
        if (ended == SongOutcome.Made && request.Genre is { } genre)
            try
            {
                genreKey = genres.Keep(Genres.GenreStore.Canonical(request.GenreName?.Trim() ?? "", genre), context.Connection.RemoteIpAddress);
                if (genreKey is not null)
                    context.Response.Headers["X-Genre-Key"] = genreKey;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Song {Seed}'s genre could not be kept", Base62.FromSeed(songSeed));
            }

        // and the file written then, labelled with the genre's key where it is kept, as the link names it, since the seed
        // alone names another song; its writing counted in the render's time, as before the genre was kept first
        if (ended == SongOutcome.Made)
            try
            {
                var started = Stopwatch.GetTimestamp();
                var stream = new MemoryStream();
                renderedSong!.Write(stream, genreKey is null ? SongsVersion.Label(songSeed) : SongsVersion.Label(songSeed, genreKey));
                stream.Seek(0, SeekOrigin.Begin);
                rendered += Milliseconds(started);
                result = view is null ? Respond(context, songSeed, report!, stream) : Answer(songSeed, report!, view, stream, genreKey);
            }
            catch (Exception ex)
            {
                ended = SongOutcome.Failed;
                logger.LogError(ex, "Song {Seed} failed, given {Overrides}, leaving out {Skipped}", Base62.FromSeed(songSeed), overrides, string.Join(", ", skipped));
                result = Results.Problem($"Song {Base62.FromSeed(songSeed)} could not be made.", statusCode: 500);
            }

        Record(ended);
        return result;
    }

    private static long Milliseconds(long since) => (long)Stopwatch.GetElapsedTime(since).TotalMilliseconds;

    private static IResult Respond(HttpContext context, ulong songSeed, SongReport report, MemoryStream stream)
    {
        // lets the page show and reuse the seed it actually got when it asked for a random one
        context.Response.Headers["X-Song-Seed"] = Base62.FromSeed(songSeed);

        // and which songs' version it is, which the page reports with what it tells of the song
        context.Response.Headers["X-Song-Version"] = SongsVersion.Number;

        // and everything the song drew or was given, and which channel plays which part, for the page to show and
        // set before a note of it is heard
        context.Response.Headers["X-Song-Settings"] = JsonSerializer.Serialize(report, AppJsonContext.Default.SongReport);

        return Results.File(stream, "audio/midi", SongFile.GetName(songSeed));
    }

    /// <summary>A song as the map asks for it: the file, what it drew or was given and its view, in one JSON answer (<see cref="SongAnswer" />).</summary>
    private static IResult Answer(ulong songSeed, SongReport report, SongView view, MemoryStream stream, string? genreKey) =>
        Results.Json(new SongAnswer(Base62.FromSeed(songSeed), SongsVersion.Number, genreKey, report, Convert.ToBase64String(stream.ToArray()), SongViewResponse.Of(view)),
            AppJsonContext.Default.SongAnswer);

    /// <summary>A song turned away by the queue, as every endpoint that makes one answers it: a client's own too many, or a busy server.</summary>
    internal static IResult Refused(HttpContext context, SongQueue.Refusal refusal)
    {
        context.Response.Headers.RetryAfter = "1";
        return refusal == SongQueue.Refusal.Client
            ? Results.Problem("You have as many songs waiting as you may.", statusCode: StatusCodes.Status429TooManyRequests)
            : Results.Problem("The server is busy making other songs.", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}

/// <summary>What a song may be given, in the order a request names them by.</summary>
/// <param name="Tempos">The tempos, in beats a minute, by their steps (<see cref="TempoScale" />).</param>
/// <param name="Lengths">The lengths, in seconds, by their steps (<see cref="LengthScale" />).</param>
/// <param name="Meters">The meters, as time signatures.</param>
/// <param name="DrumPieces">The drum pieces, by the names a request gives them in, with their groups and the notes they sound.</param>
/// <param name="Modes">The scales a song may start in, by their names.</param>
/// <param name="SectionValues">
///     Every entry a section may be set, each worded as the page shows its rows: the values of a section's own, in the order
///     its head lists them (<see cref="SongSets.SectionValues" />), who plays (<see cref="SongSets.Plays" />), each part's
///     instrument (<see cref="SongSets.Instruments" />), each part's rhythm, feel, figure and arpeggio (<see cref="SongSets.PartEntries" />),
///     and its devices, its lines', its drums', its band's and who solos (<see cref="SongSets.Devices" />).
/// </param>
/// <param name="Instruments">Every General MIDI instrument as a part's instrument names it, its option, by its program, which the page names it by.</param>
public sealed record SongOptions(ImmutableArray<double> Tempos, ImmutableArray<double> Lengths, ImmutableArray<string> Meters, ImmutableArray<DrumPiece> DrumPieces, ImmutableArray<string> Modes,
    ImmutableArray<SectionValueOption> SectionValues, ImmutableArray<string> Instruments);

/// <summary>
///     A value of a section's own it may be set (<see cref="Settable" />), as a request's set names it: its name, its kind by
///     name (<c>pool</c>, <c>amount</c>, <c>switch</c> or <c>degrees</c>), its options, and the least and the most of an amount
///     or of each of degrees, whole where it must be, none for a pool, set by its option, or a switch, set 1 to play or 0 to
///     rest; the most degrees set, given spaced in the option; whether it is set for every appearance of a section only; and
///     a mode's options' scales, each its semitones above its tonic.
/// </summary>
/// <param name="MaxCount">The most numbers a degrees' option gives, a section's own chords' (<see cref="SongSets.Chords" />); none for any other.</param>
/// <param name="Offsets">Each option's scale, in the options' order, its semitones above its tonic, a mode's (<see cref="SongSets.Mode" />); none for any other.</param>
/// <param name="RoleOptions">
///     The options that are the role's own, a part's instrument's, the first of its options, every other General MIDI
///     instrument after them (<see cref="SongSets.RoleOptionsOf" />); none for any other.
/// </param>
/// <param name="Group">
///     The group of rows the page shows it in, by name (<c>style</c>, <c>effects</c>, <c>drums</c> or <c>solos</c>, <see cref="Settable.Group" />);
///     none for an entry the page places by what it is, a value of the section's own, who plays, a part's instrument, rhythm, feel, figure and arpeggio.
/// </param>
/// <param name="Part">
///     The part whose cell shows its rows, by its name, <c>drum</c> for the drums' and a drum role's rhythm, feel and figure
///     (<see cref="Settable.Part" />); none for one shown at the section's head, or one whose options are parts, who plays among them.
/// </param>
/// <param name="OptionsAre">
///     What its options are, by name, where the page places its rows by them (<see cref="Settable.OptionsAre" />): <c>parts</c>,
///     by the names parts are served by, each option's row at its part's cell, a level's and who solos'; <c>drumRoles</c>, a
///     drum's row in the tab of the role it plays; none for any other.
/// </param>
/// <param name="Words">
///     Its rows' words (<see cref="Settable.Words" />): a setting's and a switch's one for each option, in their order, a
///     pool's, an amount's and degrees' one, each its label, its help, what may still vary under a set, its ends, what a share
///     is of, and a rhythm setting's step and the one end it moves toward (<see cref="SetWords" />).
/// </param>
/// <param name="Step">The step a setting's slider moves by where its option's words give none (<see cref="Settable.Step" />); none for any other.</param>
public sealed record SectionValueOption(string Name, string Kind, ImmutableArray<string> Options, double? Min, double? Max, bool Whole, int? MaxCount, bool EveryAppearanceOnly,
    ImmutableArray<ImmutableArray<int>>? Offsets, ImmutableArray<string>? RoleOptions, string? Group, string? Part, string? OptionsAre, ImmutableArray<SetWords> Words, double? Step)
{
    // the mode alone among the entries names scales, whose notes the page shows a mode by, every other entry's options
    // telling what they are by their names
    public static SectionValueOption Of(Settable entry) =>
        new(entry.Name, NameOf(entry.Kind.ToString()), entry.Options, entry.Min, entry.Max, entry.Whole, entry.MaxCount,
            entry.EveryAppearanceOnly, entry == SongSets.Mode ? [..entry.Options.Select(x => SongSets.ScaleOf(x).Offsets)] : null, SongSets.RoleOptionsOf(entry),
            entry.Group is { } group ? NameOf(group.ToString()) : null, entry.Part is { } part ? GenreChoices.Name(part.ToString()) : null,
            entry.OptionsAre is { } options ? NameOf(options.ToString()) : null, entry.Words, entry.Step);

    // a name as the page reads it, its first letter lower case
    private static string NameOf(string name) => char.ToLowerInvariant(name[0]) + name[1..];
}

/// <summary>RMG's version: the songs' number, which goes up when the songs change, the edited songs' fingerprint beside it, which an edited link names with it, and the commit it is built from; and whether the page offers its map (<see cref="ServerSettings.IsEditing" />).</summary>
public sealed record VersionResponse(string Version, string Edited, string? Commit, bool Editor);

using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Rmg.Core;
using Rmg.Core.Versions;
using Rmg.WebApi.Genres;
using Rmg.WebApi.Songs;

namespace Rmg.Tests.WebApi;

public sealed class SongEndpointsTest
{
    /// <summary>
    ///     A song of a genre the server keeps is labelled with the genre's key, as its link names it and the command line
    ///     labels a preset's song, since the seed alone names another song; a song of no genre with its seed alone.
    /// </summary>
    [Test]
    public async Task ASongOfAKeptGenre_IsLabelledWithItsKey()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = GenreStore.Create(directory.FullName);
            var genre = new Dictionary<string, IReadOnlyDictionary<string, JsonElement>>
                { ["meter"] = new Dictionary<string, JsonElement> { ["3/4"] = JsonSerializer.SerializeToElement(63) } };

            var (kept, keyed) = await Generate(store, new GenerateSongRequest("g", Genre: genre, GenreName: "Waltzes"));
            var key = kept.Response.Headers["X-Genre-Key"].ToString();
            await Assert.That(key).IsNotEmpty();
            await Assert.That(keyed).Contains(SongsVersion.Label(Base62.ToSeed("g")!.Value, key));

            var (plain, labelled) = await Generate(store, new GenerateSongRequest("g"));
            await Assert.That(plain.Response.Headers.ContainsKey("X-Genre-Key")).IsFalse();
            await Assert.That(labelled).Contains(SongsVersion.Label(Base62.ToSeed("g")!.Value));
            await Assert.That(labelled).DoesNotContain(", genre ");
        }
        finally
        {
            directory.Delete(true);
        }
    }

    /// <summary>
    ///     A song asked for as JSON on a server that edits is answered with its file, its report and its view, the same
    ///     song the MIDI answer is, every appearance of it viewed where the report has it start; a server that does not
    ///     edit answers the file whatever is asked.
    /// </summary>
    [Test]
    public async Task ASongAskedForAsJson_IsAnsweredWithItsView_WhereTheServerEdits()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = GenreStore.Create(directory.FullName);
            var (midi, _) = await Generate(store, new GenerateSongRequest("g"));
            var (viewed, json) = await Generate(store, new GenerateSongRequest("g"), editing: true, asJson: true);
            var (unviewed, file) = await Generate(store, new GenerateSongRequest("g"), editing: false, asJson: true);

            await Assert.That(viewed.Response.ContentType).StartsWith("application/json");
            await Assert.That(unviewed.Response.ContentType).IsEqualTo("audio/midi");
            var answer = JsonSerializer.Deserialize<SongAnswer>(json, JsonSerializerOptions.Web)!;
            await Assert.That(answer.Seed).IsEqualTo("g");
            await Assert.That(Convert.FromBase64String(answer.Midi)).IsEquivalentTo(Bytes(midi));
            await Assert.That(answer.View.Appearances.Select(x => x.Start)).IsEquivalentTo(answer.Report.Sections.Select(x => x.Start));
            await Assert.That(answer.View.Appearances.Select(x => x.Role)).IsEquivalentTo(answer.Report.Sections.Select(x => x.Role));
            await Assert.That(answer.View.Appearances.All(x => x.Plays.Length > 0 && x.BarCount > 0 && x.Passes > 0)).IsTrue();
            await Assert.That(answer.View.Bars).IsInOrder();
            await Assert.That(file).StartsWith("MThd");
        }
        finally
        {
            directory.Delete(true);
        }
    }

    private static byte[] Bytes(HttpContext context) => ((MemoryStream)context.Response.Body).ToArray();

    /// <summary>A song made through the endpoint's handler as a request makes it, and its file as text.</summary>
    private static async Task<(HttpContext Context, string File)> Generate(GenreStore store, GenerateSongRequest request, bool editing = false, bool asJson = false)
    {
        var context = new DefaultHttpContext { RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider() };
        if (asJson)
            context.Request.Headers.Accept = "application/json";
        var body = new MemoryStream();
        context.Response.Body = body;
        var result = await SongEndpoints.GenerateSong(context, new SongQueue(1, 1, 1), SongLog.Off, store, NullLogger.Instance, request, false, editing);
        await result.ExecuteAsync(context);
        return (context, asJson && editing ? System.Text.Encoding.UTF8.GetString(body.ToArray()) : System.Text.Encoding.ASCII.GetString(body.ToArray()));
    }
}

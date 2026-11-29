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

    /// <summary>A song made through the endpoint's handler as a request makes it, and its file as text.</summary>
    private static async Task<(HttpContext Context, string File)> Generate(GenreStore store, GenerateSongRequest request)
    {
        var context = new DefaultHttpContext { RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider() };
        using var body = new MemoryStream();
        context.Response.Body = body;
        var result = await SongEndpoints.GenerateSong(context, new SongQueue(1, 1, 1), SongLog.Off, store, NullLogger.Instance, request, false);
        await result.ExecuteAsync(context);
        return (context, System.Text.Encoding.ASCII.GetString(body.ToArray()));
    }
}

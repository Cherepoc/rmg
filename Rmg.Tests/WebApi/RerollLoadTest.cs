using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Rmg.WebApi;
using Rmg.WebApi.Genres;
using Rmg.WebApi.Songs;

namespace Rmg.Tests.WebApi;

/// <summary>
///     How the server holds up under the map's commonest ask, another take: its song route in-process, on a port of its own,
///     with the queue the server makes songs through (<see cref="SongQueue.OfServer" />), and as many users as each phase
///     says, each from an address of its own, rerolling a part's take in an edited song as fast as its songs come for a fixed
///     time, and a refused one waiting as long as the server says before it asks again, as the page does (app.js
///     requestSong). Songs a second, how long a song took to come, and the shares turned away, printed; a report, explicit.
///     The queue is sized by the cores the process sees: run with <c>DOTNET_PROCESSOR_COUNT</c> set to a server's, such as
///     the VPS's, to measure the queue it runs under, the songs still made on this machine's cores.
/// </summary>
public sealed class RerollLoadTest
{
    /// <summary>How long each phase's users reroll.</summary>
    private static readonly TimeSpan Phase = TimeSpan.FromSeconds(20);

    /// <summary>How many users each phase has: a few, the cores' worth, half the queue's room, and more than it holds.</summary>
    private static readonly int[] Users = [4, 16, 64, 192];

    private const string Seed = "7Fq2";

    [Test]
    [Explicit]
    public async Task Report_RerollsOfATake_By_HowManyUsers()
    {
        var directory = Directory.CreateTempSubdirectory();
        var queue = SongQueue.OfServer();
        // the thread pool's room for songs held, as the server gives it, for this test alone
        ThreadPool.GetMinThreads(out var workerThreads, out var completionThreads);
        ThreadPool.SetMinThreads(Math.Max(workerThreads, 2 * Environment.ProcessorCount), completionThreads);
        await using var app = Server(queue, directory.FullName);
        await app.StartAsync();
        try
        {
            var address = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single());
            using var client = new HttpClient(new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All, MaxConnectionsPerServer = 1024 })
                { BaseAddress = address, Timeout = TimeSpan.FromMinutes(2) };

            // the song's first appearance and a part playing in it, which every take is of, and a few songs to warm up
            using var first = await client.SendAsync(Ask(0, 0, "", 0));
            var view = JsonDocument.Parse(await first.Content.ReadAsStringAsync()).RootElement.GetProperty("view").GetProperty("appearances")[0];
            var section = view.GetProperty("section").GetInt64();
            var part = view.GetProperty("plays").EnumerateArray().Select(x => x.GetString()!).First(x => x != "riffTwin");
            for (var take = 1; take <= 4; take++)
                (await client.SendAsync(Ask(0, section, part, take))).Dispose();

            var (running, waiting, perClient) = queue.Limits;
            Console.WriteLine($"queue: {running} made at once, {waiting} waiting in all, {perClient} a client; {Environment.ProcessorCount} cores; " +
                              $"song {Seed}, takes of its {part} in section {section}, as JSON with the view, {Phase.TotalSeconds:0} s a phase");
            var songs = 0;
            foreach (var users in Users)
            {
                var outcomes = await Phased(client, users, section, part);
                var made = outcomes.Where(x => x.Status == 200).Select(x => x.Seconds).Order().ToList();
                var count = outcomes.Count;
                songs += made.Count;
                string Share(int status) => $"{100.0 * outcomes.Count(x => x.Status == status) / Math.Max(1, count):0.0}%";
                Console.WriteLine($"{users,3} users: {made.Count / Phase.TotalSeconds,5:0.0} songs/s, p50 {At(made, 0.5),5:0.00} s, p95 {At(made, 0.95),5:0.00} s; " +
                                  $"{count} asked, 429 {Share(429)}, 503 {Share(503)}, other {outcomes.Count(x => x.Status is not (200 or 429 or 503))}");
            }

            await Assert.That(songs).IsGreaterThan(0);
        }
        finally
        {
            await app.StopAsync();
            ThreadPool.SetMinThreads(workerThreads, completionThreads);
            directory.Delete(true);
        }
    }

    /// <summary>A phase: its users each rerolling until it ends, every ask's status and how long it took to come.</summary>
    private static async Task<List<(int Status, double Seconds)>> Phased(HttpClient client, int users, long section, string part)
    {
        var outcomes = new List<(int Status, double Seconds)>();
        var ends = Stopwatch.GetTimestamp() + (long)(Phase.TotalSeconds * Stopwatch.Frequency);
        await Task.WhenAll(Enumerable.Range(1, users).Select(user => Task.Run(async () =>
        {
            var random = new Random(user);
            for (var take = 1; Stopwatch.GetTimestamp() < ends; take++)
            {
                var asked = Stopwatch.GetTimestamp();
                using var response = await client.SendAsync(Ask(user, section, part, take));
                await response.Content.ReadAsByteArrayAsync();
                var outcome = ((int)response.StatusCode, Stopwatch.GetElapsedTime(asked).TotalSeconds);
                lock (outcomes) outcomes.Add(outcome);
                // turned away: as long as the server says, and up to half as long again, as the page waits
                if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
                    await Task.Delay(TimeSpan.FromSeconds((response.Headers.RetryAfter?.Delta?.TotalSeconds ?? 1) * (1 + random.NextDouble() / 2)));
            }
        })));
        return outcomes;
    }

    /// <summary>A user's ask for the song with a take of a part in a section, as the map asks, from an address of its own; take 0, the song unedited.</summary>
    private static HttpRequestMessage Ask(int user, long section, string part, int take)
    {
        var body = take == 0
            ? $$"""{"seed":"{{Seed}}"}"""
            : $$"""{"seed":"{{Seed}}","takes":[{"section":{{section}},"part":"{{part}}","take":{{take}}}]}""";
        var request = new HttpRequestMessage(HttpMethod.Post, "api/songs/generate") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Add("X-Forwarded-For", $"10.{user / 256 % 256}.{user % 256}.1");
        return request;
    }

    /// <summary>The value a part of the way through a sorted list, the nearer of two; none for none.</summary>
    private static double At(List<double> sorted, double part) =>
        sorted.Count == 0 ? double.NaN : sorted[Math.Clamp((int)Math.Round(part * (sorted.Count - 1)), 0, sorted.Count - 1)];

    /// <summary>
    ///     The server's song route as Program serves it, on a loopback port of its own: the queue given, its JSON, its answers
    ///     compressed, and a client's address as the loopback proxy forwards it.
    /// </summary>
    private static WebApplication Server(SongQueue queue, string directory)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.Configure<ForwardedHeadersOptions>(options => options.ForwardedHeaders = ForwardedHeaders.XForwardedFor);
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonContext.Default));
        builder.Services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.MimeTypes = ["application/json"];
        });
        builder.Services.AddSingleton(queue);
        builder.Services.AddSingleton(GenreStore.Create(directory));
        builder.Services.AddSingleton(SongLog.Off);

        var app = builder.Build();
        app.UseForwardedHeaders();
        app.UseResponseCompression();
        app.MapSongs(isListening: false, isEditing: true);
        return app;
    }
}

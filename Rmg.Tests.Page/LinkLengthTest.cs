using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     How long an edited song's link is (interaction §6, the link's <c>edits=</c>), with 0, 10, 30 and 60 changes of every
///     kind mixed, an order's, takes of a part, of a section, of a concern and of a part across the song, sets of every
///     kind an entry is, and lanes' point lists of two points each, each at every appearance and at one: the whole address the page writes once it has made the song,
///     printed beside the length links are kept whole within, 2,000 characters (app.js LINK_KEPT, the warning: past it the
///     page says a link handed over is long); at 30 changes within <see cref="Ceiling" />, the calibration's bound. A
///     calibration of the encoding, explicit.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class LinkLengthTest(Site site)
{
    /// <summary>
    ///     The length links are commonly kept within so that every browser, chat app and mail they pass keeps them whole
    ///     (Internet Explorer's 2,083 the oldest bound; a chat app's preview and a mail client's wrapping the usual places a
    ///     longer one is cut), which 30 changes pass (about 3,700 on 22 December 2026, point lists among them), so that the page says so (app.js LINK_KEPT).
    /// </summary>
    private const int Kept = 2000;

    /// <summary>
    ///     The calibration's bound at 30 changes, against the encoding growing: about the length of 30 changes as measured on
    ///     22 December 2026, 3,694 with three point lists among them (3,600 before them), and a tenth more. The edits ride in the fragment, which no server is sent, so no request line bounds
    ///     them; past 2,000 characters (<see cref="Kept" />) the page warns that a link may be cut.
    /// </summary>
    private const int Ceiling = 4096;

    private const string Seed = "7Fq2";

    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    [Test]
    [Explicit]
    public async Task Report_TheLinksLength_By_HowManyChanges()
    {
        // the song's view, as the map asks for it, and the entries the server serves, which the changes are made of
        JsonElement view;
        JsonElement entries;
        await using (var page = await SongPage.Open(site, $"?song={Seed}"))
        {
            await page.FirstSong();
            var response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#map").ClickAsync(), IsView);
            view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
            var options = await page.Page.APIRequest.GetAsync("api/songs/options");
            entries = (await options.JsonAsync())!.Value.GetProperty("sectionValues").Clone();
        }

        var lengths = new Dictionary<int, int>();
        foreach (var count in new[] { 0, 10, 30, 60 })
        {
            var edits = Edits(view, entries, count);
            await using var page = await SongPage.Open(site, edits is null ? $"?song={Seed}" : $"?song={Seed}#edits={edits}");
            await page.FirstSong();
            // the address the page writes of the song it made, its link, its edits in its fragment, once the version it was made
            // in is known
            await page.Until(() => count == 0 || page.Page.Url.Contains("#edits=") && page.Page.Url.Contains("&v="), "the link written with its edits and version");
            var link = page.Page.Url;
            var said = count == 0 ? "" : await page.Status();
            var asked = page.Requests.Last(x => x.Ended == "200").Body;
            var sent = (Takes: asked.TryGetProperty("takes", out var takes) ? takes.GetArrayLength() : 0,
                Sets: asked.TryGetProperty("sets", out var sets) ? sets.GetArrayLength() : 0, Form: asked.TryGetProperty("form", out _),
                Points: asked.TryGetProperty("sets", out var listed) ? listed.EnumerateArray().Count(x => x.GetProperty("choice").GetString()!.StartsWith("lane.")) : 0);
            lengths[count] = link.Length;
            Console.WriteLine($"{count} changes: {link.Length} characters{(link.Length > Kept ? $", past the {Kept} kept" : "")}, edits= {(edits ?? "").Length}; "
                + $"sent {sent.Takes} takes, {sent.Sets} sets ({sent.Points} point lists){(sent.Form ? ", an order" : "")}; \"{said}\"");
            if (count == 0) Console.WriteLine(link);
        }

        await Assert.That(lengths[30]).IsLessThanOrEqualTo(Ceiling);
    }

    /// <summary>
    ///     A song's changes as the page writes them into a link (app.js encodeEdits), <paramref name="count" /> of them, every
    ///     kind in turn, each at an address of its own; null for none.
    /// </summary>
    private static string? Edits(JsonElement view, JsonElement entries, int count)
    {
        if (count == 0) return null;

        var appearances = view.GetProperty("appearances").EnumerateArray().Where(x => x.GetProperty("plays").GetArrayLength() > 0).ToArray();
        var roles = view.GetProperty("form").GetProperty("roles");
        var ids = view.GetProperty("form").GetProperty("sectionIds").EnumerateArray().Select(x => x.GetInt64()).ToArray();
        string RoleOf(long section) => roles.GetProperty(section.ToString()).GetString()!;
        JsonObject At(JsonElement appearance) => new() { ["ordinal"] = appearance.GetProperty("ordinal").GetInt32(), ["copy"] = appearance.GetProperty("copy").GetInt32() };

        // the entries by kind, each kind's first few, those of one appearance too where they may be
        var byKind = entries.EnumerateArray().Where(x => x.GetProperty("kind").GetString() != "degrees").GroupBy(x => x.GetProperty("kind").GetString()!)
            .ToDictionary(x => x.Key, x => x.ToArray());
        var changes = new List<JsonObject>();
        var takes = new List<JsonObject>();
        var sets = new List<JsonObject>();
        var points = new List<JsonObject>();
        var used = new HashSet<string>();
        var kinds = new[] { "order", "part", "section", "concern", "across", "points" }.Concat(byKind.Keys.Order()).ToArray();
        for (var i = 0; changes.Count + takes.Count + sets.Count + points.Count < count; i++)
        {
            var kind = kinds[i % kinds.Length];
            var appearance = appearances[i / kinds.Length * 3 % appearances.Length];
            var section = appearance.GetProperty("section").GetInt64();
            var isThis = i / kinds.Length % 2 == 1;
            var parts = appearance.GetProperty("plays").EnumerateArray().Select(x => x.GetString()!).Where(x => x != "riffTwin").ToArray();
            var part = parts[i / kinds.Length % parts.Length];
            JsonObject? made = null;
            switch (kind)
            {
                case "order":
                    // another of a section at the end, or a section moved to the end, each a change of its own
                    var place = i / kinds.Length % ids.Length;
                    made = i / kinds.Length % 2 == 0
                        ? new JsonObject { ["kind"] = "another", ["source"] = new JsonObject { ["base"] = place, ["copy"] = 0 }, ["copy"] = i / kinds.Length + 1, ["before"] = "end" }
                        : new JsonObject { ["kind"] = "move", ["id"] = new JsonObject { ["base"] = place, ["copy"] = 0 }, ["before"] = "end" };
                    if (used.Add($"order {made.ToJsonString()}")) changes.Add(made);
                    continue;
                case "part":
                    made = new JsonObject { ["section"] = section, ["part"] = part, ["take"] = i % 5 + 1, ["role"] = RoleOf(section) };
                    break;
                case "section":
                    made = new JsonObject { ["section"] = section, ["part"] = null, ["take"] = i % 5 + 1, ["role"] = RoleOf(section) };
                    break;
                case "concern":
                    made = new JsonObject { ["section"] = section, ["part"] = null, ["take"] = i % 5 + 1, ["role"] = RoleOf(section), ["concern"] = i % 2 == 0 ? "chords" : "plays" };
                    break;
                case "points":
                    // a part's velocity, or the song's tempo, two points each, the second gliding
                    var isTempo = i / kinds.Length % 3 == 2;
                    var list = new JsonObject
                    {
                        ["section"] = section, ["choice"] = isTempo ? "lane.tempo" : $"lane.velocity.{part}", ["option"] = isTempo ? "1:1:1.1 3:2.5:0.9g" : "1:1:+0.3 3:2.5:-0.25g",
                        ["value"] = null, ["role"] = RoleOf(section),
                    };
                    if (isThis) list["appearance"] = At(appearance);
                    if (used.Add($"points {list["section"]} {list["choice"]} {list["appearance"]?.ToJsonString()}")) points.Add(list);
                    continue;
                case "across":
                    made = new JsonObject { ["section"] = null, ["part"] = part, ["take"] = i % 5 + 1, ["role"] = null };
                    isThis = false;
                    break;
            }

            if (made is not null)
            {
                if (isThis) made["appearance"] = At(appearance);
                if (used.Add($"take {made["section"]} {made["part"]} {made["concern"]} {made["appearance"]?.ToJsonString()}")) takes.Add(made);
                continue;
            }

            // a set of an entry of the kind, its option and its value as its kind sets them
            var ofKind = byKind[kind];
            var entry = ofKind[i / kinds.Length % ofKind.Length];
            var options = entry.GetProperty("options").EnumerateArray().Select(x => x.GetString()!).ToArray();
            var option = kind == "amount" ? null : options[i % options.Length];
            double? min = entry.GetProperty("min").ValueKind == JsonValueKind.Number ? entry.GetProperty("min").GetDouble() : null;
            double? max = entry.GetProperty("max").ValueKind == JsonValueKind.Number ? entry.GetProperty("max").GetDouble() : null;
            JsonNode? value = kind switch
            {
                "pool" => null,
                "switch" => i % 2,
                "amount" => entry.GetProperty("whole").GetBoolean() ? Math.Round((min!.Value + max!.Value) / 2) : Math.Round((min!.Value + max!.Value) / 3, 2),
                _ => Math.Round((min ?? 0) + ((max ?? 1) - (min ?? 0)) * 0.3, 2),
            };
            var set = new JsonObject { ["section"] = section, ["choice"] = entry.GetProperty("name").GetString(), ["option"] = option, ["value"] = value, ["role"] = RoleOf(section) };
            if (isThis && !entry.GetProperty("everyAppearanceOnly").GetBoolean()) set["appearance"] = At(appearance);
            if (used.Add($"set {set["section"]} {set["choice"]} {set["option"]} {set["appearance"]?.ToJsonString()}")) sets.Add(set);
        }

        var form = changes.Count == 0
            ? null
            : new JsonObject
            {
                ["base"] = new JsonObject
                {
                    ["sectionIds"] = new JsonArray([..ids.Select(x => (JsonNode)x)]), ["roles"] = JsonNode.Parse(roles.GetRawText()), ["pass"] = view.GetProperty("form").GetProperty("pass").GetInt32(),
                    ["intro"] = view.GetProperty("intro").GetProperty("kind").GetString()
                },
                ["playsLean"] = JsonNode.Parse(view.GetProperty("playsLean").GetRawText()),
                ["changes"] = new JsonArray([..changes])
            };
        var edits = new JsonObject();
        if (form is not null) edits["form"] = form;
        if (takes.Count > 0) edits["takes"] = new JsonArray([..takes]);
        if (sets.Count > 0) edits["sets"] = new JsonArray([..sets]);
        if (points.Count > 0) edits["points"] = new JsonArray([..points]);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(edits.ToJsonString())).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}

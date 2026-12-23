using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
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
            // and its lanes, the song's tempo, fade and mix filter always, each a lane the options name, its part one that plays
            await Assert.That(answer.View.Lanes.Where(x => x.Part is null).Select(x => x.Name)).Contains("tempo").And.Contains("fade").And.Contains("mixFilter");
            await Assert.That(answer.View.Lanes.Select(x => x.Name).Except(SongEndpoints.Options().Lanes.Select(x => x.Name))).IsEmpty();
            await Assert.That(answer.View.Lanes.Where(x => x.Part is not null).Select(x => x.Part!).Except(answer.View.Appearances.SelectMany(x => x.Plays))).IsEmpty();
            await Assert.That(answer.View.Lanes.All(x => x.Steps.Length > 0 && x.Steps[0].Length >= 2)).IsTrue();
            await Assert.That(file).StartsWith("MThd");
        }
        finally
        {
            directory.Delete(true);
        }
    }

    /// <summary>
    ///     A song's form echoed back from its view with its order edited, the first appearance played again after it and the
    ///     last dropped, is answered in that order, the copy named as one; the form is refused where the server does not edit,
    ///     and where it is no form.
    /// </summary>
    [Test]
    public async Task AFormEchoedWithItsOrderEdited_IsPlayedInIt_WhereTheServerEdits()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = GenreStore.Create(directory.FullName);
            var (_, json) = await Generate(store, new GenerateSongRequest("g"), editing: true, asJson: true);
            var view = JsonSerializer.Deserialize<SongAnswer>(json, JsonSerializerOptions.Web)!.View;
            var count = view.Form.SectionIds.Length;
            PlaceRequest[] order = [new(0, 0), new(0, 1), ..Enumerable.Range(1, count - 2).Select(x => new PlaceRequest(x, 0))];
            var form = new FormRequest(view.Form.SectionIds, view.Form.Roles, view.Form.Pass, order);
            var request = new GenerateSongRequest("g", Form: form, PlaysLean: view.PlaysLean);

            var (_, edited) = await Generate(store, request, editing: true, asJson: true);
            var answer = JsonSerializer.Deserialize<SongAnswer>(edited, JsonSerializerOptions.Web)!.View;
            await Assert.That(answer.Appearances.Take(order.Length).Select(x => x.Id)).IsEquivalentTo(order.Select(x => view.Form.SectionIds[x.Base]), TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(answer.Appearances[1].Copy).IsEqualTo(1);
            await Assert.That(answer.Edits.NotApplied).IsEmpty();

            var (refused, _) = await Generate(store, request, editing: false);
            await Assert.That(refused.Response.StatusCode).IsEqualTo(400);
            var (wrong, _) = await Generate(store, request with { Form = form with { Order = [new(count, 0)] } }, editing: true, asJson: true);
            await Assert.That(wrong.Response.StatusCode).IsEqualTo(400);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    /// <summary>A take of a section, by its key as the view gives it, makes the song otherwise; a take of no part is refused.</summary>
    [Test]
    public async Task ATakeOfASection_ByItsKey_MakesTheSongOtherwise()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = GenreStore.Create(directory.FullName);
            var (_, json) = await Generate(store, new GenerateSongRequest("g"), editing: true, asJson: true);
            var answer = JsonSerializer.Deserialize<SongAnswer>(json, JsonSerializerOptions.Web)!;
            var section = answer.View.Appearances[0].Section;

            var (_, taken) = await Generate(store, new GenerateSongRequest("g", Takes: [new TakeRequest(section, null, 1)]), editing: true, asJson: true);
            await Assert.That(JsonSerializer.Deserialize<SongAnswer>(taken, JsonSerializerOptions.Web)!.Midi).IsNotEqualTo(answer.Midi);
            var (wrong, _) = await Generate(store, new GenerateSongRequest("g", Takes: [new TakeRequest(section, "kazoo", 1)]), editing: true, asJson: true);
            await Assert.That(wrong.Response.StatusCode).IsEqualTo(400);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    /// <summary>
    ///     A part's take across the song, of no section in the request's JSON, makes the song otherwise; one of no part, or of a
    ///     letter, is refused.
    /// </summary>
    [Test]
    public async Task APartsTakeAcrossTheSong_OfNoSectionInTheJson_MakesTheSongOtherwise()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = GenreStore.Create(directory.FullName);
            var (_, json) = await Generate(store, new GenerateSongRequest("g"), editing: true, asJson: true);
            var answer = JsonSerializer.Deserialize<SongAnswer>(json, JsonSerializerOptions.Web)!;
            GenerateSongRequest Request(string take) => JsonSerializer.Deserialize<GenerateSongRequest>($$"""{"seed":"g","takes":[{{take}}]}""", JsonSerializerOptions.Web)!;
            await Assert.That(Request("""{"section":null,"part":"bass","take":1}""").Takes![0].Section).IsNull();

            var (_, taken) = await Generate(store, Request("""{"section":null,"part":"bass","take":1}"""), editing: true, asJson: true);
            var made = JsonSerializer.Deserialize<SongAnswer>(taken, JsonSerializerOptions.Web)!;
            await Assert.That(made.View.Edits.NotApplied).IsEmpty();
            await Assert.That(made.Midi).IsNotEqualTo(answer.Midi);
            var (noPart, _) = await Generate(store, Request("""{"section":null,"part":null,"take":1}"""), editing: true, asJson: true);
            await Assert.That(noPart.Response.StatusCode).IsEqualTo(400);
            var (letter, _) = await Generate(store, Request("""{"section":null,"part":"bass","take":1,"letter":0}"""), editing: true, asJson: true);
            await Assert.That(letter.Response.StatusCode).IsEqualTo(400);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    /// <summary>
    ///     A take of the drums' fill into a section, read from the request's JSON, at an appearance the view shows a fill into,
    ///     makes the song otherwise; one of another part is refused.
    /// </summary>
    [Test]
    public async Task AFillsTake_InTheJson_MakesTheSongOtherwise()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = GenreStore.Create(directory.FullName);
            var (_, json) = await Generate(store, new GenerateSongRequest("g"), editing: true, asJson: true);
            var answer = JsonSerializer.Deserialize<SongAnswer>(json, JsonSerializerOptions.Web)!;
            var section = answer.View.Appearances.First(x => x.Fill is not null).Section;
            GenerateSongRequest Request(string part) => JsonSerializer.Deserialize<GenerateSongRequest>(
                $$"""{"seed":"g","takes":[{"section":{{section}},"part":"{{part}}","take":1,"fill":true}]}""", JsonSerializerOptions.Web)!;
            await Assert.That(Request("drum").Takes![0].Fill).IsEqualTo(true);

            var (_, taken) = await Generate(store, Request("drum"), editing: true, asJson: true);
            var made = JsonSerializer.Deserialize<SongAnswer>(taken, JsonSerializerOptions.Web)!;
            await Assert.That(made.View.Edits.NotApplied).IsEmpty();
            await Assert.That(made.Midi).IsNotEqualTo(answer.Midi);
            var (bass, _) = await Generate(store, Request("bass"), editing: true, asJson: true);
            await Assert.That(bass.Response.StatusCode).IsEqualTo(400);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    /// <summary>
    ///     A take of a section's chords, its concern read by name from the request's JSON, makes the song otherwise; a concern
    ///     that is none, or one of a part's take, is refused.
    /// </summary>
    [Test]
    public async Task AConcernsTake_ByItsNameInTheJson_MakesTheSongOtherwise()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = GenreStore.Create(directory.FullName);
            var (_, json) = await Generate(store, new GenerateSongRequest("g"), editing: true, asJson: true);
            var answer = JsonSerializer.Deserialize<SongAnswer>(json, JsonSerializerOptions.Web)!;
            var section = answer.View.Appearances[0].Section;
            GenerateSongRequest Request(string part, string concern) => JsonSerializer.Deserialize<GenerateSongRequest>(
                $$"""{"seed":"g","takes":[{"section":{{section}},"part":{{part}},"take":1,"concern":"{{concern}}"}]}""", JsonSerializerOptions.Web)!;
            await Assert.That(Request("null", "chords").Takes![0].Concern).IsEqualTo("chords");

            var (_, taken) = await Generate(store, Request("null", "chords"), editing: true, asJson: true);
            var made = JsonSerializer.Deserialize<SongAnswer>(taken, JsonSerializerOptions.Web)!;
            await Assert.That(made.View.Edits.NotApplied).IsEmpty();
            await Assert.That(made.Midi).IsNotEqualTo(answer.Midi);
            var (none, _) = await Generate(store, Request("null", "kazoo"), editing: true, asJson: true);
            await Assert.That(none.Response.StatusCode).IsEqualTo(400);
            var (ofAPart, _) = await Generate(store, Request("\"bass\"", "plays"), editing: true, asJson: true);
            await Assert.That(ofAPart.Response.StatusCode).IsEqualTo(400);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    /// <summary>
    ///     A take of a part's bar pattern, by its letter as the view gives it, read from the request's JSON, makes the song
    ///     otherwise; one past the part's letters there is not applied, and one below A is refused.
    /// </summary>
    [Test]
    public async Task ATakeOfABarPattern_ByItsLetterInTheJson_MakesTheSongOtherwise()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = GenreStore.Create(directory.FullName);
            var (_, json) = await Generate(store, new GenerateSongRequest("g"), editing: true, asJson: true);
            var answer = JsonSerializer.Deserialize<SongAnswer>(json, JsonSerializerOptions.Web)!;
            var appearance = answer.View.Appearances[0];
            var (part, letters) = appearance.Letters.OrderBy(x => x.Key).First();
            GenerateSongRequest Request(int letter) => JsonSerializer.Deserialize<GenerateSongRequest>(
                $$"""{"seed":"g","takes":[{"section":{{appearance.Section}},"part":"{{part}}","take":1,"letter":{{letter}}}]}""", JsonSerializerOptions.Web)!;
            await Assert.That(Request(0).Takes![0].Letter).IsEqualTo(0);

            var (_, taken) = await Generate(store, Request(letters.Max()), editing: true, asJson: true);
            var made = JsonSerializer.Deserialize<SongAnswer>(taken, JsonSerializerOptions.Web)!;
            await Assert.That(made.View.Edits.NotApplied).IsEmpty();
            await Assert.That(made.Midi).IsNotEqualTo(answer.Midi);
            var (_, past) = await Generate(store, Request(letters.Max() + 1), editing: true, asJson: true);
            // told by its section, its part and its letter, as the page finds the take by them
            await Assert.That(JsonSerializer.Deserialize<SongAnswer>(past, JsonSerializerOptions.Web)!.View.Edits.NotApplied.Select(x => (x.Edit, x.Section, x.Part, x.Letter)))
                .IsEquivalentTo([("take", (long?)appearance.Section, (string?)part, (int?)(letters.Max() + 1))]);
            using (var document = JsonDocument.Parse(past))
            {
                var told = document.RootElement.GetProperty("view").GetProperty("edits").GetProperty("notApplied")[0];
                await Assert.That(told.GetProperty("part").GetString()).IsEqualTo(part);
                await Assert.That(told.GetProperty("letter").GetInt32()).IsEqualTo(letters.Max() + 1);
            }
            var (wrong, _) = await Generate(store, Request(-1), editing: true, asJson: true);
            await Assert.That(wrong.Response.StatusCode).IsEqualTo(400);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    /// <summary>A part's rhythm set in a section, by its key, makes the song otherwise; the view gives what a set inherits and each part's feel; a set that is none is refused.</summary>
    [Test]
    public async Task ASet_ByItsSectionsKey_MakesTheSongOtherwise_AndTheViewGivesWhatItInherits()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = GenreStore.Create(directory.FullName);
            var (_, json) = await Generate(store, new GenerateSongRequest("g"), editing: true, asJson: true);
            var answer = JsonSerializer.Deserialize<SongAnswer>(json, JsonSerializerOptions.Web)!;
            await Assert.That(answer.View.Rhythms["rhythm.bass"]["speed"]).IsEqualTo(0.5);
            await Assert.That(answer.View.Appearances.Any(x => x.Chosen.ContainsKey("feel.bass"))).IsTrue();
            var section = answer.View.Appearances[0].Section;

            var (_, set) = await Generate(store, new GenerateSongRequest("g", Sets: [new SetRequest(section, "rhythm.bass", "speed", 1), new SetRequest(section, "rhythm.time", "fullness", 1)]), editing: true, asJson: true);
            await Assert.That(JsonSerializer.Deserialize<SongAnswer>(set, JsonSerializerOptions.Web)!.Midi).IsNotEqualTo(answer.Midi);
            var (wrong, _) = await Generate(store, new GenerateSongRequest("g", Sets: [new SetRequest(section, "rhythm.bass", "speed", 2)]), editing: true, asJson: true);
            await Assert.That(wrong.Response.StatusCode).IsEqualTo(400);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    /// <summary>
    ///     A lane's point list in a bracket, by the bracket in place of a section, is read and played or said not applied on its
    ///     bracket; one naming a section too, or neither, or a bracket that is none, is refused, and so is a bracket on another set.
    /// </summary>
    [Test]
    public async Task APointListInABracket_IsReadByItsBracket_AndOneNamingASectionToo_IsRefused()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = GenreStore.Create(directory.FullName);
            var (_, json) = await Generate(store, new GenerateSongRequest("g"), editing: true, asJson: true);
            var answer = JsonSerializer.Deserialize<SongAnswer>(json, JsonSerializerOptions.Web)!;
            var section = answer.View.Appearances[0].Section;
            var request = JsonSerializer.Deserialize<GenerateSongRequest>("""{"seed":"g","sets":[{"bracket":"ending","choice":"lane.fade","option":"1:1:0.5","value":null}]}""", JsonSerializerOptions.Web)!;
            var (_, set) = await Generate(store, request, editing: true, asJson: true);
            var made = JsonSerializer.Deserialize<SongAnswer>(set, JsonSerializerOptions.Web)!;
            var left = made.View.Edits.NotApplied.Where(x => x.Choice == "lane.fade").ToArray();
            // played where the song holds a final chord, else said not applied on its bracket
            if (answer.View.Ending.End > answer.View.Ending.Start + 1e-9)
            {
                await Assert.That(left).IsEmpty();
                await Assert.That(made.Midi).IsNotEqualTo(answer.Midi);
            }
            else
                await Assert.That(left.Select(x => (x.Bracket, x.Section, x.Reason))).IsEquivalentTo([("ending", (long?)null, "the song has no final chord now")]);
            foreach (var wrong in new[]
                     {
                         new SetRequest(section, "lane.fade", "1:1:0.5", null, Bracket: "ending"), new SetRequest(null, "lane.fade", "1:1:0.5", null),
                         new SetRequest(null, "lane.fade", "1:1:0.5", null, Bracket: "middle"), new SetRequest(null, "rhythm.bass", "speed", 1, Bracket: "intro")
                     })
                await Assert.That((await Generate(store, new GenerateSongRequest("g", Sets: [wrong]), editing: true, asJson: true)).Context.Response.StatusCode).IsEqualTo(400);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    /// <summary>
    ///     A section's energy set by its section's key, an amount with no option, is what the view says the section plays, beside
    ///     what the song drew; one set with an option or out of its range is refused; and the options name every value of a
    ///     section's own with its kind and range, a mode's options with their scales, and a section's own chords as degrees with
    ///     their most count; a chords set of a degree out of its range, or given a value, is refused.
    /// </summary>
    [Test]
    public async Task ASectionsEnergySet_IsWhatTheViewSaysItPlays_BesideWhatTheSongDrew()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = GenreStore.Create(directory.FullName);
            var (_, json) = await Generate(store, new GenerateSongRequest("g"), editing: true, asJson: true);
            var answer = JsonSerializer.Deserialize<SongAnswer>(json, JsonSerializerOptions.Web)!;
            var section = answer.View.Appearances[0].Section;
            var drawn = answer.View.Appearances[0].Values["section.energy"].Drawn;
            await Assert.That(answer.View.Appearances[0].Values["section.energy"].Used).IsEqualTo(drawn);

            var request = JsonSerializer.Deserialize<GenerateSongRequest>($$"""{"seed":"g","sets":[{"section":{{section}},"choice":"section.energy","value":1.25}]}""", JsonSerializerOptions.Web)!;
            var (_, set) = await Generate(store, request, editing: true, asJson: true);
            var made = JsonSerializer.Deserialize<SongAnswer>(set, JsonSerializerOptions.Web)!;
            await Assert.That(made.Midi).IsNotEqualTo(answer.Midi);
            foreach (var appearance in made.View.Appearances.Where(x => x.Section == section))
                await Assert.That(appearance.Values["section.energy"]).IsEqualTo(new SectionValueView(drawn, new SetValue(null, 1.25)));
            foreach (var wrong in new[]
                     {
                         new SetRequest(section, "section.energy", "up", 1), new SetRequest(section, "section.energy", null, 3), new SetRequest(section, "section.chords", "1 8", null),
                         new SetRequest(section, "section.chords", "1 6 4 5", 1), new SetRequest(section, "section.meter", "3/4", null, new AppearanceRequest(0, 0))
                     })
                await Assert.That((await Generate(store, new GenerateSongRequest("g", Sets: [wrong]), editing: true, asJson: true)).Context.Response.StatusCode).IsEqualTo(400);

            var options = SongEndpoints.Options().SectionValues;
            // every entry a section may be set, the values of its own first, in the order its head lists them, and the lanes apart
            // from them, every lane's entry, then the instrument's, whose points are choices and which takes them
            await Assert.That(options.Select(x => x.Name)).IsEquivalentTo(SongSets.Settable.Keys);
            await Assert.That(SongEndpoints.Options().Lanes.Select(x => x.Name)).IsEquivalentTo(LaneEntries.All.Concat(LaneEntries.Choices).Select(x => x.Name), CollectionOrdering.Matching);
            var choices = SongEndpoints.Options().Lanes.Single(x => x.Join == "choice");
            await Assert.That((choices.Name, choices.ReadOnly, choices.Owner, choices.ValueEntry, choices.Least, choices.Step)).IsEqualTo(("instrument", false, "part", null, null, null));
            await Assert.That(SongEndpoints.Options().Lanes.Select(x => x.Name).Intersect(options.Select(x => x.Name))).IsEmpty();
            // a lane's value entry, the section value setting the same thing, a section value the options serve
            var valueEntries = SongEndpoints.Options().Lanes.Where(x => x.ValueEntry is not null).ToDictionary(x => x.Name, x => x.ValueEntry!);
            await Assert.That(valueEntries).IsEquivalentTo(new Dictionary<string, string> { ["tempo"] = "section.tempo", ["velocity"] = "levels" });
            await Assert.That(valueEntries.Values.Except(options.Select(x => x.Name))).IsEmpty();
            await Assert.That(options.Take(SongSets.SectionValues.Length).Select(x => x.Name)).IsEquivalentTo([
                "section.energy", "sectionLength", "texture", "section.timeFeel", "section.key", "section.tempo", "section.mode", "progression", "section.chords", "harmonicRhythm",
                "section.meter"
            ], CollectionOrdering.Matching);
            await Assert.That(options.Select(x => x.Name)).IsEquivalentTo([
                "section.chords", "section.energy", "section.key", "section.meter", "section.mode", "section.plays", "section.tempo", "section.timeFeel", "sectionLength", "texture",
                "progression", "harmonicRhythm",
                ..new[] { "melody", "chords", "bass", "pad", "counterMelody", "riff", "rhythm", "ground", "backbeat", "time", "colour" }.SelectMany(x => new[] { $"rhythm.{x}", $"feel.{x}" }),
                ..new[] { "ground", "backbeat", "riff", "claves", "chords", "bass", "time", "comp" }.Select(x => $"figure.{x}"), "arpeggio.chords", "arpeggio.rhythm",
                ..new[] { "melody", "bass", "counterMelody", "riff" }.Select(x => $"stepwiseness.{x}"),
                ..new[] { "melody", "bass", "chords", "counterMelody", "riff", "rhythm" }.Select(x => $"dynamics.{x}"),
                "section.instrument.bass",
                "section.instrument.chords", "section.instrument.counterMelody", "section.instrument.melody", "section.instrument.pad", "section.instrument.riff",
                "section.instrument.rhythm", "section.instrument.solo", "octaveBass", "section.bassCycle", "riff", "section.hook", "sung", "section.twinLead", "ghosts", "hatRolls", "push", "polymeter",
                "section.stops", "ensembleHits", "turnaround", "vamp", "planing", "deceptiveCadence", "section.pedal", "harmonyDevices", "callAndResponse", "soloAnswers", "lineChords",
                ..new[] { "articulation", "articulationMode" }.SelectMany(x => new[] { "bass", "chords", "counterMelody", "melody", "pad", "riff", "rhythm" }.Select(p => $"section.{x}.{p}")),
                "section.tremolo.chords", "section.tremolo.melody", "section.tremolo.pad", "section.tremolo.riff", "section.tremolo.rhythm", "levels",
                "section.effect.bass", "section.effect.chords", "section.effect.counterMelody", "section.effect.melody", "section.effect.pad", "section.effect.riff", "section.effect.rhythm",
                "section.solos", "solos", ..Rmg.Core.Composition.DrumPieces.All.Select(x => $"section.drumRole.{x.Name}")
            ]);
            // every entry with its rows' words: a setting's and a switch's a row for each option, its ends off and on or least
            // and most, an amount's its least and most where it words them, a pool's one, its ends its options' where it words
            // them; a setting's step and a rhythm setting's, its one end where it moves toward one alone
            foreach (var entry in options)
            {
                var words = entry.Words;
                await Assert.That(words.Length).IsEqualTo(entry.Kind is "setting" or "switch" ? entry.Options.Length : 1).Because(entry.Name);
                await Assert.That(words.All(x => x.Label.Length > 0 && (x.Ends.Length == (entry.Kind == "pool" ? entry.Options.Length : 2)
                                                                        || x.Ends.IsEmpty && entry.Kind is "pool" or "amount" or "degrees"))).IsTrue().Because(entry.Name);
                await Assert.That(words.All(x => x.Only is null or 0 or 1 && (x.Step is null || entry.Kind == "setting" && x.Step > entry.Step))).IsTrue().Because(entry.Name);
                await Assert.That(entry.Kind is "setting" or "amount" ? entry.Step > 0 : entry.Step is null).IsTrue().Because(entry.Name);
            }
            // a rhythm's settings in the engine's steps or smoothly, those that move one way alone by their end
            var bass = options.Single(x => x.Name == "rhythm.bass");
            await Assert.That(bass.Options.Zip(bass.Words).Select(x => (x.First, x.Second.Label, (x.Second.Step ?? bass.Step)!.Value, x.Second.Only))).IsEquivalentTo([
                ("speed", "Note lengths", 0.25, null), ("offbeat", "Off the beat", 0.25, 1), ("fineness", "Finest notes", 0.25, 0), ("syncopation", "Weight on weaker beats", 0.25, 1),
                ("fullness", "Fullness", 0.05, null), ("repetition", "Repetition", 0.05, (int?)null)
            ], CollectionOrdering.Matching);
            // a part's own entries and its instrument at its cell, a drum role's at the drums'
            await Assert.That(options.Where(x => x.Group is null && x.Part is not null).Select(x => x.Name))
                .IsEquivalentTo([..SongSets.PartEntries.Select(x => x.Name), ..SongSets.Instruments.Values.Select(x => x.Name)]);
            await Assert.That(options.Where(x => x.Name.StartsWith("rhythm.")).Select(x => $"{x.Name} {x.Part}")).Contains("rhythm.ground drum");
            // the devices each with its group, a part's style and the drums' at the part's cell, the band's at the section's head;
            // their words one sentence each, their ends in lower case
            foreach (var device in options.Where(x => x.Group is not null))
            {
                var words = device.Words;
                await Assert.That(words.Length).IsEqualTo(device.Kind == "pool" ? 1 : device.Options.Length).Because(device.Name);
                await Assert.That(words.All(x => x.Label.Length > 0 && x.Help.EndsWith('.') && x.Help.Count(c => c == '.') == 1 && !x.Help.Contains(": ")
                                                 && x.Varies.EndsWith('.') && x.Varies.Count(c => c == '.') == 1 && x.Ends.All(e => e.Length > 0 && char.IsLower(e[0]))
                                                 && x.Ends.Length == (device.Kind == "pool" ? device.Options.Length : 2))).IsTrue().Because(device.Name);
                await Assert.That(device.Kind == "setting" ? device.Step > 0 : device.Step is null).IsTrue().Because(device.Name);
                // but the levels, whose options are the parts; a part's effects at its cell
                await Assert.That(device.Group is "style" or "drums" or "partEffects" && device.Name != "levels" ? device.Part is not null : device.Part is null).IsTrue().Because(device.Name);
            }
            // a line's values worded as the devices are, one sentence each, their ends in lower case
            foreach (var value in options.Where(x => SongSets.LineValues.Any(e => e.Name == x.Name)))
                await Assert.That(value.Words.All(x => x.Help.EndsWith('.') && x.Help.Count(c => c == '.') == 1 && !x.Help.Contains(": ")
                                                       && x.Varies.EndsWith('.') && x.Varies.Count(c => c == '.') == 1 && x.Ends.All(e => e.Length > 0 && char.IsLower(e[0])))).IsTrue().Because(value.Name);
            // each device's chances, as its genre's options are known by, among the genre options it names
            foreach (var entry in SongSets.Devices)
                await Assert.That(entry.Chances.All(x => entry.Options.Contains(x.Key) && x.Value.All(entry.Names.Contains))).IsTrue().Because(entry.Name);
            await Assert.That(options.Where(x => x.Group is not null).GroupBy(x => x.Group).ToDictionary(x => x.Key!, x => x.Count()))
                .IsEquivalentTo(new Dictionary<string, int> { ["style"] = 26, ["drums"] = 2 + SongSets.DrumRoleDevices.Length, ["effects"] = 14, ["solos"] = 1, ["partEffects"] = SongSets.Effects.Count });
            // the General MIDI instruments by their programs, as a part's instrument names them
            var programs = SongEndpoints.Options().Instruments;
            await Assert.That(programs).IsEquivalentTo(Rmg.Core.Songs.GeneralMidi.Programs.Select(GenreChoices.Name), CollectionOrdering.Matching);
            // a part's instrument every General MIDI instrument, its role's own first, and no other entry a role's
            foreach (var instrument in options.Where(x => x.Name.StartsWith("section.instrument.")))
            {
                var role = instrument.RoleOptions!.Value;
                await Assert.That((instrument.Kind, instrument.Options.Length, instrument.Options.Distinct().Count(), role.IsEmpty)).IsEqualTo(("pool", 128, 128, false));
                await Assert.That(instrument.Options.Take(role.Length)).IsEquivalentTo(role, CollectionOrdering.Matching);
                await Assert.That(instrument.Options).IsEquivalentTo(programs);
            }
            await Assert.That(options.Where(x => !x.Name.StartsWith("section.instrument.")).All(x => x.RoleOptions is null)).IsTrue();
            // the meter alone set for every appearance only, each of the meters by its name
            await Assert.That(options.Where(x => x.EveryAppearanceOnly).Select(x => x.Name)).IsEquivalentTo(["section.meter", ..SongSets.DrumRoleDevices.Select(x => x.Name)]);
            var meter = options.Single(x => x.Name == "section.meter");
            await Assert.That(meter.Options).IsEquivalentTo(Rmg.Core.Composition.Meter.Options.Select(x => Rmg.Core.Composition.Meter.NameOf(x.Meter)), CollectionOrdering.Matching);
            await Assert.That((meter.Kind, meter.Options.Distinct().Count())).IsEqualTo(("pool", Rmg.Core.Composition.Meter.Options.Length));
            // a mode's options each with its scale, and no other entry's
            var mode = options.Single(x => x.Name == "section.mode");
            await Assert.That(mode.Offsets!.Value.Select(x => string.Join(" ", x))).IsEquivalentTo(Rmg.Core.Composition.Scales.All.Select(x => string.Join(" ", x.Offsets)), CollectionOrdering.Matching);
            await Assert.That(options.Where(x => x != mode).All(x => x.Offsets is null)).IsTrue();
            var energy = options.Single(x => x.Name == "section.energy");
            await Assert.That((energy.Kind, energy.Options.Length, energy.Min, energy.Max, energy.Whole)).IsEqualTo(("amount", 0, -2.0, 2.0, false));
            var plays = options.Single(x => x.Name == "section.plays");
            await Assert.That((plays.Kind, plays.Min, plays.Max, plays.Options.Contains("bass"))).IsEqualTo(("switch", (double?)null, (double?)null, true));
            var chords = options.Single(x => x.Name == "section.chords");
            await Assert.That((chords.Kind, chords.Options.Length, chords.Min, chords.Max, chords.Whole, chords.MaxCount)).IsEqualTo(("degrees", 0, 1.0, 7.0, true, 64));
            await Assert.That(options.Where(x => x != chords).All(x => x.MaxCount is null)).IsTrue();
        }
        finally
        {
            directory.Delete(true);
        }
    }

    /// <summary>
    ///     An appearance's own instrument is served where a choice point at its start hides it, as the song drew it and as its set
    ///     has it, and left out where what it starts on is its own: with no list, and with a point back to it there.
    /// </summary>
    [Test]
    public async Task APartsOwnInstrument_IsServedWhereAPointAtTheStartHidesIt_AndLeftOutElsewhere()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = GenreStore.Create(directory.FullName);
            async Task<(SongAnswer Answer, string Json)> Made(params SetRequest[] sets)
            {
                var (_, json) = await Generate(store, new GenerateSongRequest("g", Sets: [..sets]), editing: true, asJson: true);
                return (JsonSerializer.Deserialize<SongAnswer>(json, JsonSerializerOptions.Web)!, json);
            }
            const string entry = "section.instrument.chords";
            var (plain, unedited) = await Made();
            var at = plain.View.Appearances.Select((x, i) => (x, i)).First(x => x.x.Plays.Contains("chords")).i;
            var (section, drawn) = (plain.View.Appearances[at].Section, plain.View.Appearances[at].Values[entry].Used);
            await Assert.That(plain.View.Appearances.SelectMany(x => x.Values.Values).All(x => x.Own is null)).IsTrue();
            await Assert.That(unedited).DoesNotContain("\"own\":").And.DoesNotContain("\"at\":");

            var options = JsonSerializer.Serialize(SongEndpoints.Options(), JsonSerializerOptions.Web);
            var choice = JsonSerializer.Serialize(SongEndpoints.Options().Lanes.Single(x => x.Join == "choice"), JsonSerializerOptions.Web);
            Console.WriteLine($"a song's answer {unedited.Length} bytes, as before with no point at a start; the options {options.Length}, the instrument's lane {choice.Length} of them");

            SetRequest List(string points) => new(section, "lane.instrument.chords", points, null);
            var organ = new SetValue("drawbarOrgan", null);
            var (started, longer) = await Made(List("1:1:drawbarOrgan 2:1:own"));
            Console.WriteLine($"a list from the start of {started.View.Appearances.Count(x => x.Values.Values.Any(v => v.Own is not null))} appearances: {longer.Split("\"own\":").Length - 1} own instruments, some {JsonSerializer.Serialize(drawn, JsonSerializerOptions.Web).Length + 7} bytes each");
            var pointed = started.View.Appearances[at].Values[entry];
            await Assert.That((pointed.Used, pointed.Own)).IsEqualTo((organ, drawn));
            var set = (await Made(List("1:1:drawbarOrgan"), new SetRequest(section, entry, "flute", null))).Answer.View.Appearances[at].Values[entry];
            await Assert.That((set.Used, set.Own)).IsEqualTo((organ, new SetValue("flute", null)));
            var own = (await Made(List("1:1:own 2:1:drawbarOrgan"))).Answer.View.Appearances[at].Values[entry];
            await Assert.That((own.Used, own.Own)).IsEqualTo((drawn, null));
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

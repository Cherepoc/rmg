using System.Collections.Immutable;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Core.Composition;

namespace Rmg.Tests.Genres;

public sealed class GenrePresetsTest
{
    [Test]
    public async Task EveryChoice_IsAFamilysMemberAtMost_SoThatAFileWritesItInFamilies()
    {
        // a family's choice one dot deep, its family no choice's option, so that a file's entry holds both apart
        foreach (var choice in GenreChoices.All)
            await Assert.That(choice.Name.Count(x => x == '.')).IsLessThanOrEqualTo(1).Because(choice.Name);
        foreach (var family in GenreChoices.All.Where(x => x.Name.Contains('.')).Select(x => x.Name.Split('.')[0]).Distinct())
        foreach (var own in GenreChoices.All.Where(x => x.Name == family))
            await Assert.That(own.Options.Any(o => GenreChoices.All.Any(c => c.Name == $"{family}.{o.Name}"))).IsFalse().Because(family);
        await Assert.That(GenrePresets.All.SelectMany(x => x.Choices.Keys).All(x => GenreChoices.All.Any(c => c.Name == x))).IsTrue();
    }

    /// <summary>
    ///     A preset that names a chances choice names every option of it the songs play, as naming some switches the others
    ///     off, which a reader takes for the songs' own: an option meant off is written as 0; one the songs never play may be
    ///     left out; a choice named empty, every option off, is written so.
    /// </summary>
    [Test]
    public async Task APreset_NamingAChancesChoice_NamesEveryOptionOfItTheSongsPlay()
    {
        var partial = (from preset in GenrePresets.All
            from named in preset.Choices
            let choice = GenreChoices.All.Single(x => x.Name == named.Key)
            where choice.Kind == GenreChoiceKind.Chances && named.Value.Count > 0
            from option in choice.Options.Where(x => !named.Value.ContainsKey(x.Name) && (x.Own.Plain > 0 || x.Own.Tuned > 0 || x.Own.Wild > 0))
            select $"{preset.Id} {named.Key}.{option.Name}").ToArray();
        Console.WriteLine(string.Join("\n", partial));
        await Assert.That(partial).IsEmpty();
    }

    /// <summary>
    ///     A preset naming a rhythm setting that moves by steps, speed, off the beat, the finest notes or the weight on
    ///     weaker beats, names it at a value that moves one, the way it moves (<see cref="GenreRhythm.Of" />), so that no
    ///     value is written that plays as the songs' own, as Pop's speed 60 once did beside a verdict that asked for it.
    /// </summary>
    [Test]
    public async Task APresetsSteppedRhythmSetting_MovesAStep()
    {
        var still = (from preset in GenrePresets.All
            let genre = GenrePresets.Genre(preset)
            from choice in GenreChoices.Rhythms.Values
            where preset.Choices.TryGetValue(choice.Name, out var named) && named.Count > 0
            from setting in new (string Name, Func<double, double> Moves)[]
                { ("speed", x => x), ("offbeat", x => Math.Max(0, x)), ("fineness", x => Math.Min(0, x)), ("syncopation", x => Math.Max(0, x)) }
            where preset.Choices[choice.Name].ContainsKey(setting.Name)
            where Math.Round(GenreRhythm.Steps * setting.Moves(genre.Shift(choice, setting.Name)), MidpointRounding.AwayFromZero) == 0
            select $"{preset.Id} {choice.Name}.{setting.Name}").ToArray();
        Console.WriteLine(string.Join("\n", still));
        await Assert.That(still).IsEmpty();
    }

    [Test]
    public async Task EveryChoice_HasADescription_ThatNamesNoFamilyLeftUnreplaced()
    {
        foreach (var choice in GenreChoices.All)
        {
            await Assert.That(choice.Description.Length).IsGreaterThan(20).Because(choice.Name);
            // a family member's names its part as the page shows it, never the family's key
            if (choice.Name.Contains('.'))
            {
                await Assert.That(choice.Description.Contains(choice.Label, StringComparison.OrdinalIgnoreCase)).IsTrue().Because(choice.Name);
                await Assert.That(choice.Description.Contains(choice.Name)).IsFalse().Because(choice.Name);
            }
        }
    }

    /// <summary>
    ///     A rule: a preset that plays a drum solo over the band's hits (solos.hits) has the drums among its soloists where it
    ///     names them, as one whose soloists leave the drums out can never draw a drum solo, the setting then doing nothing.
    /// </summary>
    [Test]
    public async Task APresetsDrumSoloOverHits_HasTheDrumsAmongItsSoloists()
    {
        foreach (var preset in GenrePresets.All)
        {
            var choices = GenrePresets.Genre(preset).Choices;
            if (!choices.TryGetValue(GenreChoices.Solos.Name, out var solos) || !solos.TryGetValue("hits", out var hits) || hits is { Plain: 0, Tuned: 0, Wild: 0 }
                || !choices.TryGetValue(GenreChoices.Soloists.Name, out var soloists))
                continue;
            await Assert.That(soloists.TryGetValue("drum", out var drum) && drum is not { Plain: 0, Tuned: 0, Wild: 0 }).IsTrue().Because(preset.Name);
        }
    }

    [Test]
    public async Task EveryPreset_NamesTheInstrumentsOfEveryPartItMayPlay_SoThatNoneFallsOnTheSongsPool()
    {
        foreach (var preset in GenrePresets.All)
        {
            var genre = GenrePresets.Genre(preset);
            foreach (var (role, pool) in GenreChoices.Instruments)
            {
                // the riff's twin plays the riff's instrument
                var plays = (role == TrackRole.Riff ? [role, TrackRole.RiffTwin] : new[] { role }).Any(part =>
                    (genre.Chance(GenreChoices.Parts, GenreChoices.Name(part.ToString())) ?? SongParts.ChanceOf(part)) is var chance
                    && (chance.Plain > 0 || chance.Tuned > 0 || chance.Wild > 0));
                if (plays)
                    await Assert.That(genre.Names(pool)).IsTrue().Because($"{preset.Name} may play the {role} but names none of its instruments");
            }
        }
    }

    [Test]
    public async Task EveryPreset_IsAGenre_AsARequestReadsIt()
    {
        foreach (var preset in GenrePresets.All)
            _ = GenrePresets.Genre(preset);

        await Assert.That(GenrePresets.All.Select(x => x.Id).Distinct().Count()).IsEqualTo(GenrePresets.All.Count);
        await Assert.That(GenrePresets.All.Count).IsGreaterThan(0);
        // an id letters alone and shorter than a kept genre's key, so that the tally and the page never take one for the other
        foreach (var preset in GenrePresets.All)
            await Assert.That(preset.Id.All(char.IsAsciiLetter) && preset.Id.Length < Rmg.WebApi.Genres.GenreStore.KeyLength).IsTrue().Because(preset.Id);
    }

    /// <summary>
    ///     Every preset makes its songs at both ends, 32 at the plain and 16 at the wild, where a choice an end leaves empty
    ///     would fail (as Punk's length and Techno's intro did); and its plainest songs keep their time, no section's drums
    ///     in half or double time, but where the preset names them at its plain end.
    /// </summary>
    [Test]
    public async Task APreset_MakesSongs_AtBothEnds_ThePlainestInTheirTime()
    {
        var cases = (from preset in GenrePresets.All from @base in new[] { 0.0, 1.0 } from seed in Enumerable.Range(0, @base == 0 ? 32 : 16) select (Preset: preset, Base: @base, Seed: seed)).ToArray();
        var made = TestCorpus.InParallel(Enumerable.Range(0, cases.Length), i =>
        {
            var song = TestCorpus.Get(cases[i].Seed, new SongOverrides(Base: cases[i].Base, Genre: GenrePresets.Genre(cases[i].Preset)));
            // the sections whose time feel an edited corpus's song is set, which play it as set
            var form = (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;
            var set = (song.Overrides.Sets ?? []).Where(x => x.Choice == SongSets.TimeFeel.Name && x.Appearance is null).Select(x => x.Section).ToHashSet();
            return (cases[i].Preset, cases[i].Base, cases[i].Seed, Notes: song.Song.Notes!.Values.Sum(n => n.Count),
                TimeFeels: song.Trace.Count(x => x.Point == TracePoints.TimeFeel && (int)x.Value! != 0 && !set.Contains(form.KeyOf(x.Section))),
                Unscaled: song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is Rmg.Core.Songs.PitchInstrumentTrack)
                    .Sum(x => x.Value.Count(n => n.Value.State.GetStateValue(Rmg.Core.Events.StateKinds.ScaleOffsets).IsEmpty && !Risers.IsRiser(n.Value.State)))
                        + song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(Rmg.Core.Events.StateKinds.ScaleOffsets).Count(x => x.Value.IsEmpty));
        });
        await Assert.That(made.Where(x => x.Notes == 0).Select(x => $"{x.Preset.Name} {x.Base} {x.Seed}")).IsEmpty();
        // and every pitched note over a scale, and the song's state over one to its end, as an ending's past its home bar once
        // was not, an imitation entering there played over a chromatic scale; but a riser, a reverse cymbal of no harmony
        await Assert.That(made.Where(x => x.Unscaled > 0).Select(x => $"{x.Preset.Name} {x.Base} {x.Seed}")).IsEmpty().Because(string.Join(", ", made.Where(x => x.Unscaled > 0).Select(x => $"{x.Preset.Name} {x.Base} {x.Seed} {x.Unscaled}")));

        // a preset's plain end of half or double time, which a flat amount names at every end
        bool NamesAtThePlainEnd(GenrePresets.Preset preset) => preset.Choices.TryGetValue(GenreChoices.FeelChances.Name, out var chances)
            && new[] { "halfTime", "doubleTime" }.Any(x => chances.TryGetValue(x, out var amount) && (amount.ValueKind == System.Text.Json.JsonValueKind.Array ? amount[0] : amount).GetInt32() > 0);
        await Assert.That(made.Where(x => x.Base == 0 && x.TimeFeels > 0 && !NamesAtThePlainEnd(x.Preset)).Select(x => $"{x.Preset.Name} {x.Seed}")).IsEmpty();
    }

    /// <summary>Every setup a preset allows at an end, the songs' where it names none, is one its drum pieces kept there can make: kit and percussion a drum of the percussion group among them, percussion a drum outside the kit's family; and the percussion's own drums kept only where a setup with percussion is allowed.</summary>
    [Test]
    public async Task APresetsDrumSetup_IsOneItsPiecesCanMake()
    {
        var percussionGroup = DrumGroups.Percussion.Drums.Select(DrumPieces.NameOf).ToHashSet();
        var outsideKit = DrumGroups.AllDrums.Where(x => x.Family != DrumFamily.Kit).Select(DrumPieces.NameOf).ToHashSet();
        // a preset naming no setup draws the songs' own, percussion alone among them
        var songs = DrumSetups.All.ToImmutableDictionary(x => GenreChoices.NameOf(x.Setup), x => RhythmicUnconventionality.WeightEnds(x.Weight, x.Lean));
        var wrong = new List<string>();
        foreach (var preset in GenrePresets.All)
        {
            var choices = GenrePresets.Genre(preset).Choices;
            if (!choices.TryGetValue(GenreChoices.DrumPieces.Name, out var pieces))
                continue;
            var setups = choices.GetValueOrDefault(GenreChoices.DrumSetup.Name) ?? songs;
            foreach (var end in new[] { 0.0, 0.5, 1.0 })
            {
                var kept = pieces.Where(x => x.Value.At(end) > 0).Select(x => x.Key).ToHashSet();
                if (setups.TryGetValue("kitAndPercussion", out var both) && both.At(end) > 0 && !kept.Overlaps(percussionGroup))
                    wrong.Add($"{preset.Id} kitAndPercussion at {end}");
                if (setups.TryGetValue("percussion", out var alone) && alone.At(end) > 0 && !kept.Overlaps(outsideKit))
                    wrong.Add($"{preset.Id} percussion at {end}");
                // and the other way: a drum of the percussion's own kept only where a setup with percussion may draw it, the
                // kit alone never drawing one
                var withPercussion = setups.Where(x => x.Key != "kit").Any(x => x.Value.At(end) > 0);
                foreach (var piece in kept.Where(x => percussionGroup.Contains(x) && outsideKit.Contains(x)).Where(_ => !withPercussion))
                    wrong.Add($"{preset.Id} {piece} at {end} with the kit alone");
            }
        }

        await Assert.That(wrong).IsEmpty();
    }

    /// <summary>A polymeter at the plain end in a bar both of its plain lengths divide, 3/4's and 6/8's twelve 16ths, makes songs with notes.</summary>
    [Test]
    public async Task APlainPolymeter_InABarOfTwelve_MakesSongs()
    {
        foreach (var groups in new[] { new[] { 4, 4, 4 }, [6, 6] })
        {
            var option = Meter.Options.Select((x, i) => (x.Meter, i)).Single(x => x.Meter.Groups.SequenceEqual(groups)).i;
            var polymetric = 0;
            foreach (var seed in Enumerable.Range(0, 8))
            {
                var song = TestCorpus.Get(seed, new SongOverrides(Base: 0, MeterOption: option, Genre: GenrePresets.Genre("djent")));
                await Assert.That(song.Song.Notes!.Values.Sum(x => x.Count)).IsGreaterThan(0);
                polymetric += ((System.Collections.ICollection)song.Trace.Single(x => x.Point == TracePoints.Polymeter).Value!).Count > 0 ? 1 : 0;
            }

            // and some of them in a polymeter, the case it guards
            Console.WriteLine($"{string.Join("+", groups)}: {polymetric} of 8 songs in a polymeter");
            await Assert.That(polymetric).IsGreaterThan(0);
        }
    }

    /// <summary>A genre that keeps its harmony to seconds and its homes to the wild end makes its songs at the plain end, with notes and at the wild end's homes, the tonic.</summary>
    [Test]
    public async Task AGenre_KeepingAnEndEmpty_MakesSongs()
    {
        var genre = GenrePresets.Genre("rock");
        genre = genre with
        {
            Choices = genre.Choices
                .SetItem(GenreChoices.HarmonyInterval.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("seconds", new ByConvention(1, 1, 1)))
                .SetItem(GenreChoices.SectionHome.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("tonic", new ByConvention(0, 0, 1)))
        };
        // an edited song's chords set left out, whose own chords keep their home (seed 12's section.chords)
        foreach (var song in Enumerable.Range(0, 16).Select(seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Base: 0, Genre: genre)))))
        {
            await Assert.That(song.Song.Notes!.Values.Sum(x => x.Count)).IsGreaterThan(0);
            await Assert.That(song.Trace.Where(x => x.Point == TracePoints.SectionHome).All(x => (int)x.Value! == 0)).IsTrue().Because($"seed {song.Seed}");
        }
    }
}

public sealed class GenrePresetsReportTest
{
    private const int Count = 64;

    /// <summary>Prints for none's songs and then for every preset's, over the same seeds.</summary>
    private static void ForNoneAndEveryPreset(Action<string, IReadOnlyList<CorpusSong>> print)
    {
        print("none", TestCorpus.Range(Count));
        foreach (var preset in GenrePresets.All)
            print(preset.Name, TestCorpus.InParallel(Enumerable.Range(0, Count), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(preset)))));
    }

    [Test]
    [Explicit]
    public async Task EveryPreset_AgainstNone()
    {
        void Print(string name, IReadOnlyList<CorpusSong> songs)
        {
            GenreReportTest.Report(name, [..songs.Select(GenreReportTest.Measure)]);
            var kits = songs.Where(x => x.PlaysDrums).GroupBy(x => Rmg.Core.Songs.GeneralMidi.KitName(x.Rendered.Tracks.Single(t => t.IsPercussionInstrument).PitchInstrumentCode));
            Console.WriteLine("  kit: " + string.Join(", ", kits.OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {100.0 * x.Count() / songs.Count:0}%")));
            var shapes = songs.SelectMany(GenreReportTest.Shapes).ToArray();
            Console.WriteLine("  shapes: " + string.Join(", ", shapes.GroupBy(x => x.Name).OrderByDescending(x => x.Count()).Take(6).Select(x => $"{x.Key} {100.0 * x.Count() / shapes.Length:0}%")));
            GenreRhythmReportTest.Report(name, [..songs.Select(GenreRhythmReportTest.Falls)]);
        }

        ForNoneAndEveryPreset(Print);
        await Task.CompletedTask;
    }

    /// <summary>
    ///     How long the sections' patterns are, and in twelve bars where the phrases start and end: the second from IV, the
    ///     last from V, the first two back home; none's and every preset's.
    /// </summary>
    [Test]
    [Explicit]
    public async Task EveryPreset_Phrases()
    {
        void Print(string name, IReadOnlyList<CorpusSong> songs)
        {
            var sections = songs.SelectMany(song =>
            {
                var meters = (System.Collections.Immutable.ImmutableDictionary<int, Rmg.Core.Composition.Meter>)song.Trace.First(t => t.Point == Rmg.Core.Composition.TracePoints.SectionMeter).Value!;
                return song.Trace.Where(t => t.Point == Rmg.Core.Composition.TracePoints.Progression)
                    .Select(t => (Phrases: meters[t.Section].Phrases, Bars: meters[t.Section].Phrases * meters[t.Section].PhraseBars, Roots: (System.Collections.Immutable.ImmutableArray<int>)t.Value!));
            }).ToArray();
            int Mod7(int x) => (x % 7 + 7) % 7;
            var twelve = sections.Where(x => x.Phrases == 3 && x.Bars == 12).ToArray();
            string At(int phrase, bool start, int root) => twelve.Length == 0 ? "-" :
                $"{100.0 * twelve.Count(x => Mod7(x.Roots[start ? phrase * x.Roots.Length / 3 : (phrase + 1) * x.Roots.Length / 3 - 1]) == root) / twelve.Length:0}%";
            Console.WriteLine($"{name}: " + string.Join(", ", sections.GroupBy(x => x.Bars).OrderBy(x => x.Key).Select(x => $"{x.Key} bars {100.0 * x.Count() / sections.Length:0}%"))
                              + $"; twelve bars: IV at 5 {At(1, true, 3)}, V at 9 {At(2, true, 4)}, home at 4 {At(0, false, 0)}, at 8 {At(1, false, 0)}"
                              + $"; eight bars: home at 5 {AtEight(0)}, V at 5 {AtEight(4)}");
            string AtEight(int root) => sections.Where(x => x.Phrases == 2 && x.Bars == 8).ToArray() is { Length: > 0 } eight
                ? $"{100.0 * eight.Count(x => Mod7(x.Roots[x.Roots.Length / 2]) == root) / eight.Length:0}%"
                : "-";
        }

        ForNoneAndEveryPreset(Print);
        await Task.CompletedTask;
    }

    /// <summary>The sections' energy on the average, and how far a song's sections spread from its own: none's and every preset's.</summary>
    [Test]
    [Explicit]
    public async Task EveryPreset_Dynamics()
    {
        void Print(string name, IReadOnlyList<CorpusSong> songs)
        {
            var energies = songs.Select(x => x.Trace.Where(t => t.Point == Rmg.Core.Composition.TracePoints.SectionEnergy)
                .Select(t => ((Rmg.Core.Composition.SectionEnergyTrace)t.Value!).Energy).ToArray()).Where(x => x.Length > 0).ToArray();
            var spread = energies.Average(x => Math.Sqrt(x.Average(e => (e - x.Average()) * (e - x.Average()))));
            Console.WriteLine($"{name}: energy {energies.Average(x => x.Average()):0.00}, sections' spread {spread:0.00}");
        }

        ForNoneAndEveryPreset(Print);
        await Task.CompletedTask;
    }

    /// <summary>The share of songs in one of the forms, and the three commonest forms: none's and every preset's.</summary>
    [Test]
    [Explicit]
    public async Task EveryPreset_Forms()
    {
        void Print(string name, IReadOnlyList<CorpusSong> songs)
        {
            var forms = songs.Select(x => (Rmg.Core.Composition.SongStructure)x.Trace.First(t => t.Point == Rmg.Core.Composition.TracePoints.SongForm).Value!)
                .Select(x => x.Roles.Values.Any(r => r == Rmg.Core.Composition.SectionRole.Free) ? "own" : string.Concat(x.SectionIds.Select(id => x.Roles[id].ToString()[0])))
                .ToArray();
            Console.WriteLine($"{name}: " + string.Join(", ", forms.GroupBy(x => x).OrderByDescending(x => x.Count()).Take(4).Select(x => $"{x.Key} {100.0 * x.Count() / forms.Length:0}%")));
        }

        ForNoneAndEveryPreset(Print);
        await Task.CompletedTask;
    }

    /// <summary>How far each pitched part sits from the middle on the average, from 0, the middle, to 1, a side: none's and every preset's.</summary>
    [Test]
    [Explicit]
    public async Task EveryPreset_Pans()
    {
        TrackRole[] roles = [TrackRole.Melody, TrackRole.Chords, TrackRole.Bass, TrackRole.Pad, TrackRole.CounterMelody, TrackRole.Riff, TrackRole.Rhythm];
        void Print(string name, IReadOnlyList<CorpusSong> songs)
        {
            var tracks = songs.SelectMany(x => x.Rendered.Tracks).Where(x => !x.IsPercussionInstrument).ToArray();
            Console.WriteLine($"{name}: " + string.Join(", ", roles.Select(role => $"{role} {tracks.Where(x => x.Role == role).Select(x => Math.Abs(x.Pan)).DefaultIfEmpty(0).Average():0.00}")));
        }

        ForNoneAndEveryPreset(Print);
        await Task.CompletedTask;
    }

    /// <summary>The share of songs playing each effect at all, the gentle ones and the strong: none's and every preset's.</summary>
    [Test]
    [Explicit]
    public async Task EveryPreset_Effects()
    {
        void Print(string name, IReadOnlyList<CorpusSong> songs)
        {
            var effects = songs.Select(x => (Rmg.Core.Composition.SongEffects)x.Trace.Single(t => t.Point == Rmg.Core.Composition.TracePoints.SongEffects).Value!).ToArray();
            string Share(Func<Rmg.Core.Composition.SongEffects, bool> plays) => $"{100.0 * effects.Count(plays) / effects.Length:0}%";
            Console.WriteLine($"{name}: vibrato {Share(x => x.Vibrato)}, chorus {Share(x => x.Chorus)}, swell {Share(x => x.Swell)}, bends {Share(x => x.Bends)}; "
                              + string.Join(", ", effects.GroupBy(x => x.Strong).OrderBy(x => x.Key).Select(x => $"{x.Key} {100.0 * x.Count() / effects.Length:0}%")));
        }

        ForNoneAndEveryPreset(Print);
        await Task.CompletedTask;
    }

    /// <summary>The chords off the section's scale, of every chord: none's and every preset's, by where their scale comes from.</summary>
    [Test]
    [Explicit]
    public async Task EveryPreset_ChordScales()
    {
        void Print(string name, IReadOnlyList<CorpusSong> songs)
        {
            var kinds = songs.SelectMany(x => x.Trace.Where(t => t.Point == Rmg.Core.Composition.TracePoints.ChordScales)
                .SelectMany(t => (System.Collections.Immutable.ImmutableArray<Rmg.Core.Composition.ChordScale>)t.Value!)).ToArray();
            Console.WriteLine($"{name}: " + string.Join(", ", Enum.GetValues<Rmg.Core.Composition.ChordScaleKind>()
                .Select(k => $"{k} {100.0 * kinds.Count(x => x.Kind == k) / kinds.Length:0}%")));
        }

        ForNoneAndEveryPreset(Print);
        await Task.CompletedTask;
    }

    /// <summary>How the chord roots move, of every move between a section's chords: none's and every preset's, the four commonest.</summary>
    [Test]
    [Explicit]
    public async Task EveryPreset_RootMotions()
    {
        void Print(string name, IReadOnlyList<CorpusSong> songs)
        {
            var moves = songs.SelectMany(x => x.Trace.Where(t => t.Point == Rmg.Core.Composition.TracePoints.Progression))
                .Select(t => (System.Collections.Immutable.ImmutableArray<int>)t.Value!)
                .SelectMany(x => x.Zip(x.Skip(1)).Select(m => Rmg.Core.Composition.Progressions.Motions[((m.Second - m.First) % 7 + 7) % 7].Name))
                .ToArray();
            Console.WriteLine($"{name}: " + string.Join(", ", moves.GroupBy(x => x).OrderByDescending(x => x.Count()).Take(4).Select(x => $"{x.Key} {100.0 * x.Count() / moves.Length:0}%")));
        }

        ForNoneAndEveryPreset(Print);
        await Task.CompletedTask;
    }

    /// <summary>
    ///     Every preset's choices at the plainest, a middling and the wildest base, the three commonest options of each
    ///     and their shares, so that what a genre's ends make of it is seen: an end collapsing onto one option, or one
    ///     losing the genre.
    /// </summary>
    [Test]
    [Explicit]
    public async Task EveryPreset_ChoicesByEnd()
    {
        static string Top(IEnumerable<string> values)
        {
            var all = values.ToArray();
            return string.Join(", ", all.GroupBy(x => x).OrderByDescending(x => x.Count()).Take(3).Select(x => $"{x.Key} {100.0 * x.Count() / all.Length:0}%"));
        }

        var failures = new System.Collections.Concurrent.ConcurrentBag<string>();
        void Print(string name, Genre genre)
        {
            Console.WriteLine($"== {name}");
            // a song that fails to be made reported, its seed and base named, the others measured, and the report failing
            CorpusSong[] Made(double @base) => [..TestCorpus.InParallel(Enumerable.Range(0, Count), seed =>
            {
                try { return TestCorpus.Get(seed, new SongOverrides(Base: @base, Genre: genre)); }
                catch (Exception e)
                {
                    Console.WriteLine($"  fails at base {@base}, seed {seed}: {e.GetBaseException().Message}");
                    failures.Add($"{name} at base {@base}, seed {seed}");
                    return null;
                }
            }).OfType<CorpusSong>()];
            var ends = new[] { 0.0, 0.5, 1.0 }.Select(Made).ToArray();
            void Row(string choice, Func<CorpusSong, IEnumerable<string>> of) =>
                Console.WriteLine($"  {choice,-10} " + string.Join(" | ", ends.Select(x => Top(x.SelectMany(of)))));
            Row("meter", x => [Meter.NameOf(x.Map.Meter)]);
            // by the melody's first note, where the song has a melody
            Row("feel", x => x.Song.Notes!.TryGetValue(x.Song.Track(TrackRole.Melody), out var melody) && melody.Count > 0 ? [Feels.NameOf(Feels.Of(melody.First().Value.State))] : []);
            Row("scale", x => [x.Song.Draws!.Scale.Name]);
            Row("shapes", x => GenreReportTest.Shapes(x).Select(y => y.Name));
            Row("setup", x => [$"{x.Song.Draws!.DrumSetup}"]);
            Row("kit", x => x.PlaysDrums ? [Rmg.Core.Songs.GeneralMidi.KitName(x.Song.Draws!.Kit)] : []);
            Row("melody", x => x.Song.TrackDefinitions.Values.OfType<Rmg.Core.Songs.PitchInstrumentTrack>().Where(y => y.Role == Rmg.Core.Songs.TrackRole.Melody).Select(y => Rmg.Core.Songs.GeneralMidi.Programs[y.InstrumentCode]));
            Row("parts", x => x.Song.Draws!.Parts.Select(y => $"{y}"));
            Row("timeFeel", x => x.Trace.Where(y => y.Point == TracePoints.TimeFeel).Select(y => (int)y.Value! switch { 1 => "half", -1 => "double", _ => "as it is" }));
        }

        Print("none", Genre.None);
        foreach (var preset in GenrePresets.All)
            Print(preset.Name, GenrePresets.Genre(preset));
        await Assert.That(failures).IsEmpty().Because(string.Join("; ", failures));
    }

    /// <summary>
    ///     Every chances choice's every option, by preset: its chance at the plain end, the middle and the wild end, the
    ///     preset's where it names the choice (0 for an option it leaves out of a choice it names), and the songs' own,
    ///     marked *, where it does not; so that a device a genre plays by the songs' own, or misses, shows.
    /// </summary>
    [Test]
    [Explicit]
    public async Task EveryPreset_EveryChance()
    {
        static string Ends(Rmg.Core.Probabilities.ByConvention x) => $"{x.Plain:0.##}/{x.Tuned:0.##}/{x.Wild:0.##}";
        foreach (var choice in GenreChoices.All.Where(x => x.Kind == GenreChoiceKind.Chances))
        foreach (var option in choice.Options)
        {
            var row = GenrePresets.All.Select(preset => GenrePresets.Genre(preset).Chance(choice, option.Name) is { } named
                ? $"{preset.Id} {Ends(named)}"
                : $"{preset.Id} *{Ends(option.Own)}");
            Console.WriteLine($"{choice.Name}.{option.Name} (songs' {Ends(option.Own)}): {string.Join("; ", row)}");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     Every preset's songs at the plainest, a middling and the wildest base: how many parts they have, how many in
    ///     4/4, swung, and in the commonest scale, against none, so that a genre's wild end is seen to stray from it.
    /// </summary>
    [Test]
    [Explicit]
    public async Task EveryPreset_PlainMiddlingAndWild()
    {
        void Print(string name, Genre genre)
        {
            var cells = new[] { 0.0, 0.5, 1.0 }.Select(@base =>
            {
                var songs = TestCorpus.InParallel(Enumerable.Range(0, Count), seed => TestCorpus.Get(seed, new SongOverrides(Base: @base, Genre: genre)));
                var scale = songs.GroupBy(x => x.Song.Draws!.Scale.Name).MaxBy(x => x.Count())!;
                // the songs out of the genre's range of tempos at the base, which a song's feel strays around
                var outOfRange = genre.Range(GenreChoices.Tempo, @base) is { } range
                    ? songs.Count(x => GenreChoices.AmountOfTempo(x.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetEffectiveStateMapAt(0).GetStateValue(Rmg.Core.Events.StateKinds.Tempo)) is var amount
                                        && (amount < range.From - 1e-3 || amount > range.To + 1e-3))
                    : 0;
                return $"{@base:0.0}: parts {songs.Average(x => x.Song.Draws!.Parts.Count):0.0}, 4/4 {100.0 * songs.Count(x => Meter.NameOf(x.Map.Meter) == "4/4") / Count:0}%, "
                       + $"swung {100.0 * songs.Count(x => x.Song.Draws!.Swing.Delay > 0) / Count:0}%, lilted {100.0 * songs.Count(x => x.Song.Draws!.Swing.Lilt > 0) / Count:0}%, waltzed {100.0 * songs.Count(x => x.Song.Draws!.Swing.Waltz > 0) / Count:0}%, {scale.Key} {100.0 * scale.Count() / Count:0}%, tempo out {100.0 * outOfRange / Count:0}%, "
                       + $"bpm {songs.Select(x => x.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetEffectiveStateMapAt(0).GetStateValue(Rmg.Core.Events.StateKinds.Tempo) * Meter.BaseTempo).Order().ElementAt(Count / 2):0}";
            });
            Console.WriteLine($"{name,-12} " + string.Join(" | ", cells));
        }

        Print("none", Genre.None);
        foreach (var preset in GenrePresets.All)
            Print(preset.Name, GenrePresets.Genre(preset));
        await Task.CompletedTask;
    }
}

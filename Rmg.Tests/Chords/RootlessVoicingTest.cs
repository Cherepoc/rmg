using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Chords;

/// <summary>
///     A rootless voicing (<see cref="ChordVoicing" />): a chord of four notes or more whose root the chords part leaves to
///     the bass where one sounds under it (<see cref="RootlessVoicings" />), the chord's notes, which every other part
///     reads, keeping it.
/// </summary>
public sealed class RootlessVoicingTest
{
    /// <summary>The genres that name the rootless voicing.</summary>
    internal static readonly string[] Rootless = ["jazz", "darkJazz", "jazzFunk", "fusion", "soul", "bossa"];

    /// <summary>A preset with its chords voiced rootless at a weight at every end, its other voicings as it has them.</summary>
    internal static Genre Voiced(string id, double weight)
    {
        var genre = GenrePresets.Genre(id);
        var voicings = genre.Choices[GenreChoices.Voicing.Name];
        return genre with { Choices = genre.Choices.SetItem(GenreChoices.Voicing.Name, voicings.SetItem("rootless", new ByConvention(weight, weight, weight))) };
    }

    /// <summary>Songs of the genres naming it, a genre a seed in turn, every chord of four notes or more that may be rootless as likely rootless as all its other voicings together.</summary>
    /// <param name="kickOut">The chance a fill's line takes the kick out, and the bass with it, as the genres' songs have it where none.</param>
    private static IEnumerable<CorpusSong> Songs(int count, double? kickOut = null) =>
        TestCorpus.Streamed(Enumerable.Range(0, count), seed => TestCorpus.Get(seed, new SongOverrides(Genre: Voiced(Rootless[seed % Rootless.Length], 1) is var genre && kickOut is { } chance
            ? genre with { Choices = genre.Choices.SetItem(GenreChoices.KickOut.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("lines", new ByConvention(chance, chance, chance))) }
            : genre)));

    /// <summary>
    ///     A chords part's note as the realizer voices it: struck or rolled, of a chord shaped and not open, playing no
    ///     other part's line, its own colour none, so that its pitches are its chord's alone.
    /// </summary>
    internal static bool IsPlainChord(StateMap state) =>
        state.GetStateValue(StateKinds.ChordNotePitchOffsets) is { IsDefaultOrEmpty: false }
        && state.GetStateValue(CompositionStateKinds.OpenChords) == 0
        && !Realizer.PlaysAnothersLine(state)
        && Arpeggios.PatternOf(state) is ArpeggioPattern.None or ArpeggioPattern.Roll
        && (ChordColour)state.GetStateValue(CompositionStateKinds.Colour).Value == ChordColour.None;

    /// <summary>Whether a note's chord is voiced rootless and a bass sounds under it, which leaves its root to the bass.</summary>
    internal static bool LeavesRoot(StateMap state) =>
        state.GetStateValue(StateKinds.ChordRootless) > 0 && state.GetStateValue(CompositionStateKinds.BassSounds) > 0;

    /// <summary>The chords part's notes, every track of the role's.</summary>
    internal static IEnumerable<TimelineItem<RealizedNote>> ChordsNotes(Song song) =>
        song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Chords).SelectMany(x => song.Notes!.GetValueOrDefault(x.Key)?.ToArray() ?? []);

    [Test]
    public async Task ARootlessChord_OverABass_LeavesItsRootOut_ItsChordKeepingIt()
    {
        var (notes, rooted) = (0, 0);
        foreach (var song in Songs(70))
        foreach (var note in ChordsNotes(song.Song).Where(x => IsPlainChord(x.Value.State)))
        {
            var state = note.Value.State;
            var (chord, _, classes) = Realizer.GetChordNotes(state);
            var root = chord.Root.Mod(12);
            // the chord's notes, which the other parts read, keeping its root, but where an inner line moves it
            if (state.GetStateValue(CompositionStateKinds.InnerLine) == 0)
                await Assert.That(classes.Contains(root)).IsTrue().Because($"seed {song.Seed} at {note.Position}: root {root}, classes {string.Join(",", classes)}");
            if (LeavesRoot(state))
            {
                notes++;
                await Assert.That(note.Value.Pitches.All(x => x.Mod(12) != root)).IsTrue()
                    .Because($"seed {song.Seed} at {note.Position}: root {root}, pitches {string.Join(",", note.Value.Pitches)}");
                await Assert.That(note.Value.Pitches.Length).IsGreaterThanOrEqualTo(2).Because($"seed {song.Seed} at {note.Position}");
            }
            // a rootless chord with no bass under it, and any other chord, sounding its root, but where an inner line moves it
            else if (note.Value.Pitches.Length >= 3 && state.GetStateValue(CompositionStateKinds.InnerLine) == 0)
            {
                rooted += state.GetStateValue(StateKinds.ChordRootless) > 0 ? 1 : 0;
                await Assert.That(note.Value.Pitches.Any(x => x.Mod(12) == root)).IsTrue()
                    .Because($"seed {song.Seed} at {note.Position}: root {root}, pitches {string.Join(",", note.Value.Pitches)}");
            }
        }

        Console.WriteLine($"{notes} chords leaving their root to the bass, {rooted} rootless ones keeping it with no bass under them");
        // a floor against the mechanism breaking (5563 to 7974 at offsets 0, 924000000 and 942000000)
        await Assert.That(notes).IsGreaterThan(500);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AChordLeavingItsRoot_HasTheBassSoundingUnderIt(bool kickingOut)
    {
        var (notes, kept) = (0, 0);
        foreach (var song in Songs(70, kickingOut ? 1 : null))
        {
            var (left, keeping) = await BassUnder(song);
            (notes, kept) = (notes + left, kept + keeping);
        }

        Console.WriteLine($"{notes} chords notes leaving their root, {kept} rootless ones keeping it where the kick takes the bass out");
        // floors against the mechanism breaking (5286 to 7974 notes, and 237 to 308 kept where every line kicks out, at offsets
        // 0, 924000000 and 942000000)
        await Assert.That(notes).IsGreaterThan(500);
        if (kickingOut)
            await Assert.That(kept).IsGreaterThan(10);
    }

    /// <summary>
    ///     A gated part's held chord (<see cref="GatedChords.Hold" />), held from its chord's first beat, leaving its root only
    ///     where the bass sounds from there: Soul's song 153000052, whose chord voiced rootless at 2.5 was held from 1 with the
    ///     bass entering at 2 (review #154), and since the songs were drawn again by their sections' keys, song 4289's held at 75,
    ///     its situation asserted, so that a change redrawing the song fails here rather than skipping it.
    /// </summary>
    [Test]
    public async Task AGatedChordHeldFromBeforeTheBass_KeepsItsRoot()
    {
        var (song, at) = (TestCorpus.OfSongSeed(4289, new SongOverrides(Genre: Voiced("soul", 1))), 75);
        // the situation: the gated chord at 75 of a chord voiced rootless, and no bass sounding from 75 to the eighth after it,
        // which the rule allows the chords to push
        var held = ChordsNotes(song.Song).Single(x => Math.Abs(x.Position - at) < 1e-6);
        await Assert.That(held.Value.State.GetStateValue(CompositionStateKinds.Gate)).IsNotEqualTo(0);
        await Assert.That(held.Value.State.GetStateValue(StateKinds.ChordRootless)).IsGreaterThan(0);
        var bass = song.Song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Bass).SelectMany(x => song.Song.Notes![x.Key]).ToArray();
        await Assert.That(bass.Any(x => x.Position < at + 0.5 + 1e-6 && x.Position + x.Value.Duration > at + 1e-6)).IsFalse();
        // held keeping its root, and every chord of the song leaving it with a bass under it, some of them
        var root = Realizer.GetChordNotes(held.Value.State).Chord.Root.Mod(12);
        await Assert.That(held.Value.Pitches.Any(x => x.Mod(12) == root)).IsTrue().Because($"pitches {string.Join(",", held.Value.Pitches)}, root {root}");
        var (notes, _) = await BassUnder(song);
        Console.WriteLine($"{notes} chords notes leaving their root over a bass");
        // 22 at the commit that pinned it
        await Assert.That(notes).IsGreaterThan(0);
    }

    /// <summary>
    ///     That every chords note leaving its root has a bass note sounding under it; the notes leaving it, and those voiced
    ///     rootless keeping it where the kick takes the bass out.
    /// </summary>
    private static async Task<(int Notes, int Kept)> BassUnder(CorpusSong song)
    {
        var (notes, kept) = (0, 0);
        // the bass's own notes as they sound, a line of another part's it plays aside, and a pedal's, held under chords of
        // other roots, which sounds none of theirs
        var bass = song.Song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Bass).SelectMany(x => song.Song.Notes!.GetValueOrDefault(x.Key)?.ToArray() ?? [])
            .Where(x => !Realizer.PlaysAnothersLine(x.Value.State) && x.Value.State.GetStateValue(CompositionStateKinds.Pedal) == 0).ToArray();
        var kickOuts = (ImmutableArray<(double From, double To)>)song.Trace.Single(x => x.Point == TracePoints.KickOuts).Value!;
        foreach (var note in ChordsNotes(song.Song).Where(x => IsPlainChord(x.Value.State) && x.Value.State.GetStateValue(StateKinds.ChordRootless) > 0
                                                              && x.Value.State.GetStateValue(CompositionStateKinds.InnerLine) == 0))
        {
            var root = Realizer.GetChordNotes(note.Value.State).Chord.Root.Mod(12);
            if (note.Value.Pitches.Any(x => x.Mod(12) == root))
            {
                kept += kickOuts.Any(k => note.Position >= k.From - 1e-6 && note.Position < k.To - 1e-6) ? 1 : 0;
                continue;
            }

            // a chord leaving its root to a bass note sounding as it strikes, or struck within an eighth after, as the chords
            // push a change an eighth early
            notes++;
            await Assert.That(bass.Any(x => x.Position <= note.Position + 0.5 + 1e-6 && x.Position + x.Value.Duration > note.Position + 1e-6)).IsTrue()
                .Because($"seed {song.Seed} at {note.Position}: no bass sounding under it");
        }

        return (notes, kept);
    }

    [Test]
    public async Task ARootlessVoicing_IsOfAnUnfixedShapeOfFourNotesOrMore_AndNeverAsTheSongsHaveIt()
    {
        var context = new GenerationContext(0);
        foreach (var shape in ChordShapes.All)
        {
            // a pool of every voicing at the songs' weights and rootless as likely as the rest together
            var (inPool, own) = (0, 0);
            for (var i = 0; i < 200; i++)
            {
                inPool += ChordVoicing.Apply(context, shape, 0.5, x => x.IsRootless ? new ByConvention(1, 1, 1) : x.Weight).IsRootless ? 1 : 0;
                own += ChordVoicing.Apply(context, shape, 0.5, null).IsRootless ? 1 : 0;
            }

            await Assert.That(own).IsEqualTo(0).Because(shape.Name);
            if (!shape.IsVoicingFixed && shape.Targets.Length >= 4)
                await Assert.That(inPool).IsGreaterThan(50).Because(shape.Name);
            else
                await Assert.That(inPool).IsEqualTo(0).Because(shape.Name);
        }
    }

    [Test]
    public async Task TheGenresNamingIt_VoiceTheirChordsRootless_AShareOfTheChordsOfFourNotesOrMore()
    {
        // Jazz's songs as drawn, its chords part's struck chords of four notes or more, the share voiced rootless
        var shares = TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
        {
            var song = TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("jazz"))).Song;
            var shaped = ChordsNotes(song).Select(x => x.Value.State).Where(x => IsPlainChord(x) && x.GetStateValue(StateKinds.ChordVoicingFixed) == 0
                                                                                   && x.GetStateValue(StateKinds.ChordNotePitchOffsets).Length >= 4).ToArray();
            return (Shaped: shaped.Length, Rootless: shaped.Count(x => x.GetStateValue(StateKinds.ChordRootless) > 0), Left: shaped.Count(LeavesRoot));
        });
        var (all, rootless, left) = (shares.Sum(x => x.Shaped), shares.Sum(x => x.Rootless), shares.Sum(x => x.Left));
        var share = rootless / (double)Math.Max(1, all);
        Console.WriteLine($"jazz: {share:P1} of {all} chords of four notes or more voiced rootless, {left / (double)Math.Max(1, all):P1} leaving their root to the bass");
        // a wide bound against the mechanism breaking (32% to 45% at offsets 0, 924000000 and 942000000; what the genres play in RootlessVoicingReportTest)
        await Assert.That(share).IsBetween(0.1, 0.7);
    }
}

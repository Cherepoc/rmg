using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.WebApi;

/// <summary>The song's harmony as it plays (<see cref="SongHarmony" />), marked in its file, which the page shows as it plays.</summary>
public sealed class SongHarmonyTest
{
    /// <summary>The markers of a file's first track, its system track, each its position in ticks and its text, as the page reads them.</summary>
    internal static List<(long Ticks, string Text)> Markers(byte[] file)
    {
        // past the header's 14 bytes and the track's own 8
        var (at, end, ticks) = (22, 22 + (file[18] << 24 | file[19] << 16 | file[20] << 8 | file[21]), 0L);
        long Number()
        {
            long value = 0;
            byte b;
            do value = value << 7 | ((b = file[at++]) & 0x7F);
            while ((b & 0x80) != 0);
            return value;
        }

        var markers = new List<(long, string)>();
        while (at < end)
        {
            ticks += Number();
            var status = file[at++];
            // a meta event, its type, its length and its bytes; a system exclusive message, its length and its bytes
            var type = status == 0xFF ? file[at++] : -1;
            var length = (int)Number();
            if (type == 0x06)
                markers.Add((ticks, System.Text.Encoding.UTF8.GetString(file, at, length)));
            at += length;
        }

        return markers;
    }

    /// <summary>
    ///     Every song names its key and mode and a chord from its start, no chord where no pitched part plays, as a drums'
    ///     intro, and a chord wherever one does, the one its parts strike for it, in order, a change apart from the one
    ///     before, and its file marks each where it is.
    /// </summary>
    [Test]
    public async Task EverySongsHarmony_NamesAKeyAndAChord_InOrder_MarkedInItsFile()
    {
        var named = 0;
        foreach (var song in TestCorpus.Stream(64).Concat(GenrePresets.All.Select(x => TestCorpus.Get(1, new SongOverrides(Genre: GenrePresets.Genre(x))))))
        {
            var harmony = song.Rendered.Harmony;
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            await Assert.That(harmony.Length).IsGreaterThan(0).Because($"seed {song.Seed}");
            // from the start, no chord there where the first pitched note comes after its span, a song that opens on its
            // drums alone
            var first = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack && x.Value.Count > 0).Min(x => x.Value[0].Position);
            await Assert.That(harmony[0].Position).IsEqualTo(0).Because($"seed {song.Seed}");
            await Assert.That(harmony[0].Chord == SongHarmony.NoChord).IsEqualTo(harmony.Length > 1 && first >= harmony[1].Position - 1e-9).Because($"seed {song.Seed}");
            // and every change no chord exactly where no pitched part sounds over its span, a note struck in it or held into it
            var pitched = song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack).SelectMany(x => x.Value).ToArray();
            for (var i = 0; i < harmony.Length; i++)
            {
                var (from, to) = (harmony[i].Position, i + 1 < harmony.Length ? harmony[i + 1].Position : double.MaxValue);
                var sounds = pitched.Any(x => x.Position < to - 1e-9 && x.Position + x.Value.Duration > from + 1e-9);
                await Assert.That(harmony[i].Chord == SongHarmony.NoChord).IsEqualTo(!sounds).Because($"seed {song.Seed} at {from}");
                // and the chord it names the one the parts play for it: the root of a note struck for the change, from a push's
                // eighth before it to the next change named, where one is
                if (harmony[i].Chord == SongHarmony.NoChord)
                    continue;
                var mark = common.GetEffectiveStateMapAt(from).GetStateValue(StateKinds.ChordChange);
                var roots = pitched.Where(x => x.Position >= from - Pushes.Early - 1e-9 && x.Position < to - 1e-9 && x.Value.State.GetStateValue(StateKinds.ChordChange) == mark)
                    .Select(x => ChordNames.KeyNames[Realizer.GetChordNotes(x.Value.State).Chord.Root.Mod(12)]).ToHashSet();
                if (roots.Count == 0)
                    continue;
                named++;
                var root = harmony[i].Chord.Length > 1 && harmony[i].Chord[1] is '♯' or '♭' ? harmony[i].Chord[..2] : harmony[i].Chord[..1];
                await Assert.That(roots).Contains(root).Because($"seed {song.Seed} at {from}: {harmony[i].Chord}, struck for it {string.Join(", ", roots)}");
            }

            foreach (var (before, after) in harmony.Zip(harmony.Skip(1)))
            {
                await Assert.That(after.Position).IsGreaterThan(before.Position).Because($"seed {song.Seed}");
                await Assert.That(after.Key != before.Key || after.Chord != before.Chord).IsTrue().Because($"seed {song.Seed} at {after.Position}");
            }

            foreach (var change in harmony)
            {
                await Assert.That(System.Text.RegularExpressions.Regex.IsMatch(change.Key, "^[A-G][♯♭]? [A-Z][a-z]+( [a-z]+)*$")).IsTrue().Because($"seed {song.Seed}: {change.Key}");
                await Assert.That(System.Text.RegularExpressions.Regex.IsMatch(change.Chord, @"^([A-G][♯♭]?|N\.C\.$)")).IsTrue().Because($"seed {song.Seed}: {change.Chord}");
            }

            using var stream = new MemoryStream();
            song.Rendered.Write(stream, null);
            var markers = Markers(stream.ToArray());
            await Assert.That(markers.Select(x => x.Text)).IsEquivalentTo(harmony.Select(x => $"{x.Key}: {x.Chord}"), CollectionOrdering.Matching).Because($"seed {song.Seed}");
            await Assert.That(markers.Select(x => x.Ticks)).IsEquivalentTo(harmony.Select(x => (long)Math.Round(x.Position * 480)), CollectionOrdering.Matching).Because($"seed {song.Seed}");
        }

        Console.WriteLine($"chords named checked against the notes struck for them: {named}");
        await Assert.That(named).IsGreaterThan(1000);
    }

    /// <summary>
    ///     A change in a section that pushes its changes an eighth early names its own chord, the root of a note of a part
    ///     playing it struck for it, pushed or on time, where it had named the next: a part whose only note in the span was
    ///     its push for the next chord named that chord there.
    /// </summary>
    [Test]
    public async Task AChangeInAPushingSection_NamesItsOwnChord()
    {
        var checkedChanges = 0;
        foreach (var song in TestCorpus.Stream(64))
        {
            var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            var pushes = song.Trace.Where(x => x.Point == TracePoints.Push && x.Value is true).Select(x => x.Section).ToHashSet();
            if (pushes.Count == 0)
                continue;
            var pitched = song.Song.TrackDefinitions.Where(x => x.Value is PitchInstrumentTrack && song.Song.Notes!.ContainsKey(x.Key)).SelectMany(x => song.Song.Notes![x.Key]).ToArray();
            var harmony = song.Rendered.Harmony;
            for (var i = 0; i < harmony.Length; i++)
            {
                var (start, end) = (harmony[i].Position, i + 1 < harmony.Length ? harmony[i + 1].Position : double.MaxValue);
                var span = song.Map.Sections.FirstOrDefault(x => x.Start < start - 1e-9 && start < x.End - 1e-9);
                if (harmony[i].Chord == SongHarmony.NoChord || span is null || !pushes.Contains(span.SectionId))
                    continue;
                // the roots of the notes struck for the change, from an eighth before it to the next change named
                var mark = common.GetEffectiveStateMapAt(start).GetStateValue(StateKinds.ChordChange);
                var roots = pitched.Where(x => x.Position >= start - Pushes.Early - 1e-9 && x.Position < end - 1e-9 && x.Value.State.GetStateValue(StateKinds.ChordChange) == mark)
                    .Select(x => ChordNames.KeyNames[Realizer.GetChordNotes(x.Value.State).Chord.Root.Mod(12)]).ToHashSet();
                if (roots.Count == 0)
                    continue;
                var named = harmony[i].Chord.Length > 1 && harmony[i].Chord[1] is '♯' or '♭' ? harmony[i].Chord[..2] : harmony[i].Chord[..1];
                await Assert.That(roots).Contains(named).Because($"seed {song.Seed} at {start}: {harmony[i].Chord}, struck for it {string.Join(", ", roots)}");
                checkedChanges++;
            }
        }

        Console.WriteLine($"changes in pushing sections checked: {checkedChanges}");
        await Assert.That(checkedChanges).IsGreaterThan(100);
    }
}

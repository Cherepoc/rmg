using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;

namespace Rmg.Tests.DrumKits;

public sealed class DoublingTest
{
    /// <summary>The bars before a line a fill may play in, in beats: the bar before it, a fill a span of that bar at the most.</summary>
    private static double FillBars(Meter meter) => meter.BarDuration;

    /// <summary>
    ///     Whether a position is where a fill or a landing may take a lead's notes: the last bar of a phrase, where a fill may
    ///     take them into its run, as an intro's window ends on a phrase, from an 8th before it, where a push strikes its first
    ///     beat's change, and a phrase's first half-beat, where a call may land with the band, pushed an 8th early now and then.
    /// </summary>
    private static bool InFillOrLanding(Rmg.Core.Songs.SectionSpan span, double position)
    {
        var phrase = span.Meter.PhraseDuration;
        var inPhrase = (position - span.Start) % phrase;
        return inPhrase >= phrase - FillBars(span.Meter) - Pushes.Early - 1e-9 || inPhrase < 0.5;
    }

    /// <summary>Whether a section plays in stop time (<see cref="StopTime" />).</summary>
    private static bool InStopTime(CorpusSong song, int section) => song.Trace.Any(x => x.Point == TracePoints.StopTime && x.Section == section && ((System.Collections.Immutable.ImmutableArray<double>)x.Value!).Length > 0);

    [Test]
    public async Task ADrumThatDoublesOrAccentsALead_PlaysOnlyBeatsTheLeadPlays_AnAccentFewerOfThem()
    {
        var checkedNotes = 0;
        int accentNotes = 0, accentedLeadNotes = 0;
        foreach (var song in TestCorpus.Stream(128))
        foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.Doubles))
        foreach (var (track, doubling) in ((ImmutableDictionary<int, Doubling>)entry.Value!).Where(x => x.Value.Binding != DrumBinding.Figure))
        // but a section in stop time, whose drums keeping time play on through the stops where the lead is left out, and an
        // appearance of a drum solo, whose strokes are the drummer's own
        foreach (var span in song.Map.Sections.Where((x, i) => x.SectionId == entry.Section && !InStopTime(song, x.SectionId)
                                                               && !song.Trace.Any(t => t.Point == TracePoints.DrumSolo && ((DrumSolo)t.Value!).Index == i)))
        {
            // the groove's notes, but where a fill or a landing may take the lead's; a drum the song never plays has none
            double[] Groove(int t) => [..song.Song.Notes!.GetValueOrDefault(t, EventTimeline.Create<Rmg.Core.Songs.RealizedNote>(0))
                .Where(x => x.Position >= span.Start && x.Position < span.End && !InFillOrLanding(span, x.Position))
                .Select(x => Math.Round(x.Position, 6))];
            var lead = Groove(doubling.Lead).ToHashSet();
            var doubler = Groove(track);
            checkedNotes += doubler.Length;
            if (doubling.Binding == DrumBinding.Accent)
            {
                accentNotes += doubler.Length;
                accentedLeadNotes += lead.Count;
            }

            await Assert.That(doubler.All(lead.Contains)).IsTrue()
                .Because($"seed {song.Seed}, section {entry.Section} at {span.Start}, {DrumGroups.GetDrum(track).Name} on {DrumGroups.GetDrum(doubling.Lead).Name}: {string.Join(", ", doubler.Where(x => !lead.Contains(x)).Take(5))}");
        }

        await Assert.That(checkedNotes).IsGreaterThan(0);
        // an accent plays about a share of the lead's beats up to its rank, fewer than all of the lead's notes
        await Assert.That(accentNotes).IsGreaterThan(0);
        await Assert.That((double)accentNotes).IsLessThan(accentedLeadNotes * DrumKitGenerator.AccentShare);
    }

    [Test]
    public async Task ADrumThatAccentsALead_PlaysWhereTheLeadPlaysItsStrongBeats_HoweverPlainTheSection()
    {
        var accents = 0;
        foreach (var song in TestCorpus.Stream(128))
        foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.Doubles))
        foreach (var (track, doubling) in ((ImmutableDictionary<int, Doubling>)entry.Value!).Where(x => x.Value.Binding == DrumBinding.Accent))
        // nor an appearance of a drum solo, whose strokes are the drummer's own
        foreach (var span in song.Map.Sections.Where((x, i) => x.SectionId == entry.Section && !InStopTime(song, x.SectionId)
                                                               && !song.Trace.Any(t => t.Point == TracePoints.DrumSolo && ((DrumSolo)t.Value!).Index == i)))
        {
            var notes = song.Song.Notes!;
            // the bars the drum sits out, by their letter in the section's scheme (DrumPresence)
            var resting = song.Trace.Where(x => x.Point == TracePoints.DrumPresence && x.Section == entry.Section).Select(x => ((BarDrums)x.Value!).Resting).FirstOrDefault() ?? [];
            var letters = ((PhraseScheme)song.Trace.First(x => x.Point == TracePoints.PhraseScheme && x.Section == entry.Section).Value!).Letters;
            // the lead's strong beats in its groove, not where a fill or a landing may take them, in every phrase as the first
            // test has it, nor in a bar the drum sits out
            bool InGroove(double position)
            {
                var inPattern = (position - span.Start) % span.Meter.PatternDuration;
                var letter = letters[(int)Math.Floor(inPattern / span.Meter.BarDuration + 1e-9) % letters.Length];
                return !InFillOrLanding(span, position) && !resting.Contains((track, letter));
            }
            var strong = notes.GetValueOrDefault(doubling.Lead, EventTimeline.Create<Rmg.Core.Songs.RealizedNote>(0))
                .Any(x => x.Position >= span.Start && x.Position < span.End && InGroove(x.Position) && x.Value.State.GetStateValue(CompositionStateKinds.BeatRank) <= doubling.MaxRank);
            if (!strong)
                continue;

            accents++;
            // a bar that plays over and over in a plain section, its draw picking none of the lead's beats, still has the last
            await Assert.That(notes.GetValueOrDefault(track, EventTimeline.Create<Rmg.Core.Songs.RealizedNote>(0)).Any(x => x.Position >= span.Start && x.Position < span.End))
                .IsTrue().Because($"seed {song.Seed}, section {entry.Section} at {span.Start}, {DrumGroups.GetDrum(track).Name} on {DrumGroups.GetDrum(doubling.Lead).Name}");
        }

        await Assert.That(accents).IsGreaterThan(0);
    }

    [Test]
    public async Task ADrumOnItsLeadsFeel_PlaysItsTuplet_EveryBar_TheBoundAlways_MostColouringOnes()
    {
        int bars = 0, colours = 0, following = 0;
        foreach (var song in TestCorpus.Stream(128))
        {
            var patterns = song.Trace.Where(x => x.Point == TracePoints.BarPattern)
                .GroupBy(x => (x.Section, x.Track, x.Bar))
                .ToDictionary(x => x.Key, x => ResolvedRhythm.Of(x.First().StateMap));
            foreach (var entry in song.Trace.Where(x => x.Point == TracePoints.FeelLeads))
            {
                var feelLeads = (ImmutableDictionary<int, int>)entry.Value!;
                var kit = (SectionKit)song.Trace.Single(x => x.Point == TracePoints.Kit && x.Section == entry.Section).Value!;
                foreach (var drum in kit.Doubles.Keys)
                    await Assert.That(feelLeads[DrumGroups.GetTrackNumber(drum)]).IsEqualTo(DrumGroups.GetTrackNumber(kit.Doubles[drum]));
                var colouring = kit.Drums.Where(x => !kit.Leads.ContainsValue(x) && !kit.Doubles.ContainsKey(x) && kit.Leads.ContainsKey(x.MainRole)).ToArray();
                colours += colouring.Length;
                following += colouring.Count(x => feelLeads.ContainsKey(DrumGroups.GetTrackNumber(x)));

                foreach (var (track, lead) in feelLeads)
                for (var bar = 0; bar < song.MeterOf(entry.Section).PhraseBars; bar++)
                {
                    bars++;
                    await Assert.That(patterns[(entry.Section, track, bar)].Feel).IsEqualTo(patterns[(entry.Section, lead, bar)].Feel);
                }
            }
        }

        await Assert.That(bars).IsGreaterThan(0);
        // following the lead is the conventional choice, which the wildest sections never take (measured: 82% to 83% at offsets 0 and a million)
        Console.WriteLine($"{following} of {colours} colouring drums on their lead's feel ({following / (double)colours:P0})");
        await Assert.That(following / (double)colours).IsBetween(0.55, 0.95);
    }
}

using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;

namespace Rmg.Tests.Listening;

/// <summary>The listening measure (<see cref="HeardDifference" />), which chooses the listening questions' songs and where to listen.</summary>
public sealed class HeardDifferenceTest
{
    // the song with a part's tracks taken out, its notes all gone, and the rest of it as it was, its effects among it
    private static RenderedSong Without(RenderedSong song, TrackRole role) =>
        new(song.Duration, song.Meters, song.TempoTimeline, song.FadeTimeline, [..song.Tracks.Where(x => x.Role != role)])
        {
            Room = song.Room, Insertion = song.Insertion, Echo = song.Echo, EchoOnce = song.EchoOnce, Harmony = song.Harmony
        };

    // a song of eight beats, a note on each, every note moved by the beats given, as a swing or a pocket moves it
    private static RenderedSong Moved(double by) =>
        new(8, [(0, Rmg.Core.Composition.Meter.FourFour)], Rmg.Core.Events.StateKinds.Tempo.CreateDefaultTimeline(0), Rmg.Core.Events.StateKinds.Fade.CreateDefaultTimeline(0),
        [
            new RenderedTrack(false, TrackRole.Melody, 0,
                Rmg.Core.Events.EventTimeline.Create(8, Enumerable.Range(0, 8).Select(x => new RenderedNote(60, 0.8, 0.5, by).ToTimelineItem(x))), 0)
        ]);

    // a song of eight beats, a quarter of a second each, the melody and the bass striking every beat, the melody's track
    // changed as given and the song as given, the same notes either way
    private static RenderedSong Played(Func<RenderedTrack, RenderedTrack>? melody = null, StateTimeline<double>? fade = null, Rmg.Core.Composition.Insertion? insertion = null)
    {
        RenderedTrack Part(TrackRole role, int pitch) =>
            new(false, role, 0, EventTimeline.Create(8, Enumerable.Range(0, 8).Select(x => new RenderedNote(pitch, 0.8, 1, 0).ToTimelineItem(x))), 0);
        return new RenderedSong(8, [(0, Rmg.Core.Composition.Meter.FourFour)], StateKinds.Tempo.CreateDefaultTimeline(0), fade ?? StateKinds.Fade.CreateDefaultTimeline(0),
            [(melody ?? (x => x))(Part(TrackRole.Melody, 72)), Part(TrackRole.Bass, 36)]) { Insertion = insertion };
    }

    /// <summary>
    ///     A melody's bend, a glide shorter than a moment between two of its starts, differs by its effects, the melody's alone,
    ///     from the second it bends.
    /// </summary>
    [Test]
    public async Task AShortGlide_DiffersByTheBendingPartsEffects_FromWhereItBends()
    {
        // at the base tempo a beat is half a second: a bend from beat 2.3 to 2.5, a tenth of a second, both within the
        // moment from 1.0 s to 1.25 s
        var bent = Played(x => new RenderedTrack(false, x.Role, x.PitchInstrumentCode, x.NoteTimeline, 0) { PitchBends = [(2.3, 12000), (2.5, 8192)] });
        var heard = new HeardDifference(bent, Played());

        var parts = heard.Parts(0, bent.Seconds);
        await Assert.That(parts.Keys.ToArray()).IsEquivalentTo(new[] { parts.Keys.Single(x => x.StartsWith("Melody")) });
        await Assert.That(heard.Between(0, bent.Seconds)).IsGreaterThan(0);
        await Assert.That(heard.FirstDifference(0, bent.Seconds)!.Value).IsEqualTo(bent.SecondsAt(2.3)).Within(1e-6);
        // and none outside it
        await Assert.That(heard.Between(1.25, bent.Seconds)).IsEqualTo(0);
    }

    /// <summary>A part's expression and the song's fade, as the file plays them, the fade every part's: each differs from where it sets in.</summary>
    [Test]
    public async Task AnExpression_AndAFade_DifferFromWhereTheySetIn()
    {
        var swelled = Played(x => new RenderedTrack(false, x.Role, x.PitchInstrumentCode, x.NoteTimeline, 0) { Expression = [(4, 0.5)] });
        var heard = new HeardDifference(swelled, Played());
        var parts = heard.Parts(0, swelled.Seconds);
        await Assert.That(parts.Keys.ToArray()).IsEquivalentTo(new[] { parts.Keys.Single(x => x.StartsWith("Melody")) });
        await Assert.That(heard.Between(0, swelled.Seconds)).IsGreaterThan(0);
        await Assert.That(heard.FirstDifference(0, swelled.Seconds)!.Value).IsEqualTo(swelled.SecondsAt(4)).Within(1e-6);

        var faded = Played(fade: StateTimeline.Create(8, StateKinds.Fade, [1.0.ToTimelineItem(0.0), 0.5.ToTimelineItem(6.0)]));
        heard = new HeardDifference(faded, Played());
        await Assert.That(heard.Parts(0, faded.Seconds).Keys.Count(x => x.StartsWith("Melody") || x.StartsWith("Bass"))).IsEqualTo(2);
        await Assert.That(heard.FirstDifference(0, faded.Seconds)!.Value).IsEqualTo(faded.SecondsAt(6)).Within(1e-6);
    }

    /// <summary>
    ///     A stretch starting inside a moment, off its boundary, is compared from its own start: an expression already set in
    ///     differs there, and a glide between its start and the moment's end is heard.
    /// </summary>
    [Test]
    public async Task AStretchStartingInsideAMoment_DiffersFromItsOwnStart()
    {
        // at the base tempo a beat is half a second: an expression from beat 4.1, 2.05 s, and a glide from beat 4.25 to 4.35,
        // 2.125 s to 2.175 s, both inside the moment from 2.0 s to 2.25 s, the stretch from 2.1 s
        var swelled = Played(x => new RenderedTrack(false, x.Role, x.PitchInstrumentCode, x.NoteTimeline, 0) { Expression = [(4.1, 0.5)] });
        var swell = new HeardDifference(swelled, Played());
        await Assert.That(swell.FirstDifference(2.1, swelled.Seconds)!.Value).IsEqualTo(2.1).Within(1e-6);

        var bent = Played(x => new RenderedTrack(false, x.Role, x.PitchInstrumentCode, x.NoteTimeline, 0) { PitchBends = [(4.25, 12000), (4.35, 8192)] });
        var glide = new HeardDifference(bent, Played());
        await Assert.That(glide.FirstDifference(2.1, bent.Seconds)!.Value).IsEqualTo(bent.SecondsAt(4.25)).Within(1e-6);
        await Assert.That(glide.Between(2.1, 2.25)).IsGreaterThan(0);
    }

    /// <summary>An insertion effect is heard on every note of its part, from the song's start.</summary>
    [Test]
    public async Task AnInsertion_DiffersOnItsPart_Throughout()
    {
        var wah = Played(insertion: new Rmg.Core.Composition.Insertion(Rmg.Core.Composition.InsertionKind.Wah, TrackRole.Melody));
        var heard = new HeardDifference(wah, Played());
        var parts = heard.Parts(0, wah.Seconds);
        await Assert.That(parts.Keys.All(x => x.StartsWith("Melody"))).IsTrue();
        // the melody's every moment, half of the two parts'
        await Assert.That(heard.Between(0, wah.Seconds)).IsEqualTo(0.5).Within(1e-9);
        await Assert.That(heard.FirstDifference(0, wah.Seconds)).IsEqualTo(0);
    }

    /// <summary>A note moved too little to be heard as moved is the same note; one moved as far as a heard swing moves it is not.</summary>
    [Test]
    public async Task ANoteMovedLessThanIsHeard_IsTheSameNote()
    {
        // at the base tempo a beat is half a second: 0.03 beats 15 ms, 0.2 beats 100 ms
        await Assert.That(new HeardDifference(Moved(0), Moved(0.03)).Between(0, 4)).IsEqualTo(0);
        await Assert.That(new HeardDifference(Moved(0), Moved(0.2)).Between(0, 4)).IsGreaterThan(0.9);
    }

    [Test]
    public async Task ASong_DiffersFromItselfNowhere()
    {
        var song = TestCorpus.Get(3).Rendered;
        var heard = new HeardDifference(song, song);

        await Assert.That(heard.Between(0, song.Seconds)).IsEqualTo(0);
        await Assert.That(heard.FirstDifference(0, song.Seconds)).IsNull();
    }

    /// <summary>
    ///     A part taken out differs by its notes alone, all its part's, from where it first plays, the parts' shares adding up
    ///     to the whole.
    /// </summary>
    [Test]
    public async Task APartTakenOut_DiffersByItsNotes_FromItsFirst()
    {
        var song = TestCorpus.Get(3).Rendered;
        var bass = song.Tracks.Where(x => x.Role == TrackRole.Bass).SelectMany(x => x.NoteTimeline).ToArray();
        await Assert.That(bass).IsNotEmpty();
        var heard = new HeardDifference(song, Without(song, TrackRole.Bass));

        var parts = heard.Parts(0, song.Seconds);
        await Assert.That(parts.Keys.All(x => x.StartsWith("Bass"))).IsTrue();
        await Assert.That(parts.Values.Sum()).IsEqualTo(heard.Between(0, song.Seconds)).Within(1e-9);
        await Assert.That(heard.Between(0, song.Seconds)).IsGreaterThan(0).And.IsLessThan(1);
        await Assert.That(heard.FirstDifference(0, song.Seconds)!.Value).IsEqualTo(bass.Min(x => song.SecondsAt(Math.Max(0, x.Position + x.Value.Shift)))).Within(0.01);
    }
}

using System.Collections.Immutable;
using Rmg.Core.Composition;

namespace Rmg.Core.Songs;

/// <summary>What a generated song drew, or was given in place of drawing (<see cref="SongOverrides" />).</summary>
/// <param name="Unconventionality">How far it strays from convention, as a whole and by every facet.</param>
/// <param name="Parts">The parts it has (<see cref="SongParts" />), which its sections play or rest.</param>
/// <param name="DrumSetup">The drums it plays.</param>
/// <param name="DrumPieces">Its drum pieces, by their names (<see cref="Composition.DrumPieces" />).</param>
/// <param name="Scale">The scale it starts in.</param>
/// <param name="Swing">How it swings.</param>
/// <param name="Kit">The drum kit's sound, as the General MIDI program of the drums' channel (<see cref="GeneralMidi.KitName" />).</param>
/// <param name="Room">The room its reverb is, as the Roland GS reverb macro that sets it, none for the player's own (<see cref="GenreChoices.Room" />).</param>
/// <param name="Insertion">The effect it plays one part through, and the part, none for none (<see cref="GenreChoices.Insertion" />).</param>
/// <param name="Appearances">What every section the song plays does, in its order, as its map has them: its role and the parts that solo it, none for most.</param>
/// <param name="Mood">How dark and how intense it is (<see cref="Composition.Mood" />).</param>
/// <param name="Tempo">The tempo it drew, or was given, before a section's own, a rubato's push or an ending's ritardando.</param>
/// <param name="Chose">What it drew for every value it can be given, the given ones' draws too.</param>
public sealed record SongDraws(Unconventionality Unconventionality, ImmutableHashSet<TrackRole> Parts, DrumSetup DrumSetup, ImmutableArray<string> DrumPieces, Scale Scale, Swing Swing, int Kit,
    int? Room, Insertion? Insertion, ImmutableArray<(SectionRole Role, ImmutableArray<TrackRole> Soloists)> Appearances, Mood Mood, double Tempo, SongChoices Chose)
{
    /// <summary>How much it swings, as a part of a triplet's swing: 0 straight, 1 the second of a pair a third late.</summary>
    public double SwingAmount => Swing.Amount;
}

/// <summary>
///     What a song drew for every value it can be given, whether it was given or not, so that a value given can say what the
///     song chose: each drawn from its own sequence, where it is given too, so that drawing it moves no other draw. Each is
///     drawn by the values it is drawn by as the song has them, those given included: its facets around its unconventionality,
///     its mood, scale, meter, tempo and key at its facets and its mood, and its swing at its tempo and its meters, so that
///     each is what the song would have played with that value alone not given. Its drum pieces and its length are not here,
///     as the song draws its drums with the pieces given and its length follows its form.
/// </summary>
/// <param name="Base">Its unconventionality as a whole.</param>
/// <param name="Facets">Every facet's unconventionality.</param>
/// <param name="Parts">The parts it would have played (<see cref="SongParts" />).</param>
/// <param name="Mood">How dark and how intense it would have been.</param>
/// <param name="Scale">The scale it would have started in.</param>
/// <param name="Meter">The meter it would have played in.</param>
/// <param name="Tempo">Its tempo, before a section's own, a rubato's push or an ending's ritardando.</param>
/// <param name="Key">Its key, as semitones above C.</param>
/// <param name="Swing">How much it would have swung (<see cref="Composition.Swing.Amount" />).</param>
public sealed record SongChoices(double Base, ImmutableDictionary<Facet, double> Facets, ImmutableHashSet<TrackRole> Parts, Mood Mood, Scale Scale, Meter Meter, double Tempo, int Key, double Swing);

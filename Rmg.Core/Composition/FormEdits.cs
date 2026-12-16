using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A form edit drawn, as the editor's user might make one, for the songs the tests and the edited songs' fingerprint
///     make edited (<see cref="GivenForm" />): one appearance dropped, moved, or played again after itself; and a take of
///     one appearance of a section that plays more than once, its section's or a part's, so that an edited song plays a
///     variant of a section (<see cref="Take.Appearance" />); and a take of another kind, a section's chords or who plays,
///     a part's across the song or the drums' fill into a section (<see cref="DrawOtherTake" />).
/// </summary>
public static class FormEdits
{
    /// <summary>The stream a song's form edit is drawn from, by its seed, apart from every stream of the song's.</summary>
    private const long EditStream = 0x45646974;

    /// <summary>
    ///     A song's overrides with a form edit drawn on the form its trace records, from its seed, its plays' lean kept, and a
    ///     take of one appearance drawn after it (<see cref="DrawTake" />) and a take of another kind after that
    ///     (<see cref="DrawOtherTake" />), as the editor asks for them; the song made with them is the song edited.
    /// </summary>
    public static SongOverrides Edit(ulong seed, SongOverrides overrides, IReadOnlyList<StateTraceEntry> trace)
    {
        var form = (SongStructure)trace.First(x => x.Point == TracePoints.SongForm).Value!;
        var (lean, _) = ((double, bool))trace.First(x => x.Point == TracePoints.PlaysLean).Value!;
        var context = new GenerationContext(Seeds.Derive(seed, EditStream));
        var given = Draw(context, form);
        var take = DrawTake(context, form);
        var other = DrawOtherTake(context, form, take);
        // the other left out where the song is given a take at its address already
        var taken = overrides.Takes ?? [];
        var others = taken.Any(x => (x.Section, x.Part, x.Letter, x.Concern, x.Fill, x.Appearance) == (other.Section, other.Part, other.Letter, other.Concern, other.Fill, other.Appearance))
            ? []
            : new[] { other };
        return overrides with { Form = given, PlaysLean = lean, Takes = [..taken, ..(take is null ? (Take[])[] : [take]), ..others] };
    }

    /// <summary>The parts a take of one appearance is drawn of, none for its section's every draw.</summary>
    private static readonly TrackRole?[] TakenParts = [null, TrackRole.Melody, TrackRole.Bass, TrackRole.Drum, TrackRole.Chords];

    /// <summary>
    ///     A take of one appearance of a section the drawn form plays more than once, its section's or a part's, the
    ///     appearance one of the section's in the drawn form, which the form edit may drop, the take then not applied; none
    ///     where no section plays twice.
    /// </summary>
    public static Take? DrawTake(IGenerationContext context, SongStructure form)
    {
        int[] repeated = [..form.SectionIds.Distinct().Where(id => form.SectionIds.Count(x => x == id) > 1)];
        if (repeated.Length == 0)
            return null;
        var id = repeated[context.GenerateInt(0, repeated.Length)];
        var ordinal = context.GenerateInt(0, form.SectionIds.Count(x => x == id));
        var part = TakenParts[context.GenerateInt(0, TakenParts.Length)];
        return new Take(form.KeyOf(id), part, 1, null) { Appearance = new Appearance(ordinal, 0) };
    }

    /// <summary>The parts a take across the song is drawn of.</summary>
    private static readonly TrackRole[] AcrossParts = [TrackRole.Melody, TrackRole.Bass, TrackRole.Drum, TrackRole.Chords];

    /// <summary>
    ///     A take of a kind beside a section's and a part's, each as likely, of a section the drawn form plays: its chords
    ///     (<see cref="TakeConcern.Chords" />), or, where the take of one appearance is its section's, its chords kept under
    ///     it, a chords take 0 of the same appearance; who plays in it (<see cref="TakeConcern.Plays" />); a
    ///     part's across the song; or the drums' fill into it (<see cref="Take.Fill" />), each not applied where the song
    ///     has nothing for it to draw again.
    /// </summary>
    /// <param name="appearance">The take of one appearance drawn before it, none where none was.</param>
    public static Take DrawOtherTake(IGenerationContext context, SongStructure form, Take? appearance)
    {
        int[] ids = [..form.SectionIds.Distinct()];
        var section = form.KeyOf(ids[context.GenerateInt(0, ids.Length)]);
        return context.GenerateInt(0, 4) switch
        {
            0 when appearance is { Part: null } => new Take(appearance.Section, null, 0, null) { Appearance = appearance.Appearance, Concern = TakeConcern.Chords },
            0 => new Take(section, null, 1, null) { Concern = TakeConcern.Chords },
            1 => new Take(section, null, 1, null) { Concern = TakeConcern.Plays },
            2 => new Take(null, AcrossParts[context.GenerateInt(0, AcrossParts.Length)], 1, null),
            _ => new Take(section, TrackRole.Drum, 1, null) { Fill = true }
        };
    }

    /// <summary>The form drawn with one edit of its order, from the sequence given; a form of one appearance played again.</summary>
    public static GivenForm Draw(IGenerationContext context, SongStructure form)
    {
        var count = form.SectionIds.Length;
        List<FormPlace> order = [..Enumerable.Range(0, count).Select(x => new FormPlace(x, 0))];
        var edited = context.GenerateInt(0, count);
        var kind = count > 1 ? context.GenerateInt(0, 3) : 2;
        switch (kind)
        {
            case 0:
                order.RemoveAt(edited);
                break;
            case 1:
                var moved = order[edited];
                order.RemoveAt(edited);
                order.Insert(context.GenerateInt(0, count), moved);
                break;
            default:
                order.Insert(edited + 1, new FormPlace(edited, 1));
                break;
        }

        return new GivenForm(form, [..order]);
    }
}

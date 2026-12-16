using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A form edit drawn, as the editor's user might make one, for the songs the tests and the edited songs' fingerprint
///     make edited (<see cref="GivenForm" />): one appearance dropped, moved, or played again after itself; and a take of
///     one appearance of a section that plays more than once, its section's or a part's, so that an edited song plays a
///     variant of a section (<see cref="Take.Appearance" />).
/// </summary>
public static class FormEdits
{
    /// <summary>The stream a song's form edit is drawn from, by its seed, apart from every stream of the song's.</summary>
    private const long EditStream = 0x45646974;

    /// <summary>
    ///     A song's overrides with a form edit drawn on the form its trace records, from its seed, its plays' lean kept, and a
    ///     take of one appearance drawn after it (<see cref="DrawTake" />), as the editor asks for them; the song made with
    ///     them is the song edited.
    /// </summary>
    public static SongOverrides Edit(ulong seed, SongOverrides overrides, IReadOnlyList<StateTraceEntry> trace)
    {
        var form = (SongStructure)trace.First(x => x.Point == TracePoints.SongForm).Value!;
        var (lean, _) = ((double, bool))trace.First(x => x.Point == TracePoints.PlaysLean).Value!;
        var context = new GenerationContext(Seeds.Derive(seed, EditStream));
        var given = Draw(context, form);
        return overrides with { Form = given, PlaysLean = lean, Takes = DrawTake(context, form) is { } take ? [..overrides.Takes ?? [], take] : overrides.Takes };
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

using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;

namespace Rmg.Core.Composition;

/// <summary>
///     A form edit drawn, as the editor's user might make one, for the songs the tests and the edited songs' fingerprint
///     make edited (<see cref="GivenForm" />): one appearance dropped, moved, or played again after itself.
/// </summary>
public static class FormEdits
{
    /// <summary>The stream a song's form edit is drawn from, by its seed, apart from every stream of the song's.</summary>
    private const long EditStream = 0x45646974;

    /// <summary>
    ///     A song's overrides with a form edit drawn on the form its trace records, from its seed, its plays' lean kept, as
    ///     the editor asks for it; the song made with them is the song edited.
    /// </summary>
    public static SongOverrides Edit(ulong seed, SongOverrides overrides, IReadOnlyList<StateTraceEntry> trace)
    {
        var form = (SongStructure)trace.First(x => x.Point == TracePoints.SongForm).Value!;
        var (lean, _) = ((double, bool))trace.First(x => x.Point == TracePoints.PlaysLean).Value!;
        return overrides with { Form = Draw(new GenerationContext(Seeds.Derive(seed, EditStream)), form), PlaysLean = lean };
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

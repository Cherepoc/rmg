using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Tests.Genres;

/// <summary>
///     The louder forms' programs (<see cref="SectionForm" />) against what a section's sound moved by its energy picks
///     (<see cref="InstrumentsOverTime.Plan" />): for every preset naming a form, each part's sound the form turns, the
///     programs the form plays it on, and those the rule's leaned pick gives, within the player's sounds of the part's pool
///     and the energy's way, with their shares at a pull of 0.3 either way.
/// </summary>
public sealed class LouderFormsByRuleReportTest
{
    private static readonly TrackRole[] GuitarParts = [TrackRole.Chords, TrackRole.Rhythm, TrackRole.Riff];
    private static readonly TrackRole[] LeadParts = [TrackRole.Melody, TrackRole.CounterMelody];

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var preset in GenrePresets.All.Where(x => x.Choices.ContainsKey(GenreChoices.LouderForms.Name)))
        {
            var genre = GenrePresets.Genre(preset);
            bool Names(string option) => genre.Chance(GenreChoices.LouderForms, option) is { } chance && (chance.Plain > 0 || chance.Tuned > 0 || chance.Wild > 0);
            var forms = new List<(string Form, TrackRole[] Parts, Func<int, bool> Turns, int[] Programs, int Sign)>();
            if (Names("guitars"))
                forms.Add(("heavy", GuitarParts, x => x is 26 or 27 or 28, [..SectionForm.HeavyPrograms], 1));
            if (Names("strings"))
                forms.Add(("bowed", [TrackRole.Pad, TrackRole.Chords], x => x is 48 or 49, [SectionForm.TremoloStrings], 1));
            if (Names("quieter"))
                forms.Add(("calm", GuitarParts, x => InstrumentTraits.Has(x, InstrumentTrait.Driven), [..SectionForm.CalmPrograms], -1));
            if (Names("quieter") && Names("leads"))
                forms.Add(("calm lead", LeadParts, x => InstrumentTraits.Has(x, InstrumentTrait.Driven), [..SectionForm.CalmPrograms], -1));
            foreach (var (form, parts, turns, programs, sign) in forms)
            foreach (var part in parts)
            {
                if (InstrumentsOverTime.RoleOf(part) is not { } role)
                    continue;
                var pool = InstrumentsOverTime.PoolOf(part, 0.5, genre);
                var weight = pool ?? role.Own(0.5);
                foreach (var own in role.Of(pool).Where(x => weight(x) > 0 && turns(x.Program)))
                {
                    var family = InstrumentsOverTime.FamilyOf(own.Program);
                    var tilt = Tilt.Of(SectionEnergy.HighOdds, 0.3 * sign);
                    double Lean(RoleInstrument x) => InstrumentTraits.LoudnessOf(x.Program) - InstrumentTraits.LoudnessOf(own.Program);
                    var picks = role.Of(pool).Where(x => x.Program != own.Program && family.Contains(x.Program) && weight(x) > 0 && Lean(x) * sign > 0)
                        .Select(x => (x.Program, Weight: tilt.Weigh(weight(x), Lean(x)))).ToArray();
                    var sum = picks.Sum(x => x.Weight);
                    var same = picks.Select(x => x.Program).ToHashSet().SetEquals(programs);
                    Console.WriteLine($"{preset.Id} {form} {part} {own.Program}: the form {string.Join(" ", programs)}, the rule {(picks.Length == 0 ? "none" : string.Join(" ", picks.Select(x => $"{x.Program} {x.Weight / sum:P0}")))}{(same ? ", the same" : "")}");
                }
            }
        }

        await Task.CompletedTask;
    }
}

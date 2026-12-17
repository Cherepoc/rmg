using System.Collections.Immutable;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>How an appearance of a section brings its parts in over its phrases.</summary>
public enum TextureKind
{
    /// <summary>Every part that plays plays throughout, as the section starts.</summary>
    Steady,

    /// <summary>The pitched parts come in phrase by phrase, their share of them more every phrase, all of them playing by the last.</summary>
    Build,

    /// <summary>The pitched parts drop out phrase by phrase, the fewer every phrase, a share of them left in the last.</summary>
    Thin,

    /// <summary>
    ///     One part plays the appearance's first phrase alone, the drums or a pitched part, or a genre's riddim, the drums and
    ///     the bass together, the band coming in after it, or the whole appearance where it plays one.
    /// </summary>
    Alone
}

/// <summary>Why an appearance plays another texture than the one drawn or set (<see cref="Texture.Draw" />), the last rule that changed it.</summary>
public enum TextureRule
{
    /// <summary>It plays the one drawn or set.</summary>
    None,

    /// <summary>A pre-chorus, which builds into the chorus, never thinning nor playing one part alone.</summary>
    PreChorus,

    /// <summary>A breakdown chorus, built up from the voice.</summary>
    BreakdownChorus,

    /// <summary>One phrase, too few to bring its parts in one by one.</summary>
    Phrases,

    /// <summary>Too few of its parts playing to bring them in one by one.</summary>
    Parts,

    /// <summary>None of its parts able to play alone.</summary>
    NoneAlone,

    /// <summary>The song's opening or its stripped ending, which plays every part through.</summary>
    KeepsTexture,

    /// <summary>A breakdown, which plays every part through.</summary>
    Breakdown,

    /// <summary>A solo, which plays through.</summary>
    Solo
}

/// <summary>
///     The texture of an appearance of a section: which of the parts that play play in each play of its pattern,
///     a phrase or several, so that a section can build up as an intro does, thin out, or play one instrument alone, or a genre's riddim; by the form
///     facet: the plainest songs play every part through each section, their textures changing only where a section
///     does, the wildest take every texture as likely; those of fewer parts leaned to the quieter sections, as a band
///     thins out in a verse rather than in a chorus. The drums play through a phrase or rest the whole appearance, but
///     where a section builds or opens on one part alone, which brings them in at a phrase with a fill, as a band builds; and they play
///     alone, or first in a build, only where they keep time, never where they only mark the form.
/// </summary>
internal static class Texture
{
    /// <summary>
    ///     How likely each texture is, at the plain end, the middle and the wild end, and how it leans by the section's
    ///     energy: those of fewer parts against it, a build's first phrases among them, as a louder section arrives whole and
    ///     an intro or a breakdown builds.
    /// </summary>
    public static ImmutableArray<(TextureKind Kind, ByConvention Weight, double EnergyLean)> Kinds { get; } =
    [
        (TextureKind.Steady, new ByConvention(1, 0.82, 1), 0),
        (TextureKind.Build, new ByConvention(0, 0.1, 1), -1),
        (TextureKind.Thin, new ByConvention(0, 0.04, 1), -1),
        (TextureKind.Alone, new ByConvention(0, 0.04, 1), -1)
    ];

    /// <summary>
    ///     The parts that may play a section alone (<see cref="GenreChoices.Alone" />): each part on its own, as likely each in
    ///     the songs, and the riddim, the drums and the bass together, as a dub mix strips its riddim or a disco or funk band
    ///     breaks down to them, a genre's alone, which the songs never play.
    /// </summary>
    public static ImmutableArray<PartsAlone> Alones { get; } =
    [
        ..new[] { TrackRole.Melody, TrackRole.Chords, TrackRole.Bass, TrackRole.Pad, TrackRole.CounterMelody, TrackRole.Drum, TrackRole.Riff, TrackRole.Rhythm }.Order()
            .Select(x => new PartsAlone(GenreChoices.Name(x.ToString()), TrackRoles.LabelOf(x), [x], new ByConvention(1, 1, 1))),
        new PartsAlone("riddim", "The drums and the bass", [TrackRole.Drum, TrackRole.Bass], new ByConvention(0, 0, 0))
    ];

    /// <summary>A texture as a genre's page shows it.</summary>
    public static string LabelOf(TextureKind kind) => kind switch
    {
        TextureKind.Steady => "Every part through",
        TextureKind.Build => "Parts coming in",
        TextureKind.Thin => "Parts dropping out",
        _ => "One part alone"
    };

    /// <summary>
    ///     An appearance's texture: the parts it leaves out throughout, over those it rests already, those it leaves out in
    ///     each phrase, and where it plays parts alone, those; a texture that needs more phrases or parts than the appearance
    ///     has plays steady; and the rule that played another texture than the one drawn or given, if any.
    /// </summary>
    /// <param name="form">The form facet of the section's unconventionality.</param>
    /// <param name="phrases">How many phrases the appearance plays, its pattern's every play's.</param>
    /// <param name="playing">The parts the appearance plays, of those the song has.</param>
    /// <param name="all">
    ///     The parts that may play in the appearance, those playing and the section's lines, which a build, a thinning and a
    ///     part alone leave out where they do not play, so that a part it never brings in, a line whose first pattern rests
    ///     and whose later appearance improvises notes, stays out rather than playing over a part alone.
    /// </param>
    /// <param name="genre">The genre whose pool of textures it is drawn among, where it names one.</param>
    /// <param name="energy">The appearance's energy, which the textures of fewer parts lean against.</param>
    /// <param name="drumsMark">Whether the song's drums only mark its form, which leaves them no part to play alone.</param>
    /// <param name="role">The section's role: a pre-chorus, which builds into the chorus, never thins nor plays one part alone.</param>
    /// <param name="given">
    ///     The texture the editor sets the appearance in place of the one drawn, none where it sets none (<see cref="SongSets.Texture" />),
    ///     taken after the draw so that every draw is made, the rules below playing over it.
    /// </param>
    /// <param name="breakdown">
    ///     Whether the appearance is a breakdown chorus, built up from the melody alone, the drums coming in next, in place of
    ///     its drawn texture, every draw made all the same.
    /// </param>
    public static (TextureKind Kind, ImmutableHashSet<TrackRole> Resting, ImmutableArray<ImmutableHashSet<TrackRole>> PhraseSilent, ImmutableHashSet<TrackRole> Alone, TextureRule Rule) Draw(
        IGenerationContext context,
        double form,
        int phrases,
        IReadOnlyCollection<TrackRole> playing,
        IReadOnlyCollection<TrackRole> all,
        Genre genre,
        Tilt energy,
        bool drumsMark,
        SectionRole role,
        TextureKind? given,
        bool breakdown = false
    )
    {
        var leans = Kinds.ToDictionary(x => x.Kind, x => x.EnergyLean);
        var kind = context.Pick(energy.Weigh(
            ByConvention.Weigh(Kinds.Select(x => (x.Kind, x.Weight)), form, genre.Pool<TextureKind>(GenreChoices.Texture)),
            x => leans[x]));
        kind = given ?? kind;
        var rule = TextureRule.None;
        // but a pre-chorus, which builds, played steady where it would thin, the draws made all the same
        if (role == SectionRole.PreChorus && kind is TextureKind.Thin or TextureKind.Alone)
            (kind, rule) = (TextureKind.Steady, TextureRule.PreChorus);
        if (breakdown && kind != TextureKind.Build)
            (kind, rule) = (TextureKind.Build, TextureRule.BreakdownChorus);
        TrackRole[] pitched = [..playing.Where(x => x != TrackRole.Drum).Order()];
        // the order the pitched parts come in, drawn whatever the texture, each part's place from a sequence keyed by the
        // part, so that a part resting or held back leaves the others' places and the draws after as they were
        var orderSeed = context.GenerateSeed();
        var order = pitched.OrderBy(x => new GenerationContext(Seeds.Derive(orderSeed, (long)x)).GenerateDouble()).ToArray();
        // drawn whether any part plays or not, so that the draws stay as they are; among the parts that carry a section
        // alone, the drums only where they keep time, as likely each, or as a genre weighs them (GenreChoices.Alone), a
        // metal's clean arpeggio, an ambient piece's pad, a dub's riddim
        TrackRole[] carrying = [..playing.Where(x => x != TrackRole.Drum || !drumsMark).Order()];
        var pool = genre.Pool<PartsAlone>(GenreChoices.Alone, x => x.Name);
        // the parts alone the genre names whose every part plays, with another part to leave out, at its weights by the
        // form facet, an end it leaves empty playing the nearer's
        PartsAlone[] named = pool is null ? [] : [..Alones.Where(x => x.Parts.All(carrying.Contains) && playing.Count > x.Parts.Count && pool(x) is not null)];
        var weighed = named.Length > 0 ? ByConvention.Weigh(named.Select(x => (x, x.Weight)), form, pool) : [];
        var alone = weighed.IsEmpty ? null : context.Pick(weighed).Parts;
        // and none of a genre's that names none that plays, the section steady; the songs' own each part alike
        if (weighed.IsEmpty)
        {
            var aloneIndex = context.GenerateInt(0, Math.Max(1, carrying.Length));
            alone = carrying.Length == 0 || pool is not null ? null : [carrying[aloneIndex % carrying.Length]];
        }

        // and where the drums come in a build, among the pitched parts, drawn after the rest so that they stay as they were;
        // never first where they only mark the form, which would leave the first phrase silent but for its marks
        var drumsAt = context.GenerateInt(0, order.Length + 1);
        if (drumsMark)
            drumsAt = Math.Max(1, drumsAt);
        // a breakdown chorus's voice alone first, the drums next
        var voiceFirst = breakdown && order.Contains(TrackRole.Melody);
        if (voiceFirst)
            (order, drumsAt) = ([TrackRole.Melody, ..order.Where(x => x != TrackRole.Melody)], 1);
        ImmutableArray<ImmutableHashSet<TrackRole>> none = [..Enumerable.Repeat(ImmutableHashSet<TrackRole>.Empty, phrases)];

        switch (kind)
        {
            case TextureKind.Build or TextureKind.Thin when phrases >= 2 && order.Length >= 2:
            {
                // phrase p plays the first of the order, a share more every phrase, the parts over the phrases rounded up, to
                // all by the last, a breakdown chorus's voice alone in the first and the rest over the others; a build's
                // drums among them, a thinning's playing through, as the drums never stop within a section
                TrackRole[] parts = kind == TextureKind.Build && playing.Contains(TrackRole.Drum) ? [..order.Take(drumsAt), TrackRole.Drum, ..order.Skip(drumsAt)] : order;
                int Playing(int phrase) => voiceFirst
                    ? 1 + (int)Math.Ceiling(phrase * (parts.Length - 1) / (double)(phrases - 1))
                    : (int)Math.Ceiling((phrase + 1) * parts.Length / (double)phrases);
                var silent = Enumerable.Range(0, phrases).Select(phrase => parts.Skip(Playing(phrase)).Union(all.Except(playing)).ToImmutableHashSet()).ToArray();
                if (kind == TextureKind.Thin)
                    Array.Reverse(silent);
                return (kind, ImmutableHashSet<TrackRole>.Empty, [..silent], ImmutableHashSet<TrackRole>.Empty, rule);
            }
            // parts alone for the first phrase, the band coming in after them, as a lone guitar opens a section or a dub's
            // riddim plays stripped, or for the whole of an appearance of one phrase
            case TextureKind.Alone when alone is not null && playing.Count > alone.Count:
                return phrases >= 2
                    ? (kind, ImmutableHashSet<TrackRole>.Empty, [[..all.Where(x => !alone.Contains(x))], ..none.Skip(1)], alone, rule)
                    : (kind, [..all.Where(x => !alone.Contains(x))], none, alone, rule);
            // and steady where it needs more phrases or parts than it has
            default:
                return (TextureKind.Steady, ImmutableHashSet<TrackRole>.Empty, none, ImmutableHashSet<TrackRole>.Empty, kind switch
                {
                    TextureKind.Build or TextureKind.Thin => phrases < 2 ? TextureRule.Phrases : TextureRule.Parts,
                    TextureKind.Alone => TextureRule.NoneAlone,
                    _ => rule
                });
        }
    }
}

/// <summary>Parts that may play a section alone (<see cref="Texture.Alones" />): a part on its own, or the drums and the bass together.</summary>
/// <param name="Name">Its name in a genre's pool.</param>
/// <param name="Label">Its name on a genre's page.</param>
/// <param name="Parts">The parts it plays.</param>
/// <param name="Weight">How likely it is in the songs, at the plain end, the middle and the wild end, where the genre names no pool.</param>
public sealed record PartsAlone(string Name, string Label, ImmutableHashSet<TrackRole> Parts, ByConvention Weight);

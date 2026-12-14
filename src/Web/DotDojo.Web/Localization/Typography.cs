using System.Text.RegularExpressions;
using DotDojo.Web.Api;

namespace DotDojo.Web.Localization;

/// <summary>
/// La typographie de chaque langue. Le français met une espace insécable (U+00A0) avant <c>? ! ; :</c> et
/// <c>%</c>, et à l'intérieur des guillemets « » ; l'anglais n'en met pas : « Niveau : », « 56 % », mais « Level: »,
/// « 56% ».
/// </summary>
internal static partial class Typography
{
    /// <summary>L'espace insécable du français, qui garde la ponctuation sur la ligne du mot.</summary>
    public const string NoBreakSpace = "\u00A0";

    /// <summary>Un libellé suivi de ses deux-points : « Niveau : », « Level: ».</summary>
    public static Text Colon(Text label)
    {
        ArgumentNullException.ThrowIfNull(label);

        return new($"{label.En}:", $"{label.Fr}{NoBreakSpace}:");
    }

    /// <summary>Un pourcentage : « 56 % » en français, « 56% » en anglais.</summary>
    public static Text Percent(int value) => new($"{value}%", $"{value}{NoBreakSpace}%");

    /// <summary>
    /// Un texte des questions (énoncé, réponse, explication) dans la langue de la page. Les données sont saisies avec
    /// des espaces ordinaires : en français, celle qui précède <c>? ! ; : %</c> ou suit « et précède » devient fine et
    /// insécable, pour que la ponctuation ne commence jamais une ligne.
    /// </summary>
    public static string Display(Text text, string language)
    {
        ArgumentNullException.ThrowIfNull(text);

        string shown = text.In(language);
        return language == Languages.French ? French(shown) : shown;
    }

    /// <summary>Le même traitement sur un texte déjà en français.</summary>
    public static string French(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        // The mark must end a word ("pourquoi ?", "70 %"): "??", "?.", "!=" or "::" in code keep their space.
        string spaced = SpaceBeforeMark().Replace(text, $"{NoBreakSpace}$1");
        return QuoteSpaces().Replace(spaced, match => match.Value.Trim() == "«" ? $"«{NoBreakSpace}" : $"{NoBreakSpace}»");
    }

    [GeneratedRegex("[ \u00A0]([?!;:%])(?=\\s|$|[)»\"'.,])")]
    private static partial Regex SpaceBeforeMark();

    [GeneratedRegex("« | »")]
    private static partial Regex QuoteSpaces();
}

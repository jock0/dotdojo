using System.Globalization;
using DotDojo.Web.Catalog;

namespace DotDojo.Web.Pages;

/// <summary>
/// La page À propos : les règles du dojo (ADR 0011), lisibles sans être développeur. Le code, la documentation et le
/// site sont dans le pied de page.
/// </summary>
public partial class AboutPage
{
    /// <summary>La classe qui donne à un texte la couleur de sa famille : <c>fam-language</c>.</summary>
    internal static string FamilyClass(ThemeFamily family) => $"fam-{family.ToString().ToLowerInvariant()}";

    /// <summary>La classe qui remplit une part de la jauge de la couleur de sa famille : <c>fill-language</c>.</summary>
    internal static string FillClass(ThemeFamily family) => $"fill-{family.ToString().ToLowerInvariant()}";

    /// <summary>La classe d'un niveau, du gris le plus clair (Junior) au plus foncé (Expert) : <c>level-junior</c>.</summary>
    internal static string LevelClass(string level) => $"level-{level.ToLowerInvariant()}";

    /// <summary>Une position ou une largeur SVG en pour cent, au point décimal : <c>64.5%</c>.</summary>
    internal static string Pct(decimal percent) => percent.ToString("0.##", CultureInfo.InvariantCulture) + "%";
}

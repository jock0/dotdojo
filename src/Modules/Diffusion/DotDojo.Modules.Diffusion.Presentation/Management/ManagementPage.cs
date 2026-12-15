using System.Globalization;
using System.Resources;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace DotDojo.Modules.Diffusion.Presentation.Management;

/// <summary>
/// Le HTML des pages de gestion : un document court, sans script ni style, chaque texte tiré des ressources
/// (ManagementTexts.resx, ManagementTexts.fr.resx) et chaque valeur encodée.
/// </summary>
internal static class ManagementPage
{
    private static readonly ResourceManager Texts = new(
        "DotDojo.Modules.Diffusion.Presentation.Management.ManagementTexts",
        typeof(ManagementPage).Assembly);

    // Accented letters stay readable in the source of the page; markup characters are still encoded.
    private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);

    /// <summary>Le texte <paramref name="name"/> en <paramref name="language"/>, avec ses valeurs.</summary>
    public static string Text(string name, string language, params object[] values)
    {
        CultureInfo culture = Culture(language);
        string template = Texts.GetString(name, culture)
                          ?? throw new InvalidOperationException($"The management text {name} is missing.");

        return values.Length == 0 ? template : string.Format(culture, template, values);
    }

    /// <summary>
    /// Une page : le titre, les paragraphes donnés, puis les liens (texte, adresse relative) et le lien vers l'autre
    /// langue.
    /// </summary>
    public static string Render(
        string language,
        string otherLanguagePath,
        IEnumerable<string> paragraphs,
        IEnumerable<(string Text, string Path)> links)
    {
        HtmlEncoder html = Encoder;
        string title = html.Encode(Text("Title", language));

        var page = new StringBuilder();
        page.Append(CultureInfo.InvariantCulture, $"<!DOCTYPE html>\n<html lang=\"{language}\">\n<head>\n");
        page.Append("<meta charset=\"utf-8\">\n<meta name=\"robots\" content=\"noindex, nofollow\">\n");
        page.Append(CultureInfo.InvariantCulture, $"<title>{title}</title>\n</head>\n<body>\n<h1>{title}</h1>\n");
        foreach (string paragraph in paragraphs)
        {
            page.Append(CultureInfo.InvariantCulture, $"<p>{html.Encode(paragraph)}</p>\n");
        }

        foreach ((string text, string path) in links)
        {
            page.Append(CultureInfo.InvariantCulture, $"<p><a href=\"{html.Encode(path)}\">{html.Encode(text)}</a></p>\n");
        }

        page.Append(CultureInfo.InvariantCulture,
            $"<p><a href=\"{html.Encode(otherLanguagePath)}\">{html.Encode(Text("OtherLanguage", language))}</a></p>\n");
        page.Append("</body>\n</html>\n");
        return page.ToString();
    }

    private static CultureInfo Culture(string language) =>
        CultureInfo.GetCultureInfo(language == "en" ? "en" : "fr");
}

using DotDojo.Web.Api;
using Microsoft.AspNetCore.Components;

namespace DotDojo.Web.Localization;

/// <summary>
/// La langue d'une page se lit dans son adresse : <c>/en/…</c> en anglais, le reste en français. Ainsi les pages
/// statiques sont bilingues sans JavaScript, et chaque langue a son adresse pour les moteurs de recherche.
/// </summary>
internal static class SiteLanguage
{
    private const string EnglishPrefix = "en";

    /// <summary>La langue de la page courante.</summary>
    public static string Of(NavigationManager navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);

        return IsEnglish(RelativePath(navigation)) ? Languages.English : Languages.French;
    }

    /// <summary>
    /// L'adresse relative d'une page dans la langue donnée, à partir de son chemin français (<c>katas</c>,
    /// <c>katas/new/dotnet.efcore?niveau=Senior</c>).
    /// </summary>
    public static string Href(string language, string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        if (language == Languages.English)
        {
            return path.Length == 0 ? EnglishPrefix : $"{EnglishPrefix}/{path}";
        }

        // "./" is the home page: an empty href would point to the current page instead.
        return path.Length == 0 ? "./" : path;
    }

    /// <summary>La même page dans l'autre langue, requête comprise.</summary>
    public static string Switch(NavigationManager navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);

        string path = RelativePath(navigation);
        if (!IsEnglish(path))
        {
            return Href(Languages.English, path);
        }

        string french = path.Length > EnglishPrefix.Length && path[EnglishPrefix.Length] == '/'
            ? path[(EnglishPrefix.Length + 1)..]
            : path[EnglishPrefix.Length..];
        return Href(Languages.French, french);
    }

    private static bool IsEnglish(string path) =>
        path.StartsWith(EnglishPrefix, StringComparison.Ordinal) &&
        (path.Length == EnglishPrefix.Length || path[EnglishPrefix.Length] is '/' or '?');

    private static string RelativePath(NavigationManager navigation) =>
        navigation.ToBaseRelativePath(navigation.Uri).Split('#')[0];
}

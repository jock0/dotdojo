using DotDojo.Web.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Web.Browser;

/// <summary>Un thème de couleurs : son nom dans l'adresse et le cookie, et son libellé.</summary>
/// <param name="Name">Le nom (<c>dojo</c>, <c>dracula</c>…), aussi valeur de <c>data-theme</c> sur la page.</param>
/// <param name="Label">Le libellé du sélecteur.</param>
public sealed record ColourTheme(string Name, Text Label);

/// <summary>
/// Les thèmes de couleurs du site (variables CSS de <c>wwwroot/app.css</c>). Le choix se fait par un lien vers
/// <c>/theme/{nom}</c>, qui pose le cookie <c>dotdojo.theme</c> et revient à la page : ni script, ni style en ligne
/// (CSP). Le serveur lit le cookie et pose <c>data-theme</c> sur la page dès son rendu.
/// </summary>
public static class SiteTheme
{
    /// <summary>Le nom du cookie : il ne contient que le nom du thème choisi.</summary>
    public const string CookieName = "dotdojo.theme";

    /// <summary>Le thème par défaut, blanc.</summary>
    public const string Default = "dojo";

    /// <summary>Les thèmes dans l'ordre du sélecteur.</summary>
    public static IReadOnlyList<ColourTheme> All { get; } =
    [
        new(Default, new("Dojo", "Dojo")),
        new("gruvbox-light", new("Gruvbox light", "Gruvbox clair")),
        new("gruvbox-dark", new("Gruvbox dark", "Gruvbox sombre")),
        new("dracula", new("Dracula", "Dracula"))
    ];

    /// <summary>Le thème d'un nom lu dans une adresse ou un cookie ; le thème par défaut s'il est inconnu.</summary>
    public static string Of(string? name) => All.Any(t => t.Name == name) ? name! : Default;

    /// <summary>
    /// La route <c>GET /theme/{nom}?retour=/katas</c> : retient le thème un an et revient à la page d'où vient le lien
    /// (une adresse du site seulement).
    /// </summary>
    public static IEndpointConventionBuilder MapThemeChoice(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        return endpoints.MapGet("theme/{name}", (string name, string? retour, HttpContext context) =>
        {
            context.Response.Cookies.Append(CookieName, Of(name), new CookieOptions
            {
                MaxAge = TimeSpan.FromDays(365),
                Path = "/",
                HttpOnly = true,
                // Always: behind the reverse proxy the request may arrive in plain HTTP; browsers accept it on localhost.
                Secure = true,
                SameSite = SameSiteMode.Lax,
                IsEssential = true
            });
            return Results.LocalRedirect(IsLocal(retour) ? retour! : "/");
        }).ExcludeFromDescription();
    }

    // "/katas" yes; "//evil.example" or "https://…" no: the redirect stays on the site.
    private static bool IsLocal(string? path) =>
        !string.IsNullOrEmpty(path) && path[0] == '/' && (path.Length == 1 || path[1] is not '/' and not '\\');
}

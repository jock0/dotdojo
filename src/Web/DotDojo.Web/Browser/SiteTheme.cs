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
/// Les thèmes de couleurs du site (variables CSS de <c>wwwroot/app.css</c>). Le bouton de l'en-tête (un formulaire
/// GET) demande <c>/theme/{suivant}</c>, qui pose le cookie <c>dotdojo.theme</c> et revient à la page : ni script, ni
/// style en ligne (CSP). Le serveur lit le cookie et pose <c>data-theme</c> sur la page dès son rendu.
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

    /// <summary>Le thème d'un nom ; le thème par défaut s'il est inconnu.</summary>
    public static ColourTheme Get(string? name) => All.First(t => t.Name == Of(name));

    /// <summary>Le thème suivant dans l'ordre du sélecteur, le premier après le dernier : le bouton de l'en-tête.</summary>
    public static ColourTheme Next(string? name)
    {
        string current = Of(name);
        int index = All.Select((theme, position) => (theme, position)).First(t => t.theme.Name == current).position;
        return All[(index + 1) % All.Count];
    }

    /// <summary>
    /// La route <c>GET /theme/{nom}?retour=/katas</c> : retient le thème un an et revient à la page d'où vient le lien
    /// (une adresse du site seulement).
    /// </summary>
    public static IEndpointConventionBuilder MapThemeChoice(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        return endpoints.MapGet(
            "theme/{name}",
            (string name, string? retour, HttpContext context) => Preference.Remember(context, CookieName, Of(name), retour))
            .ExcludeFromDescription();
    }
}

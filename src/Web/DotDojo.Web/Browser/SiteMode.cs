using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Web.Browser;

/// <summary>
/// Le mode du site (ADR 0011). Mode Dojo, par défaut : les katas comptent et ne proposent que les niveaux de l'examen
/// visé et les niveaux inférieurs. Mode libre : tous les niveaux sont ouverts, rien n'est compté, et tout ce qui touche
/// aux grades est caché. Le choix se fait par un lien vers <c>/mode/{nom}</c>, qui pose le cookie <c>dotdojo.mode</c>
/// et revient à la page ; le serveur le lit au rendu, et l'API aussi (<c>FreeMode</c> de DotDojo.Common.Presentation,
/// même cookie).
/// </summary>
public static class SiteMode
{
    /// <summary>Le nom du cookie : il ne contient que le nom du mode choisi.</summary>
    public const string CookieName = "dotdojo.mode";

    /// <summary>Le Mode Dojo, par défaut.</summary>
    public const string Dojo = "dojo";

    /// <summary>Le mode libre.</summary>
    public const string Free = "libre";

    /// <summary>Le mode d'un nom lu dans une adresse ou un cookie ; le Mode Dojo s'il est inconnu.</summary>
    public static string Of(string? name) => name == Free ? Free : Dojo;

    /// <summary>Vrai quand la page est demandée en mode libre ; faux sans requête (rendu interactif).</summary>
    public static bool IsFree(HttpContext? context) => Of(context?.Request.Cookies[CookieName]) == Free;

    /// <summary>Le lien qui choisit un mode puis revient à la page <paramref name="here"/> (<c>/katas?niveau=Junior</c>).</summary>
    public static string ChoiceHref(string mode, string here) => $"mode/{mode}?retour={Uri.EscapeDataString(here)}";

    /// <summary>
    /// La route <c>GET /mode/{nom}?retour=/katas</c> : retient le mode un an et revient à la page d'où vient le lien.
    /// </summary>
    public static IEndpointConventionBuilder MapModeChoice(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        return endpoints.MapGet(
            "mode/{name}",
            (string name, string? retour, HttpContext context) => Preference.Remember(context, CookieName, Of(name), retour))
            .ExcludeFromDescription();
    }
}

using Microsoft.AspNetCore.Http;

namespace DotDojo.Common.Presentation.Endpoints;

/// <summary>
/// Le mode libre du site (ADR 0011) : tous les niveaux ouverts, rien de compté. L'interface le retient dans le cookie
/// <c>dotdojo.mode</c> (valeur <c>libre</c>) ; les routes de l'API le lisent pour ne rien enregistrer et refuser
/// l'examen de grade, quel que soit ce que la requête envoie.
/// </summary>
public static class FreeMode
{
    /// <summary>Le nom du cookie, le même que celui de l'interface (<c>DotDojo.Web.Browser.SiteMode</c>).</summary>
    public const string CookieName = "dotdojo.mode";

    /// <summary>La valeur du cookie en mode libre ; toute autre valeur, ou son absence, vaut Mode Dojo.</summary>
    public const string Value = "libre";

    /// <summary>Vrai quand la requête vient d'un navigateur en mode libre.</summary>
    public static bool IsOn(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.Request.Cookies[CookieName] == Value;
    }
}

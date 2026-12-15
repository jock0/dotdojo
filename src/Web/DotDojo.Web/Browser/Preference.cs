using Microsoft.AspNetCore.Http;

namespace DotDojo.Web.Browser;

/// <summary>
/// Un choix du visiteur retenu un an dans un cookie persistant (thème de couleurs, mode, langue) : posé par une route
/// du serveur, lu au rendu de chaque page ; ni script, ni style en ligne (CSP).
/// </summary>
internal static class Preference
{
    /// <summary>Retient la valeur et renvoie vers la page d'où vient le lien (une adresse du site seulement).</summary>
    public static IResult Remember(HttpContext context, string cookieName, string value, string? retour)
    {
        context.Response.Cookies.Append(cookieName, value, new CookieOptions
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
    }

    // "/katas" yes; "//evil.example" or "https://…" no: the redirect stays on the site.
    private static bool IsLocal(string? path) =>
        !string.IsNullOrEmpty(path) && path[0] == '/' && (path.Length == 1 || path[1] is not '/' and not '\\');
}

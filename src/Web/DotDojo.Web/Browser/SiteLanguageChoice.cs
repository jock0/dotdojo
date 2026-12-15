using DotDojo.Web.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Net.Http.Headers;

namespace DotDojo.Web.Browser;

/// <summary>
/// Le dernier choix de langue fait par le lien FR · EN de l'en-tête, retenu dans le cookie <c>dotdojo.lang</c>. L'adresse
/// fait toujours foi : une page <c>/en/…</c> est en anglais, une autre en français, quel que soit le cookie. Le cookie ne
/// sert qu'à l'arrivée sur la racine <c>/</c> depuis l'extérieur du site (adresse tapée, favori, lien d'un autre site) :
/// avec <c>en</c>, elle renvoie vers <c>/en</c>. Un clic dans le site vers <c>/</c> (le logo d'une page française) reste
/// en français, et la racine sans cookie, celle que lit un moteur de recherche, aussi.
/// </summary>
public static class SiteLanguageChoice
{
    /// <summary>Le nom du cookie : il ne contient que la langue choisie, <c>fr</c> ou <c>en</c>.</summary>
    public const string CookieName = "dotdojo.lang";

    /// <summary>La langue d'un nom lu dans une adresse ou un cookie ; le français s'il est inconnu.</summary>
    public static string Of(string? name) => name == Languages.English ? Languages.English : Languages.French;

    /// <summary>
    /// Le lien qui choisit une langue puis mène à <paramref name="target"/>, la même page dans cette langue
    /// (<c>/en/katas</c>).
    /// </summary>
    public static string ChoiceHref(string language, string target) =>
        $"langue/{Of(language)}?retour={Uri.EscapeDataString(target)}";

    /// <summary>
    /// La route <c>GET /langue/{fr|en}?retour=/en/katas</c> : retient la langue un an et mène à la page demandée.
    /// </summary>
    public static IEndpointConventionBuilder MapLanguageChoice(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        return endpoints.MapGet(
            "langue/{name}",
            (string name, string? retour, HttpContext context) => Preference.Remember(context, CookieName, Of(name), retour))
            .ExcludeFromDescription();
    }

    /// <summary>
    /// Renvoie la racine <c>/</c> vers <c>/en</c> quand le cookie dit <c>en</c> et que la visite vient de l'extérieur du
    /// site. La réponse de la racine dépend alors du cookie : elle le dit aux caches (<c>Vary: Cookie</c>).
    /// </summary>
    public static IApplicationBuilder UseLanguageChoice(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.Use(async (context, next) =>
        {
            HttpRequest request = context.Request;
            if (request.Path == "/" && (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)))
            {
                context.Response.Headers.Append(HeaderNames.Vary, HeaderNames.Cookie);
                if (Of(request.Cookies[CookieName]) == Languages.English && !FromTheSite(request))
                {
                    context.Response.Headers.CacheControl = "no-store";
                    context.Response.Redirect("/en" + request.QueryString);
                    return;
                }
            }

            await next(context);
        });
    }

    // A click inside the site: the browser says so (Sec-Fetch-Site), or else its referrer is this site.
    private static bool FromTheSite(HttpRequest request)
    {
        string? site = request.Headers["Sec-Fetch-Site"];
        if (!string.IsNullOrEmpty(site))
        {
            return site == "same-origin";
        }

        return Uri.TryCreate(request.Headers.Referer, UriKind.Absolute, out Uri? referrer) &&
            string.Equals(referrer.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase);
    }
}

using DotDojo.Web.Api;
using DotDojo.Web.Browser;
using DotDojo.Web.QuestionImage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DotDojo.Web;

/// <summary>Enregistre les services de l'interface ; l'hôte fournit l'implémentation de <c>IDojoApi</c>.</summary>
public static class WebConfiguration
{
    /// <summary>Enregistre les services de l'interface et lit ses liens externes dans la configuration.</summary>
    public static IServiceCollection AddDojoWeb(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<BrowserStore>();
        services.Configure<SiteLinks>(configuration.GetSection(SiteLinks.Section));

        // The address the site writes for others to copy: checked at start-up rather than at the first page.
        services.AddOptions<PublicSite>()
            .Bind(configuration.GetSection(PublicSite.Section))
            .Validate(site => PublicSite.IsValid(site.PublicBaseUrl), "DotDojo:PublicBaseUrl must be an absolute http(s) address.")
            .ValidateOnStart();

        // The image of the question of the day: kept in memory until it expires, dated by the clock of the system.
        services.AddMemoryCache();
        services.TryAddSingleton(TimeProvider.System);

        // The same image, drawn in memory for a post on a social network (the host hands it to Diffusion).
        services.AddScoped(sp => new QuestionPostImages(
            sp.GetRequiredService<IDojoApi>(),
            sp.GetRequiredService<IOptions<PublicSite>>()));

        return services;
    }
}

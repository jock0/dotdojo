using System.Threading.RateLimiting;
using DotDojo.Common.Presentation.Endpoints;

namespace DotDojo.Api.Extensions;

/// <summary>
/// The HTTP policies of the endpoints other sites call (the question of the day): CORS limited to the origins of
/// "Widget:AllowedOrigins", answers cached for an hour per language, calls limited per address.
/// </summary>
internal static class PublicWidgetExtensions
{
    private const string Section = "Widget";

    internal static IServiceCollection AddPublicWidgetPolicies(this IServiceCollection services, IConfiguration configuration)
    {
        string[] origins = configuration.GetSection($"{Section}:AllowedOrigins").Get<string[]>() ?? [];
        int permitPerMinute = configuration.GetValue($"{Section}:PermitPerMinute", 60);

        services.AddCors(options => options.AddPolicy(
            EndpointPolicies.PublicWidget,
            policy => policy.WithOrigins(origins).WithMethods(HttpMethods.Get)));

        // The question changes once a day: an hour of cache spares the database and keeps the answer fresh.
        services.AddOutputCache(options => options.AddPolicy(
            EndpointPolicies.PublicWidget,
            policy => policy.Expire(TimeSpan.FromHours(1)).SetVaryByQuery("lang")));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(EndpointPolicies.PublicWidget, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = permitPerMinute, Window = TimeSpan.FromMinutes(1) }));
        });

        return services;
    }

    /// <summary>CORS, then the rate limit, then the cache: a refused call never reaches the cache or the database.</summary>
    internal static WebApplication UsePublicWidgetPolicies(this WebApplication app)
    {
        // The files of widget A (runtime, assemblies) are fetched by other sites: they need the same CORS rule.
        app.UseWhen(
            context => context.Request.Path.StartsWithSegments("/widget/a", StringComparison.Ordinal)
                || context.Request.Path.StartsWithSegments("/_content/Microsoft.AspNetCore.Components.CustomElements", StringComparison.Ordinal),
            branch => branch.UseCors(EndpointPolicies.PublicWidget));

        app.UseCors();
        app.UseRateLimiter();
        app.UseOutputCache();

        return app;
    }
}

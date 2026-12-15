using System.Threading.RateLimiting;
using DotDojo.Common.Presentation.Endpoints;

namespace DotDojo.Api.Extensions;

/// <summary>
/// The HTTP policies of the endpoints other sites call (the question of the day): CORS limited to the origins of
/// "Widget:AllowedOrigins", answers cached for an hour per language, calls limited per address. The limits count in
/// memory only: the address is a key of the limiter for one minute, never stored or logged.
/// </summary>
internal static class PublicWidgetExtensions
{
    private const string Section = "Widget";

    internal static IServiceCollection AddPublicWidgetPolicies(this IServiceCollection services, IConfiguration configuration)
    {
        string[] origins = configuration.GetSection($"{Section}:AllowedOrigins").Get<string[]>() ?? [];
        int permitPerMinute = configuration.GetValue($"{Section}:PermitPerMinute", 60);
        int answersPerMinute = configuration.GetValue($"{Section}:AnswersPerMinute", 10);

        // The widget posts its answer as JSON: the browser asks first (preflight) for POST and Content-Type.
        services.AddCors(options => options.AddPolicy(
            EndpointPolicies.PublicWidget,
            policy => policy.WithOrigins(origins).WithMethods(HttpMethods.Get, HttpMethods.Post).WithHeaders("Content-Type")));

        services.AddOutputCache(options =>
        {
            // The question changes once a day: an hour of cache spares the database and keeps the answer fresh.
            options.AddPolicy(
                EndpointPolicies.PublicWidget,
                policy => policy.Expire(TimeSpan.FromHours(1)).SetVaryByQuery("lang"));

            // The totals of the counter: five minutes, emptied by the tag at each new answer.
            options.AddPolicy(
                EndpointPolicies.PublicWidgetStats,
                policy => policy.Expire(TimeSpan.FromMinutes(5)).SetVaryByQuery("days").Tag(EndpointPolicies.PublicWidgetStatsTag));
        });

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(EndpointPolicies.PublicWidget, context => PerAddress(context, permitPerMinute));
            options.AddPolicy(EndpointPolicies.PublicWidgetAnswer, context => PerAddress(context, answersPerMinute));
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

    // A fixed window per address, in the memory of the process: the limiter forgets an address once its window of a
    // minute is over and idle.
    private static RateLimitPartition<string> PerAddress(HttpContext context, int permitPerMinute) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitPerMinute, Window = TimeSpan.FromMinutes(1) });
}

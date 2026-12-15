using DotDojo.Common.Infrastructure.Configuration;
using DotDojo.Modules.Diffusion.Application.Abstractions.Data;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Application.Abstractions.Publishing;
using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Domain.Posts;
using DotDojo.Modules.Diffusion.Infrastructure.Connections;
using DotDojo.Modules.Diffusion.Infrastructure.Database;
using DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;
using DotDojo.Modules.Diffusion.Infrastructure.Management;
using DotDojo.Modules.Diffusion.Infrastructure.Posts;
using DotDojo.Modules.Diffusion.Infrastructure.Security;
using DotDojo.Modules.Diffusion.Presentation.Management;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;

namespace DotDojo.Modules.Diffusion.Infrastructure;

/// <summary>
/// Posts the question of the day on LinkedIn twice a week, once per day (a unique index), or rehearses it in a dry
/// run. The image comes from the host, through <c>IQuestionOfTheDayCardSource</c>: Diffusion references no other
/// module and not the user interface. The connection to LinkedIn goes through management pages served on a port of
/// their own (<c>Diffusion:Management:Port</c>), never on the public site.
/// </summary>
public static class DiffusionModule
{
    /// <summary>The first wait before a retry of a LinkedIn call; the next ones double it, with jitter.</summary>
    internal static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    public static IServiceCollection AddDiffusionModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddInfrastructure(configuration);

        services.AddOptions<LinkedInOptions>()
            .Bind(configuration.GetSection(LinkedInOptions.Section))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<LinkedInOptions>, LinkedInOptionsValidator>();
        services.Configure<ManagementOptions>(configuration.GetSection(ManagementOptions.Section));

        services.AddScoped<IDryRunPublisher, DryRunPublisher>();
        services.AddSingleton<IPublicationSettings, PublicationSettings>();
        services.AddLinkedInOAuthClient(RetryDelay);
        services.AddLinkedInPublisher(RetryDelay);
        services.AddLinkedInManagement();

        services.ConfigureOptions<ConfigurePublishQuestionOfTheDayJob>();
        services.ConfigureOptions<ConfigureCheckLinkedInTokenExpiryJob>();

        return services;
    }

    /// <summary>
    /// Adds the management port, when <c>Diffusion:Management:Port</c> sets one, to the addresses Kestrel listens on,
    /// next to the public port. Call it before the host is built.
    /// </summary>
    public static IWebHostBuilder UseDiffusionManagementPort(this IWebHostBuilder webHost, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(webHost);

        if (configuration.GetSection(ManagementOptions.Section).Get<ManagementOptions>()?.Port is not { } port)
        {
            return webHost;
        }

        if (port is < 1 or > 65535)
        {
            throw new InvalidOperationException($"Diffusion:Management:Port must be a TCP port: {port}.");
        }

        (string key, string value) = ManagementOptions.ListenerSetting(
            webHost.GetSetting(WebHostDefaults.ServerUrlsKey),
            webHost.GetSetting(WebHostDefaults.HttpPortsKey),
            port);

        return webHost.UseSetting(key, value);
    }

    /// <summary>
    /// Maps the management pages of the LinkedIn connection on the management port only; maps nothing when no port is
    /// set.
    /// </summary>
    public static IEndpointRouteBuilder MapDiffusionManagement(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (app.ServiceProvider.GetRequiredService<IOptions<ManagementOptions>>().Value.Port is { } port)
        {
            app.MapLinkedInManagement(port);
        }

        return app;
    }

    /// <summary>
    /// The typed client of the OAuth flow. Polly retries transient errors only (network, timeout, 408, 429, 5xx),
    /// twice; an answer of LinkedIn such as 400 or 401 is final. The default HTTP client logging is removed: at Trace,
    /// it hands the raw header values (the Authorization header, with the token) to structured loggers as properties,
    /// even when its message redacts them. <see cref="LinkedInOAuthClient"/> logs what matters, without them.
    /// </summary>
    internal static IHttpClientBuilder AddLinkedInOAuthClient(this IServiceCollection services, TimeSpan retryDelay)
    {
        IHttpClientBuilder client = services
            .AddHttpClient<ILinkedInOAuthClient, LinkedInOAuthClient>()
            .RemoveAllLoggers();

        client.AddResilienceHandler("linkedin-oauth", pipeline => pipeline
            .AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = 2,
                Delay = retryDelay,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true
            })
            .AddTimeout(TimeSpan.FromSeconds(10)));

        return client;
    }

    /// <summary>
    /// The typed client of the publication (Images API, Posts API). Polly retries a 429 or a 5xx answer only, at most
    /// <see cref="LinkedInPublisher.MaxRetryAttempts"/> times, after the wait that <c>Retry-After</c> gives when there
    /// is one (exponential, with jitter, otherwise); never a network error or a timeout, and the creation of the post
    /// on a 429 only (<see cref="LinkedInPublisher.ShouldRetry"/>). Each attempt has
    /// <see cref="LinkedInPublisher.AttemptTimeout"/>. The HTTP client logging is removed, as for the OAuth client.
    /// </summary>
    internal static IHttpClientBuilder AddLinkedInPublisher(this IServiceCollection services, TimeSpan retryDelay)
    {
        IHttpClientBuilder client = services
            .AddHttpClient<ILinkedInPublisher, LinkedInPublisher>()
            .RemoveAllLoggers();

        client.AddResilienceHandler("linkedin-publish", pipeline => pipeline
            .AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = LinkedInPublisher.MaxRetryAttempts,
                Delay = retryDelay,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                ShouldRetryAfterHeader = true,
                ShouldHandle = args => ValueTask.FromResult(LinkedInPublisher.ShouldRetry(args.Outcome, args.Context))
            })
            .AddTimeout(LinkedInPublisher.AttemptTimeout));

        return client;
    }

    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string databaseConnectionString = configuration.GetConnectionStringOrThrow("Database");

        services.AddDbContext<DiffusionDbContext>(options => UseDatabase(options, databaseConnectionString));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<DiffusionDbContext>());

        services.AddScoped<IDiffusionPostRepository, DiffusionPostRepository>();
        services.AddScoped<ILinkedInConnectionRepository, LinkedInConnectionRepository>();

        // The LinkedIn token is encrypted with a key ring of Diffusion's own, its keys kept in the diffusion schema.
        services.AddSingleton(sp => new DiffusionKeyRing(
            keyServices => keyServices.AddDbContext<DiffusionDbContext>(options => UseDatabase(options, databaseConnectionString)),
            sp.GetRequiredService<ILoggerFactory>()));
        services.AddSingleton<IAccessTokenProtector, DataProtectionAccessTokenProtector>();
    }

    private static void UseDatabase(DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseSqlServer(
                connectionString,
                sqlServerOptions => sqlServerOptions
                    .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Diffusion))
            .UseSnakeCaseNamingConvention();
}

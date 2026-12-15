using DotDojo.Common.Application.Clock;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace DotDojo.Modules.Diffusion.IntegrationTests.Abstractions;

/// <summary>
/// The real API as production would run it once Diffusion is on: <c>Enabled=true</c>, <c>DryRun=true</c>, the job
/// scheduled by Quartz, the image drawn by the engine of the site from the question of the day of the imported bank.
/// Only three things differ: a throwaway SQL Server container, a fixed clock (the day of the question never changes)
/// and a schedule that never fires on its own (the test triggers the job through the scheduler). Both LinkedIn HTTP
/// clients answer from a local handler that counts the calls: a dry run must make none.
/// </summary>
public sealed class ScheduledDryRunWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>Set to 1 to keep the image and the request of the dry run after the test, to look at them.</summary>
    public const string KeepOutputVariable = "DOTDOJO_DIFFUSION_KEEP_DRY_RUN";

    /// <summary>A cron expression that only fires in 2099: the scheduler holds the job, the test triggers it.</summary>
    public const string NeverSchedule = "0 0 0 1 1 ? 2099";

    private readonly MsSqlContainer _dbContainer =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU27-ubuntu-22.04").Build();

    /// <summary>08:30 in Brussels on a Tuesday, the time of a scheduled post.</summary>
    public static DateTime Now { get; } = new(2026, 12, 15, 7, 30, 0, DateTimeKind.Utc);

    /// <summary>Where the dry run writes: a folder of its own under the temporary folder.</summary>
    public string DryRunFolder { get; } = Path.Combine(Path.GetTempPath(), $"dotdojo-diffusion-dry-run-{Guid.NewGuid():N}");

    /// <summary>LinkedIn's OAuth endpoints: no call expected.</summary>
    public FakeLinkedIn OAuth { get; } = new();

    /// <summary>LinkedIn's Images and Posts APIs: no call expected.</summary>
    public FakeLinkedIn Api { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program reads the connection string before Build(): an environment variable is visible at that point.
        Environment.SetEnvironmentVariable("ConnectionStrings__Database", _dbContainer.GetConnectionString());
        CapturedLog.Install();

        // The rest is read through the options once the host is built: in memory, so nothing leaks to other tests.
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Diffusion:LinkedIn:Enabled"] = "true",
                ["Diffusion:LinkedIn:DryRun"] = "true",
                ["Diffusion:LinkedIn:Language"] = "fr",
                ["Diffusion:LinkedIn:Schedule"] = NeverSchedule,
                ["Diffusion:LinkedIn:ExpiryCheckSchedule"] = NeverSchedule,
                ["Diffusion:LinkedIn:DryRunOutputDirectory"] = DryRunFolder,
                ["Serilog:MinimumLevel:Override:Quartz"] = "Information"
            }));

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IDateTimeProvider>(new FixedClock(Now));
            services.AddHttpClient(nameof(ILinkedInOAuthClient)).ConfigurePrimaryHttpMessageHandler(() => OAuth);
            services.AddHttpClient(nameof(ILinkedInPublisher)).ConfigurePrimaryHttpMessageHandler(() => Api);
        });
    }

    public async Task InitializeAsync() => await _dbContainer.StartAsync();

    public new async Task DisposeAsync()
    {
        // The host first: its Quartz jobs stop before the database goes away.
        await base.DisposeAsync();
        await _dbContainer.StopAsync();

        if (Environment.GetEnvironmentVariable(KeepOutputVariable) != "1" && Directory.Exists(DryRunFolder))
        {
            Directory.Delete(DryRunFolder, recursive: true);
        }
    }
}

/// <summary>A clock stopped at one instant.</summary>
public sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
{
    public DateTime UtcNow { get; } = utcNow;
}

/// <summary>
/// The scheduled dry run starts its own host. It runs alone: the connection string goes through an environment
/// variable, which a host of another collection built at the same time would read.
/// </summary>
[CollectionDefinition(nameof(ScheduledDryRunCollection), DisableParallelization = true)]
public sealed class ScheduledDryRunCollection : ICollectionFixture<ScheduledDryRunWebAppFactory>;

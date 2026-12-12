using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.MsSql;

namespace DotDojo.IntegrationTests.Abstractions;

/// <summary>The whole API in memory, every module included, against a throwaway SQL Server 2022 container.</summary>
public sealed class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _dbContainer =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU27-ubuntu-22.04").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program reads the connection string before Build(): environment variables are visible at that point.
        Environment.SetEnvironmentVariable("ConnectionStrings__Database", _dbContainer.GetConnectionString());

        // Outboxes and inboxes every second, with large batches, so a flow across modules takes seconds.
        foreach (string module in new[] { "Questions", "Sessions", "Progression" })
        {
            foreach (string box in new[] { "Outbox", "Inbox" })
            {
                Environment.SetEnvironmentVariable($"{module}__{box}__IntervalInSeconds", "1");
                Environment.SetEnvironmentVariable($"{module}__{box}__BatchSize", "500");
            }
        }
    }

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _dbContainer.StopAsync();
        await base.DisposeAsync();
    }
}

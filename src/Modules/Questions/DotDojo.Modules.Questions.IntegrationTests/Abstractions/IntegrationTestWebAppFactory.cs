using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.MsSql;

namespace DotDojo.Modules.Questions.IntegrationTests.Abstractions;

/// <summary>The real API in memory, against a throwaway SQL Server 2022 container (same image as docker-compose).</summary>
public sealed class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _dbContainer =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU27-ubuntu-22.04").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program reads the connection string before Build(): environment variables are visible at that point.
        Environment.SetEnvironmentVariable("ConnectionStrings__Database", _dbContainer.GetConnectionString());

        // Process the outbox every second instead of every ten, so the tests do not wait.
        Environment.SetEnvironmentVariable("Questions__Outbox__IntervalInSeconds", "1");
        Environment.SetEnvironmentVariable("Questions__Inbox__IntervalInSeconds", "1");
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

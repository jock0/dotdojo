using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.MsSql;
using Testcontainers.RabbitMq;

namespace DotDojo.IntegrationTests.Abstractions;

/// <summary>
/// The whole API in memory, every module included, against throwaway SQL Server 2022 and RabbitMQ containers:
/// every flow across modules travels through the production transport (ADR 0009).
/// </summary>
public sealed class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string RabbitUser = "dotdojo";

    // A test container: the password guards nothing, it only has to be the same on both sides.
    private const string RabbitPassword = "integration-tests";

    private readonly MsSqlContainer _dbContainer =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU27-ubuntu-22.04").Build();

    private readonly RabbitMqContainer _rabbitContainer = new RabbitMqBuilder("rabbitmq:4.3.7-management")
        .WithUsername(RabbitUser)
        .WithPassword(RabbitPassword)
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program reads the connection string before Build(): environment variables are visible at that point.
        Environment.SetEnvironmentVariable("ConnectionStrings__Database", _dbContainer.GetConnectionString());

        Environment.SetEnvironmentVariable("Messaging__Transport", "RabbitMQ");
        Environment.SetEnvironmentVariable("Messaging__RabbitMQ__Host", _rabbitContainer.Hostname);
        Environment.SetEnvironmentVariable(
            "Messaging__RabbitMQ__Port",
            _rabbitContainer.GetMappedPublicPort(RabbitMqBuilder.RabbitMqPort).ToString(CultureInfo.InvariantCulture));
        Environment.SetEnvironmentVariable("Messaging__RabbitMQ__Username", RabbitUser);
        Environment.SetEnvironmentVariable("Messaging__RabbitMQ__Password", RabbitPassword);
        Environment.SetEnvironmentVariable("Messaging__RabbitMQ__UseTls", "false");

        // Outboxes and inboxes every second, with large batches, so a flow across modules takes seconds.
        foreach (string module in new[] { "Questions", "Sessions", "Progression" })
        {
            foreach (string box in new[] { "Outbox", "Inbox" })
            {
                Environment.SetEnvironmentVariable($"{module}__{box}__IntervalInSeconds", "1");
                Environment.SetEnvironmentVariable($"{module}__{box}__BatchSize", "500");
            }
        }

        // Every test calls from the same address: the answers of the question of the day must not reach its limit.
        Environment.SetEnvironmentVariable("Widget__AnswersPerMinute", "1000");
    }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_dbContainer.StartAsync(), _rabbitContainer.StartAsync());
    }

    public new async Task DisposeAsync()
    {
        await Task.WhenAll(_dbContainer.StopAsync(), _rabbitContainer.StopAsync());
        await base.DisposeAsync();
    }
}

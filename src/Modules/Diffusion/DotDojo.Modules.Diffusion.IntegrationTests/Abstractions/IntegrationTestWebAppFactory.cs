using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace DotDojo.Modules.Diffusion.IntegrationTests.Abstractions;

/// <summary>
/// The real API in memory, against a throwaway SQL Server 2022 container (same image as docker-compose). The card of
/// the question of the day is a fixed image: these tests check the posts, not the drawing.
/// </summary>
public sealed class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _dbContainer =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU27-ubuntu-22.04").Build();

    /// <summary>Where the dry runs of these tests write: a folder of their own under the temporary folder.</summary>
    public string DryRunFolder { get; } = Path.Combine(Path.GetTempPath(), $"dotdojo-diffusion-tests-{Guid.NewGuid():N}");

    /// <summary>The card source the host hands to Diffusion, counting its calls.</summary>
    public CountingCardSource Cards { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program reads the connection string before Build(): environment variables are visible at that point.
        Environment.SetEnvironmentVariable("ConnectionStrings__Database", _dbContainer.GetConnectionString());
        Environment.SetEnvironmentVariable("Diffusion__LinkedIn__DryRunOutputDirectory", DryRunFolder);

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(Cards);
            services.AddScoped<IQuestionOfTheDayCardSource>(sp => sp.GetRequiredService<CountingCardSource>());
        });
    }

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _dbContainer.StopAsync();
        await base.DisposeAsync();

        if (Directory.Exists(DryRunFolder))
        {
            Directory.Delete(DryRunFolder, recursive: true);
        }
    }
}

/// <summary>A fixed card of the question of the day, whose calls are counted: a second run must not ask again.</summary>
public sealed class CountingCardSource : IQuestionOfTheDayCardSource
{
    private int _calls;

    public int Calls => _calls;

    public Task<QuestionOfTheDayCard?> GetAsync(DateOnly day, string language, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _calls);

        return Task.FromResult<QuestionOfTheDayCard?>(
            new QuestionOfTheDayCard(new byte[] { 137, 80, 78, 71 }, "dotnet.csharp", "C#", "Senior", CardFormat.Landscape));
    }
}

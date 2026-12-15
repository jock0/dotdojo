using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Email;
using DotDojo.Common.Infrastructure.Email;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Application.Abstractions.Publishing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace DotDojo.Modules.Diffusion.IntegrationTests.Abstractions;

/// <summary>
/// The real API in memory, against a throwaway SQL Server 2022 container (same image as docker-compose). The card of
/// the question of the day is a fixed image: these tests check the posts, not the drawing. LinkedIn is a stubbed HTTP
/// handler (OAuth) and a WireMock server on a local port (images and posts), and the mails stay in memory: nothing
/// leaves the machine. The management port is on (8081), and every log
/// event of the site, at every level the configuration lets through, is captured.
/// </summary>
public sealed class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const int PublicPort = 8080;
    public const int ManagementPort = 8081;
    public const string ClientId = "test-client-id";
    public const string ClientSecret = "test-client-secret-value";

    private readonly MsSqlContainer _dbContainer =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU27-ubuntu-22.04").Build();

    /// <summary>Where the dry runs of these tests write: a folder of their own under the temporary folder.</summary>
    public string DryRunFolder { get; } = Path.Combine(Path.GetTempPath(), $"dotdojo-diffusion-tests-{Guid.NewGuid():N}");

    /// <summary>The card source the host hands to Diffusion, counting its calls.</summary>
    public CountingCardSource Cards { get; } = new();

    /// <summary>LinkedIn's OAuth endpoints, as an HTTP handler.</summary>
    public FakeLinkedIn LinkedIn { get; } = new();

    /// <summary>LinkedIn's REST API (images and posts), as a WireMock server.</summary>
    public FakeLinkedInApi LinkedInApi { get; } = new();

    /// <summary>What the buttons of the management page read: off by default, as in production; a test switches it on.</summary>
    public SwitchablePublicationSettings Publication { get; } = new();

    /// <summary>The mails the site would have sent.</summary>
    public InMemoryEmailSender Emails { get; } = new();

    /// <summary>The clock of the site: the real time, moved forward when a test needs it.</summary>
    public ShiftableClock Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program reads the connection string before Build(): environment variables are visible at that point.
        Environment.SetEnvironmentVariable("ConnectionStrings__Database", _dbContainer.GetConnectionString());
        Environment.SetEnvironmentVariable("Diffusion__LinkedIn__DryRunOutputDirectory", DryRunFolder);
        Environment.SetEnvironmentVariable("Diffusion__Management__Port", "8081");
        Environment.SetEnvironmentVariable("Diffusion__LinkedIn__ClientId", ClientId);
        Environment.SetEnvironmentVariable("Diffusion__LinkedIn__ClientSecret", ClientSecret);
        Environment.SetEnvironmentVariable("Diffusion__LinkedIn__ImageAvailabilityAttempts", "3");
        Environment.SetEnvironmentVariable("Diffusion__LinkedIn__ImageAvailabilityDelay", "00:00:00.050");
        Environment.SetEnvironmentVariable("Diffusion__LinkedIn__ImageReadyFallbackDelaySeconds", "1");
        CapturedLog.Install();

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(Cards);
            services.AddScoped<IQuestionOfTheDayCardSource>(sp => sp.GetRequiredService<CountingCardSource>());
            services.AddSingleton<IEmailSender>(Emails);
            services.AddSingleton<IDateTimeProvider>(Clock);
            services.AddHttpClient(nameof(ILinkedInOAuthClient)).ConfigurePrimaryHttpMessageHandler(() => LinkedIn);
            services.AddHttpClient(nameof(ILinkedInPublisher)).ConfigurePrimaryHttpMessageHandler(LinkedInApi.Redirect);
            services.AddSingleton<IPublicationSettings>(Publication);
        });
    }

    public async Task InitializeAsync()
    {
        LinkedInApi.Start();
        await _dbContainer.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _dbContainer.StopAsync();
        await base.DisposeAsync();
        LinkedInApi.Dispose();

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

/// <summary>The settings of the buttons of the management page, switched on by the tests that need it.</summary>
public sealed class SwitchablePublicationSettings : IPublicationSettings
{
    public bool Enabled { get; set; }

    public string Language => "fr";

    public Uri PublicBaseUrl { get; } = new("https://dotdojo.maconsult.ltd");
}

/// <summary>The real time, plus an offset a test sets to make a state or a token expire.</summary>
public sealed class ShiftableClock : IDateTimeProvider
{
    public TimeSpan Offset { get; set; }

    public DateTime UtcNow => DateTime.UtcNow + Offset;
}

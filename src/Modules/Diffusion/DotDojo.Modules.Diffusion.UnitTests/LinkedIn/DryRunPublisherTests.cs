using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;
using DotDojo.Modules.Diffusion.UnitTests.Abstractions;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace DotDojo.Modules.Diffusion.UnitTests.LinkedIn;

public sealed class DryRunPublisherTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"dotdojo-dry-run-{Guid.NewGuid():N}");

    private static readonly LinkedInPostDraft Draft = new(
        new DateOnly(2026, 12, 15),
        "fr",
        CardFormat.Landscape,
        @"Question du jour .NET · EF Core · Medior. {hashtag|\#|dotnet}",
        "Question du jour DotDojo",
        new byte[] { 137, 80, 78, 71 });

    [Fact]
    public async Task RecordAsync_Should_WriteTheImageAndTheRequest()
    {
        var logger = new ListLogger<DryRunPublisher>();

        await Publisher(logger).RecordAsync(Draft);

        (await File.ReadAllBytesAsync(Path.Combine(_folder, "dotdojo-linkedin-2026-12-15-fr-paysage.png")))
            .Should().Equal(137, 80, 78, 71);
        (await File.ReadAllTextAsync(Path.Combine(_folder, "dotdojo-linkedin-2026-12-15-fr-paysage.json")))
            .Should().Be(Draft.RequestBody());
    }

    [Fact]
    public async Task RecordAsync_Should_LogTheRequest_WithItsVersions_AndNoSecret()
    {
        var logger = new ListLogger<DryRunPublisher>();

        await Publisher(logger, clientSecret: "client-secret-value").RecordAsync(Draft);

        string line = logger.Lines.Should().ContainSingle().Subject;
        line.Should().Contain("POST https://api.linkedin.com/rest/posts")
            .And.Contain("LinkedIn-Version 202611")
            .And.Contain("X-Restli-Protocol-Version 2.0.0")
            .And.Contain("\"commentary\"")
            .And.Contain(_folder);
        line.Should().NotContainAny("client-secret-value", "Authorization", "Bearer");
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private DryRunPublisher Publisher(ListLogger<DryRunPublisher> logger, string clientSecret = "") =>
        new(
            Options.Create(new LinkedInOptions { DryRunOutputDirectory = _folder, ClientSecret = clientSecret }),
            logger);
}

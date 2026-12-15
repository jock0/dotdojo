using System.Text.Json;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using FluentAssertions;

namespace DotDojo.Modules.Diffusion.UnitTests.LinkedIn;

public class LinkedInPostDraftTests
{
    private static readonly LinkedInPostDraft Draft = new(
        new DateOnly(2026, 12, 15),
        "fr",
        CardFormat.Square,
        @"Question du jour .NET · C\# · Senior. {hashtag|\#|dotnet}",
        "Question du jour DotDojo",
        new byte[] { 137, 80, 78, 71 });

    [Fact]
    public void RequestBody_Should_BeAPublicPost_OnTheMainFeed_WithTheImage()
    {
        using var body = JsonDocument.Parse(Draft.RequestBody());
        JsonElement root = body.RootElement;

        root.GetProperty("author").GetString().Should().Be(LinkedInPostDraft.AuthorPlaceholder);
        root.GetProperty("commentary").GetString().Should().Be(Draft.Commentary);
        root.GetProperty("visibility").GetString().Should().Be("PUBLIC");
        root.GetProperty("distribution").GetProperty("feedDistribution").GetString().Should().Be("MAIN_FEED");
        root.GetProperty("content").GetProperty("media").GetProperty("id").GetString().Should().Be(LinkedInPostDraft.ImagePlaceholder);
        root.GetProperty("content").GetProperty("media").GetProperty("altText").GetString().Should().Be(Draft.AltText);
        root.GetProperty("lifecycleState").GetString().Should().Be("PUBLISHED");
    }

    [Fact]
    public void RequestBody_Should_CarryNoToken()
    {
        string body = Draft.RequestBody();

        body.Should().NotContainAny("Authorization", "Bearer", "access_token", "token");
    }

    [Fact]
    public void RequestBody_Should_StayReadable()
    {
        Draft.RequestBody().Should().Contain("Question du jour .NET · C").And.NotContain("\\u00B7");
    }

    [Fact]
    public void FileName_Should_NameTheDayLanguageAndFormat()
    {
        Draft.FileName.Should().Be("dotdojo-linkedin-2026-12-15-fr-carre");
        (Draft with { Format = CardFormat.Landscape, Language = "en" }).FileName.Should().Be("dotdojo-linkedin-2026-12-15-en-paysage");
    }
}

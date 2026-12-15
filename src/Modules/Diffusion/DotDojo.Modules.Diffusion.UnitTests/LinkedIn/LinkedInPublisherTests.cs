using System.Net;
using System.Text.Json;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Application.Connections;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using DotDojo.Modules.Diffusion.Infrastructure;
using DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;
using DotDojo.Modules.Diffusion.UnitTests.Abstractions;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DotDojo.Modules.Diffusion.UnitTests.LinkedIn;

/// <summary>
/// The publisher as the module registers it (typed HTTP client, Polly), against a stubbed LinkedIn, every log line of
/// every level captured. The retries wait no time here, apart from what Retry-After asks for.
/// </summary>
public sealed class LinkedInPublisherTests : IDisposable
{
    private const string Token = "publish-token-value";
    private const string Author = "urn:li:person:member";
    private const string Image = "urn:li:image:C4E10AQFoyyAjHPMQuQ";
    private const string UploadUrl = "https://www.linkedin.com/dms-uploads/C4E10AQFoyyAjHPMQuQ/uploaded-image/0?ca=vector_ads&sync=0";
    private const string PostUrn = "urn:li:share:7000000000000000001";

    private static readonly string StatusUrl = $"{LinkedInPublisher.ImagesEndpoint}/{Uri.EscapeDataString(Image)}";

    private static readonly LinkedInPostDraft Draft = new(
        new DateOnly(2026, 12, 15),
        "fr",
        CardFormat.Landscape,
        @"Question du jour .NET · C\# · Senior. {hashtag|\#|dotnet}",
        "La question du jour",
        new byte[] { 137, 80, 78, 71 });

    private readonly StubLinkedIn _linkedIn = new();
    private readonly CapturingLoggerProvider _logs = new();
    private readonly ServiceProvider _services;
    private StubLinkedIn? _last;
    private CapturingLoggerProvider? _lastLogs;

    public LinkedInPublisherTests()
    {
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(_logs));
        services.AddOptions<LinkedInOptions>().Configure(o =>
        {
            o.ApiVersion = "202611";
            o.ImageAvailabilityAttempts = 3;
            o.ImageAvailabilityDelay = TimeSpan.Zero;
        });
        services.AddLinkedInPublisher(TimeSpan.Zero).ConfigurePrimaryHttpMessageHandler(() => _linkedIn);
        _services = services.BuildServiceProvider();
    }

    private ILinkedInPublisher Publisher => _services.GetRequiredService<ILinkedInPublisher>();

    public void Dispose() => _services.Dispose();

    private static string InitializeJson => $$$"""{"value":{"uploadUrlExpiresAt":1650567510704,"uploadUrl":"{{{UploadUrl}}}","image":"{{{Image}}}"}}""";

    private static HttpResponseMessage Created() =>
        new(HttpStatusCode.Created) { Headers = { { "x-restli-id", PostUrn } } };

    private static HttpResponseMessage TooMany(int retryAfterSeconds)
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(retryAfterSeconds));
        return response;
    }

    private void Succeeding() =>
        _linkedIn
            .Answer(LinkedInPublisher.ImagesEndpoint, HttpStatusCode.OK, InitializeJson)
            .Answer("https://www.linkedin.com/dms-uploads/C4E10AQFoyyAjHPMQuQ/uploaded-image/0", HttpStatusCode.Created)
            .Answer(StatusUrl, HttpStatusCode.OK, """{"id":"urn:li:image:C4E10AQFoyyAjHPMQuQ","status":"AVAILABLE"}""")
            .Answer(LinkedInPublisher.PostsEndpoint, Created);

    [Fact]
    public async Task APublication_Should_UploadTheImage_WaitForIt_ThenPost_WithTheHeadersOfTheApi()
    {
        Succeeding();

        Result<string> result = await Publisher.PublishAsync(Token, Author, Draft);

        result.Value.Should().Be(PostUrn);
        _linkedIn.Requests.Select(r => $"{r.Method} {r.Uri.AbsolutePath}").Should().Equal(
            "POST /rest/images",
            "PUT /dms-uploads/C4E10AQFoyyAjHPMQuQ/uploaded-image/0",
            "GET /rest/images/urn%3Ali%3Aimage%3AC4E10AQFoyyAjHPMQuQ",
            "POST /rest/posts");
        _linkedIn.Requests[0].Uri.Query.Should().Be("?action=initializeUpload");
        _linkedIn.Requests.Should().OnlyContain(r => r.Authorization == $"Bearer {Token}");
        foreach (int rest in new[] { 0, 2, 3 })
        {
            _linkedIn.Headers[rest]["LinkedIn-Version"].Should().Be("202611");
            _linkedIn.Headers[rest]["X-Restli-Protocol-Version"].Should().Be("2.0.0");
        }

        JsonDocument.Parse(_linkedIn.Requests[0].Body).RootElement
            .GetProperty("initializeUploadRequest").GetProperty("owner").GetString().Should().Be(Author);

        JsonElement post = JsonDocument.Parse(_linkedIn.Requests[3].Body).RootElement;
        post.GetProperty("author").GetString().Should().Be(Author);
        post.GetProperty("commentary").GetString().Should().Be(Draft.Commentary);
        post.GetProperty("visibility").GetString().Should().Be("PUBLIC");
        post.GetProperty("distribution").GetProperty("feedDistribution").GetString().Should().Be("MAIN_FEED");
        post.GetProperty("distribution").GetProperty("targetEntities").GetArrayLength().Should().Be(0);
        post.GetProperty("distribution").GetProperty("thirdPartyDistributionChannels").GetArrayLength().Should().Be(0);
        post.GetProperty("content").GetProperty("media").GetProperty("id").GetString().Should().Be(Image);
        post.GetProperty("content").GetProperty("media").GetProperty("altText").GetString().Should().Be(Draft.AltText);
        post.GetProperty("lifecycleState").GetString().Should().Be("PUBLISHED");
        post.GetProperty("isReshareDisabledByAuthor").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task A429_Should_BeRetried_AfterTheWaitOfRetryAfter()
    {
        _linkedIn.Answer(LinkedInPublisher.ImagesEndpoint, () => TooMany(1));
        Succeeding();

        Result<string> result = await Publisher.PublishAsync(Token, Author, Draft);

        result.IsSuccess.Should().BeTrue();
        _linkedIn.CallsTo(LinkedInPublisher.ImagesEndpoint).Should().Be(2);
        (_linkedIn.Times[1] - _linkedIn.Times[0]).Should().BeGreaterThanOrEqualTo(
            TimeSpan.FromMilliseconds(950),
            "the base delay is zero here: only Retry-After makes the client wait");
    }

    [Fact]
    public async Task A429_AskingForMoreThanAMinute_Should_NotBeRetried()
    {
        _linkedIn.Answer(LinkedInPublisher.ImagesEndpoint, () => TooMany(3600));

        Result<string> result = await Publisher.PublishAsync(Token, Author, Draft);

        result.Error.Code.Should().Be("Diffusion.LinkedIn.RateLimited");
        _linkedIn.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task A5xx_BeforeThePost_Should_BeRetried_ThreeTimesAtMost()
    {
        _linkedIn.Answer(LinkedInPublisher.ImagesEndpoint, HttpStatusCode.ServiceUnavailable);

        Result<string> result = await Publisher.PublishAsync(Token, Author, Draft);

        result.Error.Code.Should().Be("Diffusion.LinkedIn.ServerError");
        _linkedIn.CallsTo(LinkedInPublisher.ImagesEndpoint).Should().Be(1 + LinkedInPublisher.MaxRetryAttempts);
    }

    [Fact]
    public async Task A401_Should_FailAtOnce_AsARefusedToken()
    {
        _linkedIn.Answer(LinkedInPublisher.ImagesEndpoint, HttpStatusCode.Unauthorized);

        Result<string> result = await Publisher.PublishAsync(Token, Author, Draft);

        result.Error.Code.Should().Be(LinkedInErrors.TokenRefusedCode);
        _linkedIn.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task AnImageNeverAvailable_Should_FailAfterTheConfiguredChecks_WithoutPosting()
    {
        _linkedIn
            .Answer(LinkedInPublisher.ImagesEndpoint, HttpStatusCode.OK, InitializeJson)
            .Answer("https://www.linkedin.com/dms-uploads/C4E10AQFoyyAjHPMQuQ/uploaded-image/0", HttpStatusCode.Created)
            .Answer(StatusUrl, HttpStatusCode.OK, """{"status":"PROCESSING"}""");

        Result<string> result = await Publisher.PublishAsync(Token, Author, Draft);

        result.Error.Code.Should().Be("Diffusion.LinkedIn.ImageNotAvailable");
        _linkedIn.CallsTo(StatusUrl).Should().Be(3);
        _linkedIn.CallsTo(LinkedInPublisher.PostsEndpoint).Should().Be(0);
    }

    [Fact]
    public async Task A403OnTheImageStatus_Should_WaitTheConfiguredFallbackDelay_ThenPost()
    {
        Result<string> result = await PublisherWith(
            stub => stub
                .Answer(LinkedInPublisher.ImagesEndpoint, HttpStatusCode.OK, InitializeJson)
                .Answer("https://www.linkedin.com/dms-uploads/C4E10AQFoyyAjHPMQuQ/uploaded-image/0", HttpStatusCode.Created)
                .Answer(StatusUrl, HttpStatusCode.Forbidden)
                .Answer(LinkedInPublisher.PostsEndpoint, Created),
            fallbackDelaySeconds: 1);

        result.Value.Should().Be(PostUrn);
        _last!.CallsTo(StatusUrl).Should().Be(1, "a 403 is not read again");
        (_last.Times[3] - _last.Times[2]).Should().BeGreaterThanOrEqualTo(
            TimeSpan.FromMilliseconds(950),
            "Diffusion:LinkedIn:ImageReadyFallbackDelaySeconds is 1 here");
        _lastLogs!.Lines.Should().Contain(line =>
            line.StartsWith("Warning", StringComparison.Ordinal) &&
            line.Contains("image status not readable (403), fallback delay of 1 s", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnotherRefusalOfTheImageStatus_Should_StillFail()
    {
        Result<string> result = await PublisherWith(stub => stub
            .Answer(LinkedInPublisher.ImagesEndpoint, HttpStatusCode.OK, InitializeJson)
            .Answer("https://www.linkedin.com/dms-uploads/C4E10AQFoyyAjHPMQuQ/uploaded-image/0", HttpStatusCode.Created)
            .Answer(StatusUrl, HttpStatusCode.NotFound)
            .Answer(LinkedInPublisher.PostsEndpoint, Created));

        result.Error.Code.Should().Be("Diffusion.LinkedIn.Refused");
        _last!.CallsTo(LinkedInPublisher.PostsEndpoint).Should().Be(0);
    }

    [Fact]
    public async Task AnImageThatFailsProcessing_Should_StopAtOnce()
    {
        _linkedIn
            .Answer(LinkedInPublisher.ImagesEndpoint, HttpStatusCode.OK, InitializeJson)
            .Answer("https://www.linkedin.com/dms-uploads/C4E10AQFoyyAjHPMQuQ/uploaded-image/0", HttpStatusCode.Created)
            .Answer(StatusUrl, HttpStatusCode.OK, """{"status":"PROCESSING_FAILED"}""");

        Result<string> result = await Publisher.PublishAsync(Token, Author, Draft);

        result.Error.Code.Should().Be("Diffusion.LinkedIn.ImageProcessingFailed");
        _linkedIn.CallsTo(StatusUrl).Should().Be(1);
    }

    [Fact]
    public async Task AnUploadAddressOutsideLinkedIn_Should_NeverReceiveTheToken()
    {
        _linkedIn.Answer(
            LinkedInPublisher.ImagesEndpoint,
            HttpStatusCode.OK,
            $$$"""{"value":{"uploadUrl":"https://uploads.example.org/x","image":"{{{Image}}}"}}""");

        Result<string> result = await Publisher.PublishAsync(Token, Author, Draft);

        result.Error.Code.Should().Be("Diffusion.LinkedIn.UnexpectedResponse");
        _linkedIn.Requests.Should().ContainSingle("nothing goes to an address that is not LinkedIn's");
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task A5xx_OnTheCreationOfThePost_Should_NeverBeRetried_AndBeReportedAsUnknown(HttpStatusCode status)
    {
        Result<string> result = await PublisherWith(stub => stub
            .Answer(LinkedInPublisher.ImagesEndpoint, HttpStatusCode.OK, InitializeJson)
            .Answer("https://www.linkedin.com/dms-uploads/C4E10AQFoyyAjHPMQuQ/uploaded-image/0", HttpStatusCode.Created)
            .Answer(StatusUrl, HttpStatusCode.OK, """{"status":"AVAILABLE"}""")
            .Answer(LinkedInPublisher.PostsEndpoint, status));

        result.Error.Code.Should().Be(LinkedInErrors.PostOutcomeUnknownCode);
        _last!.CallsTo(LinkedInPublisher.PostsEndpoint).Should().Be(1, "a 5xx may come after the post was created");
    }

    [Fact]
    public async Task A429_OnTheCreationOfThePost_Should_BeRetried_ItWasNotHandled()
    {
        Result<string> result = await PublisherWith(stub => stub
            .Answer(LinkedInPublisher.ImagesEndpoint, HttpStatusCode.OK, InitializeJson)
            .Answer("https://www.linkedin.com/dms-uploads/C4E10AQFoyyAjHPMQuQ/uploaded-image/0", HttpStatusCode.Created)
            .Answer(StatusUrl, HttpStatusCode.OK, """{"status":"AVAILABLE"}""")
            .Answer(LinkedInPublisher.PostsEndpoint, () => TooMany(0))
            .Answer(LinkedInPublisher.PostsEndpoint, Created));

        result.Value.Should().Be(PostUrn);
        _last!.CallsTo(LinkedInPublisher.PostsEndpoint).Should().Be(2);
    }

    [Fact]
    public async Task ALostAnswer_OnTheCreationOfThePost_Should_NeverBeRetried_AndBeReportedAsUnknown()
    {
        Result<string> result = await PublisherWith(stub => stub
            .Answer(LinkedInPublisher.ImagesEndpoint, HttpStatusCode.OK, InitializeJson)
            .Answer("https://www.linkedin.com/dms-uploads/C4E10AQFoyyAjHPMQuQ/uploaded-image/0", HttpStatusCode.Created)
            .Answer(StatusUrl, HttpStatusCode.OK, """{"status":"AVAILABLE"}""")
            .Fail(LinkedInPublisher.PostsEndpoint));

        result.Error.Code.Should().Be(LinkedInErrors.PostOutcomeUnknownCode);
        _last!.CallsTo(LinkedInPublisher.PostsEndpoint).Should().Be(1);
    }

    [Fact]
    public async Task NoLogLine_OfAnyLevel_Should_HoldTheToken()
    {
        _linkedIn.Answer(LinkedInPublisher.ImagesEndpoint, () => TooMany(0));
        Succeeding();
        await Publisher.PublishAsync(Token, Author, Draft);
        await PublisherWith(stub => stub.Answer(LinkedInPublisher.ImagesEndpoint, HttpStatusCode.Unauthorized));

        IReadOnlyList<string> lines = [.. _logs.Lines, .. _lastLogs!.Lines];

        lines.Should().Contain(line => line.Contains("Polly", StringComparison.Ordinal), "the retries are logged");
        lines.Should().Contain(line => line.Contains("LinkedIn post created", StringComparison.Ordinal));
        lines.Should().NotContain(line => line.Contains("System.Net.Http.HttpClient", StringComparison.Ordinal));
        lines.Should().NotContain(line => line.Contains(Token, StringComparison.Ordinal));
        lines.Should().NotContain(line => line.Contains("ut=", StringComparison.Ordinal), "the upload address is signed");
    }

    // A publisher of its own, on a fresh stub: for the tests whose queues would mix with Succeeding.
    private async Task<Result<string>> PublisherWith(Action<StubLinkedIn> arrange, int fallbackDelaySeconds = 0)
    {
        _last = new StubLinkedIn();
        _lastLogs = new CapturingLoggerProvider();
        arrange(_last);

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(_lastLogs));
        services.AddOptions<LinkedInOptions>().Configure(o =>
        {
            o.ImageAvailabilityDelay = TimeSpan.Zero;
            o.ImageReadyFallbackDelaySeconds = fallbackDelaySeconds;
        });
        StubLinkedIn stub = _last;
        services.AddLinkedInPublisher(TimeSpan.Zero).ConfigurePrimaryHttpMessageHandler(() => stub);
        await using ServiceProvider provider = services.BuildServiceProvider();

        return await provider.GetRequiredService<ILinkedInPublisher>().PublishAsync(Token, Author, Draft);
    }
}

using System.Text.Json;
using System.Text.RegularExpressions;
using DotDojo.Common.Application.Email;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Data;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Application.Connections;
using DotDojo.Modules.Diffusion.Application.Posts.PublishQuestionOfTheDay;
using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Domain.Posts;
using DotDojo.Modules.Diffusion.Infrastructure.Database;
using DotDojo.Modules.Diffusion.IntegrationTests.Abstractions;
using DotDojo.Modules.Diffusion.Presentation.Management;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WireMock;

namespace DotDojo.Modules.Diffusion.IntegrationTests.Posts;

/// <summary>
/// The real publication against a fake LinkedIn (WireMock on a local port): the image, the post, the retries, the
/// failures, a rerun of the same day, « Publish now » on the management port, and the log. No call reaches LinkedIn.
/// </summary>
[Collection(nameof(IntegrationTestCollection))]
public sealed partial class PublishToLinkedInTests(IntegrationTestWebAppFactory factory) : IAsyncLifetime
{
    private const string Token = "integration-publish-token-value";
    private const string Author = "urn:li:person:publisher";
    private const int Public = IntegrationTestWebAppFactory.PublicPort;
    private const int Management = IntegrationTestWebAppFactory.ManagementPort;

    private static readonly Uri Site = new("https://dotdojo.maconsult.ltd");

    // Days of their own, apart from those of the other tests of the collection.
    private static int _nextDay;

    private readonly DateOnly _day = new DateOnly(2029, 1, 1).AddDays(Interlocked.Increment(ref _nextDay));

    public async Task InitializeAsync()
    {
        factory.LinkedInApi.Reset();
        factory.Clock.Offset = TimeSpan.Zero;
        factory.Publication.Enabled = false;
        await ConnectAsync();
    }

    public Task DisposeAsync()
    {
        factory.Clock.Offset = TimeSpan.Zero;
        factory.Publication.Enabled = false;
        return Task.CompletedTask;
    }

    [Fact]
    public async Task APublication_Should_UploadTheImage_WaitForIt_Post_AndKeepTheUrn()
    {
        factory.LinkedInApi.Succeeding();

        Result<PublishOutcome> result = await PublishAsync();

        result.Value.Should().Be(PublishOutcome.Published);
        DiffusionPost post = (await PostsAsync()).Should().ContainSingle().Subject;
        post.Status.Should().Be(PostStatus.Published);
        post.PostUrn.Should().Be(FakeLinkedInApi.PostUrn);

        IReadOnlyList<IRequestMessage> calls = factory.LinkedInApi.Requests;
        calls.Select(c => $"{c.Method} {c.AbsolutePath}").Should().Equal(
            "POST /rest/images",
            $"PUT {FakeLinkedInApi.UploadPath}",
            // WireMock shows the path decoded; the unit tests of the publisher check that the URN goes encoded.
            $"GET /rest/images/{FakeLinkedInApi.Image}",
            "POST /rest/posts");
        calls.Should().OnlyContain(c => Header(c, "Authorization") == $"Bearer {Token}");
        foreach (IRequestMessage rest in calls.Where(c => c.AbsolutePath.StartsWith("/rest/", StringComparison.Ordinal)))
        {
            Header(rest, "LinkedIn-Version").Should().Be("202611");
            Header(rest, "X-Restli-Protocol-Version").Should().Be("2.0.0");
        }

        JsonDocument.Parse(calls[0].Body!).RootElement.GetProperty("initializeUploadRequest").GetProperty("owner")
            .GetString().Should().Be(Author);
        JsonElement body = JsonDocument.Parse(calls[3].Body!).RootElement;
        body.GetProperty("author").GetString().Should().Be(Author);
        body.GetProperty("commentary").GetString().Should().StartWith(@"Question du jour .NET · C\# · Senior.");
        body.GetProperty("visibility").GetString().Should().Be("PUBLIC");
        body.GetProperty("distribution").GetProperty("feedDistribution").GetString().Should().Be("MAIN_FEED");
        body.GetProperty("content").GetProperty("media").GetProperty("id").GetString().Should().Be(FakeLinkedInApi.Image);
        body.GetProperty("content").GetProperty("media").GetProperty("altText").GetString().Should().NotBeNullOrEmpty();
        body.GetProperty("lifecycleState").GetString().Should().Be("PUBLISHED");
    }

    [Fact]
    public async Task ARerunOfThePublishedDay_Should_NeitherPostAgain_NorCallLinkedIn()
    {
        factory.LinkedInApi.Succeeding();
        await PublishAsync();
        int calls = factory.LinkedInApi.Requests.Count;

        Result<PublishOutcome> rerun = await PublishAsync();

        rerun.Value.Should().Be(PublishOutcome.AlreadyHandled);
        factory.LinkedInApi.Requests.Should().HaveCount(calls, "a day is posted once");
        (await PostsAsync()).Should().ContainSingle().Which.Status.Should().Be(PostStatus.Published);
    }

    [Fact]
    public async Task A401_Should_FailTheDay_AndAlert_WithoutRetry()
    {
        factory.LinkedInApi.InitializeUpload(() => FakeLinkedInApi.Status(401));
        int mails = factory.Emails.Messages.Count;

        Result<PublishOutcome> result = await PublishAsync();

        result.Error.Code.Should().Be(LinkedInErrors.TokenRefusedCode);
        factory.LinkedInApi.Requests.Should().ContainSingle("a refused token is never retried");
        DiffusionPost post = (await PostsAsync()).Should().ContainSingle().Subject;
        post.Status.Should().Be(PostStatus.Failed);
        post.Error.Should().Contain("401");
        EmailMessage alert = factory.Emails.Messages.Skip(mails).Should().ContainSingle().Subject;
        alert.Subject.Should().Contain("n'est pas parti").And.Contain("did not go out");
        alert.TextBody.Should().Contain("révoqué").And.Contain("revoked").And.NotContain(Token);
    }

    [Fact]
    public async Task A429ThenSuccess_OnTheImage_Should_WaitForRetryAfter_ThenPublish()
    {
        factory.LinkedInApi
            .InitializeUpload(() => FakeLinkedInApi.TooManyRequests(2), FakeLinkedInApi.Initialized)
            .Upload().ImageStatus("AVAILABLE").Posts();

        Result<PublishOutcome> result = await PublishAsync();

        result.Value.Should().Be(PublishOutcome.Published);
        IRequestMessage[] initialize = [.. factory.LinkedInApi.Requests.Where(r => r.AbsolutePath == "/rest/images" && r.Method == "POST")];
        initialize.Should().HaveCount(2);
        (initialize[1].DateTime - initialize[0].DateTime).Should().BeGreaterThanOrEqualTo(
            TimeSpan.FromMilliseconds(1950),
            "LinkedIn asked to wait two seconds");
        factory.LinkedInApi.CallsTo("POST", "/rest/posts").Should().Be(1);
    }

    [Fact]
    public async Task APersistent429_Should_FailTheDay_AfterTheRetries()
    {
        factory.LinkedInApi.InitializeUpload(() => FakeLinkedInApi.TooManyRequests(1));

        Result<PublishOutcome> result = await PublishAsync();

        result.Error.Code.Should().Be("Diffusion.LinkedIn.RateLimited");
        factory.LinkedInApi.CallsTo("POST", "/rest/images").Should().Be(4, "one call and three retries");
        factory.LinkedInApi.CallsTo("POST", "/rest/posts").Should().Be(0);
        (await PostsAsync()).Should().ContainSingle().Which.Status.Should().Be(PostStatus.Failed);
    }

    [Fact]
    public async Task AnImageNeverAvailable_Should_FailTheDay_WithoutPosting()
    {
        factory.LinkedInApi.InitializeUpload(FakeLinkedInApi.Initialized).Upload().ImageStatus("PROCESSING").Posts();

        Result<PublishOutcome> result = await PublishAsync();

        result.Error.Code.Should().Be("Diffusion.LinkedIn.ImageNotAvailable");
        factory.LinkedInApi.CallsTo("GET", "/rest/images/").Should().Be(3, "Diffusion:LinkedIn:ImageAvailabilityAttempts is 3 here");
        factory.LinkedInApi.CallsTo("POST", "/rest/posts").Should().Be(0);
        DiffusionPost post = (await PostsAsync()).Should().ContainSingle().Subject;
        post.Status.Should().Be(PostStatus.Failed);
        post.Error.Should().Contain("not AVAILABLE after 3 checks");
    }

    [Fact]
    public async Task PublishNow_Should_NotExist_OnThePublicPort()
    {
        factory.Publication.Enabled = true;
        factory.LinkedInApi.Succeeding();

        foreach (string path in new[] { LinkedInManagement.PublishPath, $"/en{LinkedInManagement.PublishPath}" })
        {
            Answer onPublic = await factory.Server.PostFormAsync(path, Public, new Dictionary<string, string>());
            Answer forgedHost = await factory.Server.PostFormAsync(path, Public, new Dictionary<string, string>(), hostPort: Management);

            onPublic.Status.Should().Be(404);
            forgedHost.Status.Should().Be(404, "a Host header naming the management port is not enough");
        }

        factory.LinkedInApi.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task PublishNow_WithoutTheAntiforgeryToken_Should_BeRefused_BeforeAnythingIsSent()
    {
        factory.Publication.Enabled = true;
        factory.LinkedInApi.Succeeding();
        (_, string cookie) = await PageAsync();

        Answer withoutToken = await factory.Server.PostFormAsync(LinkedInManagement.PublishPath, Management, new Dictionary<string, string>(), cookie: cookie);
        Answer forgedToken = await factory.Server.PostFormAsync(
            LinkedInManagement.PublishPath,
            Management,
            new Dictionary<string, string> { ["__RequestVerificationToken"] = "forged" },
            cookie: cookie);
        Answer withoutCookie = await factory.Server.PostFormAsync(
            LinkedInManagement.PublishPath,
            Management,
            new Dictionary<string, string> { ["__RequestVerificationToken"] = (await PageAsync()).Token });

        foreach (Answer refused in new[] { withoutToken, forgedToken, withoutCookie })
        {
            refused.Status.Should().Be(400);
            refused.Body.Should().Contain("ne vient pas de la page de gestion");
        }

        factory.LinkedInApi.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task PublishNow_Should_PublishToday_ThenAnswerAlreadyHandled_TheSameDay()
    {
        // Today, for this test, is a day of its own: the clock moves to it.
        var target = new DateOnly(2031, 1, 1).AddDays(Interlocked.Increment(ref _nextDay)).ToDateTime(new TimeOnly(9, 0));
        factory.Clock.Offset = target - DateTime.UtcNow;
        await ConnectAsync();
        factory.Publication.Enabled = true;
        factory.LinkedInApi.Succeeding();

        (string token, string cookie) = await PageAsync();
        var form = new Dictionary<string, string> { ["__RequestVerificationToken"] = token };
        Answer first = await factory.Server.PostFormAsync(LinkedInManagement.PublishPath, Management, form, cookie: cookie);
        int calls = factory.LinkedInApi.Requests.Count;
        Answer second = await factory.Server.PostFormAsync($"/en{LinkedInManagement.PublishPath}", Management, form, cookie: cookie);

        first.Status.Should().Be(200);
        first.Body.Should().Contain("Le post du jour est publié sur LinkedIn.");
        second.Status.Should().Be(409);
        second.Body.Should().Contain("already handled: nothing was sent again");
        factory.LinkedInApi.Requests.Should().HaveCount(calls, "the second click calls nothing");
        factory.LinkedInApi.CallsTo("POST", "/rest/posts").Should().Be(1);

        List<DiffusionPost> today = await PostsAsync(DateOnly.FromDateTime(target));
        today.Should().ContainSingle().Which.PostUrn.Should().Be(FakeLinkedInApi.PostUrn);
    }

    [Fact]
    public async Task PublishNow_WhileThePublicationIsOff_Should_SendNothing()
    {
        factory.LinkedInApi.Succeeding();
        (string token, string cookie) = await PageAsync();

        Answer answer = await factory.Server.PostFormAsync(
            LinkedInManagement.PublishPath,
            Management,
            new Dictionary<string, string> { ["__RequestVerificationToken"] = token },
            cookie: cookie);

        answer.Status.Should().Be(409);
        answer.Body.Should().Contain("La publication est éteinte");
        factory.LinkedInApi.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task NoLogLine_OfAnyLevel_Should_EverHoldTheToken()
    {
        factory.LinkedInApi
            .InitializeUpload(() => FakeLinkedInApi.TooManyRequests(0), FakeLinkedInApi.Initialized)
            .Upload().ImageStatus("AVAILABLE").Posts();
        await PublishAsync();

        factory.LinkedInApi.Requests.Should().Contain(r => Header(r, "Authorization") == $"Bearer {Token}",
            "the token did go out, in its header");
        IReadOnlyList<string> lines = CapturedLog.Lines;
        lines.Should().Contain(line => line.Contains("LinkedIn post created", StringComparison.Ordinal),
            "the sink sees the log of the publisher");
        lines.Should().Contain(line => line.Contains("Polly", StringComparison.Ordinal) || line.Contains("OnRetry", StringComparison.Ordinal),
            "the retry is logged");
        lines.Should().NotContain(line => line.Contains(Token, StringComparison.Ordinal));
    }

    private async Task<Result<PublishOutcome>> PublishAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(new PublishQuestionOfTheDayCommand(_day, "fr", Site, DryRun: false));
    }

    // The single LinkedIn connection, valid for 30 more days by the clock of the site.
    private async Task ConnectAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        ILinkedInConnectionRepository connections = scope.ServiceProvider.GetRequiredService<ILinkedInConnectionRepository>();
        string protectedToken = scope.ServiceProvider.GetRequiredService<IAccessTokenProtector>().Protect(Token);
        DateTime now = factory.Clock.UtcNow;

        LinkedInConnection? connection = await connections.GetAsync(Channels.LinkedIn);
        if (connection is null)
        {
            connections.Add(LinkedInConnection.Connect(
                Channels.LinkedIn, Author, protectedToken, "w_member_social", now.AddDays(30), now));
        }
        else
        {
            connection.Reconnect(Author, protectedToken, "w_member_social", now.AddDays(30), now);
        }

        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
    }

    // The management page, with its form: the antiforgery token of the form and the cookie that goes with it.
    private async Task<(string Token, string Cookie)> PageAsync()
    {
        Answer page = await factory.Server.GetAsync(LinkedInManagement.PagePath, Management);
        page.Status.Should().Be(200);
        page.Body.Should().Contain($"<form method=\"post\" action=\"{LinkedInManagement.PublishPath}\">");

        string token = TokenField().Match(page.Body).Groups[1].Value;
        token.Should().NotBeEmpty();
        return (token, page.CookieStartingWith(".AspNetCore.Antiforgery.")!);
    }

    private Task<List<DiffusionPost>> PostsAsync() => PostsAsync(_day);

    private async Task<List<DiffusionPost>> PostsAsync(DateOnly day)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        DiffusionDbContext db = scope.ServiceProvider.GetRequiredService<DiffusionDbContext>();

        return await db.Posts.AsNoTracking().Where(p => p.QuestionDay == day).ToListAsync();
    }

    private static string? Header(IRequestMessage request, string name) =>
        request.Headers?.FirstOrDefault(h => h.Key.Equals(name, StringComparison.OrdinalIgnoreCase)) is { Key: not null } header
            ? string.Join(",", header.Value)
            : null;

    [GeneratedRegex("name=\"__RequestVerificationToken\" value=\"([^\"]+)\"")]
    private static partial Regex TokenField();
}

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
/// failures, a rerun of the same day, a real post over a dry run, the « Dry run » and « Publish for real » buttons of
/// the management port, and the log. No call reaches LinkedIn.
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
    public async Task A403OnTheImageStatus_Should_WaitTheFallbackDelay_ThenPost()
    {
        factory.LinkedInApi.InitializeUpload(FakeLinkedInApi.Initialized).Upload().ImageStatusRefused().Posts();

        Result<PublishOutcome> result = await PublishAsync();

        result.Value.Should().Be(PublishOutcome.Published);
        IReadOnlyList<IRequestMessage> calls = factory.LinkedInApi.Requests;
        factory.LinkedInApi.CallsTo("GET", "/rest/images/").Should().Be(1, "a 403 is not read again");
        factory.LinkedInApi.CallsTo("POST", "/rest/posts").Should().Be(1);
        (calls[3].DateTime - calls[2].DateTime).Should().BeGreaterThanOrEqualTo(
            TimeSpan.FromMilliseconds(950),
            "Diffusion:LinkedIn:ImageReadyFallbackDelaySeconds is 1 here");
        (await PostsAsync()).Should().ContainSingle().Which.PostUrn.Should().Be(FakeLinkedInApi.PostUrn);
        CapturedLog.Lines.Should().Contain(line =>
            line.StartsWith("Warning", StringComparison.Ordinal) &&
            line.Contains("image status not readable (403), fallback delay", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ConcurrentRealPublications_OfADryRunDay_Should_SendOnePostOnly()
    {
        factory.LinkedInApi.Succeeding();
        (await PublishAsync(dryRun: true)).Value.Should().Be(PublishOutcome.DryRun);

        Result<PublishOutcome>[] results = await Task.WhenAll(PublishAsync(), PublishAsync(), PublishAsync(), PublishAsync());

        results.Select(r => r.Value).Should().ContainSingle(outcome => outcome == PublishOutcome.Published);
        results.Select(r => r.Value).Where(outcome => outcome != PublishOutcome.Published)
            .Should().AllBeEquivalentTo(PublishOutcome.AlreadyHandled);
        factory.LinkedInApi.CallsTo("POST", "/rest/posts").Should().Be(1, "the conditional update lets one run take the row");
        DiffusionPost post = (await PostsAsync()).Should().ContainSingle().Subject;
        post.Status.Should().Be(PostStatus.Published);
        post.PostUrn.Should().Be(FakeLinkedInApi.PostUrn);
    }

    [Fact]
    public async Task ADryRunDay_Should_StillBlockASecondDryRun()
    {
        (await PublishAsync(dryRun: true)).Value.Should().Be(PublishOutcome.DryRun);

        (await PublishAsync(dryRun: true)).Value.Should().Be(PublishOutcome.AlreadyHandled);
        (await PostsAsync()).Should().ContainSingle().Which.Status.Should().Be(PostStatus.DryRun);
    }

    public static TheoryData<string> ButtonPaths => new()
    {
        LinkedInManagement.DryRunPath,
        $"/en{LinkedInManagement.DryRunPath}",
        LinkedInManagement.PublishPath,
        $"/en{LinkedInManagement.PublishPath}",
        LinkedInManagement.ConfirmPath,
        $"/en{LinkedInManagement.ConfirmPath}"
    };

    [Theory]
    [MemberData(nameof(ButtonPaths))]
    public async Task TheButtons_Should_NotExist_OnThePublicPort(string path)
    {
        factory.Publication.Enabled = true;
        factory.LinkedInApi.Succeeding();

        Answer onPublic = await factory.Server.PostFormAsync(path, Public, new Dictionary<string, string>());
        Answer forgedHost = await factory.Server.PostFormAsync(path, Public, new Dictionary<string, string>(), hostPort: Management);

        onPublic.Status.Should().Be(404);
        forgedHost.Status.Should().Be(404, "a Host header naming the management port is not enough");
        factory.LinkedInApi.Requests.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(ButtonPaths))]
    public async Task TheButtons_WithoutTheAntiforgeryToken_Should_BeRefused_BeforeAnythingIsDone(string path)
    {
        await MoveToADayOfItsOwnAsync();
        factory.Publication.Enabled = true;
        factory.LinkedInApi.Succeeding();
        (_, string cookie) = await PageAsync();

        Answer withoutToken = await factory.Server.PostFormAsync(path, Management, new Dictionary<string, string>(), cookie: cookie);
        Answer forgedToken = await factory.Server.PostFormAsync(path, Management, Form("forged"), cookie: cookie);
        Answer withoutCookie = await factory.Server.PostFormAsync(path, Management, Form((await PageAsync()).Token));

        foreach (Answer refused in new[] { withoutToken, forgedToken, withoutCookie })
        {
            refused.Status.Should().Be(400);
            refused.Body.Should().ContainAny("ne vient pas de la page de gestion", "does not come from the management page");
        }

        factory.LinkedInApi.Requests.Should().BeEmpty();
        (await PostsAsync(Today)).Should().BeEmpty("nothing is reserved");
    }

    [Fact]
    public async Task DryRun_ThenPublishForReal_Should_RehearseOnce_ThenConfirm_ThenPostOnce()
    {
        await MoveToADayOfItsOwnAsync();
        factory.Publication.Enabled = true;
        factory.LinkedInApi.Succeeding();
        (string token, string cookie) = await PageAsync();

        // Dry run: the files of the day, a DryRun row, nothing sent; a second click writes nothing.
        Answer dryRun = await factory.Server.PostFormAsync(LinkedInManagement.DryRunPath, Management, Form(token), cookie: cookie);
        Answer dryRunAgain = await factory.Server.PostFormAsync(LinkedInManagement.DryRunPath, Management, Form(token), cookie: cookie);

        dryRun.Status.Should().Be(200);
        dryRun.Body.Should().Contain("Essai fait");
        dryRunAgain.Status.Should().Be(409);
        dryRunAgain.Body.Should().Contain("déjà traité").And.Contain("été réécrit");
        Directory.GetFiles(factory.DryRunFolder, $"dotdojo-linkedin-{Today:yyyy-MM-dd}-fr-paysage.*").Should().HaveCount(2);
        (await PostsAsync(Today)).Should().ContainSingle().Which.Status.Should().Be(PostStatus.DryRun);
        factory.LinkedInApi.Requests.Should().BeEmpty();

        // Publish for real, first step: the confirmation page, nothing sent.
        Answer confirmation = await factory.Server.PostFormAsync(LinkedInManagement.PublishPath, Management, Form(token), cookie: cookie);

        confirmation.Status.Should().Be(200);
        confirmation.Body.Should().Contain("Tu vas publier pour de bon").And.Contain(", en fr.")
            .And.Contain("Question : C#, niveau Senior.").And.Contain("Texte du post : Question du jour .NET")
            .And.Contain($"action=\"{LinkedInManagement.ConfirmPath}\"").And.Contain("Confirmer la publication");
        factory.LinkedInApi.Requests.Should().BeEmpty("the confirmation page sends nothing");

        // Confirmed: the dry-run row is taken over and posted, once.
        var confirmed = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = TokenField().Match(confirmation.Body).Groups[1].Value,
            [LinkedInManagement.ConfirmationField] = ConfirmationValue().Match(confirmation.Body).Groups[1].Value
        };
        Answer published = await factory.Server.PostFormAsync(LinkedInManagement.ConfirmPath, Management, confirmed, cookie: cookie);
        Answer again = await factory.Server.PostFormAsync($"/en{LinkedInManagement.ConfirmPath}", Management, confirmed, cookie: cookie);

        published.Status.Should().Be(200);
        published.Body.Should().Contain("Le post du jour est publié sur LinkedIn.");
        again.Status.Should().Be(409);
        again.Body.Should().Contain("already handled: nothing was sent again");
        factory.LinkedInApi.CallsTo("POST", "/rest/posts").Should().Be(1);
        DiffusionPost post = (await PostsAsync(Today)).Should().ContainSingle().Subject;
        post.Status.Should().Be(PostStatus.Published);
        post.PostUrn.Should().Be(FakeLinkedInApi.PostUrn);
    }

    [Fact]
    public async Task TheConfirmation_Should_BeRequired_ToPublishForReal()
    {
        await MoveToADayOfItsOwnAsync();
        factory.Publication.Enabled = true;
        factory.LinkedInApi.Succeeding();
        (string token, string cookie) = await PageAsync();

        Answer withoutConfirmation = await factory.Server.PostFormAsync(LinkedInManagement.ConfirmPath, Management, Form(token), cookie: cookie);
        Answer forgedConfirmation = await factory.Server.PostFormAsync(
            LinkedInManagement.ConfirmPath,
            Management,
            new Dictionary<string, string> { ["__RequestVerificationToken"] = token, [LinkedInManagement.ConfirmationField] = $"{Today:yyyy-MM-dd}" },
            cookie: cookie);

        foreach (Answer refused in new[] { withoutConfirmation, forgedConfirmation })
        {
            refused.Status.Should().Be(400);
            refused.Body.Should().Contain("Cette confirmation a expiré");
        }

        factory.LinkedInApi.Requests.Should().BeEmpty();
        (await PostsAsync(Today)).Should().BeEmpty();
    }

    [Fact]
    public async Task PublishForReal_WhileThePublicationIsOff_Should_SendNothing()
    {
        await MoveToADayOfItsOwnAsync();
        factory.LinkedInApi.Succeeding();
        (string token, string cookie) = await PageAsync();

        Answer answer = await factory.Server.PostFormAsync(LinkedInManagement.PublishPath, Management, Form(token), cookie: cookie);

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

    // Today by the clock of the site: the day the buttons act on.
    private DateOnly Today => DateOnly.FromDateTime(factory.Clock.UtcNow);

    private static Dictionary<string, string> Form(string token) => new() { ["__RequestVerificationToken"] = token };

    private async Task<Result<PublishOutcome>> PublishAsync(bool dryRun = false)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(new PublishQuestionOfTheDayCommand(_day, "fr", Site, dryRun));
    }

    // The buttons act on today: the clock of the site moves to a day of this test's own, the connection with it.
    private async Task MoveToADayOfItsOwnAsync()
    {
        var target = new DateOnly(2031, 1, 1).AddDays(Interlocked.Increment(ref _nextDay)).ToDateTime(new TimeOnly(9, 0));
        factory.Clock.Offset = target - DateTime.UtcNow;
        await ConnectAsync();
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

    [GeneratedRegex("name=\"confirmation\" value=\"([^\"]+)\"")]
    private static partial Regex ConfirmationValue();
}

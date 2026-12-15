using DotDojo.Common.Application.Email;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using DotDojo.Modules.Diffusion.Application.Connections;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Application.Posts.PublishQuestionOfTheDay;
using DotDojo.Modules.Diffusion.Domain.Posts;
using DotDojo.Modules.Diffusion.UnitTests.Abstractions;
using FluentAssertions;

namespace DotDojo.Modules.Diffusion.UnitTests.Posts;

public class PublishQuestionOfTheDayCommandHandlerTests
{
    private static readonly DateOnly Day = new(2026, 12, 15);
    private static readonly Uri Site = new("https://dotdojo.maconsult.ltd");

    private static readonly QuestionOfTheDayCard Card =
        new(new byte[] { 137, 80, 78, 71 }, "dotnet.efcore", "EF Core", "Medior", CardFormat.Landscape);

    private static readonly DateTime Now = new(2026, 12, 15, 7, 30, 0, DateTimeKind.Utc);

    private readonly InMemoryPosts _posts = new();
    private readonly FakeDryRun _dryRun = new();
    private readonly InMemoryConnections _connections = new();
    private readonly FakeEmailSender _email = new();
    private readonly FakeLinkedInPublisher _linkedIn = new();
    private FakeCardSource _cards = new(Card);

    private PublishQuestionOfTheDayCommandHandler Handler() =>
        new(_posts, _posts, _cards, _dryRun, _linkedIn, _connections, new FakeProtector(), _email, new FixedClock(Now));

    private void Connect(DateTime expiresOnUtc, string protectedToken = "protected:nekot") =>
        _connections.Connection = LinkedInConnection.Connect(
            Channels.LinkedIn, "urn:li:person:member", protectedToken, "w_member_social", expiresOnUtc, Now.AddDays(-50));

    private Task<Result<PublishOutcome>> RunAsync(bool dryRun = true) =>
        Handler().Handle(new PublishQuestionOfTheDayCommand(Day, "fr", Site, dryRun), CancellationToken.None);

    [Fact]
    public async Task DryRun_Should_RecordThePost_AndMarkTheDayAsTried()
    {
        Result<PublishOutcome> result = await RunAsync();

        result.Value.Should().Be(PublishOutcome.DryRun);
        _posts.Saved.Should().ContainSingle().Which.Status.Should().Be(PostStatus.DryRun);
        _dryRun.Recorded.Should().ContainSingle()
            .Which.Commentary.Should().StartWith("Question du jour .NET · EF Core · Medior.");
        _dryRun.Recorded[0].Image.ToArray().Should().Equal(Card.Png.ToArray());
    }

    [Fact]
    public async Task ASecondRunOfTheSameDay_Should_SendNothing()
    {
        await RunAsync();

        Result<PublishOutcome> again = await RunAsync();

        again.Value.Should().Be(PublishOutcome.AlreadyHandled);
        _posts.Saved.Should().ContainSingle();
        _dryRun.Recorded.Should().ContainSingle("the second run neither draws nor records anything");
        _cards.Calls.Should().Be(1);
    }

    [Fact]
    public async Task AConcurrentRun_Should_LoseOnTheUniqueIndex_AndSendNothing()
    {
        _posts.ConflictOnNextSave = true;

        Result<PublishOutcome> result = await RunAsync();

        result.Value.Should().Be(PublishOutcome.AlreadyHandled);
        _dryRun.Recorded.Should().BeEmpty();
    }

    [Fact]
    public async Task AnEmptyBank_Should_ReserveNothing()
    {
        _cards = new FakeCardSource(null);

        Result<PublishOutcome> result = await RunAsync();

        result.Value.Should().Be(PublishOutcome.NoQuestion);
        _posts.Saved.Should().BeEmpty();
        _dryRun.Recorded.Should().BeEmpty();
    }

    [Fact]
    public async Task ADryRunThatCannotWrite_Should_MarkThePostAsFailed()
    {
        _dryRun.Failure = new IOException("disk full");

        Result<PublishOutcome> result = await RunAsync();

        result.Error.Code.Should().Be("Diffusion.DryRunFailed");
        DiffusionPost post = _posts.Saved.Should().ContainSingle().Subject;
        post.Status.Should().Be(PostStatus.Failed);
        post.Error.Should().Be("disk full");
    }

    [Fact]
    public async Task ARealPublication_WithAValidToken_Should_PostWithTheClearToken_AndKeepTheUrn()
    {
        Connect(Now.AddDays(10));

        Result<PublishOutcome> result = await RunAsync(dryRun: false);

        result.Value.Should().Be(PublishOutcome.Published);
        (string token, string author, LinkedInPostDraft draft) = _linkedIn.Published.Should().ContainSingle().Subject;
        token.Should().Be("token", "the protector gives back the clear token");
        author.Should().Be("urn:li:person:member");
        draft.Commentary.Should().StartWith("Question du jour .NET · EF Core · Medior.");
        DiffusionPost post = _posts.Saved.Should().ContainSingle().Subject;
        post.Status.Should().Be(PostStatus.Published);
        post.PostUrn.Should().Be("urn:li:share:7000000000000000001");
        _dryRun.Recorded.Should().BeEmpty();
        _email.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task ARealPublication_Should_TakeTheRowOfADryRunOver_AndPost()
    {
        Connect(Now.AddDays(10));
        await RunAsync(dryRun: true);

        Result<PublishOutcome> result = await RunAsync(dryRun: false);

        result.Value.Should().Be(PublishOutcome.Published);
        _linkedIn.Published.Should().ContainSingle();
        DiffusionPost post = _posts.Saved.Should().ContainSingle("the dry-run row is taken over, not duplicated").Subject;
        post.Status.Should().Be(PostStatus.Published);
        post.PostUrn.Should().Be("urn:li:share:7000000000000000001");
    }

    [Fact]
    public async Task ARealPublication_WithoutToken_OnADryRunDay_Should_FailThatRow()
    {
        await RunAsync(dryRun: true);

        Result<PublishOutcome> result = await RunAsync(dryRun: false);

        result.Error.Code.Should().Be("Diffusion.LinkedIn.NotConnected");
        _posts.Saved.Should().ContainSingle().Which.Status.Should().Be(PostStatus.Failed);
    }

    [Fact]
    public async Task ARealPublication_ThatLosesTheDryRunRow_Should_SendNothing()
    {
        Connect(Now.AddDays(10));
        await RunAsync(dryRun: true);
        _posts.ResumeLostOnNextTry = true;

        Result<PublishOutcome> result = await RunAsync(dryRun: false);

        result.Value.Should().Be(PublishOutcome.AlreadyHandled);
        _linkedIn.Published.Should().BeEmpty();
        _posts.Saved.Should().ContainSingle().Which.Status.Should().Be(PostStatus.DryRun);
    }

    [Fact]
    public async Task ASecondDryRun_OnADryRunDay_Should_WriteNothing()
    {
        await RunAsync(dryRun: true);

        Result<PublishOutcome> again = await RunAsync(dryRun: true);

        again.Value.Should().Be(PublishOutcome.AlreadyHandled);
        _dryRun.Recorded.Should().ContainSingle();
    }

    [Theory]
    [InlineData(PostStatus.Published)]
    [InlineData(PostStatus.Failed)]
    public async Task APublishedOrFailedDay_Should_BlockARealPublication(PostStatus status)
    {
        Connect(Now.AddDays(10));
        if (status == PostStatus.Failed)
        {
            _linkedIn.Answer = Result.Failure<string>(LinkedInErrors.RateLimited("POST /rest/posts"));
        }

        await RunAsync(dryRun: false);
        _posts.Saved.Should().ContainSingle().Which.Status.Should().Be(status);
        _linkedIn.Answer = "urn:li:share:7000000000000000002";

        Result<PublishOutcome> again = await RunAsync(dryRun: false);

        again.Value.Should().Be(PublishOutcome.AlreadyHandled);
        _linkedIn.Published.Should().ContainSingle();
    }

    [Fact]
    public async Task APlannedDay_Should_BlockEverything()
    {
        Connect(Now.AddDays(10));
        _posts.Add(DiffusionPost.Plan(Day, Channels.LinkedIn, "fr", Now));
        await _posts.SaveChangesAsync();

        (await RunAsync(dryRun: false)).Value.Should().Be(PublishOutcome.AlreadyHandled);
        (await RunAsync(dryRun: true)).Value.Should().Be(PublishOutcome.AlreadyHandled);
        _linkedIn.Published.Should().BeEmpty();
    }

    [Fact]
    public async Task APublishedDay_Should_NeverBePostedAgain()
    {
        Connect(Now.AddDays(10));
        await RunAsync(dryRun: false);

        Result<PublishOutcome> rerun = await RunAsync(dryRun: false);

        rerun.Value.Should().Be(PublishOutcome.AlreadyHandled);
        _linkedIn.Published.Should().ContainSingle();
    }

    [Fact]
    public async Task ARefusalOfLinkedIn_Should_FailTheDay_AndAlert_WithoutTheToken()
    {
        Connect(Now.AddDays(10));
        _linkedIn.Answer = Result.Failure<string>(LinkedInErrors.TokenRefused("POST /rest/images?action=initializeUpload"));

        Result<PublishOutcome> result = await RunAsync(dryRun: false);
        Result<PublishOutcome> rerun = await RunAsync(dryRun: false);

        result.Error.Code.Should().Be(LinkedInErrors.TokenRefusedCode);
        rerun.Value.Should().Be(PublishOutcome.AlreadyHandled);
        DiffusionPost post = _posts.Saved.Should().ContainSingle().Subject;
        post.Status.Should().Be(PostStatus.Failed);
        post.Error.Should().Contain("401");
        EmailMessage alert = _email.Sent.Should().ContainSingle().Subject;
        alert.TextBody.Should().Contain("révoqué").And.Contain("revoked").And.NotContain("token-value");
        _linkedIn.Published.Should().ContainSingle("a failed day is never tried again");
    }

    [Fact]
    public async Task AnUnknownOutcome_Should_FailTheDay_AndSayThePostMayExist()
    {
        Connect(Now.AddDays(10));
        _linkedIn.Answer = Result.Failure<string>(LinkedInErrors.PostOutcomeUnknown("TimeoutRejectedException"));

        Result<PublishOutcome> result = await RunAsync(dryRun: false);

        result.Error.Code.Should().Be(LinkedInErrors.PostOutcomeUnknownCode);
        _posts.Saved.Should().ContainSingle().Which.Status.Should().Be(PostStatus.Failed);
        EmailMessage alert = _email.Sent.Should().ContainSingle().Subject;
        alert.Subject.Should().Contain("peut-être parti").And.Contain("may have gone out");
    }

    [Fact]
    public async Task AnyOtherFailure_Should_AlertWithItsCode()
    {
        Connect(Now.AddDays(10));
        _linkedIn.Answer = Result.Failure<string>(LinkedInErrors.ImageNotAvailable(10, "PROCESSING"));

        await RunAsync(dryRun: false);

        _email.Sent.Should().ContainSingle()
            .Which.TextBody.Should().Contain("Diffusion.LinkedIn.ImageNotAvailable").And.Contain("n'est pas parti");
    }

    [Fact]
    public async Task ADryRun_WithoutToken_Should_StillRun_WithTheAuthorAsAPlaceholder()
    {
        Result<PublishOutcome> result = await RunAsync();

        result.Value.Should().Be(PublishOutcome.DryRun);
        _dryRun.Recorded.Should().ContainSingle()
            .Which.RequestBody().Should().Contain(LinkedInPostDraft.AuthorPlaceholder);
        _email.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task ARealPublication_WithAnExpiredToken_Should_FailTheDay_AlertOnce_AndNeverRetry()
    {
        Connect(Now.AddMinutes(-1));

        Result<PublishOutcome> first = await RunAsync(dryRun: false);
        Result<PublishOutcome> rerun = await RunAsync(dryRun: false);

        first.Error.Code.Should().Be("Diffusion.LinkedIn.TokenExpired");
        DiffusionPost post = _posts.Saved.Should().ContainSingle().Subject;
        post.Status.Should().Be(PostStatus.Failed);
        post.Error.Should().Contain("expired");
        rerun.Value.Should().Be(PublishOutcome.AlreadyHandled, "a failed day is never tried again");
        EmailMessage alert = _email.Sent.Should().ContainSingle().Subject;
        alert.Subject.Should().Contain("n'est pas parti").And.Contain("did not go out");
        alert.TextBody.Should().Contain("a expiré").And.Contain("expired").And.NotContain("token-value");
        _cards.Calls.Should().Be(0);
        _dryRun.Recorded.Should().BeEmpty();
    }

    [Fact]
    public async Task ARealPublication_WithoutToken_Should_FailTheDay_AndAlert()
    {
        Result<PublishOutcome> result = await RunAsync(dryRun: false);

        result.Error.Code.Should().Be("Diffusion.LinkedIn.NotConnected");
        _posts.Saved.Should().ContainSingle().Which.Status.Should().Be(PostStatus.Failed);
        _email.Sent.Should().ContainSingle()
            .Which.TextBody.Should().Contain("n'est pas connecté").And.Contain("is not connected");
    }

    [Fact]
    public async Task ARealPublication_WithATokenThatNoLongerDecrypts_Should_FailTheDay_AndAlert()
    {
        Connect(Now.AddDays(10), protectedToken: "written-with-lost-keys");

        Result<PublishOutcome> result = await RunAsync(dryRun: false);

        result.Error.Code.Should().Be("Diffusion.LinkedIn.TokenUnreadable");
        _posts.Saved.Should().ContainSingle().Which.Status.Should().Be(PostStatus.Failed);
        _email.Sent.Should().ContainSingle();
    }
}

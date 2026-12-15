using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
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

    private readonly InMemoryPosts _posts = new();
    private readonly FakeDryRun _dryRun = new();
    private FakeCardSource _cards = new(Card);

    private PublishQuestionOfTheDayCommandHandler Handler() =>
        new(_posts, _posts, _cards, _dryRun, new FixedClock(new DateTime(2026, 12, 15, 7, 30, 0, DateTimeKind.Utc)));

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
    public async Task ARealPublication_Should_BeRefused_UntilLinkedInIsConnected()
    {
        Result<PublishOutcome> result = await RunAsync(dryRun: false);

        result.Error.Code.Should().Be("Diffusion.PublishingUnavailable");
        _cards.Calls.Should().Be(0);
        _posts.Saves.Should().Be(0);
    }
}

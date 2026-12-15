using DotDojo.Modules.Diffusion.Domain.Posts;
using FluentAssertions;

namespace DotDojo.Modules.Diffusion.UnitTests.Posts;

public class DiffusionPostTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 7, 30, 0, DateTimeKind.Utc);
    private static readonly DateOnly Day = new(2026, 12, 15);

    [Fact]
    public void Plan_Should_ReserveTheDay()
    {
        var post = DiffusionPost.Plan(Day, Channels.LinkedIn, "fr", Now);

        post.Status.Should().Be(PostStatus.Planned);
        post.QuestionDay.Should().Be(Day);
        post.Channel.Should().Be("linkedin");
        post.CreatedOnUtc.Should().Be(Now);
        post.PostUrn.Should().BeNull();
        post.Error.Should().BeNull();
    }

    [Fact]
    public void RecordDryRun_Should_EndThePost()
    {
        var post = DiffusionPost.Plan(Day, Channels.LinkedIn, "fr", Now);

        post.RecordDryRun(Now.AddSeconds(2)).IsSuccess.Should().BeTrue();

        post.Status.Should().Be(PostStatus.DryRun);
        post.UpdatedOnUtc.Should().Be(Now.AddSeconds(2));
    }

    [Fact]
    public void RecordPublished_Should_KeepTheIdentifierOfThePost()
    {
        var post = DiffusionPost.Plan(Day, Channels.LinkedIn, "fr", Now);

        post.RecordPublished("urn:li:share:7", Now).IsSuccess.Should().BeTrue();

        post.Status.Should().Be(PostStatus.Published);
        post.PostUrn.Should().Be("urn:li:share:7");
    }

    [Fact]
    public void AnEndedPost_Should_NeverChangeAgain()
    {
        var post = DiffusionPost.Plan(Day, Channels.LinkedIn, "fr", Now);
        post.RecordDryRun(Now);

        post.RecordPublished("urn:li:share:7", Now).Error.Code.Should().Be("Diffusion.NotPlanned");
        post.RecordFailure("late", Now).IsFailure.Should().BeTrue();

        post.Status.Should().Be(PostStatus.DryRun);
        post.PostUrn.Should().BeNull();
    }

    [Fact]
    public void RecordFailure_Should_CutALongMessage()
    {
        var post = DiffusionPost.Plan(Day, Channels.LinkedIn, "fr", Now);

        post.RecordFailure(new string('x', DiffusionPost.ErrorMaxLength + 10), Now);

        post.Status.Should().Be(PostStatus.Failed);
        post.Error.Should().HaveLength(DiffusionPost.ErrorMaxLength);
    }
}

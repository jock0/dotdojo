using DotDojo.Common.Application.Email;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Data;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Application.Connections.CheckLinkedInTokenExpiry;
using DotDojo.Modules.Diffusion.Application.Posts.PublishQuestionOfTheDay;
using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Domain.Posts;
using DotDojo.Modules.Diffusion.Infrastructure.Database;
using DotDojo.Modules.Diffusion.IntegrationTests.Abstractions;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Modules.Diffusion.IntegrationTests.Connections;

/// <summary>The 60-day limit of the token, against the real database: the alert at J-7 and a post with an expired token.</summary>
[Collection(nameof(IntegrationTestCollection))]
public sealed class LinkedInTokenExpiryTests(IntegrationTestWebAppFactory factory)
{
    private static readonly Uri Site = new("https://dotdojo.maconsult.ltd");

    // Days of their own, apart from those of the dry-run tests.
    private static int _nextDay;

    private readonly DateOnly _day = new DateOnly(2028, 1, 1).AddDays(Interlocked.Increment(ref _nextDay));

    [Fact]
    public async Task APostWithAnExpiredToken_Should_FailTheDay_SendOneAlert_AndNeverRetry()
    {
        await SetConnectionAsync(expiresOnUtc: DateTime.UtcNow.AddHours(-1), alertSent: true);
        int mailsBefore = factory.Emails.Messages.Count;
        int cardsBefore = factory.Cards.Calls;

        Result<PublishOutcome> first = await SendAsync(new PublishQuestionOfTheDayCommand(_day, "fr", Site, DryRun: false));
        Result<PublishOutcome> rerun = await SendAsync(new PublishQuestionOfTheDayCommand(_day, "fr", Site, DryRun: false));

        first.Error.Code.Should().Be("Diffusion.LinkedIn.TokenExpired");
        rerun.Value.Should().Be(PublishOutcome.AlreadyHandled);

        DiffusionPost post = (await PostsAsync()).Should().ContainSingle().Subject;
        post.Status.Should().Be(PostStatus.Failed);
        post.Error.Should().StartWith("The LinkedIn token expired on");

        EmailMessage alert = factory.Emails.Messages.Skip(mailsBefore).Should().ContainSingle().Subject;
        alert.Subject.Should().Contain("n'est pas parti").And.Contain("did not go out");
        factory.Cards.Calls.Should().Be(cardsBefore, "nothing is drawn for a post that cannot go out");
    }

    [Fact]
    public async Task ADryRun_Should_StillWork_WithAnExpiredToken()
    {
        await SetConnectionAsync(expiresOnUtc: DateTime.UtcNow.AddHours(-1), alertSent: true);

        Result<PublishOutcome> result = await SendAsync(new PublishQuestionOfTheDayCommand(_day, "fr", Site, DryRun: true));

        result.Value.Should().Be(PublishOutcome.DryRun);
    }

    [Fact]
    public async Task TheDailyCheck_Should_MailTheAlertAtSevenDays_OnceForTheToken()
    {
        await SetConnectionAsync(expiresOnUtc: DateTime.UtcNow.AddDays(7).AddHours(-1), alertSent: false);
        int mailsBefore = factory.Emails.Messages.Count;

        Result<TokenExpiryCheck> first = await SendAsync(new CheckLinkedInTokenExpiryCommand());
        Result<TokenExpiryCheck> second = await SendAsync(new CheckLinkedInTokenExpiryCommand());

        first.Value.Alert.Should().Be(ExpiryAlert.Sent);
        first.Value.Connection.DaysLeft.Should().Be(7);
        second.Value.Alert.Should().Be(ExpiryAlert.AlreadySent);
        factory.Emails.Messages.Skip(mailsBefore).Should().ContainSingle()
            .Which.Subject.Should().Contain("expire dans 7 jours").And.Contain("expires in 7 days");
    }

    private async Task<Result<T>> SendAsync<T>(IRequest<Result<T>> request)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    // The single LinkedIn connection, set as the test needs it.
    private async Task SetConnectionAsync(DateTime expiresOnUtc, bool alertSent)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        ILinkedInConnectionRepository connections = scope.ServiceProvider.GetRequiredService<ILinkedInConnectionRepository>();
        string protectedToken = scope.ServiceProvider.GetRequiredService<IAccessTokenProtector>().Protect("expiry-test-token");
        DateTime now = DateTime.UtcNow;

        LinkedInConnection? connection = await connections.GetAsync(Channels.LinkedIn);
        if (connection is null)
        {
            connection = LinkedInConnection.Connect(
                Channels.LinkedIn, "urn:li:person:expiry", protectedToken, "w_member_social", expiresOnUtc, now);
            connections.Add(connection);
        }
        else
        {
            connection.Reconnect("urn:li:person:expiry", protectedToken, "w_member_social", expiresOnUtc, now);
        }

        if (alertSent)
        {
            connection.RecordExpiryAlert(now);
        }

        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
    }

    private async Task<List<DiffusionPost>> PostsAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        DiffusionDbContext db = scope.ServiceProvider.GetRequiredService<DiffusionDbContext>();

        return await db.Posts.AsNoTracking().Where(p => p.QuestionDay == _day).ToListAsync();
    }
}

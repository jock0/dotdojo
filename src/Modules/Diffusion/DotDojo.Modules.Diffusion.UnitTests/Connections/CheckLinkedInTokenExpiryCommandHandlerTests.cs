using DotDojo.Common.Application.Email;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Connections.CheckLinkedInTokenExpiry;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Domain.Posts;
using DotDojo.Modules.Diffusion.UnitTests.Abstractions;
using FluentAssertions;

namespace DotDojo.Modules.Diffusion.UnitTests.Connections;

public class CheckLinkedInTokenExpiryCommandHandlerTests
{
    // Connected on 15/12/2026 at 09:00 UTC: the token expires on 13/02/2027 at 09:00, J-7 is 06/02/2027 at 09:00.
    private static readonly DateTime ConnectedOn = new(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ExpiresOn = ConnectedOn.AddDays(60);

    private readonly InMemoryConnections _connections = new();
    private readonly InMemoryPosts _unitOfWork = new();
    private readonly FakeEmailSender _email = new();
    private readonly MovableClock _clock = new(ConnectedOn);

    public CheckLinkedInTokenExpiryCommandHandlerTests()
    {
        _connections.Connection = LinkedInConnection.Connect(
            Channels.LinkedIn, "urn:li:person:member", "protected:secret", "w_member_social", ExpiresOn, ConnectedOn);
    }

    private async Task<TokenExpiryCheck> CheckAt(DateTime utcNow)
    {
        _clock.UtcNow = utcNow;
        Result<TokenExpiryCheck> result =
            await new CheckLinkedInTokenExpiryCommandHandler(_connections, _unitOfWork, _email, _clock)
                .Handle(new CheckLinkedInTokenExpiryCommand(), CancellationToken.None);
        return result.Value;
    }

    [Fact]
    public async Task EightDaysBefore_Should_SendNothing()
    {
        TokenExpiryCheck check = await CheckAt(ExpiresOn.AddDays(-8));

        check.Alert.Should().Be(ExpiryAlert.NotDue);
        check.IsDue.Should().BeFalse();
        check.Connection.DaysLeft.Should().Be(8);
        _email.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task SevenDaysBefore_Should_SendTheAlert_OnlyOnce_ForThisToken()
    {
        TokenExpiryCheck first = await CheckAt(ExpiresOn.AddDays(-7));
        TokenExpiryCheck nextDay = await CheckAt(ExpiresOn.AddDays(-6));
        TokenExpiryCheck lastDay = await CheckAt(ExpiresOn.AddHours(-1));

        first.Alert.Should().Be(ExpiryAlert.Sent);
        first.IsDue.Should().BeTrue();
        first.Connection.DaysLeft.Should().Be(7);
        nextDay.Alert.Should().Be(ExpiryAlert.AlreadySent);
        lastDay.Alert.Should().Be(ExpiryAlert.AlreadySent);
        _email.Sent.Should().ContainSingle();
        _connections.Connection!.ExpiryAlertSentOnUtc.Should().Be(ExpiresOn.AddDays(-7));
    }

    [Fact]
    public async Task TheAlert_Should_BeBilingual_AndNeverQuoteTheToken()
    {
        await CheckAt(ExpiresOn.AddDays(-7));

        EmailMessage alert = _email.Sent.Single();
        alert.To.Should().BeNull("it goes to Email:DefaultTo, info@maconsult.ltd");
        alert.Subject.Should().Be(
            "DotDojo : le jeton LinkedIn expire dans 7 jours / DotDojo: the LinkedIn token expires in 7 days");
        alert.TextBody.Should().Contain("expire le 13 février 2027 à 09:00 UTC")
            .And.Contain("expires on February 13, 2027, 09:00 UTC")
            .And.Contain(LinkedInAlerts.LanguageSeparator)
            .And.Contain("urn:li:person:member")
            .And.NotContain("secret");
    }

    [Fact]
    public async Task AFailedSend_Should_NotCount_SoTheNextDayTriesAgain()
    {
        _email.Failing = true;
        TokenExpiryCheck failed = await CheckAt(ExpiresOn.AddDays(-7));
        _email.Failing = false;
        TokenExpiryCheck retried = await CheckAt(ExpiresOn.AddDays(-6));

        failed.Alert.Should().Be(ExpiryAlert.Failed);
        retried.Alert.Should().Be(ExpiryAlert.Sent);
        _email.Sent.Should().ContainSingle();
    }

    [Fact]
    public async Task AnExpiredTokenWithoutAlert_Should_SendOneAlert_SayingItExpired()
    {
        TokenExpiryCheck check = await CheckAt(ExpiresOn.AddDays(1));
        await CheckAt(ExpiresOn.AddDays(2));

        check.Alert.Should().Be(ExpiryAlert.Sent);
        check.Connection.Expired.Should().BeTrue();
        _email.Sent.Should().ContainSingle().Which.Subject.Should().Contain("a expiré").And.Contain("has expired");
    }

    [Fact]
    public async Task ANewToken_Should_GetItsOwnAlert()
    {
        await CheckAt(ExpiresOn.AddDays(-7));
        DateTime reconnectedOn = ExpiresOn.AddDays(-2);
        _connections.Connection!.Reconnect(
            "urn:li:person:member", "protected:new", "w_member_social", reconnectedOn.AddDays(60), reconnectedOn);

        await CheckAt(reconnectedOn.AddDays(53));

        _email.Sent.Should().HaveCount(2);
    }

    [Fact]
    public async Task WithoutConnection_Should_SendNothing()
    {
        _connections.Connection = null;

        TokenExpiryCheck check = await CheckAt(ExpiresOn);

        check.Connection.Connected.Should().BeFalse();
        check.Alert.Should().Be(ExpiryAlert.NotDue);
        _email.Sent.Should().BeEmpty();
    }
}

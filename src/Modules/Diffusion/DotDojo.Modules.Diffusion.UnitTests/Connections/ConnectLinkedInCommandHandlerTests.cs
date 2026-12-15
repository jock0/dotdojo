using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Application.Connections;
using DotDojo.Modules.Diffusion.Application.Connections.ConnectLinkedIn;
using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Domain.Posts;
using DotDojo.Modules.Diffusion.UnitTests.Abstractions;
using FluentAssertions;

namespace DotDojo.Modules.Diffusion.UnitTests.Connections;

public class ConnectLinkedInCommandHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc);

    private readonly FakeOAuthClient _linkedIn = new();
    private readonly InMemoryConnections _connections = new();
    private readonly InMemoryPosts _unitOfWork = new();

    private Task<Result<LinkedInConnectionView>> RunAsync(string code = "code-value") =>
        new ConnectLinkedInCommandHandler(_linkedIn, new FakeProtector(), _connections, _unitOfWork, new FixedClock(Now))
            .Handle(new ConnectLinkedInCommand(code), CancellationToken.None);

    [Fact]
    public async Task ASuccessfulExchange_Should_KeepTheAuthor_TheTokenEncrypted_AndItsExpiry()
    {
        Result<LinkedInConnectionView> result = await RunAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Author.Should().Be("urn:li:person:member-sub");
        result.Value.DaysLeft.Should().Be(60);
        _linkedIn.ExchangedCodes.Should().Equal("code-value");

        LinkedInConnection connection = _connections.Connection!;
        connection.Channel.Should().Be(Channels.LinkedIn);
        connection.ProtectedAccessToken.Should().NotContain("token-value").And.Be(FakeProtector.Encrypt("token-value"));
        connection.ExpiresOnUtc.Should().Be(Now.AddDays(60));
        connection.ExpiryAlertSentOnUtc.Should().BeNull();
        _unitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task ANewConnection_Should_ReplaceTheToken_AndAllowANewExpiryAlert()
    {
        var previous = LinkedInConnection.Connect(
            Channels.LinkedIn, "urn:li:person:old", "protected:old", "w_member_social", Now.AddDays(3), Now.AddDays(-57));
        previous.RecordExpiryAlert(Now.AddDays(-4));
        _connections.Connection = previous;

        await RunAsync();

        _connections.Connection.Should().BeSameAs(previous, "one connection per channel");
        previous.AuthorUrn.Should().Be("urn:li:person:member-sub");
        previous.ExpiresOnUtc.Should().Be(Now.AddDays(60));
        previous.ExpiryAlertSentOnUtc.Should().BeNull("the alert is once per token");
    }

    [Fact]
    public async Task ARefusedExchange_Should_SaveNothing()
    {
        _linkedIn.Grant = Result.Failure<LinkedInAccessGrant>(LinkedInErrors.ExchangeRefused(401, "invalid_request"));

        Result<LinkedInConnectionView> result = await RunAsync();

        result.Error.Code.Should().Be("Diffusion.LinkedIn.ExchangeRefused");
        _connections.Connection.Should().BeNull();
        _unitOfWork.Saves.Should().Be(0);
    }

    [Fact]
    public async Task ATokenWithoutTheRightToPost_Should_BeRefused()
    {
        _linkedIn.Grant = new LinkedInAccessGrant("token-value", TimeSpan.FromDays(60), "openid,profile");

        Result<LinkedInConnectionView> result = await RunAsync();

        result.Error.Code.Should().Be("Diffusion.LinkedIn.PublishScopeMissing");
        _connections.Connection.Should().BeNull();
    }

    [Theory]
    [InlineData("openid profile w_member_social")]
    [InlineData("email,openid,profile,w_member_social")]
    public void TheScope_Should_BeReadSeparatedBySpacesOrCommas(string scope)
    {
        new LinkedInAccessGrant("t", TimeSpan.FromDays(1), scope).CanPublish.Should().BeTrue();
    }

    [Fact]
    public void NeitherTheGrantNorTheCommand_Should_PrintASecret()
    {
        new LinkedInAccessGrant("token-value", TimeSpan.FromDays(60), "w_member_social").ToString()
            .Should().NotContain("token-value");
        new ConnectLinkedInCommand("code-value").ToString().Should().NotContain("code-value");
    }
}

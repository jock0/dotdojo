using System.Net;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Infrastructure;
using DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;
using DotDojo.Modules.Diffusion.Infrastructure.Management;
using DotDojo.Modules.Diffusion.UnitTests.Abstractions;
using FluentAssertions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;

namespace DotDojo.Modules.Diffusion.UnitTests.LinkedIn;

/// <summary>
/// The OAuth client as the module registers it (typed HTTP client, Polly, header redaction), against a stubbed
/// LinkedIn, every log line of every level captured.
/// </summary>
public sealed class LinkedInOAuthClientTests : IDisposable
{
    private const string ClientId = "client-id-value";
    private const string ClientSecret = "client-secret-value";
    private const string Code = "code-value";
    private const string Token = "token-value";

    private const string TokenJson = """{"access_token":"token-value","expires_in":5184000,"scope":"openid,profile,w_member_social"}""";

    private readonly StubLinkedIn _linkedIn = new();
    private readonly CapturingLoggerProvider _logs = new();
    private readonly ServiceProvider _services;

    public LinkedInOAuthClientTests()
    {
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(_logs));
        services.AddOptions<LinkedInOptions>().Configure(o =>
        {
            o.ClientId = ClientId;
            o.ClientSecret = ClientSecret;
        });
        services.AddOptions<ManagementOptions>().Configure(o => o.Port = 8081);
        services.AddLinkedInOAuthClient(TimeSpan.Zero).ConfigurePrimaryHttpMessageHandler(() => _linkedIn);
        _services = services.BuildServiceProvider();
    }

    private ILinkedInOAuthClient Client => _services.GetRequiredService<ILinkedInOAuthClient>();

    public void Dispose() => _services.Dispose();

    [Fact]
    public void TheAuthorizationUrl_Should_AskForTheThreeScopes_WithTheStateAndTheCallbackOnTheManagementPort()
    {
        Uri url = Client.AuthorizationUrl("state-value").Value;

        url.GetLeftPart(UriPartial.Path).Should().Be("https://www.linkedin.com/oauth/v2/authorization");
        Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(url.Query);
        query["response_type"].ToString().Should().Be("code");
        query["client_id"].ToString().Should().Be(ClientId);
        query["redirect_uri"].ToString().Should().Be("http://localhost:8081/diffusion/linkedin/callback");
        query["state"].ToString().Should().Be("state-value");
        query["scope"].ToString().Should().Be("openid profile w_member_social");
        url.Query.Should().NotContain(ClientSecret);
    }

    [Fact]
    public void WithoutTheAppSecrets_Should_RefuseToStart()
    {
        IServiceProvider services = new ServiceCollection()
            .AddLogging()
            .AddOptions()
            .AddLinkedInOAuthClient(TimeSpan.Zero).Services
            .BuildServiceProvider();

        Result<Uri> url = services.GetRequiredService<ILinkedInOAuthClient>().AuthorizationUrl("state-value");

        url.Error.Code.Should().Be("Diffusion.LinkedIn.NotConfigured");
    }

    [Fact]
    public async Task ASuccessfulExchange_Should_PostTheCodeWithTheSecret_AndReturnA60DayToken()
    {
        _linkedIn.Answer(LinkedInOAuthClient.TokenEndpoint, HttpStatusCode.OK, TokenJson);

        Result<LinkedInAccessGrant> grant = await Client.ExchangeCodeAsync(Code);

        grant.Value.AccessToken.Should().Be(Token);
        grant.Value.ExpiresIn.Should().Be(TimeSpan.FromDays(60));
        grant.Value.CanPublish.Should().BeTrue();
        (HttpMethod method, _, _, string body) = _linkedIn.Requests.Should().ContainSingle().Subject;
        method.Should().Be(HttpMethod.Post);
        Dictionary<string, StringValues> form = QueryHelpers.ParseQuery(body);
        form["grant_type"].ToString().Should().Be("authorization_code");
        form["code"].ToString().Should().Be(Code);
        form["client_id"].ToString().Should().Be(ClientId);
        form["client_secret"].ToString().Should().Be(ClientSecret);
        form["redirect_uri"].ToString().Should().Be("http://localhost:8081/diffusion/linkedin/callback");
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ATransientError_Should_BeRetried(HttpStatusCode transient)
    {
        _linkedIn
            .Answer(LinkedInOAuthClient.TokenEndpoint, transient)
            .Answer(LinkedInOAuthClient.TokenEndpoint, HttpStatusCode.OK, TokenJson);

        Result<LinkedInAccessGrant> grant = await Client.ExchangeCodeAsync(Code);

        grant.IsSuccess.Should().BeTrue();
        _linkedIn.CallsTo(LinkedInOAuthClient.TokenEndpoint).Should().Be(2);
    }

    [Fact]
    public async Task ARefusalOfLinkedIn_Should_NotBeRetried_AndKeepOnlyItsErrorCode()
    {
        _linkedIn.Answer(
            LinkedInOAuthClient.TokenEndpoint,
            HttpStatusCode.BadRequest,
            """{"error":"invalid_redirect_uri","error_description":"Unable to retrieve access token for code-value"}""");

        Result<LinkedInAccessGrant> grant = await Client.ExchangeCodeAsync(Code);

        grant.Error.Code.Should().Be("Diffusion.LinkedIn.ExchangeRefused");
        grant.Error.Description.Should().Contain("400").And.Contain("invalid_redirect_uri").And.NotContain(Code);
        _linkedIn.CallsTo(LinkedInOAuthClient.TokenEndpoint).Should().Be(1);
    }

    [Fact]
    public async Task AnUnreachableLinkedIn_Should_BeTriedThreeTimes_ThenReported()
    {
        _linkedIn.Fail(LinkedInOAuthClient.TokenEndpoint);

        Result<LinkedInAccessGrant> grant = await Client.ExchangeCodeAsync(Code);

        grant.Error.Code.Should().Be("Diffusion.LinkedIn.Unreachable");
        _linkedIn.CallsTo(LinkedInOAuthClient.TokenEndpoint).Should().Be(3);
    }

    [Fact]
    public async Task UserInfo_Should_SendTheTokenAsBearer_AndReturnTheSub()
    {
        _linkedIn.Answer(LinkedInOAuthClient.UserInfoEndpoint, HttpStatusCode.OK, """{"sub":"782bbtaQ","name":"Someone"}""");

        Result<string> member = await Client.GetMemberIdAsync(Token);

        member.Value.Should().Be("782bbtaQ");
        _linkedIn.Requests.Should().ContainSingle().Which.Authorization.Should().Be($"Bearer {Token}");
    }

    [Fact]
    public async Task ARefusedUserInfo_Should_BeReported_WithoutRetry()
    {
        _linkedIn.Answer(LinkedInOAuthClient.UserInfoEndpoint, HttpStatusCode.Unauthorized);

        Result<string> member = await Client.GetMemberIdAsync(Token);

        member.Error.Code.Should().Be("Diffusion.LinkedIn.UserInfoRefused");
        _linkedIn.CallsTo(LinkedInOAuthClient.UserInfoEndpoint).Should().Be(1);
    }

    [Fact]
    public async Task NoLogLine_OfAnyLevel_Should_HoldTheSecret_TheCode_OrTheToken()
    {
        _linkedIn
            .Answer(LinkedInOAuthClient.TokenEndpoint, HttpStatusCode.ServiceUnavailable)
            .Answer(LinkedInOAuthClient.TokenEndpoint, HttpStatusCode.OK, TokenJson)
            .Answer(LinkedInOAuthClient.UserInfoEndpoint, HttpStatusCode.InternalServerError)
            .Answer(LinkedInOAuthClient.UserInfoEndpoint, HttpStatusCode.Unauthorized);

        Client.AuthorizationUrl("state-value");
        await Client.ExchangeCodeAsync(Code);
        await Client.GetMemberIdAsync(Token);

        _logs.Lines.Should().Contain(line => line.Contains("Polly", StringComparison.Ordinal),
            "the retries are logged, at every level");
        _logs.Lines.Should().Contain(line => line.Contains("refused /v2/userinfo with status 401", StringComparison.Ordinal));
        _logs.Lines.Should().NotContain(line => line.Contains("System.Net.Http.HttpClient", StringComparison.Ordinal),
            "the HTTP client logging would hand the Authorization header to a structured logger");
        _logs.Lines.Should().NotContain(line =>
            line.Contains(ClientSecret, StringComparison.Ordinal) ||
            line.Contains(Code, StringComparison.Ordinal) ||
            line.Contains(Token, StringComparison.Ordinal));
    }
}

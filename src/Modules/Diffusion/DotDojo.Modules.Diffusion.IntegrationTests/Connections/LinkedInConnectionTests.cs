using System.Net;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Infrastructure.Database;
using DotDojo.Modules.Diffusion.IntegrationTests.Abstractions;
using DotDojo.Modules.Diffusion.Presentation.Management;
using FluentAssertions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Modules.Diffusion.IntegrationTests.Connections;

/// <summary>
/// The connection to LinkedIn through the management pages, against the real host: the port that serves them, the
/// state, the stubbed LinkedIn, the token in the database and the log.
/// </summary>
[Collection(nameof(IntegrationTestCollection))]
public sealed class LinkedInConnectionTests(IntegrationTestWebAppFactory factory) : IAsyncLifetime
{
    private const int Public = IntegrationTestWebAppFactory.PublicPort;
    private const int Management = IntegrationTestWebAppFactory.ManagementPort;
    private const string Code = "integration-authorization-code-value";

    public static TheoryData<string> ManagementPaths => new()
    {
        "/diffusion/linkedin",
        "/en/diffusion/linkedin",
        "/diffusion/linkedin/connect",
        "/en/diffusion/linkedin/connect",
        "/diffusion/linkedin/callback?code=x&state=y"
    };

    public Task InitializeAsync()
    {
        factory.LinkedIn.TokenStatus = HttpStatusCode.OK;
        factory.LinkedIn.Sub = "member-sub";
        factory.Clock.Offset = TimeSpan.Zero;
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        factory.Clock.Offset = TimeSpan.Zero;
        return Task.CompletedTask;
    }

    [Theory]
    [MemberData(nameof(ManagementPaths))]
    public async Task TheManagementPages_Should_NotExist_OnThePublicPort(string path)
    {
        Answer onPublic = await factory.Server.GetAsync(path, Public);
        Answer forgedHost = await factory.Server.GetAsync(path, Public, hostPort: Management);

        onPublic.Status.Should().Be(StatusCodes.NotFound);
        forgedHost.Status.Should().Be(StatusCodes.NotFound, "a Host header naming the management port is not enough");
        onPublic.Body.Should().NotContain("LinkedIn");
    }

    [Fact]
    public async Task ThePage_Should_Answer_OnTheManagementPort_InBothLanguages_NeverCached()
    {
        Answer french = await factory.Server.GetAsync("/diffusion/linkedin", Management);
        Answer english = await factory.Server.GetAsync("/en/diffusion/linkedin", Management);

        french.Status.Should().Be(StatusCodes.OK);
        french.Body.Should().Contain("<html lang=\"fr\">").And.Contain("port de gestion").And.Contain("href=\"/diffusion/linkedin/connect\"");
        english.Status.Should().Be(StatusCodes.OK);
        english.Body.Should().Contain("<html lang=\"en\">").And.Contain("management port").And.Contain("href=\"/en/diffusion/linkedin/connect\"");
        french.Headers.CacheControl.ToString().Should().Be("no-store");
        french.Headers.ContentSecurityPolicy.ToString().Should().Be(LinkedInManagement.PagePolicy);
    }

    [Fact]
    public async Task AConnection_Should_ExchangeTheCode_AndStoreTheTokenEncrypted_WithItsExpiry()
    {
        DateTime before = DateTime.UtcNow;

        (string state, string cookie) = await StartAsync();
        Answer callback = await CallbackAsync($"code={Code}&state={state}", cookie);

        callback.Status.Should().Be(StatusCodes.Found);
        callback.Location.Should().Be("/diffusion/linkedin?result=connected");

        (string author, string stored, DateTime expiresOn) = await StoredConnectionAsync();

        author.Should().Be("urn:li:person:member-sub");
        expiresOn.Should().BeCloseTo(before.AddDays(60), TimeSpan.FromMinutes(1));
        stored.Should().NotContain(FakeLinkedIn.AccessToken, "the column holds the encrypted token only");
        stored.Length.Should().BeGreaterThan(FakeLinkedIn.AccessToken.Length);
        factory.Services.GetRequiredService<IAccessTokenProtector>().Unprotect(stored).Should().Be(FakeLinkedIn.AccessToken);
        (await KeysAsync()).Should().BePositive("the keys of the key ring live in the diffusion schema");

        Answer page = await factory.Server.GetAsync("/diffusion/linkedin?result=connected", Management);
        page.Body.Should().Contain("Connexion réussie").And.Contain("urn:li:person:member-sub").And.Contain("dans 60 jours");
    }

    [Fact]
    public async Task TheConnect_Should_SendTheBrowserToLinkedIn_WithAStateBoundToAProtectedCookie()
    {
        Answer connect = await factory.Server.GetAsync("/en/diffusion/linkedin/connect", Management);

        connect.Status.Should().Be(StatusCodes.Found);
        var location = new Uri(connect.Location!);
        location.GetLeftPart(UriPartial.Path).Should().Be("https://www.linkedin.com/oauth/v2/authorization");
        Dictionary<string, Microsoft.Extensions.Primitives.StringValues> query = QueryHelpers.ParseQuery(location.Query);
        query["client_id"].ToString().Should().Be(IntegrationTestWebAppFactory.ClientId);
        query["redirect_uri"].ToString().Should().Be("http://localhost:8081/diffusion/linkedin/callback");
        query["scope"].ToString().Should().Be("openid profile w_member_social");
        string state = query["state"].ToString();

        string setCookie = connect.Headers.SetCookie.ToString();
        setCookie.Should().Contain("httponly").And.Contain("samesite=lax").And.Contain("path=/diffusion/linkedin")
            .And.Contain("secure");
        connect.Cookie(LinkedInManagement.StateCookie).Should().NotContain(state, "the cookie is encrypted");
    }

    [Fact]
    public async Task AStateWithoutItsCookie_OrNotTheOneOfThisBrowser_Should_BeRefused_BeforeLinkedInIsCalled()
    {
        (string state, string cookie) = await StartAsync();
        (_, string otherCookie) = await StartAsync();
        int tokenCalls = factory.LinkedIn.TokenCalls;

        Answer withoutCookie = await CallbackAsync($"code={Code}&state={state}", cookie: null);
        Answer otherBrowser = await CallbackAsync($"code={Code}&state={state}", otherCookie);
        Answer forged = await CallbackAsync($"code={Code}&state={state}x", cookie);
        Answer forgedCookie = await CallbackAsync($"code={Code}&state={state}", $"{LinkedInManagement.StateCookie}={state}");

        foreach (Answer refused in new[] { withoutCookie, otherBrowser, forged, forgedCookie })
        {
            refused.Status.Should().Be(StatusCodes.BadRequest);
            refused.Body.Should().Contain("invalide ou a déjà servi");
        }

        factory.LinkedIn.TokenCalls.Should().Be(tokenCalls, "no code goes to LinkedIn without a valid state");
    }

    [Fact]
    public async Task AStateUsedOnce_Should_BeRefused_TheSecondTime()
    {
        (string state, string cookie) = await StartAsync();
        Answer first = await CallbackAsync($"code={Code}&state={state}", cookie);
        int tokenCalls = factory.LinkedIn.TokenCalls;

        Answer replay = await CallbackAsync($"code={Code}&state={state}", cookie);

        first.Status.Should().Be(StatusCodes.Found);
        replay.Status.Should().Be(StatusCodes.BadRequest);
        replay.Body.Should().Contain("invalide ou a déjà servi");
        factory.LinkedIn.TokenCalls.Should().Be(tokenCalls);
    }

    [Fact]
    public async Task AStateOlderThanTenMinutes_Should_BeRefused()
    {
        (string state, string cookie) = await StartAsync(english: true);
        factory.Clock.Offset = TimeSpan.FromMinutes(11);
        int tokenCalls = factory.LinkedIn.TokenCalls;

        Answer late = await CallbackAsync($"code={Code}&state={state}", cookie);

        late.Status.Should().Be(StatusCodes.BadRequest);
        late.Body.Should().Contain("has expired (ten minutes)", "the page keeps the language of the connection");
        factory.LinkedIn.TokenCalls.Should().Be(tokenCalls);
    }

    [Fact]
    public async Task AnErrorOfLinkedIn_OnTheCallback_Should_SaveNothing()
    {
        await ConnectAsync("kept-sub");
        factory.LinkedIn.Sub = "other-sub";

        (string cancelledState, string cancelledCookie) = await StartAsync();
        Answer cancelled = await CallbackAsync(
            $"error=user_cancelled_authorize&error_description=The+user+cancelled&state={cancelledState}",
            cancelledCookie);

        factory.LinkedIn.TokenStatus = HttpStatusCode.Unauthorized;
        (string refusedState, string refusedCookie) = await StartAsync();
        Answer refused = await CallbackAsync($"code={Code}&state={refusedState}", refusedCookie);

        cancelled.Status.Should().Be(StatusCodes.BadRequest);
        cancelled.Body.Should().Contain("LinkedIn a refusé la connexion (user_cancelled_authorize)");
        refused.Status.Should().Be(StatusCodes.BadGateway);
        refused.Body.Should().Contain("Diffusion.LinkedIn.ExchangeRefused").And.Contain("a été enregistré");
        (await StoredConnectionAsync()).Author.Should().Be("urn:li:person:kept-sub");
    }

    [Fact]
    public async Task NoLogLine_Should_EverHoldTheCode_TheToken_OrTheClientSecret()
    {
        await ConnectAsync("logged-sub");
        factory.LinkedIn.TokenStatus = HttpStatusCode.BadRequest;
        (string state, string cookie) = await StartAsync();
        await CallbackAsync($"code={Code}&state={state}", cookie);

        IReadOnlyList<string> lines = CapturedLog.Lines;

        lines.Should().Contain(line => line.Contains("LinkedIn connected as", StringComparison.Ordinal),
            "the sink sees the log of the site");
        lines.Should().Contain(line => line.Contains("/diffusion/linkedin/callback", StringComparison.Ordinal),
            "the requests to the callback are logged, without their query string");
        lines.Should().NotContain(line =>
            line.Contains(Code, StringComparison.Ordinal) ||
            line.Contains(FakeLinkedIn.AccessToken, StringComparison.Ordinal) ||
            line.Contains(IntegrationTestWebAppFactory.ClientSecret, StringComparison.Ordinal));
    }

    private async Task<(string State, string Cookie)> StartAsync(bool english = false)
    {
        Answer connect = await factory.Server.GetAsync(
            english ? "/en/diffusion/linkedin/connect" : "/diffusion/linkedin/connect",
            Management);
        connect.Status.Should().Be(StatusCodes.Found);

        string state = QueryHelpers.ParseQuery(new Uri(connect.Location!).Query)["state"].ToString();
        return (state, connect.Cookie(LinkedInManagement.StateCookie)!);
    }

    private Task<Answer> CallbackAsync(string query, string? cookie) =>
        factory.Server.GetAsync($"{LinkedInManagement.CallbackPath}?{query}", Management, cookie: cookie);

    private async Task ConnectAsync(string sub)
    {
        factory.LinkedIn.Sub = sub;
        (string state, string cookie) = await StartAsync();
        (await CallbackAsync($"code={Code}&state={state}", cookie)).Status.Should().Be(StatusCodes.Found);
    }

    private async Task<StoredConnection> StoredConnectionAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        DiffusionDbContext db = scope.ServiceProvider.GetRequiredService<DiffusionDbContext>();

        // Read as SQL, the way a dump or a query of the table would see it (columns named as the snake case convention
        // names the properties of StoredConnection).
        List<StoredConnection> rows = await db.Database
            .SqlQueryRaw<StoredConnection>(
                "SELECT author_urn AS author, protected_access_token AS stored, expires_on_utc AS expires_on " +
                "FROM diffusion.connections WHERE channel = 'linkedin'")
            .ToListAsync();

        return rows.Single();
    }

    private async Task<int> KeysAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        DiffusionDbContext db = scope.ServiceProvider.GetRequiredService<DiffusionDbContext>();

        return await db.DataProtectionKeys.CountAsync();
    }

    internal sealed record StoredConnection(string Author, string Stored, DateTime ExpiresOn);

    private static class StatusCodes
    {
        public const int OK = 200;
        public const int Found = 302;
        public const int BadRequest = 400;
        public const int NotFound = 404;
        public const int BadGateway = 502;
    }
}

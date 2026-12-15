using System.Net;
using DotDojo.IntegrationTests.Abstractions;
using FluentAssertions;

namespace DotDojo.IntegrationTests.Web;

/// <summary>
/// The choices of the header (theme, mode, language): persistent cookies of a year, read by the server when it renders a
/// page, so the page comes in its colours at once. The address keeps the last word on the language: the language cookie
/// only leads the root, reached from outside the site, to <c>/en</c>.
/// </summary>
public sealed class PreferenceCookiesTests : BaseIntegrationTest
{
    private readonly IntegrationTestWebAppFactory factory;

    public PreferenceCookiesTests(IntegrationTestWebAppFactory factory)
        : base(factory) => this.factory = factory;

    [Theory]
    [InlineData("/theme/gruvbox-dark?retour=%2Fkatas", "dotdojo.theme=gruvbox-dark")]
    [InlineData("/mode/libre?retour=%2Fkatas", "dotdojo.mode=libre")]
    [InlineData("/langue/en?retour=%2Fen%2Fkatas", "dotdojo.lang=en")]
    [InlineData("/langue/fr?retour=%2Fkatas", "dotdojo.lang=fr")]
    public async Task Choice_Should_SetAPersistentCookie_ForAYear(string path, string value)
    {
        HttpResponseMessage chosen = await Raw().GetAsync(path);

        chosen.StatusCode.Should().Be(HttpStatusCode.Redirect);
        string[] attributes = [.. chosen.Headers.GetValues("Set-Cookie").Single().Split(';').Select(a => a.Trim().ToLowerInvariant())];
        attributes[0].Should().Be(value);
        attributes.Should().Contain("max-age=31536000", "a year: not a session cookie");
        attributes.Should().Contain("path=/").And.Contain("secure").And.Contain("samesite=lax").And.Contain("httponly");
        attributes.Should().NotContain(a => a.StartsWith("domain=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task LanguageChoice_Should_LeadToThePageAsked_OnTheSiteOnly()
    {
        HttpClient client = Raw();

        (await client.GetAsync("/langue/en?retour=%2Fen%2Fkatas%3Fniveau%3DSenior")).Headers.Location!.OriginalString
            .Should().Be("/en/katas?niveau=Senior");
        (await client.GetAsync("/langue/en?retour=https%3A%2F%2Fevil.example")).Headers.Location!.OriginalString
            .Should().Be("/");
        (await client.GetAsync("/langue/de?retour=%2F")).Headers.GetValues("Set-Cookie").Single()
            .Should().StartWith("dotdojo.lang=fr;", "an unknown language is French");
    }

    [Theory]
    [InlineData("dotdojo.theme=gruvbox-light", "data-theme=\"gruvbox-light\" data-mode=\"dojo\"")]
    [InlineData("dotdojo.theme=dracula; dotdojo.mode=libre", "data-theme=\"dracula\" data-mode=\"libre\"")]
    [InlineData("dotdojo.theme=neon", "data-theme=\"dojo\" data-mode=\"dojo\"")]
    public async Task Page_Should_ComeInTheColoursOfTheCookie_FromTheServer(string cookie, string html)
    {
        HttpResponseMessage page = await SendAsync("/katas", cookie);

        page.StatusCode.Should().Be(HttpStatusCode.OK);
        (await page.Content.ReadAsStringAsync()).Should().Contain($"<html lang=\"fr\" {html}>");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("none")]
    [InlineData("cross-site")]
    public async Task Root_Should_LeadToEnglish_WhenTheLastChoiceWasEnglish_FromOutsideTheSite(string? fetchSite)
    {
        HttpResponseMessage root = await SendAsync("/?source=linkedin", "dotdojo.lang=en", fetchSite);

        root.StatusCode.Should().Be(HttpStatusCode.Redirect);
        root.Headers.Location!.OriginalString.Should().Be("/en?source=linkedin");
        root.Headers.CacheControl!.NoStore.Should().BeTrue();
        root.Headers.Vary.Should().Contain("Cookie");
    }

    [Fact]
    public async Task Root_Should_StayFrench_ForAClickInsideTheSite()
    {
        HttpResponseMessage root = await SendAsync("/", "dotdojo.lang=en", "same-origin");

        root.StatusCode.Should().Be(HttpStatusCode.OK, "the logo of a French page leads to the French home page");
        (await root.Content.ReadAsStringAsync()).Should().Contain("<html lang=\"fr\"");
    }

    [Fact]
    public async Task Root_Should_StayFrench_WithoutACookie_OrWithFrench()
    {
        HttpResponseMessage bare = await SendAsync("/", null);
        HttpResponseMessage french = await SendAsync("/", "dotdojo.lang=fr", "none");

        bare.StatusCode.Should().Be(HttpStatusCode.OK, "a search engine carries no cookie: the root stays French");
        bare.Headers.Vary.Should().Contain("Cookie");
        french.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("/katas", "dotdojo.lang=en", "fr")]
    [InlineData("/en/katas", "dotdojo.lang=fr", "en")]
    [InlineData("/en", "dotdojo.lang=fr", "en")]
    public async Task Address_Should_KeepTheLastWord_OnTheLanguage(string path, string cookie, string language)
    {
        HttpResponseMessage page = await SendAsync(path, cookie, "none");

        page.StatusCode.Should().Be(HttpStatusCode.OK);
        (await page.Content.ReadAsStringAsync()).Should().Contain($"<html lang=\"{language}\"");
    }

    // A client that follows no redirect and keeps no cookie: each request says exactly what it carries.
    private HttpClient Raw() => factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = false });

    private async Task<HttpResponseMessage> SendAsync(string path, string? cookie, string? fetchSite = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        if (fetchSite is not null)
        {
            request.Headers.Add("Sec-Fetch-Site", fetchSite);
        }

        return await Raw().SendAsync(request);
    }
}

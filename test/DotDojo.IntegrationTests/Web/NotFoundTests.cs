using System.Net;
using DotDojo.IntegrationTests.Abstractions;
using FluentAssertions;

namespace DotDojo.IntegrationTests.Web;

/// <summary>
/// An unknown address: the not-found page of the site, in the language of the address and still with status 404;
/// the API, the files and the forms keep their bare status codes.
/// </summary>
public sealed class NotFoundTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Theory]
    [InlineData("/nimporte/quoi", "fr", "Page introuvable", "href=\"katas\"")]
    [InlineData("/en/nowhere?x=1", "en", "Page not found", "href=\"en/katas\"")]
    [InlineData("/introuvable", "fr", "Page introuvable", "href=\"./\"")]
    public async Task UnknownPage_Should_AnswerTheNotFoundPage_WithStatus404(string path, string language, string title, string link)
    {
        HttpResponseMessage response = await Client.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        string html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        html.Should().Contain($"<html lang=\"{language}\"").And.Contain($"<title>DotDojo — {title}</title>");
        html.Should().Contain("<header class=\"top\"").And.Contain("<footer class=\"foot\"").And.Contain(link);
        html.Should().Contain("<meta name=\"robots\" content=\"noindex\"");
        html.Should().NotContain("style=\"", "the Content-Security-Policy allows no inline style");
        response.Headers.GetValues("Content-Security-Policy").Should().Contain(p => p.Contains("script-src 'self' 'nonce-"));
    }

    [Theory]
    [InlineData("/api/nothing-here")]
    [InlineData("/_content/DotDojo.Web/nothing-here.css")]
    public async Task UnknownResource_Should_KeepItsBare404(string path)
    {
        HttpResponseMessage response = await Client.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).Should().NotContain("<html");
    }

    [Fact]
    public async Task KnownPage_Should_CarryItsDescription_AndItsAlternates()
    {
        string html = WebUtility.HtmlDecode(await (await Client.GetAsync("/en/a-propos")).Content.ReadAsStringAsync());

        html.Should().Contain("<meta name=\"description\" content=\"The rules of the dojo:");
        html.Should().Contain("<link rel=\"canonical\" href=\"https://dotdojo.maconsult.ltd/en/a-propos\"");
        html.Should().Contain("<link rel=\"alternate\" hreflang=\"fr\" href=\"https://dotdojo.maconsult.ltd/a-propos\"");
        html.Should().Contain("<link rel=\"alternate\" hreflang=\"x-default\" href=\"https://dotdojo.maconsult.ltd/a-propos\"");
        html.Should().Contain("<meta property=\"og:image\" content=\"https://dotdojo.maconsult.ltd/_content/DotDojo.Web/dotdojo-apercu-en.png\"");
    }
}

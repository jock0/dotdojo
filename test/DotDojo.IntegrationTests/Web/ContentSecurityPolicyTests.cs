using System.Net;
using System.Text.RegularExpressions;
using DotDojo.IntegrationTests.Abstractions;
using FluentAssertions;

namespace DotDojo.IntegrationTests.Web;

/// <summary>
/// The Content-Security-Policy header: on every page, without 'unsafe-inline', with a nonce that changes on every
/// response (the CDN in front of the site copies it into the one inline script it injects). The pages themselves
/// carry no inline script and no style attribute, which such a policy would refuse.
/// </summary>
public sealed partial class ContentSecurityPolicyTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Theory]
    [InlineData("/")]
    [InlineData("/en")]
    [InlineData("/katas")]
    [InlineData("/progression")]
    [InlineData("/question-du-jour")]
    [InlineData("/katas/00000000-0000-0000-0000-000000000001")]
    public async Task Pages_Should_CarryAStrictPolicy_AndNoInlineContent(string path)
    {
        HttpResponseMessage response = await Client.GetAsync(path);
        response.StatusCode.Should().Be(HttpStatusCode.OK, path);

        string policy = string.Join(" ", response.Headers.GetValues("Content-Security-Policy"));
        policy.Should().NotContain("unsafe-inline").And.NotContain("unsafe-eval");
        policy.Should().MatchRegex(@"script-src 'self' 'nonce-[A-Za-z0-9+/]{22}==';");
        policy.Should().Contain("style-src 'self';").And.Contain("frame-ancestors 'none'");

        string html = await response.Content.ReadAsStringAsync();
        InlineScript().IsMatch(html).Should().BeFalse("{0} must not carry an inline script", path);
        html.Should().NotContain("style=\"", "{0} must not carry a style attribute", path);
    }

    [Fact]
    public async Task Nonce_Should_ChangeOnEveryResponse()
    {
        string first = Nonce(await Client.GetAsync("/"));
        string second = Nonce(await Client.GetAsync("/"));

        first.Should().NotBe(second);
    }

    private static string Nonce(HttpResponseMessage response) =>
        NonceValue().Match(string.Join(" ", response.Headers.GetValues("Content-Security-Policy"))).Groups[1].Value;

    // A <script> element without a src attribute.
    [GeneratedRegex("<script(?![^>]*\\bsrc=)[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex InlineScript();

    [GeneratedRegex("'nonce-([^']+)'")]
    private static partial Regex NonceValue();
}

using FluentAssertions;

namespace DotDojo.Web.Tests;

/// <summary>
/// The public address of DotDojo (DotDojo:PublicBaseUrl): what the snippets and the image write, whatever address the
/// request came by.
/// </summary>
public sealed class PublicSiteTests
{
    [Fact]
    public void Default_Should_BeTheProductionSite()
    {
        var site = new PublicSite();

        site.PublicBaseUrl.Should().Be("https://dotdojo.maconsult.ltd");
        site.Address.Should().Be("dotdojo.maconsult.ltd");
        site.Url("api/widget/stats").Should().Be("https://dotdojo.maconsult.ltd/api/widget/stats");
    }

    [Theory]
    [InlineData("https://dotdojo.maconsult.ltd/", "dotdojo.maconsult.ltd", "https://dotdojo.maconsult.ltd/x")]
    [InlineData("http://127.0.0.1:18140", "127.0.0.1:18140", "http://127.0.0.1:18140/x")]
    [InlineData("https://example.org/dotdojo/", "example.org/dotdojo", "https://example.org/dotdojo/x")]
    public void Address_Should_DropTheSchemeAndTheLastSlash(string setting, string address, string pageX)
    {
        var site = new PublicSite { PublicBaseUrl = setting };

        site.Address.Should().Be(address);
        site.Url("/x").Should().Be(pageX);
    }

    [Theory]
    [InlineData("https://dotdojo.maconsult.ltd", true)]
    [InlineData("http://127.0.0.1:18140/", true)]
    [InlineData("dotdojo.maconsult.ltd", false)]
    [InlineData("ftp://dotdojo.maconsult.ltd", false)]
    [InlineData("https://dotdojo.maconsult.ltd/?src=x", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Setting_Should_BeAnAbsoluteWebAddress(string? value, bool valid) =>
        PublicSite.IsValid(value).Should().Be(valid);
}

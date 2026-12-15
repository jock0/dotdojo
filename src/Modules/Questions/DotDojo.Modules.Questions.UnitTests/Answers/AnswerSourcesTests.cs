using DotDojo.Modules.Questions.Domain.Answers;
using FluentAssertions;

namespace DotDojo.Modules.Questions.UnitTests.Answers;

/// <summary>Where an answer of the question of the day comes from: a widget, DotDojo's page, a link, or "autre".</summary>
public class AnswerSourcesTests
{
    private const string Host = "dotdojo.example";

    private static readonly string[] Allowed = ["https://maconsult.ltd", "https://blog.example:8443"];

    [Theory]
    [InlineData("https://maconsult.ltd", "maconsult.ltd")]
    [InlineData("https://MACONSULT.ltd", "maconsult.ltd")]
    [InlineData("https://blog.example:8443", "blog.example")]
    public void Widget_OnAnAllowedSite_Should_BeNamedAfterTheSite(string origin, string expected)
    {
        AnswerSources.Resolve(origin, Host, null, Allowed)
            .Should().Be(new AnswerSource(expected, AnswerChannel.Widget));
    }

    [Theory]
    [InlineData("https://someone-else.example")]
    [InlineData("http://maconsult.ltd")]
    [InlineData("https://blog.example")]
    [InlineData("null")]
    public void Widget_OnAnyOtherSite_Should_CountAsOther(string origin)
    {
        AnswerSources.Resolve(origin, Host, null, Allowed)
            .Should().Be(new AnswerSource(AnswerSources.Other, AnswerChannel.Widget));
    }

    [Fact]
    public void Widget_OnAnotherSite_Should_IgnoreTheSourceItClaims()
    {
        AnswerSources.Resolve("https://someone-else.example", Host, "maconsult.ltd", Allowed)
            .Should().Be(new AnswerSource(AnswerSources.Other, AnswerChannel.Widget));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://dotdojo.example")]
    [InlineData("https://dotdojo.maconsult.ltd")]
    public void Page_WithoutSource_Should_BeTheSite(string? origin)
    {
        AnswerSources.Resolve(origin, Host, null, Allowed)
            .Should().Be(new AnswerSource(AnswerSources.Site, AnswerChannel.Page));
    }

    [Theory]
    [InlineData("maconsult.ltd", "maconsult.ltd")]
    [InlineData(" MaConsult.LTD ", "maconsult.ltd")]
    [InlineData("blog.example", "blog.example")]
    [InlineData("linkedin", "linkedin")]
    public void Page_FromALink_Should_KeepAnAcceptedSource(string source, string expected)
    {
        AnswerSources.Resolve("https://dotdojo.example", Host, source, Allowed)
            .Should().Be(new AnswerSource(expected, AnswerChannel.Link));
    }

    [Theory]
    [InlineData("nowhere.example")]
    [InlineData("<script>")]
    public void Page_FromALink_WithAnUnknownSource_Should_BeTheSite(string source)
    {
        AnswerSources.Resolve("https://dotdojo.example", Host, source, Allowed)
            .Should().Be(new AnswerSource(AnswerSources.Site, AnswerChannel.Page));
    }

    [Fact]
    public void Accepted_Should_BeTheAllowedSites_ThenTheLinkNames()
    {
        AnswerSources.Accepted(Allowed).Should().BeEquivalentTo(["maconsult.ltd", "blog.example", .. AnswerSources.LinkNames]);
    }
}

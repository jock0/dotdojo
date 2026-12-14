using System.Reflection;
using Bunit;
using DotDojo.Web.Api;
using DotDojo.Web.Localization;
using DotDojo.Web.Pages;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Web.Tests.Pages;

/// <summary>
/// The not-found page: an unknown address answers 404 inside the site, in the language of the address, with a way back
/// to the home page and to the katas.
/// </summary>
public sealed class NotFoundPageTests : BunitContext
{
    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    [Fact]
    public void Page_Should_SayItInWords_AndLeadToTheHomePage_AndTheKatas()
    {
        Navigation.NavigateTo("nimporte/quoi");

        IRenderedComponent<NotFoundPage> page = Render<NotFoundPage>();

        page.Find("h1").TextContent.Should().Be("Page introuvable");
        page.Find(".lead").TextContent.Should().Be(PageText.NotFoundLead.Fr);
        page.FindAll(".actions a").Select(a => $"{a.GetAttribute("href")} {a.TextContent}")
            .Should().Equal("./ Retour à l'accueil", "katas Voir les katas");
    }

    [Fact]
    public void Page_Should_SpeakEnglish_UnderEn()
    {
        Navigation.NavigateTo("en/nowhere?x=1");

        IRenderedComponent<NotFoundPage> page = Render<NotFoundPage>();

        page.Find("h1").TextContent.Should().Be("Page not found");
        page.FindAll(".actions a").Select(a => $"{a.GetAttribute("href")} {a.TextContent}")
            .Should().Equal("en Back to the home page", "en/katas See the katas");
        page.Markup.Should().NotContain("introuvable").And.NotContain("Retour");
    }

    [Fact]
    public void Page_Should_AnswerWithStatus404_EvenWhenAskedByItsOwnAddress()
    {
        var context = new DefaultHttpContext();

        Render<NotFoundPage>(p => p.AddCascadingValue(context));

        context.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public void Page_Should_UseNoInlineStyle()
    {
        IRenderedComponent<NotFoundPage> page = Render<NotFoundPage>();

        page.FindAll("[style]").Should().BeEmpty("the Content-Security-Policy allows no inline style");
        page.FindAll("style").Should().BeEmpty();
    }

    [Fact]
    public void Texts_Should_ExistInBothLanguages()
    {
        IEnumerable<Text> texts = typeof(PageText)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(Text))
            .Select(f => (Text)f.GetValue(null)!);

        texts.Should().NotBeEmpty();
        texts.Should().OnlyContain(t => !string.IsNullOrWhiteSpace(t.En) && !string.IsNullOrWhiteSpace(t.Fr));
    }
}

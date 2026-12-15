using AngleSharp.Dom;
using Bunit;
using DotDojo.Web.Api;
using DotDojo.Web.Browser;
using DotDojo.Web.Components;
using DotDojo.Web.Layout;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DotDojo.Web.Tests.Layout;

/// <summary>
/// The header: logo, menu, FR · EN, the mode switch and one theme button that moves to the next theme, in a loop; no
/// start button (the home page and the question of the day have their own).
/// </summary>
public sealed class HeaderTests : BunitContext
{
    public HeaderTests() => Services.AddSingleton(Options.Create(new SiteLinks()));

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    [Theory]
    [InlineData("katas", "Commencer")]
    [InlineData("en/katas", "Start")]
    public void Header_Should_HaveNoStartButton(string path, string start)
    {
        Navigation.NavigateTo(path);

        IElement header = RenderLayout().Find("header.top");

        header.QuerySelectorAll("a.btn, .start").Should().BeEmpty();
        header.QuerySelectorAll("a").Select(a => a.TextContent.Trim()).Should().NotContain(start);
    }

    [Fact]
    public void Header_Should_ChangeTheThemeWithOneButton_NotWithTabs()
    {
        IElement header = RenderLayout().Find("header.top");

        header.QuerySelectorAll(".colour-themes, a[href^='theme/']").Should().BeEmpty();
        header.QuerySelectorAll("button").Should().ContainSingle().Which.GetAttribute("data-theme-switch").Should().Be("dojo");
    }

    [Theory]
    [InlineData("", "langue/en?retour=%2Fen")]
    [InlineData("katas?niveau=Senior", "langue/en?retour=%2Fen%2Fkatas%3Fniveau%3DSenior")]
    [InlineData("en", "langue/fr?retour=%2F")]
    [InlineData("en/a-propos", "langue/fr?retour=%2Fa-propos")]
    public void LanguageLink_Should_RememberTheChoice_OnTheWayToTheSamePage(string path, string href)
    {
        Navigation.NavigateTo(path);

        IElement link = RenderLayout().Find("a.lang");

        link.GetAttribute("href").Should().Be(href);
        link.GetAttribute("data-enhance-nav").Should().Be("false", "the whole page changes language: a full load");
        link.GetAttribute("rel").Should().Be("nofollow", "search engines follow the alternate addresses of the head");
    }

    [Theory]
    [InlineData("dojo", "Dojo", "gruvbox-light")]
    [InlineData("gruvbox-light", "Gruvbox clair", "gruvbox-dark")]
    [InlineData("gruvbox-dark", "Gruvbox sombre", "dracula")]
    [InlineData("dracula", "Dracula", "dojo")]
    public void ThemeSwitch_Should_NameTheTheme_AndAskForTheNextOne(string theme, string name, string next)
    {
        IRenderedComponent<ThemeSwitch> switcher = RenderSwitch(theme, Languages.French, "/katas?niveau=Senior");

        IElement form = switcher.Find("form");
        form.GetAttribute("method").Should().Be("get");
        form.GetAttribute("action").Should().Be($"theme/{next}");
        form.HasAttribute("data-enhance").Should().BeFalse("a full load brings the page back in its new colours");
        switcher.Find("input[type=hidden]").GetAttribute("name").Should().Be("retour");
        switcher.Find("input[type=hidden]").GetAttribute("value").Should().Be("/katas?niveau=Senior");

        IElement button = switcher.Find("button");
        button.GetAttribute("type").Should().Be("submit");
        button.GetAttribute("aria-label").Should().Be($"Thème : {name}, cliquer pour changer");
        switcher.Find($".swatch.swatch-{theme}").GetAttribute("aria-hidden").Should().Be("true");
        switcher.Find(".names .on").TextContent.Should().Be(name);
    }

    [Fact]
    public void ThemeSwitch_Should_SpeakEnglish_UnderEn()
    {
        IRenderedComponent<ThemeSwitch> switcher = RenderSwitch("gruvbox-dark", Languages.English, "/en");

        switcher.Find("button").GetAttribute("aria-label").Should().Be("Theme: Gruvbox dark, click to change");
        switcher.Find(".names .on").TextContent.Should().Be("Gruvbox dark");
    }

    [Fact]
    public void ThemeSwitch_Should_HoldEveryName_ToKeepItsWidth()
    {
        IRenderedComponent<ThemeSwitch> switcher = RenderSwitch("dojo", Languages.French, "/");

        // All four in the same cell (CSS): the longest sets the width, only the current one is read.
        switcher.FindAll(".names > span").Select(s => s.TextContent)
            .Should().Equal("Dojo", "Gruvbox clair", "Gruvbox sombre", "Dracula");
        switcher.FindAll(".names > span[aria-hidden=true]").Should().HaveCount(3);
    }

    [Fact]
    public void ThemeSwitch_Should_FallBackToDojo_ForAnUnknownTheme()
    {
        IRenderedComponent<ThemeSwitch> switcher = RenderSwitch("neon", Languages.French, "/");

        switcher.Find("button").GetAttribute("data-theme-switch").Should().Be("dojo");
        switcher.Find("form").GetAttribute("action").Should().Be("theme/gruvbox-light");
    }

    [Fact]
    public void SiteTheme_Should_ComeBackToTheFirstTheme_AfterTheLast()
    {
        string name = SiteTheme.Default;
        var seen = new List<string>();
        for (int i = 0; i < SiteTheme.All.Count; i++)
        {
            name = SiteTheme.Next(name).Name;
            seen.Add(name);
        }

        seen.Should().Equal("gruvbox-light", "gruvbox-dark", "dracula", "dojo");
    }

    private IRenderedComponent<MainLayout> RenderLayout() =>
        Render<MainLayout>(p => p.Add(l => l.Body, (RenderFragment)(b => b.AddContent(0, "page"))));

    private IRenderedComponent<ThemeSwitch> RenderSwitch(string theme, string language, string back) =>
        Render<ThemeSwitch>(p => p.Add(s => s.Theme, theme).Add(s => s.Language, language).Add(s => s.Return, back));
}

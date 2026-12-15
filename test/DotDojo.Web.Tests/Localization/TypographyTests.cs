using System.Reflection;
using Bunit;
using DotDojo.Web.Api;
using DotDojo.Web.Localization;
using DotDojo.Web.Pages;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Web.Tests.Localization;

/// <summary>
/// Each language its typography: French puts a no-break space before ? ! ; : and %, so that the mark never starts
/// a line; English puts none.
/// </summary>
public sealed class TypographyTests : BunitContext
{
    private const string N = "\u00A0";

    [Fact]
    public void Colon_And_Percent_Should_FollowTheLanguage()
    {
        Typography.Colon(UiText.Level).Should().Be(new Text("Level:", $"Niveau{N}:"));
        Typography.Percent(56).Should().Be(new Text("56%", $"56{N}%"));
    }

    [Theory]
    [InlineData("Que fait AsNoTracking() ?", "Que fait AsNoTracking()\u00A0?")]
    [InlineData("Attention : 50 % des cas ; vraiment !", "Attention\u00A0: 50\u00A0% des cas\u00A0; vraiment\u00A0!")]
    [InlineData("Le mot « await » suffit.", "Le mot «\u00A0await\u00A0» suffit.")]
    [InlineData("Pourquoi ?\nParce que.", "Pourquoi\u00A0?\nParce que.")]
    public void Display_Should_GiveFrenchTextsTheirNoBreakSpaces(string data, string shown)
    {
        Typography.Display(new Text("unused", data), Languages.French).Should().Be(shown);
    }

    [Theory]
    [InlineData("var x = a ?? b;")]
    [InlineData("if (a != b) return;")]
    [InlineData("int? count = list?.Count;")]
    [InlineData("global::System.String")]
    public void Display_Should_LeaveTheOperatorsOfCodeAlone(string code)
    {
        Typography.Display(new Text("unused", code), Languages.French).Should().Be(code);
    }

    [Fact]
    public void Display_Should_LeaveEnglishAsItIs()
    {
        Typography.Display(new Text("Why ? Because : 50 %", "unused"), Languages.English).Should().Be("Why ? Because : 50 %");
    }

    [Fact]
    public void Texts_Should_HaveTheTypographyOfTheirLanguage()
    {
        Text[] texts = [.. Fields(typeof(UiText)), .. Fields(typeof(RulesText))];

        texts.Should().OnlyContain(t => !string.IsNullOrWhiteSpace(t.En) && !string.IsNullOrWhiteSpace(t.Fr));
        texts.Select(t => t.Fr).Should().NotContain(fr => HasOrdinarySpaceBeforeMark(fr), "French takes a no-break space");
        texts.Select(t => t.En).Should().NotContain(en => en.Contains(" :", StringComparison.Ordinal) || en.Contains(" %", StringComparison.Ordinal));
        texts.Select(t => t.Fr).Should().NotContain(fr => fr.Contains("Mode Dojo", StringComparison.Ordinal) && !fr.StartsWith("Mode Dojo", StringComparison.Ordinal),
            "a mode takes a capital at the start of a label only");
    }

    [Fact]
    public void KatasEyebrow_Should_NotSoundLikeTheFreeMode()
    {
        UiText.KatasEyebrow.Fr.Should().NotContainEquivalentOf("libre");
        UiText.KatasEyebrow.En.Should().NotContainEquivalentOf("free");
    }

    [Theory]
    [InlineData("confidentialite")]
    [InlineData("en/confidentialite")]
    public void PrivacyPage_Should_NameEveryCookieTheSiteSets(string path)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(path);

        IRenderedComponent<PrivacyPage> page = Render<PrivacyPage>();

        page.FindAll(".cookies li").Select(li => li.TextContent).Should().SatisfyRespectively(
            theme => theme.Should().StartWith("dotdojo.theme"),
            mode => mode.Should().StartWith("dotdojo.mode"),
            language => language.Should().StartWith("dotdojo.lang"),
            antiforgery => antiforgery.Should().StartWith(".AspNetCore.Antiforgery."));
    }

    private static IEnumerable<Text> Fields(Type type) => type
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.FieldType == typeof(Text))
        .Select(f => (Text)f.GetValue(null)!);

    private static bool HasOrdinarySpaceBeforeMark(string text) =>
        Enumerable.Range(1, text.Length - 1).Any(i => "?!;:%".Contains(text[i], StringComparison.Ordinal) && text[i - 1] == ' ');
}

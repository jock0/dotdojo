using Bunit;
using DotDojo.Web.Api;
using DotDojo.Web.Browser;
using DotDojo.Web.Pages;
using DotDojo.Web.Tests.Abstractions;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Web.Tests.Pages;

/// <summary>The Progress page (ADR 0011): the belt, the next grade, mastery by family and theme, the locked grades.</summary>
public sealed class ProgressPageTests : BunitContext
{
    private readonly FakeDojoApi api = new();

    public ProgressPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.Setup<string?>("localStorage.getItem", _ => true).SetResult(Guid.NewGuid().ToString());
        Services.AddSingleton<IDojoApi>(api);
        Services.AddScoped<BrowserStore>();
    }

    [Fact]
    public void Belt_Should_BeShown()
    {
        IRenderedComponent<ProgressPage> page = Render<ProgressPage>();

        page.WaitForAssertion(() => page.Find(".belt-intro .belt-name").TextContent.Should().Be("Ceinture jaune"));
        page.Find(".belt-sensei").GetAttribute("src").Should().EndWith("dotdojo-ceinture-jaune.svg");
    }

    [Fact]
    public void NextGrade_BelowTheThreshold_Should_ShowWhatIsMissing_AndNoButton()
    {
        IRenderedComponent<ProgressPage> page = Render<ProgressPage>();

        page.WaitForAssertion(() => page.Find(".grade-next .unlock").TextContent
            .Should().Be("Préparation 60 % sur 75 % requis"));
        page.FindAll(".start-grade").Should().BeEmpty("the button appears only at the threshold");
        page.FindAll(".grade-next .family-readiness li").Select(li => li.TextContent.Trim().Replace("\n", " ", StringComparison.Ordinal))
            .Select(t => string.Join(' ', t.Split(' ', StringSplitOptions.RemoveEmptyEntries)))
            .Should().Equal(
                "C# et langage 80 %",
                "Architecture et web 70 %",
                "Données 80 %",
                "Scrum 3 réponses sur 5 minimum",
                "Pratiques 1 réponse sur 5 minimum");
        page.FindAll(".grade-next .priority li").Should().HaveCount(2);
        page.Find(".grade-next .needs-answers").TextContent.Trim()
            .Should().Be("Réponds à quelques katas de ces familles : Pratiques, Scrum");
    }

    [Fact]
    public void NextGrade_Ready_Should_OfferTheExam_AndStartIt()
    {
        api.NextGrade = api.NextGrade with { ReadinessPercent = 80, Ready = true };
        IRenderedComponent<ProgressPage> page = Render<ProgressPage>();

        page.WaitForAssertion(() => page.Find(".start-grade").TextContent.Trim()
            .Should().Be("Passer ma ceinture verte"));
        page.Find(".start-grade").Click();

        api.StartedGrade.Should().Be("Green");
    }

    [Fact]
    public void NextGrade_AfterAFailure_Should_GiveTheRetakeDelay_AndNoButton()
    {
        api.NextGrade = api.NextGrade with { Ready = true, RetakeAvailableOnUtc = DateTime.UtcNow.AddHours(5).AddMinutes(-1) };
        IRenderedComponent<ProgressPage> page = Render<ProgressPage>();

        page.WaitForAssertion(() => page.Find(".retake").TextContent.Should().Be("Tu pourras repasser cet examen dans 5 h."));
        page.FindAll(".start-grade").Should().BeEmpty();
    }

    [Fact]
    public void BrownAndBlack_Should_BeLocked_WithSoon()
    {
        IRenderedComponent<ProgressPage> page = Render<ProgressPage>();

        page.WaitForAssertion(() => page.FindAll(".grades .grade.soon").Should().HaveCount(2));
        page.FindAll(".grades .grade.soon .pill").Select(p => p.TextContent).Should().AllBe("bientôt");
    }

    [Fact]
    public void Mastery_Should_BeShownByFamily_AndByTheme()
    {
        IRenderedComponent<ProgressPage> page = Render<ProgressPage>();

        page.WaitForAssertion(() => page.FindAll(".families .family").Should().HaveCount(2));
        page.Find(".families .family").TextContent.Should().Contain("C# et langage").And.Contain("20 questions maîtrisées sur 76");
        page.FindAll(".themes .mastery").Select(m => m.TextContent)
            .Should().Equal("Maîtrise : 1 question maîtrisée sur 29", "Maîtrise : 5 questions maîtrisées sur 14");
    }

    [Fact]
    public void ThemeCards_Should_ShowTheMasteryOnly()
    {
        IRenderedComponent<ProgressPage> page = Render<ProgressPage>();

        page.WaitForAssertion(() => page.FindAll(".themes .theme").Should().HaveCount(2));
        page.FindAll(".themes .theme .readiness-label").Should().OnlyContain(l => l.ClassList.Contains("mastery"));
        page.Find(".themes").TextContent.Should().NotContain("Préparation").And.NotContain("justes sur");
    }
}

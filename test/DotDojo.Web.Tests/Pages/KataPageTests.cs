using Bunit;
using DotDojo.Web.Api;
using DotDojo.Web.Browser;
using DotDojo.Web.Pages;
using DotDojo.Web.Tests.Abstractions;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Web.Tests.Pages;

/// <summary>A whole kata through the page: question, check, stamp and correction, next, result, review.</summary>
public sealed class KataPageTests : BunitContext
{
    // French typography: a no-break space before ? and the colon.
    private const string N = "\u00A0";

    private readonly FakeDojoApi api = new();

    public KataPageTests()
    {
        // localStorage starts empty: no learner yet.
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IDojoApi>(api);
        Services.AddScoped<BrowserStore>();
    }

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    [Fact]
    public void Kata_Should_GoFromTheFirstQuestionToTheResult()
    {
        IRenderedComponent<KataPage> page = Render<KataPage>(p => p.Add(c => c.KataId, FakeDojoApi.KataId));

        page.WaitForAssertion(() => page.Find(".position").TextContent.Should().Be("Question 1 / 2"));
        page.Find("button.validate").HasAttribute("disabled").Should().BeTrue("nothing is selected yet");

        page.Find("input[value=B]").Change(true);
        page.Find("button.validate").Click();

        page.Find(".stamp").TextContent.Trim().Should().Be("VALIDÉ");
        page.Find(".verdict").TextContent.Should().Contain("Correct");
        page.Find("button.next").TextContent.Should().Contain("Question suivante");

        page.Find("button.next").Click();
        page.WaitForAssertion(() => page.Find(".position").TextContent.Should().Be("Question 2 / 2"));

        page.Find("input[value=A]").Change(true);
        page.Find("button.validate").Click();

        page.Find(".stamp").TextContent.Trim().Should().Be("À REVOIR", "A alone misses C");
        page.Find("button.next").TextContent.Should().Contain("Voir mon résultat");

        page.Find("button.next").Click();
        page.WaitForAssertion(() => page.Find(".score").TextContent.Should().Contain("1 / 2"));
        page.Find(".kata-mastery").TextContent.Should().Be($"Maîtrise{N}: 40{N}%", "medior right (2 points) of medior + senior (5)");
        page.FindAll(".answer").Should().HaveCount(2);
        page.Find(".answer.is-wrong").TextContent.Should().Contain($"Lesquelles sont vraies{N}?");
    }

    [Fact]
    public void Result_Should_UseEnglishTypography_AndShareTheEnglishHome_UnderEn()
    {
        Navigation.NavigateTo($"en/katas/{FakeDojoApi.KataId}");
        IRenderedComponent<KataPage> page = Render<KataPage>(p => p.Add(c => c.KataId, FakeDojoApi.KataId));
        page.WaitForAssertion(() => page.Find(".statement"));

        page.Find("input[value=B]").Change(true);
        page.Find("button.validate").Click();
        page.Find("button.next").Click();
        page.WaitForAssertion(() => page.Find("input[value=A]"));
        page.Find("input[value=A]").Change(true);
        page.Find("button.validate").Click();
        page.Find("button.next").Click();

        page.WaitForAssertion(() => page.Find(".kata-mastery").TextContent.Should().Be("Mastery: 40%"));
        page.Find("a[href^='https://www.linkedin.com']").GetAttribute("href")
            .Should().EndWith($"?url={Uri.EscapeDataString(Navigation.BaseUri + "en")}");
    }

    [Fact]
    public void Result_Should_ShareTheFrenchHome_InFrench()
    {
        IRenderedComponent<KataPage> page = Render<KataPage>(p => p.Add(c => c.KataId, FakeDojoApi.KataId));
        page.WaitForAssertion(() => page.Find(".statement"));

        page.Find("input[value=B]").Change(true);
        page.Find("button.validate").Click();
        page.Find("button.next").Click();
        page.WaitForAssertion(() => page.Find("input[value=A]"));
        page.Find("input[value=A]").Change(true);
        page.Find("button.validate").Click();
        page.Find("button.next").Click();

        page.WaitForAssertion(() => page.Find("a[href^='https://www.linkedin.com']").GetAttribute("href")
            .Should().EndWith($"?url={Uri.EscapeDataString(Navigation.BaseUri)}"));
    }

    [Fact]
    public void MissingKata_Should_SaySo_AndLeadBackToTheKatas()
    {
        IRenderedComponent<KataPage> page = Render<KataPage>(p => p.Add(c => c.KataId, FakeDojoApi.MissingKataId));

        page.WaitForAssertion(() => page.Find(".error").TextContent.Should().Be("Ce kata n'existe pas."));
        page.Find("a.btn").GetAttribute("href").Should().Be("katas");
        page.Find("a.btn").TextContent.Should().Be("Retour aux katas");
    }

    [Fact]
    public void StartKata_OnAThemeThatDoesNotExist_Should_SaySo_AndLeadBackToTheKatas()
    {
        Navigation.NavigateTo("en/katas/new/inconnu");

        IRenderedComponent<StartKata> page = Render<StartKata>(p => p.Add(c => c.ThemeCode, "inconnu"));

        page.WaitForAssertion(() => page.Find(".error").TextContent.Should().Be("This theme does not exist."));
        page.Find("h1").TextContent.Should().Be("Unknown theme");
        page.Find("a.btn").GetAttribute("href").Should().Be("en/katas");
        page.Markup.Should().NotContain("at this level");
    }

    [Fact]
    public void Statements_Should_KeepTheirFrenchPunctuationOnTheLine()
    {
        IRenderedComponent<KataPage> page = Render<KataPage>(p => p.Add(c => c.KataId, FakeDojoApi.KataId));

        // The data has an ordinary space before "?": shown in French, it becomes a no-break space.
        page.WaitForAssertion(() => page.Find(".statement").TextContent.Should().Be($"Que fait AsNoTracking(){N}?"));
        page.Find("legend").TextContent.Should().Be($"Que fait AsNoTracking(){N}?");
    }

    [Fact]
    public void FreeKata_Should_SayItIsNotCounted_AndShowNothingOfTheGrades()
    {
        api.KataCounted = false;
        IRenderedComponent<KataPage> page = Render<KataPage>(p => p.Add(c => c.KataId, FakeDojoApi.KataId));
        page.WaitForAssertion(() => page.Find(".statement"));

        page.Find("input[value=B]").Change(true);
        page.Find("button.validate").Click();
        page.Find("button.next").Click();
        page.WaitForAssertion(() => page.Find("input[value=A]"));
        page.Find("input[value=A]").Change(true);
        page.Find("button.validate").Click();
        page.Find("button.next").Click();

        page.WaitForAssertion(() => page.Find(".kata-mastery").TextContent.Should().Be("Mode libre, ce kata n'est pas compté"));
        page.FindAll("[data-sensei]").Should().BeEmpty("the belt mascot touches the grades");
        page.FindAll("a[href='progression']").Should().BeEmpty();
    }

    [Fact]
    public void SeveralAnswers_Should_AddAndRemoveKeys()
    {
        IRenderedComponent<KataPage> page = Render<KataPage>(p => p.Add(c => c.KataId, FakeDojoApi.KataId));
        page.WaitForAssertion(() => page.Find(".position"));
        page.Find("input[value=B]").Change(true);
        page.Find("button.validate").Click();
        page.Find("button.next").Click();
        page.WaitForAssertion(() => page.Find(".position").TextContent.Should().Be("Question 2 / 2"));

        page.Find("input[value=A]").Change(true);
        page.Find("input[value=B]").Change(true);
        page.Find("input[value=C]").Change(true);
        page.Find("input[value=B]").Change(false);
        page.Find("button.validate").Click();

        page.Find(".stamp").TextContent.Trim().Should().Be("VALIDÉ");
    }

    [Fact]
    public void Skip_Should_AskTheOtherQuestionFirst_AndDisappearOnTheLastOne()
    {
        IRenderedComponent<KataPage> page = Render<KataPage>(p => p.Add(c => c.KataId, FakeDojoApi.KataId));
        page.WaitForAssertion(() => page.Find(".statement").TextContent.Should().Be($"Que fait AsNoTracking(){N}?"));

        page.Find("button.sec").Click();

        page.WaitForAssertion(() => page.Find(".statement").TextContent.Should().Be($"Lesquelles sont vraies{N}?"));
        page.Find("input[value=A]").Change(true);
        page.Find("button.validate").Click();
        page.Find("button.next").Click();
        page.WaitForAssertion(() => page.Find(".statement").TextContent.Should().Be($"Que fait AsNoTracking(){N}?"));
        page.FindAll("button.sec").Should().BeEmpty("skipping the last question would ask it again");
    }

    [Fact]
    public void Kata_Should_SpeakEnglish_UnderEn()
    {
        Navigation.NavigateTo($"en/katas/{FakeDojoApi.KataId}");

        IRenderedComponent<KataPage> page = Render<KataPage>(p => p.Add(c => c.KataId, FakeDojoApi.KataId));

        page.WaitForAssertion(() => page.Find(".statement").TextContent.Should().Be("What does AsNoTracking() do?"));
        page.Find("button.validate").TextContent.Trim().Should().Be("Check");
    }

    [Fact]
    public void Result_Should_StartAReviewOfTheMisses()
    {
        IRenderedComponent<KataPage> page = Render<KataPage>(p => p.Add(c => c.KataId, FakeDojoApi.KataId));
        page.WaitForAssertion(() => page.Find(".position"));
        page.Find("input[value=A]").Change(true);
        page.Find("button.validate").Click();
        page.Find("button.next").Click();
        page.WaitForAssertion(() => page.Find(".position").TextContent.Should().Be("Question 2 / 2"));
        page.Find("input[value=A]").Change(true);
        page.Find("button.validate").Click();
        page.Find("button.next").Click();

        page.WaitForAssertion(() => page.Find(".next button.btn").TextContent.Should().Contain("Refaire les 2 questions ratées"));
        page.Find(".next button.btn").Click();

        api.ReviewedKata.Should().Be(FakeDojoApi.KataId);
        Navigation.Uri.Should().EndWith($"katas/{FakeDojoApi.ReviewId}");
    }

    [Fact]
    public void StartKata_Should_DrawALearnerId_KeepTheLevel_AndOpenTheKata()
    {
        Navigation.NavigateTo("katas/new/dotnet.efcore?niveau=Senior");

        Render<StartKata>(p => p.Add(c => c.ThemeCode, "dotnet.efcore"));

        api.StartedForLearner.Should().NotBeNull().And.NotBe(Guid.Empty);
        api.StartedAtLevel.Should().Be("Senior");
        Navigation.Uri.Should().EndWith($"katas/{FakeDojoApi.KataId}");
        JSInterop.VerifyInvoke("localStorage.setItem").Arguments[0].Should().Be("dotdojo.learnerId");
    }
}

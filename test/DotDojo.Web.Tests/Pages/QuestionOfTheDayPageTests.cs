using Bunit;
using DotDojo.Web.Api;
using DotDojo.Web.Pages;
using DotDojo.Web.Tests.Abstractions;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DotDojo.Web.Tests.Pages;

/// <summary>
/// The Question of the day page: the widget, today's count with its detail held back until the visitor answers, the
/// anonymous counter of the week, and the two ways to put the question on another site.
/// </summary>
public sealed class QuestionOfTheDayPageTests : BunitContext
{
    // French typography: a no-break space before % and the colon.
    private const string N = " ";

    private static readonly DateOnly Today = new(2026, 12, 15);

    // The answers of the seven days, from Wednesday to today, Tuesday.
    private static readonly int[] DailyAnswers = [4, 0, 6, 8, 2, 12, 8];

    private readonly FakeDojoApi api = new();

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    public QuestionOfTheDayPageTests()
    {
        Services.AddSingleton<IDojoApi>(api);
        api.QuestionOfTheDayStats = new QuestionOfTheDayStatsView(
            Today,
            "dotnet.csharp-0042",
            "dotnet.csharp",
            TodayAnswers: 8,
            TodayCorrect: 5,
            TodaySources: [new SiteCountView("dotdojo.maconsult.ltd", 6, 4), new SiteCountView("autre", 2, 1)],
            Answers: 40,
            Correct: 26,
            Days: [.. Enumerable.Range(0, 7).Select(i => new DayCountView(Today.AddDays(i - 6), DailyAnswers[i], 1))],
            Sources:
            [
                new SourceCountView("dotdojo.maconsult.ltd", "Page", 25, 18),
                new SourceCountView("maconsult.ltd", "Link", 10, 5),
                new SourceCountView("maconsult.ltd", "Widget", 4, 3),
                new SourceCountView("autre", "Widget", 1, 0)
            ],
            Sites: 2,
            MostMissed: new MostMissedView(
                "dotnet.async-0007",
                new Text(
                    "Which call blocks the thread of the caller until the task completes and can deadlock a UI?",
                    "Quel appel bloque le thread de l'appelant jusqu'à la fin de la tâche et peut bloquer une interface ?"),
                5,
                1));
    }

    [Fact]
    public void Today_Should_CountTheAnswers_AndHoldTheDetailBackUntilTheAnswer()
    {
        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.Find("[data-today-answers]").TextContent.Should().Be("8 réponses");
        page.Find("[data-today-rate]").TextContent.Should().Be($"63{N}%");
        page.Find("[data-today-bar]").GetAttribute("value").Should().Be("63");
        page.Find("[data-detail]").HasAttribute("hidden").Should().BeTrue("the detail would give the answer away");
        page.Find("[data-detail-note]").TextContent.Should().Contain("quand tu as répondu");
        api.StatsDays.Should().Be(7);
    }

    [Fact]
    public void Today_Should_ListItsSites_FromTheSameTotals_HiddenUntilTheAnswer()
    {
        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.FindAll("[data-by-site] li").Select(li => $"{li.QuerySelector(".site")!.TextContent} {li.QuerySelector(".share")!.TextContent}")
            .Should().Equal("dotdojo.maconsult.ltd 6", "autre 2");
        page.Find("[data-by-site]").Closest("[data-detail]")!.HasAttribute("hidden").Should().BeTrue();
    }

    [Fact]
    public void Totals_Should_BeMarkedLive_ForTheScriptToTakeThemAgainAfterAnAnswer()
    {
        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        // wwwroot/question-du-jour.js replaces each of them by the same element of the page served after the answer.
        page.FindAll("[data-live]").Select(e => e.GetAttribute("data-live"))
            .Should().Equal("today-answers", "today-rate", "today-bar", "today-sites", "tiles", "charts");
        page.Find(".by-source").Closest("[data-live]")!.GetAttribute("data-live").Should().Be("charts");
        page.Find("[data-by-answer]").Closest("[data-live]").Should().BeNull("the detail by answer comes from the answer itself");
    }

    [Fact]
    public void Kata_Should_BeOnTheThemeOfTheQuestion()
    {
        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.Find(".more a").GetAttribute("href").Should().Be("katas/new/dotnet.csharp");
        page.Find(".more a").TextContent.Should().Be("Faire un kata →");
    }

    [Fact]
    public void Tiles_Should_ShowTheWeek()
    {
        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.Find("[data-tile=answers]").TextContent.Should().Be("40");
        page.Find("[data-tile=right]").TextContent.Should().Be($"65{N}%");
        page.Find("[data-tile=sites]").TextContent.Should().Be("2");
        page.Find("[data-tile=missed]").TextContent.Trim()
            .Should().Be($"Quel appel bloque le thread de l'appelant jusqu'à la fin de… · 20{N}%");
    }

    [Fact]
    public void Bars_Should_TakeTheirHeightFromAClass_InStepsOfFivePercent()
    {
        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.FindAll(".bars .bar").Select(b => b.ClassList.Single(c => c.StartsWith("h-", StringComparison.Ordinal)))
            .Should().Equal("h-35", "h-0", "h-50", "h-65", "h-15", "h-100", "h-65");
        page.FindAll(".bars .weekday").Select(d => d.TextContent).Should().Equal("mer", "jeu", "ven", "sam", "dim", "lun", "mar");
        page.FindAll(".bars .day")[5].GetAttribute("aria-label").Should().Be($"lun{N}: 12 réponses");
        page.Markup.Should().NotContain("style=", "the CSP refuses a style attribute");
    }

    [Fact]
    public void Sources_Should_NameTheSite_AndHowItShowsTheQuestion()
    {
        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.FindAll(".by-source tbody tr").Select(r => string.Join(" | ", r.QuerySelectorAll("td").Select(c => c.TextContent.Trim())))
            .Should().Equal(
                $"dotdojo.maconsult.ltd | page | 25 | 72{N}%",
                $"maconsult.ltd | lien | 10 | 50{N}%",
                $"maconsult.ltd | widget | 4 | 75{N}%",
                $"autre | widget | 1 | 0{N}%");
    }

    [Fact]
    public void Sources_Should_NameTheChannels_InEnglish()
    {
        Navigation.NavigateTo("en/question-du-jour");

        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.FindAll(".by-source .channel").Select(c => c.TextContent).Should().Equal("page", "link", "widget", "widget");
        page.FindAll(".by-source tbody tr b").Select(c => c.TextContent).Last().Should().Be("other");
    }

    [Fact]
    public void EmptyCounter_Should_SayNothingYet_WithoutAFalseRate()
    {
        api.QuestionOfTheDayStats = QuestionOfTheDayStatsView.Empty(Today);

        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.Find("[data-today-answers]").TextContent.Should().Be("0 réponses");
        page.Find("[data-today-rate]").TextContent.Should().Be("—");
        page.Find("[data-tile=missed]").TextContent.Trim().Should().Be("—");
        page.Find(".by-source .empty").TextContent.Should().Be("Pas encore de réponse cette semaine.");
        page.Find(".more a").GetAttribute("href").Should().Be("katas", "without a question, the kata is chosen on the Katas page");
    }

    [Fact]
    public void Widget_Should_ReceiveTheSourceOfTheLink()
    {
        Navigation.NavigateTo("question-du-jour?src=maconsult.ltd");

        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.Find("dotdojo-question-du-jour").GetAttribute("source").Should().Be("maconsult.ltd");
    }

    [Fact]
    public void Widget_WithoutALink_Should_HaveNoSource()
    {
        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.Find("dotdojo-question-du-jour").HasAttribute("source").Should().BeFalse();
    }

    [Fact]
    public void Embed_Should_GiveThePublicAddress_NotTheOneOfTheRequest()
    {
        // bUnit serves the page from http://localhost/: the snippets still name the production site.
        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.Find("[data-snippet=widget]").TextContent.Should()
            .Contain("<script src=\"https://dotdojo.maconsult.ltd/_content/DotDojo.Web/widget/dotdojo-question-du-jour.js\" defer></script>")
            .And.Contain("<dotdojo-question-du-jour lang=\"fr\"></dotdojo-question-du-jour>");
        page.Find("[data-snippet=api]").TextContent.Should()
            .StartWith("GET https://dotdojo.maconsult.ltd/api/widget/question-of-the-day?lang=fr");
        page.Markup.Should().NotContain("localhost");
        page.Find(".block-lead a").GetAttribute("href").Should().Be("https://maconsult.ltd");
    }

    [Fact]
    public void Embed_Should_FollowTheSetting_DotDojoPublicBaseUrl()
    {
        Services.AddSingleton(Options.Create(new PublicSite { PublicBaseUrl = "https://staging.example/" }));

        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.Find("[data-snippet=widget]").TextContent.Should()
            .Contain("<script src=\"https://staging.example/_content/DotDojo.Web/widget/dotdojo-question-du-jour.js\" defer></script>");
        page.Find("[data-snippet=api]").TextContent.Should().StartWith("GET https://staging.example/api/widget/question-of-the-day?lang=fr");
    }

    [Fact]
    public void Page_Should_SpeakEnglish_UnderEn()
    {
        Navigation.NavigateTo("en/question-du-jour");

        IRenderedComponent<QuestionOfTheDayPage> page = Render<QuestionOfTheDayPage>();

        page.Find("h1").TextContent.Should().Be(".NET question of the day");
        page.FindAll("h2").Select(h => h.TextContent).Should().Equal("Who answers, and from where?", "Put it on your site");
        page.FindAll(".way h3").Select(h => h.TextContent).Should().Equal("The widget", "The JSON API");
        page.Find(".more a").TextContent.Should().Be("Take a kata →");
        page.Find(".more a").GetAttribute("href").Should().Be("en/katas/new/dotnet.csharp");
        page.Find("[data-today-rate]").TextContent.Should().Be("63%");
        page.FindAll("[data-by-site] .site").Select(s => s.TextContent).Should().Equal("dotdojo.maconsult.ltd", "other");
    }
}

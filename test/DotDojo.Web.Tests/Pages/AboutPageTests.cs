using System.Globalization;
using System.Reflection;
using Bunit;
using DotDojo.Common.Domain.Grades;
using DotDojo.Web.Api;
using DotDojo.Web.Localization;
using DotDojo.Web.Pages;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Web.Tests.Pages;

/// <summary>
/// The rules page (ADR 0011): every number it shows comes from the constants of the domain, so that a change of a grid,
/// a weight or the readiness reaches the page without touching its text.
/// </summary>
public sealed class AboutPageTests : BunitContext
{
    // French typography: a no-break space before % and the colon.
    private const string N = "\u00A0";

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    [Fact]
    public void PassMarks_Should_BeThoseOfTheExamGrids()
    {
        IRenderedComponent<AboutPage> page = Render<AboutPage>();

        page.FindAll("[data-line-card] .line-value").Select(e => e.TextContent)
            .Should().Equal(GradeExams.All.Select(e => $"{e.PassPercent}{N}%"));
        page.FindAll("[data-line-card]").Select(e => e.GetAttribute("data-line-card"))
            .Should().Equal(GradeExams.All.Select(e => e.Grade.ToString()));
    }

    [Fact]
    public void ExamGrid_Should_ShowTheQuestions_TheLevels_AndThePassMarkOfEachExam()
    {
        IRenderedComponent<AboutPage> page = Render<AboutPage>();

        IReadOnlyList<AngleSharp.Dom.IElement> rows = page.FindAll("[data-exam]");
        rows.Should().HaveCount(GradeExams.All.Count);
        foreach ((GradeExam exam, AngleSharp.Dom.IElement row) in GradeExams.All.Zip(rows))
        {
            row.QuerySelector("[data-questions]")!.TextContent.Should().Be(exam.QuestionCount.ToString(CultureInfo.InvariantCulture));
            row.TextContent.Should().Contain($"{exam.PassPercent}{N}% de bonnes réponses");
            // The difficulty bar lists the levels from the easiest to the hardest, with their shares.
            row.QuerySelectorAll("[data-level]").Select(g => $"{g.GetAttribute("data-level")} {g.TextContent.Trim()}")
                .Should().Equal(exam.Levels
                    .OrderBy(l => QuestionLevels.Points(l.Level))
                    .Select(l => $"{l.Level} {l.Percent}{N}%"));
        }
    }

    [Fact]
    public void BlackBelt_Should_ShowItsTimer_AndItsMinimumPerFamily()
    {
        GradeExam black = GradeExams.For(Grade.Black)!;

        IRenderedComponent<AboutPage> page = Render<AboutPage>();

        page.Find("[data-exam=Black] .extra").TextContent
            .Should().Be($"⏱ {black.SecondsPerQuestion} s par question · au moins {black.FamilyMinimumPercent}{N}% dans chaque famille");
        page.Find("[data-strict]").TextContent.Should()
            .Contain($"Une famille de {GradeExam.FamilyRuleMinimumQuestions} questions ou plus sous {black.FamilyMinimumPercent}{N}%")
            .And.Contain($"même avec {black.PassPercent}{N}% au total");
    }

    [Fact]
    public void Weights_Should_BeThoseOfTheFamilies()
    {
        IRenderedComponent<AboutPage> page = Render<AboutPage>();

        page.FindAll("[data-weight]").Select(e => int.Parse(e.GetAttribute("data-weight")!, CultureInfo.InvariantCulture))
            .Should().Equal(ThemeFamilies.All.Select(ThemeFamilies.Weight));
    }

    [Fact]
    public void Weights_Should_ReadTheSame_InTheTextAndInTheTable()
    {
        IRenderedComponent<AboutPage> page = Render<AboutPage>();

        // "Données × 25 %" in the sentence, "× 25 %" in the example table: one writing, never "×25".
        IEnumerable<string> inText = page.FindAll("[data-weight]").Select(e => e.TextContent[e.TextContent.IndexOf('×', StringComparison.Ordinal)..]);
        IEnumerable<string> inTable = page.FindAll("[data-example-row] [data-label^=Coefficient]").Select(e => e.TextContent);

        inText.Should().OnlyContain(w => w.StartsWith("×\U000000A0", StringComparison.Ordinal) && w.EndsWith($"{N}%", StringComparison.Ordinal));
        inTable.Should().NotBeEmpty().And.OnlyContain(w => inText.Contains(w));
    }

    [Fact]
    public void Readiness_Should_UseTheWindow_TheMinimum_AndTheRetakeDelayOfTheDomain()
    {
        IRenderedComponent<AboutPage> page = Render<AboutPage>();

        page.Find("[data-window]").TextContent.Should().Be($"{GradeReadiness.Window} dernières réponses");
        page.Find(".tip").TextContent.Should().Contain($"au moins {GradeReadiness.MinimumAnswers} réponses");
        page.Find("[data-retake]").TextContent.Should().Be($"{(int)GradeExams.RetakeDelay.TotalHours} heures");
    }

    [Fact]
    public void Example_Should_ComputeItsReadinessAsTheDomainDoes()
    {
        GradeExam first = GradeExams.All[0];
        // The marks of the example: 80, 70, 60 and 75 % of the window, and Practices one answer short of the minimum.
        int expected = GradeReadiness.Of(family => family switch
        {
            ThemeFamily.Language => GradeReadiness.FamilyPercent(GradeReadiness.Window * 80 / 100, GradeReadiness.Window),
            ThemeFamily.Architecture => GradeReadiness.FamilyPercent(GradeReadiness.Window * 70 / 100, GradeReadiness.Window),
            ThemeFamily.Data => GradeReadiness.FamilyPercent(GradeReadiness.Window * 60 / 100, GradeReadiness.Window),
            ThemeFamily.Scrum => GradeReadiness.FamilyPercent(GradeReadiness.Window * 75 / 100, GradeReadiness.Window),
            _ => GradeReadiness.FamilyPercent(0, GradeReadiness.MinimumAnswers - 1)
        });

        IRenderedComponent<AboutPage> page = Render<AboutPage>();

        page.Find("[data-readiness]").TextContent.Should().Be($"{expected}{N}%");
        page.Find("[data-missing]").TextContent.Should().Be($"Il manque {first.PassPercent - expected}{N}%.");
        page.Find("[data-line]").GetAttribute("data-line").Should().Be(first.PassPercent.ToString(CultureInfo.InvariantCulture));
        page.Find("[data-example-row=Practices]").TextContent.Should().Contain($"{GradeReadiness.MinimumAnswers - 1} réponses seulement = 0{N}%");
        // Today's constants give the figures of the validated model.
        expected.Should().Be(64);
        (first.PassPercent - expected).Should().Be(6);
    }

    [Fact]
    public void Unlocks_Should_FollowTheKataLevelsOfEachBelt()
    {
        IRenderedComponent<AboutPage> page = Render<AboutPage>();

        page.FindAll("[data-unlock-step]").Select(li => string.Join(' ', li.TextContent.Split((char[])[' ', '\n'], StringSplitOptions.RemoveEmptyEntries)))
            .Should().Equal(
                $"Blanche et jaune{N}: Junior et Medior.",
                $"Dès la {UiText.BeltColor(GradeExams.UnlockedAt(QuestionLevels.Senior).ToString()).Fr}{N}: Senior en plus.",
                $"Dès la {UiText.BeltColor(GradeExams.UnlockedAt(QuestionLevels.Expert).ToString()).Fr}{N}: Expert en plus.");
    }

    [Fact]
    public void Page_Should_SpeakEnglish_UnderEn()
    {
        Navigation.NavigateTo("en/a-propos");

        IRenderedComponent<AboutPage> page = Render<AboutPage>();

        page.Find("h1").TextContent.Should().Be("The rules of the dojo");
        page.Find("[data-window]").TextContent.Should().Be($"{GradeReadiness.Window} latest answers");
        page.Find("[data-exam=Black] [data-label]").GetAttribute("data-label").Should().Be("Questions: ");
        page.Markup.Should().NotContain("Ceinture").And.NotContain("réponses");
        // English typography: no space before the per cent sign.
        page.FindAll("[data-line-card] .line-value").Select(e => e.TextContent)
            .Should().Equal(GradeExams.All.Select(e => $"{e.PassPercent}%"));
        page.Markup.Should().NotContain(" %").And.NotContain($"{N}%");
    }

    [Fact]
    public void Page_Should_UseNoInlineStyle()
    {
        IRenderedComponent<AboutPage> page = Render<AboutPage>();

        page.FindAll("[style]").Should().BeEmpty("the Content-Security-Policy allows no inline style");
        page.FindAll("style").Should().BeEmpty();
    }

    [Fact]
    public void Texts_Should_ExistInBothLanguages()
    {
        IEnumerable<Text> texts = typeof(RulesText)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(Text))
            .Select(f => (Text)f.GetValue(null)!);

        texts.Should().OnlyContain(t => !string.IsNullOrWhiteSpace(t.En) && !string.IsNullOrWhiteSpace(t.Fr));
    }
}

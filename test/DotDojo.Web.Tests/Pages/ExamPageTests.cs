using Bunit;
using DotDojo.Web.Api;
using DotDojo.Web.Browser;
using DotDojo.Web.Catalog;
using DotDojo.Web.Pages;
using DotDojo.Web.Tests.Abstractions;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Web.Tests.Pages;

/// <summary>An exam through the page: timer, answers saved at once, navigation, marks, finish, correction.</summary>
public sealed class ExamPageTests : BunitContext
{
    private readonly FakeDojoApi api = new();

    public ExamPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IDojoApi>(api);
        Services.AddScoped<BrowserStore>();
    }

    [Fact]
    public void Exam_Should_ShowTheServerTime_AndNoCorrection()
    {
        api.ExamRemainingSeconds = 17 * 60 + 42;

        IRenderedComponent<ExamPage> page = Render<ExamPage>(p => p.Add(c => c.ExamId, FakeDojoApi.ExamId));

        page.WaitForAssertion(() => page.Find(".timer").TextContent.Should().Contain("17:42"));
        page.FindAll(".numbers .number").Should().HaveCount(2);
        page.FindAll(".correction, .stamp, .option-mark").Should().BeEmpty("an exam is corrected at the end");
    }

    [Fact]
    public void Answers_Should_BeSavedAtOnce_AndShowInTheNavigation()
    {
        IRenderedComponent<ExamPage> page = Render<ExamPage>(p => p.Add(c => c.ExamId, FakeDojoApi.ExamId));
        page.WaitForAssertion(() => page.Find(".statement"));

        page.Find("input[value=B]").Change(true);

        api.ExamAnswersRecorded.Should().Be(1);
        page.Find(".number.current").ClassList.Should().Contain("answered");

        page.Find("button.following").Click();
        page.Find(".statement").TextContent.Should().Be("Lesquelles sont vraies\u00A0?");
        page.Find("button.mark").Click();
        page.FindAll(".number")[1].ClassList.Should().Contain("marked");
    }

    [Fact]
    public void Finish_Should_AskFirst_WhenQuestionsHaveNoAnswer_ThenShowTheCorrection()
    {
        IRenderedComponent<ExamPage> page = Render<ExamPage>(p => p.Add(c => c.ExamId, FakeDojoApi.ExamId));
        page.WaitForAssertion(() => page.Find(".statement"));
        page.Find("input[value=B]").Change(true);

        page.Find("button.finish").Click();
        page.Markup.Should().Contain("Une question n'a pas encore de réponse.");
        page.Find("button.finish").Click();

        page.WaitForAssertion(() => page.Find(".score").TextContent.Should().Contain("1 / 2"));
        page.FindAll(".correction-item").Should().HaveCount(2);
        page.Find(".correction-item.is-wrong summary").TextContent.Should().Contain("—").And.Contain("Lesquelles sont vraies\u00A0?");
    }

    [Fact]
    public void TimeUp_Should_FinishTheExam()
    {
        api.ExamRemainingSeconds = 0;

        IRenderedComponent<ExamPage> page = Render<ExamPage>(p => p.Add(c => c.ExamId, FakeDojoApi.ExamId));

        page.WaitForAssertion(() => page.Find(".score").TextContent.Should().Contain("0 / 2"));
    }

    [Fact]
    public void Failure_Should_GiveTheRetake_AndTheDetailByFamily()
    {
        IRenderedComponent<ExamPage> page = Render<ExamPage>(p => p.Add(c => c.ExamId, FakeDojoApi.ExamId));
        page.WaitForAssertion(() => page.Find(".statement"));
        page.Find("input[value=B]").Change(true);
        page.Find("button.finish").Click();
        page.Find("button.finish").Click();

        page.WaitForAssertion(() => page.Find(".outcome").TextContent.Should().Be("Examen échoué, repassage dans 24 h"));
        page.FindAll(".by-family li").Select(li => li.TextContent.Trim())
            .Should().Equal("C# et langage\u00A0: 0 / 1", "Données\u00A0: 1 / 1");
    }

    [Fact]
    public void Success_Should_SayTheBeltIsEarned()
    {
        IRenderedComponent<ExamPage> page = Render<ExamPage>(p => p.Add(c => c.ExamId, FakeDojoApi.ExamId));
        page.WaitForAssertion(() => page.Find(".statement"));
        page.Find("input[value=B]").Change(true);
        page.Find("button.following").Click();
        page.Find("input[value=A]").Change(true);
        page.Find("input[value=C]").Change(true);
        page.Find("button.finish").Click();

        page.WaitForAssertion(() => page.Find(".outcome").TextContent.Should().Be("Ceinture noire obtenue"));
    }
}

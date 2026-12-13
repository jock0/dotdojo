using Bunit;
using DotDojo.Web.Api;
using DotDojo.Web.Components;
using DotDojo.Web.Tests.Abstractions;
using FluentAssertions;

namespace DotDojo.Web.Tests.Components;

public sealed class ComponentsTests : BunitContext
{
    [Theory]
    [InlineData("Junior", "●○○○")]
    [InlineData("Expert", "●●●●")]
    public void LevelBadge_Should_ShowTheLevel_InDotsAndWords(string level, string dots)
    {
        IRenderedComponent<LevelBadge> badge = Render<LevelBadge>(p => p.Add(c => c.Level, level));

        badge.Markup.Should().Contain(dots).And.Contain(level);
    }

    [Fact]
    public void QuestionCard_Should_LetterTheOptionsByPosition_AndAnswerWithTheirKeys()
    {
        // Shuffled by the server: key C comes first. It is shown as A, and still answers as C.
        QuestionView shuffled = FakeDojoApi.OneAnswer with
        {
            Options = [new("C", new("Third", "Troisième")), new("A", new("First", "Première"))]
        };

        IRenderedComponent<QuestionCard> card = Render<QuestionCard>(p => p.Add(c => c.Question, shuffled));

        card.FindAll(".option-key").Select(k => k.TextContent).Should().Equal("A", "B");
        card.FindAll("input").Select(i => i.GetAttribute("value")).Should().Equal("C", "A");
    }

    [Fact]
    public void Correction_Should_SayTheVerdictInWords_NotOnlyWithColour()
    {
        var wrong = new AnswerView(false, ["B"], new Text("Because.", "Parce que."), false, 0, 2);

        IRenderedComponent<Correction> correction = Render<Correction>(p => p.Add(c => c.Answer, wrong));

        correction.Find(".verdict").TextContent.Should().Contain("✗").And.Contain("À revoir");
        correction.Find(".explanation").TextContent.Should().Be("Parce que.");
    }

    [Fact]
    public void Correction_Should_FollowTheLanguage()
    {
        var right = new AnswerView(true, ["B"], new Text("Because.", "Parce que."), false, 1, 2);

        IRenderedComponent<Correction> correction = Render<Correction>(p => p
            .Add(c => c.Answer, right)
            .Add(c => c.Language, Languages.English));

        correction.Find(".verdict").TextContent.Should().Contain("✔").And.Contain("Correct");
        correction.Find(".explanation").TextContent.Should().Be("Because.");
    }

    [Fact]
    public void QuestionCard_Should_UseRadios_ForOneAnswer_AndCheckboxes_ForSeveral()
    {
        IRenderedComponent<QuestionCard> single = Render<QuestionCard>(p => p.Add(c => c.Question, FakeDojoApi.OneAnswer));
        IRenderedComponent<QuestionCard> several = Render<QuestionCard>(p => p.Add(c => c.Question, FakeDojoApi.SeveralAnswers));

        single.FindAll("input[type=radio]").Should().HaveCount(2);
        several.FindAll("input[type=checkbox]").Should().HaveCount(3);
        several.Markup.Should().Contain("Plusieurs réponses");
    }

    [Fact]
    public void QuestionCard_Should_ShowNoCorrection_BeforeTheAnswer()
    {
        IRenderedComponent<QuestionCard> card = Render<QuestionCard>(p => p.Add(c => c.Question, FakeDojoApi.OneAnswer));

        card.FindAll(".option-mark").Should().BeEmpty();
        card.FindAll(".is-right, .is-wrong").Should().BeEmpty();
        card.Find("fieldset").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void QuestionCard_Should_MarkTheRightAnswerInWords_AndLock_AfterTheAnswer()
    {
        IRenderedComponent<QuestionCard> card = Render<QuestionCard>(p => p
            .Add(c => c.Question, FakeDojoApi.OneAnswer)
            .Add(c => c.SelectedKeys, new HashSet<string> { "A" })
            .Add(c => c.CorrectKeys, ["B"]));

        card.Find(".is-wrong").TextContent.Should().Contain("Met en cache").And.Contain("✘ Ta réponse");
        card.Find(".is-right .option-mark").TextContent.Should().Contain("Bonne réponse");
        card.Find("fieldset").HasAttribute("disabled").Should().BeTrue();
    }

    [Theory]
    [InlineData(true, "VALIDÉ")]
    [InlineData(false, "À REVOIR")]
    public void Stamp_Should_SayTheVerdictInWords(bool isCorrect, string word)
    {
        IRenderedComponent<Stamp> stamp = Render<Stamp>(p => p.Add(c => c.IsCorrect, isCorrect));

        stamp.Find(".stamp").TextContent.Trim().Should().Be(word);
    }
}

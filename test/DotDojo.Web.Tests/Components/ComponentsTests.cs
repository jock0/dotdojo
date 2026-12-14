using Bunit;
using DotDojo.Web.Api;
using DotDojo.Web.Catalog;
using DotDojo.Web.Components;
using DotDojo.Web.Localization;
using DotDojo.Web.Tests.Abstractions;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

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

        correction.Find(".verdict").TextContent.Should().Contain("✘").And.Contain("À revoir");
        correction.Find(".explanation").TextContent.Should().Be("Parce que.");
    }

    [Fact]
    public void Correction_Should_GiveTheExplanationItsFrenchTypography()
    {
        var wrong = new AnswerView(false, ["B"], new Text("Why? Because.", "Pourquoi ? Parce que « non »."), false, 0, 2);

        IRenderedComponent<Correction> correction = Render<Correction>(p => p.Add(c => c.Answer, wrong));

        correction.Find(".explanation").TextContent.Should().Be("Pourquoi\u00A0? Parce que «\u00A0non\u00A0».");
        correction.Find(".verdict").TextContent.Should().Contain("pourquoi\u00A0?");
    }

    [Fact]
    public void ThemeChooser_Should_ShowTheThemeNames_NotTheirCodes()
    {
        Services.AddSingleton<IDojoApi>(new FakeDojoApi());

        IRenderedComponent<ThemeChooser> chooser = Render<ThemeChooser>(p => p
            .Add(c => c.Header, "<h1>Katas</h1>")
            .Add(c => c.PagePath, "katas")
            .Add(c => c.StartPath, "katas/new"));

        AngleSharp.Dom.IElement card = chooser.Find("a[data-theme-code]");
        card.GetAttribute("data-theme-code").Should().Be("dotnet.efcore", "the script finds the card by its code");
        card.TextContent.Should().Contain("EF Core").And.NotContain("dotnet.efcore");
        chooser.FindAll(".slug").Should().BeEmpty();
    }

    [Theory]
    [InlineData(Languages.French, "Niveau\u00A0:", "Famille\u00A0:", "0\u00A0%", "{0}\u00A0%")]
    [InlineData(Languages.English, "Level:", "Family:", "0%", "{0}%")]
    public void ThemeChooser_Should_FollowTheTypographyOfTheLanguage(
        string language, string level, string family, string mastery, string template)
    {
        Services.AddSingleton<IDojoApi>(new FakeDojoApi());

        IRenderedComponent<ThemeChooser> chooser = Render<ThemeChooser>(p => p
            .Add(c => c.Header, "<h1>Katas</h1>")
            .Add(c => c.Language, language)
            .Add(c => c.PagePath, "katas")
            .Add(c => c.StartPath, "katas/new"));

        chooser.FindAll(".filters .label").Select(l => l.TextContent).Should().Equal(level, family);
        chooser.Find("[data-mastery]").TextContent.Should().Be(mastery);
        chooser.Find("[data-mastery]").GetAttribute("data-template").Should().Be(template, "wwwroot/progress.js fills it in");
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
    }

    [Fact]
    public void QuestionCard_Should_SayHowManyAnswersAreExpected_NeverWhich()
    {
        IRenderedComponent<QuestionCard> single = Render<QuestionCard>(p => p.Add(c => c.Question, FakeDojoApi.OneAnswer));
        IRenderedComponent<QuestionCard> several = Render<QuestionCard>(p => p.Add(c => c.Question, FakeDojoApi.SeveralAnswers));
        IRenderedComponent<QuestionCard> english = Render<QuestionCard>(p => p
            .Add(c => c.Question, FakeDojoApi.SeveralAnswers)
            .Add(c => c.Language, Languages.English));

        single.Find(".question-id").TextContent.Should().EndWith("Une réponse");
        several.Find(".question-id").TextContent.Should().EndWith("2 réponses");
        english.Find(".question-id").TextContent.Should().EndWith("2 answers");
        several.FindAll(".is-right, .option-mark").Should().BeEmpty("the count says how many, not which");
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

    [Theory]
    [InlineData("Black", "belt-black")]
    [InlineData("Yellow", "belt-yellow")]
    public void BeltIcon_Should_TakeTheColourOfItsGrade_FromTheStylesheet(string grade, string cssClass)
    {
        IRenderedComponent<BeltIcon> icon = Render<BeltIcon>(p => p.Add(c => c.Grade, grade));

        icon.Find("svg").ClassList.Should().Contain(cssClass);
        icon.Find("svg").GetAttribute("aria-hidden").Should().Be("true");
        icon.Markup.Should().NotContain("style=", "the CSP has no 'unsafe-inline' for styles");
    }

    [Theory]
    [InlineData(1, "1 réponse sur 5 minimum")]
    [InlineData(3, "3 réponses sur 5 minimum")]
    public void AnswersOutOfMinimum_Should_AgreeInNumber(int answers, string french)
    {
        UiText.AnswersOutOfMinimum(answers).Fr.Should().Be(french);
    }

    [Theory]
    [InlineData(2, "Junior", "2 questions en Junior")]
    [InlineData(1, "Senior", "1 question en Senior")]
    [InlineData(14, null, "14 questions")]
    public void QuestionCountAt_Should_NameTheLevel(int count, string? level, string french)
    {
        UiText.QuestionCountAt(count, level).Fr.Should().Be(french);
    }

    [Theory]
    [InlineData(1, 14, "1 question maîtrisée sur 14")]
    [InlineData(5, 14, "5 questions maîtrisées sur 14")]
    public void MasteredQuestions_Should_AgreeInNumber(int mastered, int questions, string french)
    {
        UiText.MasteredQuestions(mastered, questions).Fr.Should().Be(french);
    }

    [Fact]
    public void ThemeCatalog_Should_GiveEachCodeOneCard_UnderItsOwnLabel()
    {
        // A theme listed twice, or a label paired with another theme's code, shows a wrong card on the Katas page.
        string[] codes = [.. Directory.GetFiles(ContentFolder(), "*.json").Select(Path.GetFileNameWithoutExtension).OfType<string>()];

        codes.Should().OnlyHaveUniqueItems();
        codes.Select(c => ThemeCatalog.Get(c).Code).Should().Equal(codes);
        codes.Select(c => ThemeCatalog.Get(c).Label.Fr).Should().OnlyHaveUniqueItems();
        ThemeCatalog.Get("dotnet.messaging").Label.Fr.Should().Be("Messagerie");
        ThemeCatalog.Get("dotnet.security").Label.Fr.Should().Be("Sécurité des API");
    }

    private static string ContentFolder()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !Directory.Exists(Path.Combine(folder.FullName, "content", "questions")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(folder!.FullName, "content", "questions");
    }
}

using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Domain.Questions;
using DotDojo.Modules.Questions.UnitTests.Abstractions;
using FluentAssertions;

namespace DotDojo.Modules.Questions.UnitTests.Questions;

public class QuestionRulesTests : BaseTest
{
    [Fact]
    public void Check_Should_AcceptValidQuestion()
    {
        QuestionRules.Check(ValidContent()).Should().BeEmpty();
    }

    public static TheoryData<string, QuestionContent> InvalidContents => new()
    {
        { "Themes.InvalidCode", ValidContent() with { ThemeCode = "efcore", Id = "efcore-0001" } },
        { "Questions.InvalidId", ValidContent() with { Id = "dotnet.efcore-1" } },
        { "Questions.InvalidId", ValidContent() with { Id = "dotnet.sql-0001" } },
        { "Questions.InvalidVersion", ValidContent() with { Version = 0 } },
        { "Questions.MissingText", ValidContent() with { Statement = new LocalizedText(" ", "Énoncé") } },
        { "Questions.MissingText", ValidContent() with { Explanation = new LocalizedText(string.Empty, "Explication") } },
        { "Questions.InvalidOptionCount", ValidContent() with { Options = [Option("A", "Only one")], CorrectKeys = ["A"] } },
        {
            "Questions.InvalidOptionCount",
            ValidContent() with { Options = [.. "ABCDEFG".Select(k => Option(k.ToString(), $"Answer {k}"))] }
        },
        {
            "Questions.InvalidOptionKeys",
            ValidContent() with { Options = [Option("A", "One"), Option("C", "Two")], CorrectKeys = ["A"] }
        },
        {
            "Questions.DuplicateOptions",
            ValidContent() with { Options = [Option("A", "Same"), Option("B", "Same")], CorrectKeys = ["A"] }
        },
        { "Questions.InvalidCorrectKeys", ValidContent() with { CorrectKeys = [] } },
        { "Questions.InvalidCorrectKeys", ValidContent() with { CorrectKeys = ["E"] } },
        { "Questions.InvalidCorrectKeys", ValidContent() with { Type = QuestionType.MultipleAnswers, CorrectKeys = ["B", "B"] } },
        { "Questions.SingleNeedsOneCorrect", ValidContent() with { CorrectKeys = ["A", "B"] } },
        {
            "Questions.AllOptionsCorrect",
            ValidContent() with { Type = QuestionType.MultipleAnswers, CorrectKeys = ["A", "B", "C", "D"] }
        }
    };

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void Check_Should_ReportBrokenRule(string expectedCode, QuestionContent content)
    {
        IReadOnlyList<Error> errors = QuestionRules.Check(content);

        errors.Select(e => e.Code).Should().Contain(expectedCode);
    }

    [Fact]
    public void Check_Should_AcceptMultipleAnswersWithSeveralCorrectKeys()
    {
        QuestionContent content = ValidContent() with
        {
            Type = QuestionType.MultipleAnswers,
            CorrectKeys = ["A", "C"]
        };

        QuestionRules.Check(content).Should().BeEmpty();
    }

    [Fact]
    public void Check_Should_ReportEveryBrokenRuleAtOnce()
    {
        QuestionContent content = ValidContent() with
        {
            Version = 0,
            Statement = new LocalizedText(string.Empty, string.Empty),
            CorrectKeys = ["A", "B"]
        };

        QuestionRules.Check(content).Select(e => e.Code).Should().BeEquivalentTo(
            "Questions.InvalidVersion",
            "Questions.MissingText",
            "Questions.SingleNeedsOneCorrect");
    }
}

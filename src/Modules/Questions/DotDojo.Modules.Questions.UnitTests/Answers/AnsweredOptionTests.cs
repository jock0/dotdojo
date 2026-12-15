using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Domain.Answers;
using DotDojo.Modules.Questions.Domain.Questions;
using DotDojo.Modules.Questions.UnitTests.Abstractions;
using FluentAssertions;

namespace DotDojo.Modules.Questions.UnitTests.Answers;

/// <summary>The answer the counter keeps: keys of the question, sorted, and whether they are the right ones.</summary>
public class AnsweredOptionTests : BaseTest
{
    private static readonly Question Single = Question.Create(ValidContent()).Value;

    private static readonly Question Multiple = Question.Create(ValidContent() with
    {
        Type = QuestionType.MultipleAnswers,
        CorrectKeys = ["A", "C"]
    }).Value;

    [Theory]
    [InlineData("B", "B", true)]
    [InlineData("b", "B", true)]
    [InlineData("A", "A", false)]
    public void Parse_Should_KeepTheKey_AndTellIfItIsRight(string option, string keys, bool isCorrect)
    {
        AnsweredOption.Parse(Single, option).Value.Should().Be(new AnsweredOption(keys, isCorrect));
    }

    [Theory]
    [InlineData("C,A", "A,C", true)]
    [InlineData(" a , c ", "A,C", true)]
    [InlineData("A", "A", false)]
    [InlineData("A,B,C", "A,B,C", false)]
    public void Parse_Should_SortTheKeysOfSeveralAnswers(string option, string keys, bool isCorrect)
    {
        AnsweredOption.Parse(Multiple, option).Value.Should().Be(new AnsweredOption(keys, isCorrect));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("E")]
    [InlineData("A,B")]
    [InlineData("B,B")]
    [InlineData("Caches the results")]
    public void Parse_Should_RefuseAnythingButOneKeyOfTheQuestion(string? option)
    {
        Result<AnsweredOption> result = AnsweredOption.Parse(Single, option);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("QuestionOfTheDay.InvalidOption");
    }

    [Fact]
    public void Parse_Should_RefuseTheSameKeyTwice_InSeveralAnswers()
    {
        AnsweredOption.Parse(Multiple, "A,A").IsFailure.Should().BeTrue();
    }
}

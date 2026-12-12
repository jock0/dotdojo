using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;
using DotDojo.Modules.Sessions.UnitTests.Abstractions;
using FluentAssertions;

namespace DotDojo.Modules.Sessions.UnitTests.Katas;

public class QuizSessionTests : BaseTest
{
    private static readonly SessionQuestion First = Question("dotnet.efcore-0001");
    private static readonly SessionQuestion Second = Question("dotnet.efcore-0002");

    private static QuizSession TwoQuestionKata() =>
        QuizSession.StartKata("dotnet.efcore", [First.Id, Second.Id], Now).Value;

    [Fact]
    public void StartKata_Should_Fail_WhenThemeHasNoQuestion()
    {
        Result<QuizSession> result = QuizSession.StartKata("dotnet.devops", [], Now);

        result.Error.Code.Should().Be("Katas.NoQuestions");
    }

    [Fact]
    public void StartKata_Should_Fail_WhenAQuestionAppearsTwice()
    {
        Result<QuizSession> result = QuizSession.StartKata("dotnet.efcore", [First.Id, First.Id], Now);

        result.Error.Code.Should().Be("Katas.InvalidQuestionSet");
    }

    [Fact]
    public void Answer_Should_CorrectAtOnce_AndRaiseQuestionAnswered()
    {
        QuizSession kata = TwoQuestionKata();

        Result<SessionAnswer> answer = kata.Answer(First, ["B"], Now.AddSeconds(20));

        answer.Value.IsCorrect.Should().BeTrue();
        kata.NextQuestionId.Should().Be(Second.Id);
        kata.IsCompleted.Should().BeFalse();
        AssertDomainEventWasPublished<QuestionAnsweredDomainEvent>(kata).IsCorrect.Should().BeTrue();
    }

    [Fact]
    public void Answer_Should_CarryTheLearnerId_IntoQuestionAnswered()
    {
        var learnerId = Guid.NewGuid();
        QuizSession kata = QuizSession.StartKata("dotnet.efcore", [First.Id], Now, learnerId).Value;

        kata.Answer(First, ["B"], Now);

        kata.LearnerId.Should().Be(learnerId);
        AssertDomainEventWasPublished<QuestionAnsweredDomainEvent>(kata).LearnerId.Should().Be(learnerId);
    }

    [Fact]
    public void Answer_Should_CompleteKata_OnLastQuestion()
    {
        QuizSession kata = TwoQuestionKata();
        kata.Answer(First, ["B"], Now.AddSeconds(20));

        kata.Answer(Second, ["A"], Now.AddSeconds(45));

        kata.IsCompleted.Should().BeTrue();
        kata.CompletedOnUtc.Should().Be(Now.AddSeconds(45));
        kata.CorrectCount.Should().Be(1);
        kata.NextQuestionId.Should().BeNull();
        AssertDomainEventWasPublished<QuizCompletedDomainEvent>(kata).SessionId.Should().Be(kata.Id);
    }

    [Fact]
    public void Answer_Should_Fail_WhenQuestionAlreadyAnswered()
    {
        QuizSession kata = TwoQuestionKata();
        kata.Answer(First, ["B"], Now);

        kata.Answer(First, ["A"], Now).Error.Code.Should().Be("Katas.AlreadyAnswered");
        kata.Answers.Should().ContainSingle();
    }

    [Fact]
    public void Answer_Should_Fail_WhenQuestionIsNotInKata()
    {
        QuizSession kata = TwoQuestionKata();

        kata.Answer(Question("dotnet.efcore-0099"), ["B"], Now).Error.Code.Should().Be("Katas.QuestionNotInSession");
    }

    public static TheoryData<string[]> InvalidSelections => new([], ["Z"]);

    [Theory]
    [MemberData(nameof(InvalidSelections))]
    public void Answer_Should_Fail_WhenSelectionIsInvalid(string[] selected)
    {
        QuizSession kata = TwoQuestionKata();

        kata.Answer(First, selected, Now).Error.Code.Should().Be("Katas.InvalidSelection");
        kata.Answers.Should().BeEmpty();
    }

    [Fact]
    public void Answer_Should_Fail_WhenKataIsCompleted()
    {
        QuizSession kata = QuizSession.StartKata("dotnet.efcore", [First.Id], Now).Value;
        kata.Answer(First, ["B"], Now);

        kata.Answer(First, ["B"], Now).Error.Code.Should().Be("Katas.AlreadyCompleted");
    }

    [Fact]
    public void StartKata_Should_KeepTheChosenLevel()
    {
        QuizSession kata = QuizSession.StartKata("dotnet.efcore", [First.Id], Now, level: "Senior").Value;

        kata.Level.Should().Be("Senior");
    }

    [Fact]
    public void Skip_Should_MoveTheQuestionToTheEnd()
    {
        QuizSession kata = TwoQuestionKata();

        kata.Skip(First.Id).IsSuccess.Should().BeTrue();

        kata.QuestionIds.Should().Equal(Second.Id, First.Id);
        kata.NextQuestionId.Should().Be(Second.Id);
        kata.Answers.Should().BeEmpty();
    }

    [Fact]
    public void Skip_Should_Fail_WhenQuestionAlreadyAnswered()
    {
        QuizSession kata = TwoQuestionKata();
        kata.Answer(First, ["B"], Now);

        kata.Skip(First.Id).Error.Code.Should().Be("Katas.AlreadyAnswered");
        kata.QuestionIds.Should().Equal(First.Id, Second.Id);
    }

    [Fact]
    public void Skip_Should_Fail_WhenQuestionIsNotInKata()
    {
        QuizSession kata = TwoQuestionKata();

        kata.Skip("dotnet.efcore-0099").Error.Code.Should().Be("Katas.QuestionNotInSession");
    }

    [Fact]
    public void Skip_Should_Fail_WhenKataIsCompleted()
    {
        QuizSession kata = QuizSession.StartKata("dotnet.efcore", [First.Id], Now).Value;
        kata.Answer(First, ["B"], Now);

        kata.Skip(First.Id).Error.Code.Should().Be("Katas.AlreadyCompleted");
    }

    [Fact]
    public void WrongQuestionIds_Should_ListOnlyTheWrongAnswers()
    {
        QuizSession kata = TwoQuestionKata();
        kata.Answer(First, ["B"], Now);
        kata.Answer(Second, ["A"], Now);

        kata.WrongQuestionIds.Should().Equal(Second.Id);
    }
}

using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;
using DotDojo.Modules.Sessions.Domain.Grades;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;
using DotDojo.Modules.Sessions.UnitTests.Abstractions;
using FluentAssertions;

namespace DotDojo.Modules.Sessions.UnitTests.Exams;

public class ExamTests : BaseTest
{
    private static readonly SessionQuestion First = Question("dotnet.efcore-0001");
    private static readonly SessionQuestion Second = Question("dotnet.efcore-0002");
    // The black belt exam, the only timed one (ADR 0011): 90 seconds per question.
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(2 * 90);

    private static QuizSession TwoQuestionExam() =>
        QuizSession.StartGradeExam(
            GradeExams.For(Grade.Black)!,
            [new DrawnQuestion(First.Id, First.ThemeCode), new DrawnQuestion(Second.Id, Second.ThemeCode)],
            Now,
            Guid.NewGuid()).Value;

    [Fact]
    public void StartExam_Should_FixTheEndTime_OnTheServer()
    {
        QuizSession exam = TwoQuestionExam();

        exam.Mode.Should().Be(SessionMode.Exam);
        exam.EndsAtUtc.Should().Be(Now + Duration);
    }

    [Fact]
    public void RecordExamAnswer_Should_RaiseNothing_AndNotComplete_EvenWhenAllAreAnswered()
    {
        QuizSession exam = TwoQuestionExam();

        exam.RecordExamAnswer(First, ["B"], Now.AddMinutes(1)).IsSuccess.Should().BeTrue();
        exam.RecordExamAnswer(Second, ["A"], Now.AddMinutes(2)).IsSuccess.Should().BeTrue();

        exam.IsCompleted.Should().BeFalse("an exam ends when the learner finishes it or the time is up");
        exam.DomainEvents.Should().BeEmpty("nothing reaches the progression before the end");
    }

    [Fact]
    public void RecordExamAnswer_Should_ReplaceThePreviousAnswer()
    {
        QuizSession exam = TwoQuestionExam();
        exam.RecordExamAnswer(First, ["A"], Now.AddMinutes(1));

        exam.RecordExamAnswer(First, ["B"], Now.AddMinutes(2));

        exam.Answers.Should().ContainSingle().Which.SelectedKeys.Should().Equal("B");
        exam.CorrectCount.Should().Be(1);
    }

    [Fact]
    public void RecordExamAnswer_Should_ClearTheAnswer_WhenNothingIsSelected()
    {
        QuizSession exam = TwoQuestionExam();
        exam.RecordExamAnswer(First, ["B"], Now.AddMinutes(1));

        exam.RecordExamAnswer(First, [], Now.AddMinutes(2)).IsSuccess.Should().BeTrue();

        exam.Answers.Should().BeEmpty();
    }

    [Fact]
    public void RecordExamAnswer_Should_BeRefused_AfterTheEndTime()
    {
        QuizSession exam = TwoQuestionExam();

        Result late = exam.RecordExamAnswer(First, ["B"], Now + Duration + TimeSpan.FromSeconds(1));

        late.Error.Code.Should().Be("Katas.Expired");
        exam.Answers.Should().BeEmpty();
    }

    [Fact]
    public void Finish_Should_ReportEveryAnswer_ThenTheCompletion()
    {
        QuizSession exam = TwoQuestionExam();
        exam.RecordExamAnswer(First, ["B"], Now.AddMinutes(1));

        exam.Finish(Now.AddMinutes(2)).IsSuccess.Should().BeTrue();

        exam.IsCompleted.Should().BeTrue();
        exam.CompletedOnUtc.Should().Be(Now.AddMinutes(2));
        AssertDomainEventWasPublished<QuestionAnsweredDomainEvent>(exam).QuestionId.Should().Be(First.Id);
        AssertDomainEventWasPublished<GradeExamCompletedDomainEvent>(exam).SessionId.Should().Be(exam.Id);
        exam.CorrectCount.Should().Be(1, "the unanswered question counts as a miss");
        exam.Passed.Should().BeFalse("1 of 2 is under the 85 % of the black belt");
    }

    [Fact]
    public void Finish_Should_DateALateEnd_AtTheEndTime()
    {
        QuizSession exam = TwoQuestionExam();

        exam.IsExpiredAt(Now + Duration + TimeSpan.FromMinutes(3)).Should().BeTrue();
        exam.Finish(Now + Duration + TimeSpan.FromMinutes(3));

        exam.CompletedOnUtc.Should().Be(Now + Duration);
        exam.IsExpiredAt(Now + Duration + TimeSpan.FromMinutes(4)).Should().BeFalse("it is finished now");
    }

    [Fact]
    public void Finish_Should_BeRefused_Twice()
    {
        QuizSession exam = TwoQuestionExam();
        exam.Finish(Now.AddMinutes(1));

        exam.Finish(Now.AddMinutes(2)).Error.Code.Should().Be("Katas.AlreadyCompleted");
    }

    [Fact]
    public void KataMoves_Should_BeRefused_InAnExam_AndExamMoves_InAKata()
    {
        QuizSession exam = TwoQuestionExam();
        QuizSession kata = QuizSession.StartKata("dotnet.efcore", [First.Id], Now).Value;

        exam.Answer(First, ["B"], Now).Error.Code.Should().Be("Katas.WrongMode");
        exam.Skip(First.Id).Error.Code.Should().Be("Katas.WrongMode");
        kata.RecordExamAnswer(First, ["B"], Now).Error.Code.Should().Be("Katas.WrongMode");
        kata.Finish(Now).Error.Code.Should().Be("Katas.WrongMode");
    }
}

using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Domain.Questions;
using DotDojo.Modules.Questions.UnitTests.Abstractions;
using FluentAssertions;

namespace DotDojo.Modules.Questions.UnitTests.Questions;

public class QuestionTests : BaseTest
{
    [Fact]
    public void Create_Should_ReturnQuestion_WhenContentIsValid()
    {
        Result<Question> result = Question.Create(ValidContent());

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be("dotnet.efcore-0001");
        result.Value.Options.Should().HaveCount(4);
        result.Value.CorrectKeys.Should().Equal("B");
    }

    [Fact]
    public void Create_Should_ReturnValidationError_WhenContentIsInvalid()
    {
        Result<Question> result = Question.Create(ValidContent() with { CorrectKeys = [] });

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeOfType<ValidationError>()
            .Which.Errors.Select(e => e.Code).Should().Contain("Questions.InvalidCorrectKeys");
    }

    [Fact]
    public void Create_Should_RaiseQuestionPublished_WhenPublished()
    {
        Question question = Question.Create(ValidContent()).Value;

        QuestionPublishedDomainEvent domainEvent = AssertDomainEventWasPublished<QuestionPublishedDomainEvent>(question);

        domainEvent.QuestionId.Should().Be(question.Id);
        domainEvent.Version.Should().Be(1);
    }

    [Fact]
    public void Create_Should_RaiseNothing_WhenDraft()
    {
        Question question = Question.Create(ValidContent(QuestionStatus.Draft)).Value;

        question.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Revise_Should_ApplyNewVersion_AndRaiseQuestionPublished()
    {
        Question question = Question.Create(ValidContent()).Value;
        question.ClearDomainEvents();

        Result result = question.Revise(ValidContent() with { Version = 2, Level = QuestionLevel.Senior });

        result.IsSuccess.Should().BeTrue();
        question.Version.Should().Be(2);
        question.Level.Should().Be(QuestionLevel.Senior);
        AssertDomainEventWasPublished<QuestionPublishedDomainEvent>(question).Version.Should().Be(2);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public void Revise_Should_Fail_WhenVersionIsNotHigher(int version)
    {
        Question question = Question.Create(ValidContent()).Value;

        Result result = question.Revise(ValidContent() with { Version = version });

        result.Error.Code.Should().Be("Questions.VersionNotIncreased");
        question.Version.Should().Be(1);
    }

    [Fact]
    public void Revise_Should_Fail_WhenIdChanges()
    {
        Question question = Question.Create(ValidContent()).Value;

        Result result = question.Revise(ValidContent() with { Id = "dotnet.efcore-0002", Version = 2 });

        result.Error.Code.Should().Be("Questions.IdChanged");
    }

    [Fact]
    public void Revise_Should_RaiseQuestionRetired_WhenPublishedQuestionIsRetired()
    {
        Question question = Question.Create(ValidContent()).Value;
        question.ClearDomainEvents();

        question.Revise(ValidContent(QuestionStatus.Retired) with { Version = 2 });

        AssertDomainEventWasPublished<QuestionRetiredDomainEvent>(question).QuestionId.Should().Be(question.Id);
        question.DomainEvents.OfType<QuestionPublishedDomainEvent>().Should().BeEmpty();
    }

    [Fact]
    public void Revise_Should_RaiseNothing_WhenDraftStaysDraft()
    {
        Question question = Question.Create(ValidContent(QuestionStatus.Draft)).Value;

        question.Revise(ValidContent(QuestionStatus.Draft) with { Version = 2 });

        question.DomainEvents.Should().BeEmpty();
    }
}

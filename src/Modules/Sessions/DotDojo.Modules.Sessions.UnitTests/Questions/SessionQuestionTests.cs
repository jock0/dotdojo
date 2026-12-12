using DotDojo.Modules.Sessions.Domain.Questions;
using DotDojo.Modules.Sessions.UnitTests.Abstractions;
using FluentAssertions;

namespace DotDojo.Modules.Sessions.UnitTests.Questions;

public class SessionQuestionTests : BaseTest
{
    [Fact]
    public void Update_Should_ApplyNewerVersion()
    {
        SessionQuestion question = Question();

        bool updated = question.Update(Content(version: 2) with { Level = "Senior" });

        updated.Should().BeTrue();
        question.Version.Should().Be(2);
        question.Level.Should().Be("Senior");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public void Update_Should_IgnoreSameOrOlderVersion(int version)
    {
        SessionQuestion question = Question();

        bool updated = question.Update(Content(version: version) with { Level = "Senior" });

        updated.Should().BeFalse();
        question.Level.Should().Be("Medior");
    }

    [Fact]
    public void Retire_Should_Deactivate_AndKeepRetiredWhenAnOlderPublicationArrivesLate()
    {
        SessionQuestion question = Question();

        question.Retire(2).Should().BeTrue();
        question.Update(Content(version: 2)).Should().BeFalse();

        question.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Update_Should_ReactivateRetiredQuestion_WhenANewerVersionIsPublished()
    {
        SessionQuestion question = Question();
        question.Retire(2);

        question.Update(Content(version: 3)).Should().BeTrue();

        question.IsActive.Should().BeTrue();
    }

    [Theory]
    [InlineData(new[] { "B" }, true)]
    [InlineData(new[] { "A" }, false)]
    [InlineData(new[] { "A", "B" }, false)]
    public void IsCorrect_Should_RequireExactlyTheCorrectKeys(string[] selected, bool expected)
    {
        Question().IsCorrect(selected).Should().Be(expected);
    }

    [Fact]
    public void IsCorrect_Should_IgnoreOrder_ForSeveralAnswers()
    {
        SessionQuestion question = Question("dotnet.efcore-0001", "A", "C");

        question.IsCorrect(["C", "A"]).Should().BeTrue();
        question.IsCorrect(["A"]).Should().BeFalse();
    }
}

using DotDojo.Modules.Progression.Domain.Questions;
using FluentAssertions;

namespace DotDojo.Modules.Progression.UnitTests.Questions;

public class ProgressionQuestionTests
{
    [Theory]
    [InlineData("Junior", 1, false)]
    [InlineData("Medior", 2, false)]
    [InlineData("Senior", 3, true)]
    [InlineData("Expert", 4, true)]
    public void Create_Should_GiveThePointsOfTheLevel(string level, int points, bool advanced)
    {
        var question = ProgressionQuestion.Create("dotnet.efcore-0001", 1, "dotnet.efcore", level);

        question.Points.Should().Be(points);
        question.IsAdvanced.Should().Be(advanced);
        question.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Create_Should_RefuseAnUnknownLevel()
    {
        Action create = () => ProgressionQuestion.Create("dotnet.efcore-0001", 1, "dotnet.efcore", "Guru");

        create.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Update_Should_ApplyANewerVersion_AndIgnoreAnOlderOne()
    {
        var question = ProgressionQuestion.Create("dotnet.efcore-0001", 2, "dotnet.efcore", "Junior");

        question.Update(1, "dotnet.efcore", "Expert").Should().BeFalse();
        question.Points.Should().Be(1);

        question.Update(3, "dotnet.efcore", "Expert").Should().BeTrue();
        question.Points.Should().Be(4);
    }

    [Fact]
    public void Retire_Should_TakeTheQuestionOutOfTheBelts_Once()
    {
        var question = ProgressionQuestion.Create("dotnet.efcore-0001", 1, "dotnet.efcore", "Junior");

        question.Retire(2).Should().BeTrue();
        question.IsActive.Should().BeFalse();
        question.Retire(3).Should().BeFalse();
    }

    [Fact]
    public void Update_Should_BringARetiredQuestionBack()
    {
        var question = ProgressionQuestion.Create("dotnet.efcore-0001", 1, "dotnet.efcore", "Junior");
        question.Retire(2);

        question.Update(3, "dotnet.efcore", "Junior").Should().BeTrue();
        question.IsActive.Should().BeTrue();
    }
}

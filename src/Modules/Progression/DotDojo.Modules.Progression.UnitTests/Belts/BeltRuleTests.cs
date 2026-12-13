using DotDojo.Modules.Progression.Domain.Belts;
using FluentAssertions;

namespace DotDojo.Modules.Progression.UnitTests.Belts;

public class BeltRuleTests
{
    // A theme worth 100 points: the percent is the number of points mastered.
    [Theory]
    [InlineData(0, Belt.White)]
    [InlineData(19, Belt.White)]
    [InlineData(20, Belt.Yellow)]
    [InlineData(39, Belt.Yellow)]
    [InlineData(40, Belt.Green)]
    [InlineData(59, Belt.Green)]
    [InlineData(60, Belt.Blue)]
    [InlineData(74, Belt.Blue)]
    [InlineData(75, Belt.Brown)]
    [InlineData(89, Belt.Brown)]
    [InlineData(90, Belt.Black)]
    [InlineData(100, Belt.Black)]
    public void For_Should_GiveTheHighestThresholdReached(int mastered, Belt expected)
    {
        BeltRule.For(mastered, 100, advancedMastered: true).Should().Be(expected);
    }

    [Fact]
    public void For_Should_StopAtBrown_WithoutASeniorOrExpertQuestionMastered()
    {
        BeltRule.For(100, 100, advancedMastered: false).Should().Be(Belt.Brown);
    }

    [Fact]
    public void MasteredPercent_Should_RoundDown()
    {
        // 19 of 20 points = 95 %; 2 of 3 points = 66.6 %, shown as 66.
        BeltRule.MasteredPercent(19, 20).Should().Be(95);
        BeltRule.MasteredPercent(2, 3).Should().Be(66);
    }

    [Fact]
    public void For_Should_GiveWhite_ForAThemeWithoutPoints()
    {
        BeltRule.MasteredPercent(0, 0).Should().Be(0);
        BeltRule.For(0, 0, advancedMastered: false).Should().Be(Belt.White);
    }
}

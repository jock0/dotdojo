using DotDojo.Common.Domain;
using FluentAssertions;

namespace DotDojo.Modules.Sessions.UnitTests.Katas;

public class OptionOrderTests
{
    private static readonly string[] Keys = ["A", "B", "C", "D"];

    [Fact]
    public void Shuffle_Should_KeepEveryOption_AndBeStableForOneSeed()
    {
        IReadOnlyList<string> first = OptionOrder.Shuffle(Keys, k => k, "session-1:dotnet.di-0011");
        IReadOnlyList<string> again = OptionOrder.Shuffle(Keys, k => k, "session-1:dotnet.di-0011");

        first.Should().BeEquivalentTo(Keys);
        again.Should().Equal(first, "a reload must not move the options");
    }

    [Fact]
    public void Shuffle_Should_SpreadTheFirstOptionOverEveryPosition()
    {
        // The right answer is often written first: over 400 sessions, A must land at every position, about a
        // quarter of the time each.
        var positions = Enumerable.Range(0, 400)
            .Select(i => OptionOrder.Shuffle(Keys, k => k, $"session-{i}:dotnet.di-0011").ToList().IndexOf("A"))
            .GroupBy(p => p)
            .ToDictionary(g => g.Key, g => g.Count());

        positions.Keys.Should().BeEquivalentTo([0, 1, 2, 3]);
        positions.Values.Should().OnlyContain(count => count > 60, "each position near 100 of 400");
    }

    [Fact]
    public void Letter_Should_FollowThePosition()
    {
        OptionOrder.Letter(0).Should().Be("A");
        OptionOrder.Letter(3).Should().Be("D");
    }
}

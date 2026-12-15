using DotDojo.Modules.Questions.Domain.Answers;
using FluentAssertions;

namespace DotDojo.Modules.Questions.UnitTests.Answers;

/// <summary>What the page shows of the totals: per day, per source, per key, and the most missed question.</summary>
public class AnswerStatisticsTests
{
    private static readonly DateOnly Monday = new(2026, 12, 14);

    private static readonly AnswerSource Page = new(AnswerSources.Site, AnswerChannel.Page);

    private static readonly AnswerSource Blog = new("maconsult.ltd", AnswerChannel.Widget);

    private static readonly AnswerSource Other = new(AnswerSources.Other, AnswerChannel.Widget);

    private static DailyAnswerCount One(DateOnly day, string question, AnswerSource source, string keys, bool right) =>
        DailyAnswerCount.One(day, question, source, new AnsweredOption(keys, right));

    [Fact]
    public void Tally_Should_AddTheCounts_AndRoundThePercentOfRightAnswers()
    {
        DailyAnswerCount[] counts =
        [
            One(Monday, "q-1", Page, "B", true),
            One(Monday, "q-1", Page, "B", true),
            One(Monday, "q-1", Blog, "A", false)
        ];

        var tally = AnswerTally.Of(counts);

        tally.Should().Be(new AnswerTally(3, 2));
        tally.CorrectPercent.Should().Be(67);
        AnswerTally.None.CorrectPercent.Should().BeNull("no answer has no rate, not 0 %");
    }

    [Fact]
    public void ByDay_Should_ListEveryDay_TheQuietOnesIncluded()
    {
        DailyAnswerCount[] counts = [One(Monday, "q-1", Page, "B", true), One(Monday.AddDays(2), "q-3", Page, "A", false)];

        AnswerStatistics.ByDay(counts, Monday, Monday.AddDays(3))
            .Select(d => (d.Day, d.Tally.Answers))
            .Should().Equal((Monday, 1), (Monday.AddDays(1), 0), (Monday.AddDays(2), 1), (Monday.AddDays(3), 0));
    }

    [Fact]
    public void BySource_Should_GroupBySiteAndChannel_TheBusiestFirst()
    {
        DailyAnswerCount[] counts =
        [
            One(Monday, "q-1", Page, "B", true),
            One(Monday, "q-1", Blog, "B", true),
            One(Monday, "q-1", Blog, "A", false),
            One(Monday, "q-1", new AnswerSource("maconsult.ltd", AnswerChannel.Link), "B", true)
        ];

        AnswerStatistics.BySource(counts).Should().Equal(
            new SourceTally("maconsult.ltd", AnswerChannel.Widget, new AnswerTally(2, 1)),
            new SourceTally(AnswerSources.Site, AnswerChannel.Page, new AnswerTally(1, 1)),
            new SourceTally("maconsult.ltd", AnswerChannel.Link, new AnswerTally(1, 1)));
    }

    [Fact]
    public void BySource_Should_ShowOtherAsAWidget_EvenForALineCountedByALink()
    {
        // Before 15/12/2026 an unknown ?src= was counted as « autre » by a link; it is a widget on a site not allowed.
        DailyAnswerCount[] counts =
        [
            One(Monday, "q-1", Other, "B", true),
            One(Monday, "q-1", new AnswerSource(AnswerSources.Other, AnswerChannel.Link), "A", false)
        ];

        AnswerStatistics.BySource(counts).Should().Equal(
            new SourceTally(AnswerSources.Other, AnswerChannel.Widget, new AnswerTally(2, 1)));
    }

    [Fact]
    public void BySite_Should_AddTheChannelsOfASite_TheBusiestFirst()
    {
        DailyAnswerCount[] counts =
        [
            One(Monday, "q-1", Page, "B", true),
            One(Monday, "q-1", Blog, "B", true),
            One(Monday, "q-1", Blog, "A", false),
            One(Monday, "q-1", new AnswerSource("maconsult.ltd", AnswerChannel.Link), "B", true)
        ];

        AnswerStatistics.BySite(counts).Should().Equal(
            new SiteTally("maconsult.ltd", new AnswerTally(3, 2)),
            new SiteTally(AnswerSources.Site, new AnswerTally(1, 1)));
    }

    [Fact]
    public void ByKey_Should_CountEachKeyOfSeveralAnswers()
    {
        DailyAnswerCount[] counts = [One(Monday, "q-1", Page, "A,C", true), One(Monday, "q-1", Page, "A", false)];

        AnswerStatistics.ByKey(counts).Should().BeEquivalentTo(new Dictionary<string, int> { ["A"] = 2, ["C"] = 1 });
    }

    [Fact]
    public void Sites_Should_CountTheExternalSources_NotThePage()
    {
        DailyAnswerCount[] counts =
        [
            One(Monday, "q-1", Page, "B", true),
            One(Monday, "q-1", Blog, "B", true),
            One(Monday, "q-1", new AnswerSource("maconsult.ltd", AnswerChannel.Link), "B", true),
            One(Monday, "q-1", new AnswerSource("linkedin", AnswerChannel.Link), "B", true),
            One(Monday, "q-1", Other, "B", true)
        ];

        AnswerStatistics.Sites(counts).Should().Be(3, "maconsult.ltd, linkedin and « autre »");
    }

    [Fact]
    public void Sites_Should_BeZero_WhenOnlyThePageWasUsed()
    {
        AnswerStatistics.Sites([One(Monday, "q-1", Page, "B", true)]).Should().Be(0);
    }

    [Fact]
    public void MostMissed_Should_BeTheLowestRate_TheMostAnsweredOnATie()
    {
        DailyAnswerCount[] counts =
        [
            One(Monday, "q-1", Page, "B", true),
            One(Monday, "q-1", Page, "A", false),
            One(Monday.AddDays(1), "q-2", Page, "A", false),
            One(Monday.AddDays(2), "q-3", Page, "A", false),
            One(Monday.AddDays(2), "q-3", Blog, "C", false)
        ];

        AnswerStatistics.MostMissed(counts).Should().Be(new QuestionTally("q-3", new AnswerTally(2, 0)));
        AnswerStatistics.MostMissed([]).Should().BeNull();
    }
}

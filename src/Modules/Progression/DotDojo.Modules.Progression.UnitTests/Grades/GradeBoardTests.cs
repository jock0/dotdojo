using DotDojo.Common.Domain.Grades;
using DotDojo.Modules.Progression.Domain.Grades;
using FluentAssertions;

namespace DotDojo.Modules.Progression.UnitTests.Grades;

public class GradeBoardTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 18, 0, 0, DateTimeKind.Utc);

    // One theme per family, 40 questions per level: every grade is open (the pool rule asks at most 2 × 10).
    private static readonly string[] Themes = ["dotnet.csharp", "dotnet.efcore", "dotnet.architecture", "dotnet.testing", "scrum.events"];

    [Fact]
    public void Belt_Should_BeTheHighestGradePassed()
    {
        GradeBoard.Belt([]).Should().Be(Grade.White);
        GradeBoard.Belt([Result(Grade.Yellow, true), Result(Grade.Green, false)]).Should().Be(Grade.Yellow);
        GradeBoard.Belt([Result(Grade.Yellow, true), Result(Grade.Green, true)]).Should().Be(Grade.Green);
    }

    [Fact]
    public void Outlook_Should_GiveEachGradeItsState()
    {
        IReadOnlyList<GradeOutlook> outlook = GradeBoard.Outlook(Bank(mastered: 0), [Result(Grade.Yellow, true)], Now);

        outlook.Select(g => (g.Grade, g.State)).Should().Equal(
            (Grade.Yellow, GradeState.Earned),
            (Grade.Green, GradeState.Next),
            (Grade.Blue, GradeState.Later),
            (Grade.Brown, GradeState.Later),
            (Grade.Black, GradeState.Later));
    }

    [Fact]
    public void Outlook_Should_LockAGrade_WhoseBankIsTooSmall()
    {
        // No expert question at all: brown and black stay "soon".
        ThemeLevelMastery[] withoutExpert = [.. Bank(mastered: 0).Where(r => r.Points != 4)];

        GradeBoard.Outlook(withoutExpert, [], Now).Where(g => g.State == GradeState.Soon).Select(g => g.Grade)
            .Should().Equal(Grade.Brown, Grade.Black);
    }

    [Theory]
    [InlineData(60, false)]
    [InlineData(70, true)]
    public void Readiness_Should_UnlockAtThePassMark_OnTheLevelsOfTheExam(int masteredPercent, bool ready)
    {
        // Yellow: junior and medior. Senior mastered at 100 % must not count.
        ThemeLevelMastery[] rows =
        [
            .. Bank(masteredPercent).Where(r => r.Points <= 2),
            .. Bank(100).Where(r => r.Points >= 3)
        ];

        GradeOutlook yellow = GradeBoard.Outlook(rows, [], Now).Single(g => g.Grade == Grade.Yellow);

        yellow.ReadinessPercent.Should().Be(masteredPercent);
        yellow.Ready.Should().Be(ready);
    }

    [Fact]
    public void Black_Should_AskForEveryFamilyAt70()
    {
        // 90 % everywhere but Scrum at 50 %: the weighted readiness (82) misses 85, and Scrum is under 70 anyway.
        ThemeLevelMastery[] rows = [.. Bank(90).Select(r => r.ThemeCode == "scrum.events" ? Mastered(r, 50) : r)];
        GradeResult[] passed = [.. new[] { Grade.Yellow, Grade.Green, Grade.Blue, Grade.Brown }.Select(g => Result(g, true))];

        GradeOutlook black = GradeBoard.Outlook(rows, passed, Now).Single(g => g.Grade == Grade.Black);

        black.State.Should().Be(GradeState.Next);
        black.Ready.Should().BeFalse();
        black.PriorityThemes[0].Should().Be("scrum.events");
    }

    [Fact]
    public void Retake_Should_WaitFor24HoursAfterAFailure()
    {
        GradeResult failed = Result(Grade.Yellow, false, Now.AddHours(-20));

        GradeBoard.Outlook(Bank(100), [failed], Now).Single(g => g.Grade == Grade.Yellow)
            .RetakeAvailableOnUtc.Should().Be(Now.AddHours(4));
        GradeBoard.Outlook(Bank(100), [failed], Now.AddHours(5)).Single(g => g.Grade == Grade.Yellow)
            .RetakeAvailableOnUtc.Should().BeNull();
    }

    [Fact]
    public void FamilyMastery_Should_WeighByPoints()
    {
        // C#: 40 junior (40 points) all mastered, 40 expert (160 points) none: 40 of 200 = 20 %.
        ThemeLevelMastery[] rows = [new("dotnet.csharp", 1, 40, 40), new("dotnet.csharp", 4, 40, 0)];

        GradeBoard.FamilyMastery(rows)[ThemeFamily.Language].Should().Be(20);
        GradeBoard.FamilyMastery(rows)[ThemeFamily.Scrum].Should().Be(0);
    }

    private static ThemeLevelMastery[] Bank(int mastered) =>
        [.. Themes.SelectMany(theme => Enumerable.Range(1, 4).Select(points => Mastered(new ThemeLevelMastery(theme, points, 40, 0), mastered)))];

    private static ThemeLevelMastery Mastered(ThemeLevelMastery row, int percent) =>
        row with { MasteredPoints = row.TotalPoints * percent / 100 };

    private static GradeResult Result(Grade grade, bool passed, DateTime? completedOnUtc = null) =>
        GradeResult.Record(Guid.NewGuid(), Guid.NewGuid(), grade, passed, 0, 20, completedOnUtc ?? Now.AddDays(-2));
}

using DotDojo.Common.Domain.Grades;
using DotDojo.Modules.Progression.Domain.Grades;
using FluentAssertions;

namespace DotDojo.Modules.Progression.UnitTests.Grades;

public class GradeBoardTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 18, 0, 0, DateTimeKind.Utc);

    // One theme per family, 40 questions per level: every grade is open (the pool rule asks at most 2 × 10).
    private static readonly Dictionary<ThemeFamily, string> Themes = new()
    {
        [ThemeFamily.Language] = "dotnet.csharp",
        [ThemeFamily.Data] = "dotnet.efcore",
        [ThemeFamily.Architecture] = "dotnet.architecture",
        [ThemeFamily.Practices] = "dotnet.testing",
        [ThemeFamily.Scrum] = "scrum.events"
    };

    private static readonly GradeResult[] UpToBrown =
        [.. new[] { Grade.Yellow, Grade.Green, Grade.Blue, Grade.Brown }.Select(g => Result(g, true))];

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
        IReadOnlyList<GradeOutlook> outlook = GradeBoard.Outlook(Bank(), [], [Result(Grade.Yellow, true)], Now);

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
        ThemeLevelMastery[] withoutExpert = [.. Bank().Where(r => r.Points != 4)];

        GradeBoard.Outlook(withoutExpert, [], [], Now).Where(g => g.State == GradeState.Soon).Select(g => g.Grade)
            .Should().Equal(Grade.Brown, Grade.Black);
    }

    [Theory]
    [InlineData(13, 65, false)]
    [InlineData(14, 70, true)]
    public void Yellow_Should_Unlock_OnTheRecentSuccessRate_NotOnTheBankCoverage(int right, int readiness, bool ready)
    {
        // 20 recent junior answers per family, `right` of them right, in a bank of 400 questions: the rate counts, not
        // how much of the bank was answered. Senior answers (not a yellow level) and older answers do not count.
        RecentAnswer[] answers =
        [
            .. Themes.Values.SelectMany(t => Window(t, points: 1, right, 20)),
            .. Themes.Values.SelectMany(t => Window(t, points: 3, right: 0, 20)),
            .. Themes.Values.SelectMany(t => Window(t, points: 1, right: 0, 10, hoursAgo: 100))
        ];

        GradeOutlook yellow = GradeBoard.Outlook(Bank(), answers, [], Now).Single(g => g.Grade == Grade.Yellow);

        yellow.ReadinessPercent.Should().Be(readiness);
        yellow.Ready.Should().Be(ready);
        yellow.FamiliesNeedingAnswers.Should().BeEmpty();
    }

    [Fact]
    public void AFamily_WithFewerThan5Answers_Should_Count0_AndBeNamed()
    {
        // Every family at 100 % but Practices, with 4 answers only: 0 % for it, its 10 % weight lost.
        RecentAnswer[] answers =
        [
            .. Themes.Where(t => t.Key != ThemeFamily.Practices).SelectMany(t => Window(t.Value, 1, 20, 20)),
            .. Window(Themes[ThemeFamily.Practices], 1, 4, 4)
        ];

        GradeOutlook yellow = GradeBoard.Outlook(Bank(), answers, [], Now).Single(g => g.Grade == Grade.Yellow);

        yellow.ReadinessPercent.Should().Be(90);
        yellow.FamiliesNeedingAnswers.Should().Equal(ThemeFamily.Practices);
    }

    [Fact]
    public void Black_Should_AskForEveryFamilyAt70()
    {
        // 100 % everywhere but Scrum at 60 %: 92 % weighted reaches 85, Scrum under 70 does not.
        RecentAnswer[] answers =
        [
            .. Themes.Where(t => t.Key != ThemeFamily.Scrum).SelectMany(t => Window(t.Value, 4, 20, 20)),
            .. Window(Themes[ThemeFamily.Scrum], 4, 12, 20)
        ];

        GradeOutlook black = GradeBoard.Outlook(Bank(), answers, UpToBrown, Now).Single(g => g.Grade == Grade.Black);

        black.State.Should().Be(GradeState.Next);
        black.ReadinessPercent.Should().Be(92);
        black.Ready.Should().BeFalse();
        black.PriorityThemes[0].Should().Be("scrum.events", "its misses weigh the most");
    }

    [Fact]
    public void Retake_Should_WaitFor24HoursAfterAFailure()
    {
        GradeResult failed = Result(Grade.Yellow, false, Now.AddHours(-20));

        GradeBoard.Outlook(Bank(), [], [failed], Now).Single(g => g.Grade == Grade.Yellow)
            .RetakeAvailableOnUtc.Should().Be(Now.AddHours(4));
        GradeBoard.Outlook(Bank(), [], [failed], Now.AddHours(5)).Single(g => g.Grade == Grade.Yellow)
            .RetakeAvailableOnUtc.Should().BeNull();
    }

    [Theory]
    [InlineData(1, 25, 5)]
    [InlineData(2, 25, 5)]
    [InlineData(3, 0, 0)]
    public void FiveRightAnswersInCSharp_Should_Give25_AtTheLevelsOfTheExam_Only(int points, int readiness, int counted)
    {
        // The case of 14/12: five right answers in C#, nothing elsewhere. C# weighs 25 %: 25 % when they are junior or
        // medior (the yellow levels); 0 % when they are senior, as the yellow exam draws no senior question.
        RecentAnswer[] answers = [.. Window(Themes[ThemeFamily.Language], points, right: 5, count: 5)];

        GradeOutlook yellow = GradeBoard.Outlook(Bank(), answers, [], Now).Single(g => g.Grade == Grade.Yellow);

        yellow.ReadinessPercent.Should().Be(readiness);
        FamilyReadiness language = yellow.Families!.Single(f => f.Family == ThemeFamily.Language);
        language.Answers.Should().Be(counted);
        language.Weight.Should().Be(25);
        yellow.Families!.Where(f => f.Family != ThemeFamily.Language).Should().AllSatisfy(f => f.Answers.Should().Be(0));
    }

    [Fact]
    public void FamilyMastery_Should_WeighByPoints()
    {
        // C#: 40 junior (40 points) all mastered, 40 expert (160 points) none: 40 of 200 = 20 %.
        ThemeLevelMastery[] rows = [new("dotnet.csharp", 1, 40, 40), new("dotnet.csharp", 4, 40, 0)];

        GradeBoard.FamilyMastery(rows)[ThemeFamily.Language].Should().Be(20);
        GradeBoard.FamilyMastery(rows)[ThemeFamily.Scrum].Should().Be(0);
    }

    private static ThemeLevelMastery[] Bank() =>
        [.. Themes.Values.SelectMany(theme => Enumerable.Range(1, 4).Select(points => new ThemeLevelMastery(theme, points, 40, 0)))];

    // `count` answers at one level, the `right` most recent ones right, one minute apart, ending `hoursAgo` hours ago.
    private static IEnumerable<RecentAnswer> Window(string theme, int points, int right, int count, int hoursAgo = 1) =>
        Enumerable.Range(0, count).Select(i => new RecentAnswer(theme, points, i < right, Now.AddHours(-hoursAgo).AddMinutes(-i)));

    private static GradeResult Result(Grade grade, bool passed, DateTime? completedOnUtc = null) =>
        GradeResult.Record(Guid.NewGuid(), Guid.NewGuid(), grade, passed, 0, 20, completedOnUtc ?? Now.AddDays(-2));
}

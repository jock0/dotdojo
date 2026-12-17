using DotDojo.Common.Domain.Grades;
using FluentAssertions;

namespace DotDojo.Modules.Sessions.UnitTests.Grades;

public class GradeExamTests
{
    [Theory]
    [InlineData(Grade.Yellow, 5, 5, 4, 4, 2)]
    [InlineData(Grade.Green, 6, 6, 5, 5, 3)]
    [InlineData(Grade.Blue, 7, 8, 6, 6, 3)]
    [InlineData(Grade.Brown, 8, 9, 7, 7, 4)]
    [InlineData(Grade.Black, 10, 10, 8, 8, 4)]
    public void QuestionsPerFamily_Should_FollowTheFixedWeights(
        Grade grade, int language, int architecture, int data, int scrum, int practices)
    {
        GradeExam exam = GradeExams.For(grade)!;

        IReadOnlyDictionary<ThemeFamily, int> counts = exam.QuestionsPerFamily();

        counts[ThemeFamily.Language].Should().Be(language);
        counts[ThemeFamily.Architecture].Should().Be(architecture);
        counts[ThemeFamily.Data].Should().Be(data);
        counts[ThemeFamily.Scrum].Should().Be(scrum);
        counts[ThemeFamily.Practices].Should().Be(practices);
        counts.Values.Sum().Should().Be(exam.QuestionCount);
    }

    [Theory]
    [InlineData(Grade.White, "Junior,Medior")]
    [InlineData(Grade.Yellow, "Junior,Medior")]
    [InlineData(Grade.Green, "Junior,Medior,Senior")]
    [InlineData(Grade.Blue, "Junior,Medior,Senior,Expert")]
    [InlineData(Grade.Brown, "Junior,Medior,Senior,Expert")]
    [InlineData(Grade.Black, "Junior,Medior,Senior,Expert")]
    public void KataLevels_Should_OpenTheLevelsOfTheNextExam_AndBelow(Grade belt, string levels)
    {
        GradeExams.KataLevels(belt).Should().Equal(levels.Split(','));
    }

    [Theory]
    [InlineData("Junior", Grade.White)]
    [InlineData("Medior", Grade.White)]
    [InlineData("Senior", Grade.Green)]
    [InlineData("Expert", Grade.Blue)]
    public void UnlockedAt_Should_GiveTheFirstBeltThatOpensTheLevel(string level, Grade belt)
    {
        GradeExams.UnlockedAt(level).Should().Be(belt);
    }

    [Fact]
    public void Slots_Should_ShareEachFamilyBetweenTheLevels()
    {
        foreach (GradeExam exam in GradeExams.All)
        {
            exam.Slots().Sum(s => s.Count).Should().Be(exam.QuestionCount, exam.Grade.ToString());
            exam.Slots().Select(s => s.Level).Distinct().Should().BeSubsetOf(exam.Levels.Select(l => l.Level));
        }

        // Yellow, C# and language (5 questions): 70 % junior, 30 % medior = 3 + 1, the rounding to junior.
        GradeExams.For(Grade.Yellow)!.Slots().Where(s => s.Family == ThemeFamily.Language)
            .Should().BeEquivalentTo(
            [
                new ExamSlot(ThemeFamily.Language, QuestionLevels.Junior, 4),
                new ExamSlot(ThemeFamily.Language, QuestionLevels.Medior, 1)
            ]);
    }

    [Theory]
    [InlineData(Grade.Yellow, 14, true)]
    [InlineData(Grade.Yellow, 13, false)]
    [InlineData(Grade.Green, 19, true)]
    [InlineData(Grade.Green, 18, false)]
    [InlineData(Grade.Blue, 23, true)]
    [InlineData(Grade.Blue, 22, false)]
    public void IsPassed_Should_ApplyThePassMark(Grade grade, int correct, bool passed)
    {
        GradeExam exam = GradeExams.For(grade)!;

        exam.IsPassed(Answers(exam, correct)).Should().Be(passed);
    }

    [Fact]
    public void Black_Should_FailOnAFamilyBelow70_ButIgnoreAFamilyOfFewerThan4Questions()
    {
        GradeExam black = GradeExams.For(Grade.Black)!;

        // 36 of 40 right (90 %), the 4 wrong all in Scrum (8 questions): Scrum at 50 %, failed.
        List<GradedAnswer> scrumWeak = [.. Answers(black, black.QuestionCount)];
        int wrong = 0;
        for (int i = 0; i < scrumWeak.Count && wrong < 4; i++)
        {
            if (scrumWeak[i].Family == ThemeFamily.Scrum)
            {
                scrumWeak[i] = scrumWeak[i] with { IsCorrect = false };
                wrong++;
            }
        }

        black.IsPassed(scrumWeak).Should().BeFalse();

        // A family of 3 questions, all wrong, does not count in the family rule.
        List<GradedAnswer> small = [.. Enumerable.Repeat(new GradedAnswer(ThemeFamily.Language, true), 37)];
        small.AddRange(Enumerable.Repeat(new GradedAnswer(ThemeFamily.Practices, false), 3));
        black.IsPassed(small).Should().BeTrue("37 of 40 is 92 %, and Practices has fewer than 4 questions");
    }

    [Fact]
    public void Brown_And_Black_Should_StayClosed_WithTheBankOf2026_12_13()
    {
        // Published questions per family and level on 13/12/2026 (docs/adr/0011).
        Dictionary<(ThemeFamily, string), int> bank = new()
        {
            [(ThemeFamily.Language, QuestionLevels.Junior)] = 17,
            [(ThemeFamily.Language, QuestionLevels.Medior)] = 33,
            [(ThemeFamily.Language, QuestionLevels.Senior)] = 18,
            [(ThemeFamily.Language, QuestionLevels.Expert)] = 8,
            [(ThemeFamily.Data, QuestionLevels.Junior)] = 7,
            [(ThemeFamily.Data, QuestionLevels.Medior)] = 19,
            [(ThemeFamily.Data, QuestionLevels.Senior)] = 23,
            [(ThemeFamily.Data, QuestionLevels.Expert)] = 2,
            [(ThemeFamily.Architecture, QuestionLevels.Junior)] = 29,
            [(ThemeFamily.Architecture, QuestionLevels.Medior)] = 52,
            [(ThemeFamily.Architecture, QuestionLevels.Senior)] = 15,
            [(ThemeFamily.Practices, QuestionLevels.Junior)] = 9,
            [(ThemeFamily.Practices, QuestionLevels.Medior)] = 10,
            [(ThemeFamily.Practices, QuestionLevels.Senior)] = 2,
            [(ThemeFamily.Scrum, QuestionLevels.Junior)] = 71,
            [(ThemeFamily.Scrum, QuestionLevels.Medior)] = 90,
            [(ThemeFamily.Scrum, QuestionLevels.Senior)] = 20
        };
        int Published(ThemeFamily family, string level) => bank.GetValueOrDefault((family, level));

        GradeExams.All.Where(e => GradeExams.IsOpen(e, Published)).Select(e => e.Grade)
            .Should().Equal(Grade.Yellow, Grade.Green, Grade.Blue);
    }

    private static List<GradedAnswer> Answers(GradeExam exam, int correct)
    {
        List<GradedAnswer> answers = [];
        foreach (ExamSlot slot in exam.Slots())
        {
            answers.AddRange(Enumerable.Range(0, slot.Count).Select(_ => new GradedAnswer(slot.Family, false)));
        }

        return [.. answers.Select((a, i) => a with { IsCorrect = i < correct })];
    }
}

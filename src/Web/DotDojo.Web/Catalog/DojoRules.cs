using DotDojo.Web.Pages;
using Grades = DotDojo.Common.Domain.Grades;

namespace DotDojo.Web.Catalog;

/// <summary>Un niveau dans un examen de grade, du plus simple au plus difficile, et sa part des questions.</summary>
/// <param name="Level">Le niveau (Junior, Medior, Senior, Expert).</param>
/// <param name="Percent">Sa part, en pour cent.</param>
/// <param name="Start">Le pour cent où sa part commence dans la barre de difficulté.</param>
internal sealed record RulesLevel(string Level, int Percent, int Start);

/// <summary>Un examen de grade tel que la page des règles le montre.</summary>
/// <param name="Grade">La ceinture visée (Yellow…Black).</param>
/// <param name="Questions">Le nombre de questions.</param>
/// <param name="Levels">Les niveaux, du plus simple au plus difficile.</param>
/// <param name="PassPercent">La note pour réussir, qui est aussi la ligne de la préparation.</param>
/// <param name="FamilyMinimumPercent">Le minimum de chaque famille, ou null.</param>
/// <param name="SecondsPerQuestion">Le chrono par question, ou null.</param>
internal sealed record RulesExam(
    string Grade,
    int Questions,
    IReadOnlyList<RulesLevel> Levels,
    int PassPercent,
    int? FamilyMinimumPercent,
    int? SecondsPerQuestion);

/// <summary>Une ligne de l'exemple de préparation : la note d'une famille et ce qu'elle rapporte.</summary>
/// <param name="Family">La famille.</param>
/// <param name="Correct">Les bonnes réponses.</param>
/// <param name="Answers">Les réponses comptées.</param>
/// <param name="Weight">Le poids de la famille.</param>
/// <param name="Percent">Sa note, 0 sous le minimum de réponses.</param>
/// <param name="Start">Le pour cent où sa part commence dans la jauge.</param>
/// <param name="Width">Sa part de la jauge, en pour cent.</param>
internal sealed record RulesExampleRow(
    ThemeFamily Family, int Correct, int Answers, int Weight, int Percent, decimal Start, decimal Width)
{
    /// <summary>Les points gagnés : la note multipliée par le poids, sur 100.</summary>
    public decimal Points => Weight * Percent / 100m;
}

/// <summary>Une marche du déblocage des niveaux : les ceintures qui la partagent et les niveaux qu'elle ouvre.</summary>
/// <param name="Grades">Les ceintures, de la plus basse à la plus haute.</param>
/// <param name="Levels">Les niveaux qu'elle ouvre, en plus des précédents.</param>
internal sealed record RulesUnlock(IReadOnlyList<string> Grades, IReadOnlyList<string> Levels);

/// <summary>
/// Les règles du dojo (ADR 0011) pour la page À propos : tout vient des constantes du domaine (Common.Domain.Grades), si
/// bien que la page suit toute modification des grilles, des poids ou de la préparation.
/// </summary>
internal static class DojoRules
{
    // The example of the readiness: fixed marks, the same for every visitor, counted on the window of the domain.
    private static readonly (ThemeFamily Family, int Percent)[] ExampleMarks =
        [(ThemeFamily.Language, 80), (ThemeFamily.Architecture, 70), (ThemeFamily.Data, 60), (ThemeFamily.Scrum, 75)];

    // With one more answer, the family that was too thin reaches the minimum with this share of right answers.
    private const int ExampleFixPercent = 60;

    /// <summary>Les questions d'un kata, au plus.</summary>
    public static int KataQuestions => StartKata.QuestionsPerKata;

    /// <summary>Les dernières réponses d'une famille qui font sa note.</summary>
    public static int Window => Grades.GradeReadiness.Window;

    /// <summary>Les réponses qu'il faut à une famille pour compter.</summary>
    public static int MinimumAnswers => Grades.GradeReadiness.MinimumAnswers;

    /// <summary>Le délai avant de repasser un examen raté, en heures.</summary>
    public static int RetakeHours => (int)Grades.GradeExams.RetakeDelay.TotalHours;

    /// <summary>Les ceintures, de la blanche à la noire.</summary>
    public static IReadOnlyList<string> Belts { get; } = [.. Enum.GetValues<Grades.Grade>().Select(g => g.ToString())];

    /// <summary>Les familles et leur poids, dans l'ordre d'affichage.</summary>
    public static IReadOnlyList<(ThemeFamily Family, int Weight)> Weights { get; } =
        [.. Grades.ThemeFamilies.All.Select(f => (ToWeb(f), Grades.ThemeFamilies.Weight(f)))];

    /// <summary>Les cinq examens, de la jaune à la noire.</summary>
    public static IReadOnlyList<RulesExam> Exams { get; } = [.. Grades.GradeExams.All.Select(ToRules)];

    /// <summary>Le niveau le plus simple et le plus difficile, pour la légende des examens.</summary>
    public static IReadOnlyList<string> Levels => Grades.QuestionLevels.All;

    /// <summary>L'examen de l'exemple : le premier, celui d'une ceinture blanche.</summary>
    public static RulesExam ExampleExam => Exams[0];

    /// <summary>
    /// L'exemple de préparation : quatre familles notées sur la fenêtre, la dernière avec une réponse de moins que le
    /// minimum, donc à 0 %.
    /// </summary>
    public static IReadOnlyList<RulesExampleRow> ExampleRows { get; } = BuildExample(fixedFamily: false);

    /// <summary>La préparation de l'exemple.</summary>
    public static int ExampleReadiness => Readiness(ExampleRows);

    /// <summary>Ce qui manque à l'exemple pour atteindre la ligne de son examen.</summary>
    public static int ExampleMissing => Math.Max(0, ExampleExam.PassPercent - ExampleReadiness);

    /// <summary>La famille à 0 % de l'exemple, faute de réponses.</summary>
    public static RulesExampleRow ExampleThinFamily => ExampleRows[^1];

    /// <summary>La même famille avec une réponse de plus : le minimum atteint.</summary>
    public static RulesExampleRow ExampleFixedFamily => BuildExample(fixedFamily: true)[^1];

    /// <summary>La préparation de l'exemple avec cette réponse de plus.</summary>
    public static int ExampleFixedReadiness => Readiness(BuildExample(fixedFamily: true));

    /// <summary>Les marches du déblocage des niveaux en Mode Dojo, de la blanche à la noire.</summary>
    public static IReadOnlyList<RulesUnlock> Unlocks { get; } = BuildUnlocks();

    /// <summary>La famille du domaine vue par l'interface : les deux énumérations portent les mêmes noms.</summary>
    public static ThemeFamily ToWeb(Grades.ThemeFamily family) => Enum.Parse<ThemeFamily>(family.ToString());

    private static Grades.ThemeFamily ToDomain(ThemeFamily family) => Enum.Parse<Grades.ThemeFamily>(family.ToString());

    private static RulesExam ToRules(Grades.GradeExam exam)
    {
        int start = 0;
        List<RulesLevel> levels = [];
        foreach (Grades.LevelShare share in exam.Levels.OrderBy(l => Grades.QuestionLevels.Points(l.Level)))
        {
            levels.Add(new RulesLevel(share.Level, share.Percent, start));
            start += share.Percent;
        }

        return new RulesExam(
            exam.Grade.ToString(), exam.QuestionCount, levels, exam.PassPercent, exam.FamilyMinimumPercent, exam.SecondsPerQuestion);
    }

    private static List<RulesExampleRow> BuildExample(bool fixedFamily)
    {
        List<(ThemeFamily Family, int Correct, int Answers)> marks =
            [.. ExampleMarks.Select(m => (m.Family, Window * m.Percent / 100, Window))];
        int thinAnswers = fixedFamily ? MinimumAnswers : MinimumAnswers - 1;
        marks.Add((ThemeFamily.Practices, fixedFamily ? MinimumAnswers * ExampleFixPercent / 100 : 0, thinAnswers));

        int readiness = Grades.GradeReadiness.Of(f => Percent(marks.Single(m => m.Family == ToWeb(f))));
        decimal points = marks.Sum(m => Weight(m.Family) * Percent(m) / 100m);
        decimal start = 0;
        List<RulesExampleRow> rows = [];
        foreach ((ThemeFamily family, int correct, int answers) in marks)
        {
            int percent = Grades.GradeReadiness.FamilyPercent(correct, answers);
            // The gauge is filled up to the readiness, each family in proportion to the points it brings.
            decimal width = points == 0 ? 0 : Math.Round(Weight(family) * percent / 100m * readiness / points, 2);
            rows.Add(new RulesExampleRow(family, correct, answers, Weight(family), percent, start, width));
            start += width;
        }

        return rows;
    }

    private static int Percent((ThemeFamily Family, int Correct, int Answers) mark) =>
        Grades.GradeReadiness.FamilyPercent(mark.Correct, mark.Answers);

    private static int Weight(ThemeFamily family) => Grades.ThemeFamilies.Weight(ToDomain(family));

    private static int Readiness(IReadOnlyList<RulesExampleRow> rows) =>
        Grades.GradeReadiness.Of(f => rows.Single(r => r.Family == ToWeb(f)).Percent);

    private static List<RulesUnlock> BuildUnlocks()
    {
        List<RulesUnlock> steps = [];
        List<string> open = [];
        foreach (Grades.Grade grade in Enum.GetValues<Grades.Grade>())
        {
            string[] added = [.. Grades.GradeExams.KataLevels(grade).Except(open)];
            if (added.Length == 0 && steps.Count > 0)
            {
                // Nothing new at this belt: it shares the step of the belt below only if that step is the first one.
                if (steps.Count == 1)
                {
                    steps[0] = steps[0] with { Grades = [.. steps[0].Grades, grade.ToString()] };
                }

                continue;
            }

            steps.Add(new RulesUnlock([grade.ToString()], added));
            open.AddRange(added);
        }

        return steps;
    }
}

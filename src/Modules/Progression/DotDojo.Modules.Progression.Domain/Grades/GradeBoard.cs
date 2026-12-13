using DotDojo.Common.Domain.Grades;

namespace DotDojo.Modules.Progression.Domain.Grades;

/// <summary>Les questions actives d'un thème à un niveau, et les points que l'apprenant y maîtrise.</summary>
/// <param name="ThemeCode">Le thème.</param>
/// <param name="Points">Les points du niveau (junior 1 à expert 4).</param>
/// <param name="Questions">Le nombre de questions actives.</param>
/// <param name="MasteredPoints">Les points des questions dont la dernière réponse de l'apprenant est juste.</param>
public sealed record ThemeLevelMastery(string ThemeCode, int Points, int Questions, int MasteredPoints)
{
    /// <summary>Les points de toutes ces questions.</summary>
    public int TotalPoints => Points * Questions;
}

/// <summary>Où en est un grade pour l'apprenant.</summary>
public enum GradeState
{
    /// <summary>Réussi : la ceinture est acquise.</summary>
    Earned,

    /// <summary>Le prochain grade, ouvert.</summary>
    Next,

    /// <summary>Ouvert, mais après le prochain.</summary>
    Later,

    /// <summary>Pas encore ouvert : la banque est trop petite (« bientôt »).</summary>
    Soon
}

/// <summary>Un grade vu par l'apprenant ; préparation, repassage et thèmes prioritaires pour le prochain seulement.</summary>
/// <param name="Grade">La ceinture.</param>
/// <param name="State">Acquise, prochaine, plus tard ou bientôt.</param>
/// <param name="PassPercent">Le seuil de réussite de l'examen.</param>
/// <param name="ReadinessPercent">La maîtrise sur les niveaux de l'examen, pondérée par famille.</param>
/// <param name="Ready">Vrai si la préparation atteint le seuil (et, pour la noire, 70 % dans chaque famille).</param>
/// <param name="RetakeAvailableOnUtc">Après un échec, l'heure du repassage possible ; nulle sinon.</param>
/// <param name="PriorityThemes">Les thèmes qui rapportent le plus à la préparation, au plus trois.</param>
public sealed record GradeOutlook(
    Grade Grade,
    GradeState State,
    int PassPercent,
    int ReadinessPercent,
    bool Ready,
    DateTime? RetakeAvailableOnUtc,
    IReadOnlyList<string> PriorityThemes);

/// <summary>
/// La maîtrise (ADR 0011) : une question compte les points de son niveau quand la dernière réponse de l'apprenant est
/// juste. La ceinture et l'état de chaque grade s'en déduisent avec les examens réussis ou ratés.
/// </summary>
public static class GradeBoard
{
    private const int MaxPriorityThemes = 3;

    /// <summary>Une part en pour cent, arrondie vers le bas ; 0 quand il n'y a rien à maîtriser.</summary>
    public static int Percent(int mastered, int total) => total <= 0 ? 0 : mastered * 100 / total;

    /// <summary>La ceinture : le plus haut grade réussi, blanche sans examen réussi.</summary>
    public static Grade Belt(IEnumerable<GradeResult> results) =>
        results.Where(r => r.Passed).Select(r => r.Grade).DefaultIfEmpty(Grade.White).Max();

    /// <summary>La maîtrise de chaque famille, sur tous les niveaux.</summary>
    public static IReadOnlyDictionary<ThemeFamily, int> FamilyMastery(IReadOnlyList<ThemeLevelMastery> rows) =>
        ThemeFamilies.All.ToDictionary(
            family => family,
            family => Percent(
                rows.Where(r => ThemeFamilies.Of(r.ThemeCode) == family).Sum(r => r.MasteredPoints),
                rows.Where(r => ThemeFamilies.Of(r.ThemeCode) == family).Sum(r => r.TotalPoints)));

    /// <summary>Les cinq grades, de la jaune à la noire, pour cet apprenant à cet instant.</summary>
    public static IReadOnlyList<GradeOutlook> Outlook(
        IReadOnlyList<ThemeLevelMastery> rows,
        IReadOnlyList<GradeResult> results,
        DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(results);

        Grade belt = Belt(results);
        Grade? next = GradeExams.Next(belt);

        return [.. GradeExams.All.Select(exam => Describe(exam, belt, next, rows, results, nowUtc))];
    }

    private static GradeOutlook Describe(
        GradeExam exam,
        Grade belt,
        Grade? next,
        IReadOnlyList<ThemeLevelMastery> rows,
        IReadOnlyList<GradeResult> results,
        DateTime nowUtc)
    {
        if (exam.Grade <= belt)
        {
            return new GradeOutlook(exam.Grade, GradeState.Earned, exam.PassPercent, 100, true, null, []);
        }

        bool open = GradeExams.IsOpen(exam, (family, level) => rows
            .Where(r => ThemeFamilies.Of(r.ThemeCode) == family && r.Points == QuestionLevels.Points(level))
            .Sum(r => r.Questions));
        if (!open)
        {
            return new GradeOutlook(exam.Grade, GradeState.Soon, exam.PassPercent, 0, false, null, []);
        }

        if (exam.Grade != next)
        {
            return new GradeOutlook(exam.Grade, GradeState.Later, exam.PassPercent, 0, false, null, []);
        }

        int[] levels = [.. exam.Levels.Select(l => QuestionLevels.Points(l.Level))];
        ThemeLevelMastery[] onLevels = [.. rows.Where(r => levels.Contains(r.Points))];

        var familyPercent = ThemeFamilies.All.ToDictionary(
            family => family,
            family => Percent(
                onLevels.Where(r => ThemeFamilies.Of(r.ThemeCode) == family).Sum(r => r.MasteredPoints),
                onLevels.Where(r => ThemeFamilies.Of(r.ThemeCode) == family).Sum(r => r.TotalPoints)));
        int readiness = ThemeFamilies.All.Sum(f => ThemeFamilies.Weight(f) * familyPercent[f]) / 100;

        bool familiesHold = exam.FamilyMinimumPercent is not { } minimum || exam.QuestionsPerFamily()
            .Where(f => f.Value >= GradeExam.FamilyRuleMinimumQuestions)
            .All(f => familyPercent[f.Key] >= minimum);

        DateTime? lastFailure = results
            .Where(r => r.Grade == exam.Grade && !r.Passed)
            .Select(r => (DateTime?)r.CompletedOnUtc)
            .Max();
        DateTime? retake = lastFailure + GradeExams.RetakeDelay > nowUtc ? lastFailure + GradeExams.RetakeDelay : null;

        return new GradeOutlook(
            exam.Grade,
            GradeState.Next,
            exam.PassPercent,
            readiness,
            readiness >= exam.PassPercent && familiesHold,
            retake,
            PriorityThemes(onLevels));
    }

    // A theme's weight in the readiness: its missing points, scaled by its family's weight over the family's total.
    private static List<string> PriorityThemes(ThemeLevelMastery[] onLevels)
    {
        var familyTotal = ThemeFamilies.All.ToDictionary(
            family => family,
            family => onLevels.Where(r => ThemeFamilies.Of(r.ThemeCode) == family).Sum(r => r.TotalPoints));

        return
        [
            .. onLevels
                .GroupBy(r => r.ThemeCode)
                .Select(g => (
                    Theme: g.Key,
                    Gain: (double)g.Sum(r => r.TotalPoints - r.MasteredPoints)
                        * ThemeFamilies.Weight(ThemeFamilies.Of(g.Key))
                        / Math.Max(1, familyTotal[ThemeFamilies.Of(g.Key)])))
                .Where(t => t.Gain > 0)
                .OrderByDescending(t => t.Gain)
                .ThenBy(t => t.Theme, StringComparer.Ordinal)
                .Take(MaxPriorityThemes)
                .Select(t => t.Theme)
        ];
    }
}

using DotDojo.Common.Domain.Grades;

namespace DotDojo.Modules.Progression.Domain.Grades;

/// <summary>Les questions actives d'un thème à un niveau, et les points que l'apprenant y maîtrise.</summary>
/// <param name="ThemeCode">Le thème.</param>
/// <param name="Points">Les points du niveau (junior 1 à expert 4).</param>
/// <param name="Questions">Le nombre de questions actives.</param>
/// <param name="MasteredPoints">Les points des questions dont la dernière réponse de l'apprenant est juste.</param>
/// <param name="MasteredQuestions">Le nombre de ces questions.</param>
public sealed record ThemeLevelMastery(string ThemeCode, int Points, int Questions, int MasteredPoints, int MasteredQuestions = 0)
{
    /// <summary>Les points de toutes ces questions.</summary>
    public int TotalPoints => Points * Questions;
}

/// <summary>Une réponse de l'apprenant, avec le niveau de sa question : la préparation d'un grade s'en calcule.</summary>
/// <param name="ThemeCode">Le thème de la question.</param>
/// <param name="Points">Les points de son niveau (junior 1 à expert 4).</param>
/// <param name="IsCorrect">Vrai si la réponse était juste.</param>
/// <param name="AnsweredOnUtc">L'heure de la réponse.</param>
public sealed record RecentAnswer(string ThemeCode, int Points, bool IsCorrect, DateTime AnsweredOnUtc);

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

/// <summary>Un grade vu par l'apprenant ; préparation, repassage et conseils pour le prochain seulement.</summary>
/// <param name="Grade">La ceinture.</param>
/// <param name="State">Acquise, prochaine, plus tard ou bientôt.</param>
/// <param name="PassPercent">Le seuil de réussite de l'examen.</param>
/// <param name="ReadinessPercent">La préparation : taux de réussite récent par famille, pondéré par les poids fixes.</param>
/// <param name="Ready">Vrai si la préparation atteint le seuil (et, pour la noire, 70 % dans chaque famille).</param>
/// <param name="RetakeAvailableOnUtc">Après un échec, l'heure du repassage possible ; nulle sinon.</param>
/// <param name="PriorityThemes">Les thèmes à travailler en priorité, au plus trois.</param>
/// <param name="FamiliesNeedingAnswers">Les familles qui ont moins de 5 réponses aux niveaux de l'examen.</param>
/// <param name="Families">Le détail de la préparation, famille par famille ; vide sauf pour le prochain grade.</param>
public sealed record GradeOutlook(
    Grade Grade,
    GradeState State,
    int PassPercent,
    int ReadinessPercent,
    bool Ready,
    DateTime? RetakeAvailableOnUtc,
    IReadOnlyList<string> PriorityThemes,
    IReadOnlyList<ThemeFamily> FamiliesNeedingAnswers,
    IReadOnlyList<FamilyReadiness>? Families = null);

/// <summary>La préparation d'une famille au prochain grade.</summary>
/// <param name="Family">La famille.</param>
/// <param name="Weight">Son poids dans l'examen, en pour cent.</param>
/// <param name="Answers">
/// Ses réponses récentes <b>aux niveaux de l'examen</b> (au plus 20) : une réponse à une question senior ne prépare pas
/// la jaune (junior et medior).
/// </param>
/// <param name="Percent">Leur taux de réussite ; 0 sous 5 réponses.</param>
public sealed record FamilyReadiness(ThemeFamily Family, int Weight, int Answers, int Percent);

/// <summary>
/// La ceinture, la maîtrise et l'état des grades (ADR 0011). La <b>préparation</b> au prochain grade : par famille, le
/// taux de réussite des 20 dernières réponses aux niveaux de l'examen (0 % sous 5 réponses), puis la moyenne pondérée
/// par les poids fixes. La <b>maîtrise</b> (points des questions dont la dernière réponse est juste) n'est qu'un
/// indicateur, sans effet sur le bouton de l'examen.
/// </summary>
public static class GradeBoard
{
    /// <summary>Les dernières réponses d'une famille qui font sa préparation.</summary>
    public const int ReadinessWindow = 20;

    /// <summary>En dessous de ce nombre de réponses, une famille compte 0 % : la mesure ne dirait rien.</summary>
    public const int MinimumAnswers = 5;

    private const int MaxPriorityThemes = 3;

    /// <summary>Une part en pour cent, arrondie vers le bas ; 0 quand il n'y a rien à compter.</summary>
    public static int Percent(int part, int total) => total <= 0 ? 0 : part * 100 / total;

    /// <summary>La ceinture : le plus haut grade réussi, blanche sans examen réussi.</summary>
    public static Grade Belt(IEnumerable<GradeResult> results) =>
        results.Where(r => r.Passed).Select(r => r.Grade).DefaultIfEmpty(Grade.White).Max();

    /// <summary>La maîtrise de chaque famille, sur tous les niveaux : un indicateur.</summary>
    public static IReadOnlyDictionary<ThemeFamily, int> FamilyMastery(IReadOnlyList<ThemeLevelMastery> rows) =>
        ThemeFamilies.All.ToDictionary(
            family => family,
            family => Percent(
                rows.Where(r => ThemeFamilies.Of(r.ThemeCode) == family).Sum(r => r.MasteredPoints),
                rows.Where(r => ThemeFamilies.Of(r.ThemeCode) == family).Sum(r => r.TotalPoints)));

    /// <summary>Les cinq grades, de la jaune à la noire, pour cet apprenant à cet instant.</summary>
    public static IReadOnlyList<GradeOutlook> Outlook(
        IReadOnlyList<ThemeLevelMastery> rows,
        IReadOnlyList<RecentAnswer> answers,
        IReadOnlyList<GradeResult> results,
        DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(answers);
        ArgumentNullException.ThrowIfNull(results);

        Grade belt = Belt(results);
        Grade? next = GradeExams.Next(belt);

        return [.. GradeExams.All.Select(exam => Describe(exam, belt, next, rows, answers, results, nowUtc))];
    }

    private static GradeOutlook Describe(
        GradeExam exam,
        Grade belt,
        Grade? next,
        IReadOnlyList<ThemeLevelMastery> rows,
        IReadOnlyList<RecentAnswer> answers,
        IReadOnlyList<GradeResult> results,
        DateTime nowUtc)
    {
        if (exam.Grade <= belt)
        {
            return new GradeOutlook(exam.Grade, GradeState.Earned, exam.PassPercent, 100, true, null, [], []);
        }

        bool open = GradeExams.IsOpen(exam, (family, level) => rows
            .Where(r => ThemeFamilies.Of(r.ThemeCode) == family && r.Points == QuestionLevels.Points(level))
            .Sum(r => r.Questions));
        if (!open)
        {
            return new GradeOutlook(exam.Grade, GradeState.Soon, exam.PassPercent, 0, false, null, [], []);
        }

        if (exam.Grade != next)
        {
            return new GradeOutlook(exam.Grade, GradeState.Later, exam.PassPercent, 0, false, null, [], []);
        }

        int[] levels = [.. exam.Levels.Select(l => QuestionLevels.Points(l.Level))];
        var windows = ThemeFamilies.All.ToDictionary(
            family => family,
            family => answers
                .Where(a => ThemeFamilies.Of(a.ThemeCode) == family && levels.Contains(a.Points))
                .OrderByDescending(a => a.AnsweredOnUtc)
                .Take(ReadinessWindow)
                .ToArray());

        var familyPercent = windows.ToDictionary(
            w => w.Key,
            w => w.Value.Length < MinimumAnswers ? 0 : Percent(w.Value.Count(a => a.IsCorrect), w.Value.Length));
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
            PriorityThemes(windows, rows.Where(r => levels.Contains(r.Points)).ToArray()),
            [.. ThemeFamilies.All.Where(f => windows[f].Length < MinimumAnswers)],
            [.. ThemeFamilies.All.Select(f => new FamilyReadiness(f, ThemeFamilies.Weight(f), windows[f].Length, familyPercent[f]))]);
    }

    // First the themes of the recent misses, weighted like the readiness (family weight over the size of its window);
    // without misses yet, the themes with the most points left to master at the exam's levels.
    private static List<string> PriorityThemes(
        Dictionary<ThemeFamily, RecentAnswer[]> windows,
        ThemeLevelMastery[] onLevels)
    {
        List<string> fromMisses =
        [
            .. windows
                .SelectMany(w => w.Value
                    .Where(a => !a.IsCorrect)
                    .Select(a => (a.ThemeCode, Weight: (double)ThemeFamilies.Weight(w.Key) / w.Value.Length)))
                .GroupBy(m => m.ThemeCode)
                .Select(g => (Theme: g.Key, Gain: g.Sum(m => m.Weight)))
                .OrderByDescending(t => t.Gain)
                .ThenBy(t => t.Theme, StringComparer.Ordinal)
                .Select(t => t.Theme)
        ];

        IEnumerable<string> fromMastery = onLevels
            .GroupBy(r => r.ThemeCode)
            .Select(g => (Theme: g.Key, Missing: g.Sum(r => r.TotalPoints - r.MasteredPoints)
                * ThemeFamilies.Weight(ThemeFamilies.Of(g.Key))))
            .Where(t => t.Missing > 0)
            .OrderByDescending(t => t.Missing)
            .ThenBy(t => t.Theme, StringComparer.Ordinal)
            .Select(t => t.Theme);

        return [.. fromMisses.Concat(fromMastery).Distinct(StringComparer.Ordinal).Take(MaxPriorityThemes)];
    }
}

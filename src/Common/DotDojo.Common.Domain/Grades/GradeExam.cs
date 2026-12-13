namespace DotDojo.Common.Domain.Grades;

/// <summary>La part d'un niveau dans un examen de grade, en pour cent.</summary>
/// <param name="Level">Le niveau (QuestionLevels).</param>
/// <param name="Percent">Sa part des questions de chaque famille.</param>
public sealed record LevelShare(string Level, int Percent);

/// <summary>Le nombre de questions qu'un examen tire dans une famille, à un niveau.</summary>
/// <param name="Family">La famille.</param>
/// <param name="Level">Le niveau.</param>
/// <param name="Count">Le nombre de questions.</param>
public sealed record ExamSlot(ThemeFamily Family, string Level, int Count);

/// <summary>Une réponse d'examen vue par la règle de réussite : sa famille et si elle est juste.</summary>
/// <param name="Family">La famille de la question.</param>
/// <param name="IsCorrect">Vrai si la réponse est juste.</param>
public sealed record GradedAnswer(ThemeFamily Family, bool IsCorrect);

/// <summary>La grille d'un examen de grade (ADR 0011).</summary>
/// <param name="Grade">La ceinture visée.</param>
/// <param name="QuestionCount">Le nombre de questions.</param>
/// <param name="Levels">Les niveaux et leurs parts, le premier recevant l'arrondi.</param>
/// <param name="PassPercent">Le score de réussite.</param>
/// <param name="FamilyMinimumPercent">Le score minimal de chaque famille assez représentée, ou null.</param>
/// <param name="SecondsPerQuestion">Le chrono par question, ou null pour un examen sans chrono.</param>
public sealed record GradeExam(
    Grade Grade,
    int QuestionCount,
    IReadOnlyList<LevelShare> Levels,
    int PassPercent,
    int? FamilyMinimumPercent,
    int? SecondsPerQuestion)
{
    /// <summary>Une famille ne compte dans la règle du minimum que si elle a au moins ce nombre de questions.</summary>
    public const int FamilyRuleMinimumQuestions = 4;

    /// <summary>Le nombre minimal de questions de Pratiques, la famille la plus légère.</summary>
    public const int PracticesMinimumQuestions = 2;

    /// <summary>
    /// Les questions par famille : poids fixes arrondis, Pratiques au moins 2, le reste à la famille la plus lourde
    /// (C# et langage).
    /// </summary>
    public IReadOnlyDictionary<ThemeFamily, int> QuestionsPerFamily()
    {
        var counts = ThemeFamilies.All.ToDictionary(
            family => family,
            family => (int)Math.Round(QuestionCount * ThemeFamilies.Weight(family) / 100.0, MidpointRounding.AwayFromZero));
        counts[ThemeFamily.Practices] = Math.Max(counts[ThemeFamily.Practices], PracticesMinimumQuestions);
        counts[ThemeFamily.Language] += QuestionCount - counts.Values.Sum();
        return counts;
    }

    /// <summary>Ce que l'examen tire : chaque famille partagée entre les niveaux, l'arrondi au premier niveau.</summary>
    public IReadOnlyList<ExamSlot> Slots()
    {
        List<ExamSlot> slots = [];

        foreach ((ThemeFamily family, int count) in QuestionsPerFamily())
        {
            int[] perLevel = [.. Levels.Select(l => (int)Math.Round(count * l.Percent / 100.0, MidpointRounding.ToZero))];
            perLevel[0] += count - perLevel.Sum();

            for (int i = 0; i < Levels.Count; i++)
            {
                if (perLevel[i] > 0)
                {
                    slots.Add(new ExamSlot(family, Levels[i].Level, perLevel[i]));
                }
            }
        }

        return slots;
    }

    /// <summary>Le score en pour cent, arrondi vers le bas ; une question sans réponse compte fausse.</summary>
    public int ScorePercent(IReadOnlyCollection<GradedAnswer> answers)
    {
        ArgumentNullException.ThrowIfNull(answers);

        return answers.Count(a => a.IsCorrect) * 100 / QuestionCount;
    }

    /// <summary>
    /// Réussi : le score atteint le seuil et, si la grille l'exige, chaque famille d'au moins 4 questions atteint son
    /// minimum. <paramref name="answers"/> porte une entrée par question tirée, fausse si elle est restée sans réponse.
    /// </summary>
    public bool IsPassed(IReadOnlyCollection<GradedAnswer> answers)
    {
        ArgumentNullException.ThrowIfNull(answers);

        if (ScorePercent(answers) < PassPercent)
        {
            return false;
        }

        return FamilyMinimumPercent is not { } minimum || answers
            .GroupBy(a => a.Family)
            .Where(g => g.Count() >= FamilyRuleMinimumQuestions)
            .All(g => g.Count(a => a.IsCorrect) * 100 / g.Count() >= minimum);
    }
}

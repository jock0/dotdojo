namespace DotDojo.Modules.Questions.Domain.Answers;

/// <summary>Un nombre de réponses et, parmi elles, les bonnes.</summary>
/// <param name="Answers">Les réponses comptées.</param>
/// <param name="Correct">Les bonnes réponses parmi elles.</param>
public sealed record AnswerTally(int Answers, int Correct)
{
    /// <summary>Aucune réponse.</summary>
    public static AnswerTally None { get; } = new(0, 0);

    /// <summary>La part de bonnes réponses, en pour cent arrondis ; nulle tant que personne n'a répondu.</summary>
    public int? CorrectPercent => Answers == 0
        ? null
        : (int)Math.Round(100.0 * Correct / Answers, MidpointRounding.AwayFromZero);

    /// <summary>Le total de ces lignes du compteur.</summary>
    public static AnswerTally Of(IEnumerable<DailyAnswerCount> counts)
    {
        ArgumentNullException.ThrowIfNull(counts);

        int answers = 0;
        int correct = 0;
        foreach (DailyAnswerCount count in counts)
        {
            answers += count.Count;
            correct += count.IsCorrect ? count.Count : 0;
        }

        return new AnswerTally(answers, correct);
    }
}

/// <summary>Les réponses d'un jour.</summary>
/// <param name="Day">Le jour UTC.</param>
/// <param name="Tally">Ses réponses et ses bonnes réponses.</param>
public sealed record DayTally(DateOnly Day, AnswerTally Tally);

/// <summary>Les réponses venues d'une source, par un canal.</summary>
/// <param name="Source">Le site, ou <c>autre</c>.</param>
/// <param name="Channel">La page, le widget ou un lien.</param>
/// <param name="Tally">Ses réponses et ses bonnes réponses.</param>
public sealed record SourceTally(string Source, AnswerChannel Channel, AnswerTally Tally);

/// <summary>Les réponses venues d'un site, tous canaux confondus.</summary>
/// <param name="Source">Le site, ou <c>autre</c>.</param>
/// <param name="Tally">Ses réponses et ses bonnes réponses.</param>
public sealed record SiteTally(string Source, AnswerTally Tally);

/// <summary>La question la moins réussie d'une période.</summary>
/// <param name="QuestionId">La question.</param>
/// <param name="Tally">Ses réponses et ses bonnes réponses.</param>
public sealed record QuestionTally(string QuestionId, AnswerTally Tally);

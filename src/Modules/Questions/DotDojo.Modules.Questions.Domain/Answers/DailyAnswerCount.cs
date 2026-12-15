using DotDojo.Common.Domain;

namespace DotDojo.Modules.Questions.Domain.Answers;

/// <summary>
/// Le nombre de réponses données un jour à la question du jour, pour une source et une option : le compteur anonyme ne
/// garde que ces totaux, jamais une réponse isolée ni rien qui désigne la personne qui l'a donnée.
/// </summary>
public sealed class DailyAnswerCount : Entity
{
    private DailyAnswerCount()
    {
    }

    /// <summary>Le jour UTC de la question.</summary>
    public DateOnly Day { get; private set; }

    /// <summary>La question du jour à laquelle ces réponses s'adressent.</summary>
    public string QuestionId { get; private set; } = string.Empty;

    /// <summary>Le site d'où viennent les réponses, ou <c>autre</c>.</summary>
    public string Source { get; private set; } = string.Empty;

    /// <summary>La page, le widget ou un lien.</summary>
    public AnswerChannel Channel { get; private set; }

    /// <summary>Les lettres choisies, triées (<c>B</c>, <c>A,C</c>).</summary>
    public string Option { get; private set; } = string.Empty;

    /// <summary>Vrai si cette option est la bonne réponse.</summary>
    public bool IsCorrect { get; private set; }

    /// <summary>Le nombre de réponses identiques ce jour-là.</summary>
    public int Count { get; private set; }

    /// <summary>Une réponse de plus : le dépôt l'ajoute au total de sa ligne, ou crée la ligne à 1.</summary>
    public static DailyAnswerCount One(DateOnly day, string questionId, AnswerSource source, AnsweredOption option)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(option);

        return new DailyAnswerCount
        {
            Day = day,
            QuestionId = questionId,
            Source = source.Name,
            Channel = source.Channel,
            Option = option.Keys,
            IsCorrect = option.IsCorrect,
            Count = 1
        };
    }
}

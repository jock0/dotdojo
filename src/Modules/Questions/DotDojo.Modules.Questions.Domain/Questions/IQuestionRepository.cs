namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>La banque de questions, lue par identifiant ou en entier pour les questions publiées.</summary>
public interface IQuestionRepository
{
    /// <summary>La question de cet identifiant, ou nul si la banque ne la connaît pas.</summary>
    Task<Question?> GetAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Charge les questions demandées en un seul aller-retour ; les identifiants inconnus sont absents.
    /// </summary>
    Task<IReadOnlyDictionary<string, Question>> GetManyAsync(
        IReadOnlyCollection<string> ids,
        CancellationToken cancellationToken = default);

    /// <summary>Les questions publiées, pour les republier aux autres modules.</summary>
    Task<IReadOnlyList<Question>> GetPublishedAsync(CancellationToken cancellationToken = default);

    /// <summary>Les identifiants des questions publiées, triés : la question du jour y est choisie.</summary>
    Task<IReadOnlyList<string>> GetPublishedIdsAsync(CancellationToken cancellationToken = default);

    /// <summary>Ajoute une question à la banque.</summary>
    void Insert(Question question);
}

namespace DotDojo.Modules.Progression.Domain.Answers;

/// <summary>Le journal des réponses, où l'on ne fait qu'ajouter.</summary>
public interface ILearnerAnswerRepository
{
    /// <summary>
    /// Une question ne reçoit qu'une réponse par session : la même réponse reçue deux fois est un doublon.
    /// </summary>
    Task<bool> ExistsAsync(Guid sessionId, string questionId, CancellationToken cancellationToken = default);

    /// <summary>Ajoute une réponse au journal.</summary>
    void Insert(LearnerAnswer answer);
}

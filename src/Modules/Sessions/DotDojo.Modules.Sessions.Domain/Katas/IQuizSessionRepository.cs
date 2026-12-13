namespace DotDojo.Modules.Sessions.Domain.Katas;

/// <summary>Les katas et les examens, en cours et terminés.</summary>
public interface IQuizSessionRepository
{
    /// <summary>La session de cet identifiant, ou nul.</summary>
    Task<QuizSession?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Les examens dont l'heure de fin est passée sans qu'ils aient été terminés, au plus <paramref name="max"/>.
    /// </summary>
    Task<IReadOnlyList<QuizSession>> GetExpiredExamsAsync(
        DateTime nowUtc,
        int max,
        CancellationToken cancellationToken = default);

    /// <summary>Les examens de grade terminés d'un apprenant : sa ceinture et ses échecs récents s'en déduisent.</summary>
    Task<IReadOnlyList<QuizSession>> GetCompletedGradeExamsAsync(
        Guid learnerId,
        CancellationToken cancellationToken = default);

    /// <summary>Ajoute une session.</summary>
    void Insert(QuizSession session);
}

namespace DotDojo.Modules.Questions.Domain.Answers;

/// <summary>Les totaux du compteur anonyme de la question du jour.</summary>
public interface IDailyAnswerCountRepository
{
    /// <summary>
    /// Ajoute une réponse au total de sa ligne (jour, question, source, option), ou crée la ligne ; deux appels
    /// simultanés comptent bien deux réponses.
    /// </summary>
    Task AddOneAsync(DailyAnswerCount answer, CancellationToken cancellationToken = default);

    /// <summary>Les totaux du jour <paramref name="from"/> au jour <paramref name="to"/>, inclus.</summary>
    Task<IReadOnlyList<DailyAnswerCount>> GetBetweenAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);
}

namespace DotDojo.Modules.Progression.Domain.Katas;

/// <summary>Les katas terminés, avec la vérification qu'un kata n'est pas déjà connu.</summary>
public interface ICompletedKataRepository
{
    /// <summary>Vrai si ce kata est déjà connu : un message rejoué ne le compte pas deux fois.</summary>
    Task<bool> ExistsAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Ajoute un kata terminé.</summary>
    void Insert(CompletedKata kata);
}

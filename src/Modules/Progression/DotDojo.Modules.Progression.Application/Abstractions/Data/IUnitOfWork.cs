namespace DotDojo.Modules.Progression.Application.Abstractions.Data;

/// <summary>Enregistre en une transaction les changements de Progression et ses messages d'outbox.</summary>
public interface IUnitOfWork
{
    /// <summary>Enregistre les changements et les événements de l'outbox en une transaction.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

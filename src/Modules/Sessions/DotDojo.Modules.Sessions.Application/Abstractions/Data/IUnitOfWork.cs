namespace DotDojo.Modules.Sessions.Application.Abstractions.Data;

/// <summary>Enregistre en une transaction les changements de Sessions et ses messages d'outbox.</summary>
public interface IUnitOfWork
{
    /// <exception cref="ConcurrencyConflictException">
    /// Une autre transaction a modifié la même session juste avant.
    /// </exception>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Levée quand deux réponses arrivent en même temps sur le même kata : la seconde est refusée.</summary>
public sealed class ConcurrencyConflictException(string message, Exception innerException)
    : Exception(message, innerException);

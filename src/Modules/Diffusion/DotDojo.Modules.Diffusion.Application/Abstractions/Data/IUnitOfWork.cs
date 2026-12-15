namespace DotDojo.Modules.Diffusion.Application.Abstractions.Data;

/// <summary>Enregistre en une transaction les changements de Diffusion.</summary>
public interface IUnitOfWork
{
    /// <summary>Enregistre les changements.</summary>
    /// <exception cref="PostAlreadyExistsException">
    /// Une autre exécution a réservé le même jour sur le même canal juste avant.
    /// </exception>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Levée quand deux exécutions réservent en même temps le même jour sur le même canal : l'index unique (jour, canal)
/// refuse la seconde, qui n'envoie alors rien.
/// </summary>
public sealed class PostAlreadyExistsException(string message, Exception innerException)
    : Exception(message, innerException);

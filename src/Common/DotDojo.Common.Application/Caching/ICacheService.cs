namespace DotDojo.Common.Application.Caching;

/// <summary>Un cache de valeurs par clé, pour éviter de relire la base à chaque requête.</summary>
public interface ICacheService
{
    /// <summary>La valeur gardée sous cette clé, ou la valeur par défaut si elle est absente ou expirée.</summary>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    /// <summary>Garde une valeur sous une clé, pour la durée donnée ou celle par défaut du cache.</summary>
    Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default);

    /// <summary>Oublie la valeur gardée sous cette clé.</summary>
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}

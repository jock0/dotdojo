using System.Collections.Concurrent;
using System.Security.Cryptography;
using DotDojo.Common.Application.Clock;
using Microsoft.AspNetCore.WebUtilities;

namespace DotDojo.Modules.Diffusion.Presentation.Management;

/// <summary>
/// Les valeurs <c>state</c> anti-CSRF du flux OAuth qui attendent leur rappel : aléatoires (256 bits), à usage unique
/// (retirées au premier rappel, valide ou non) et de courte durée (<see cref="Lifetime"/>). Gardées en mémoire : un
/// seul processus sert le site, et un redémarrage au milieu d'une connexion oblige seulement à la recommencer.
/// </summary>
internal sealed class LinkedInStates(IDateTimeProvider clock)
{
    /// <summary>Combien de temps un state attend son rappel : dix minutes.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private readonly ConcurrentDictionary<string, PendingState> _pending = new(StringComparer.Ordinal);

    /// <summary>Tire un nouveau state pour une connexion lancée depuis la page en <paramref name="language"/>.</summary>
    public PendingState Issue(string language)
    {
        DateTime now = clock.UtcNow;
        foreach (KeyValuePair<string, PendingState> stale in _pending.Where(p => p.Value.ExpiresOnUtc <= now))
        {
            _pending.TryRemove(stale);
        }

        var pending = new PendingState(
            WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32)),
            language,
            now + Lifetime);
        _pending[pending.State] = pending;
        return pending;
    }

    /// <summary>
    /// Retire <paramref name="state"/> : il ne pourra plus jamais servir. Un state inconnu (jamais tiré, ou déjà
    /// utilisé) ou expiré est refusé.
    /// </summary>
    public StateCheck Consume(string state)
    {
        if (!_pending.TryRemove(state, out PendingState? pending))
        {
            return new StateCheck(StateStatus.Unknown, null);
        }

        return pending.ExpiresOnUtc <= clock.UtcNow
            ? new StateCheck(StateStatus.Expired, pending)
            : new StateCheck(StateStatus.Valid, pending);
    }
}

/// <summary>Un state qui attend son rappel, et la langue de la page qui a lancé la connexion.</summary>
/// <param name="State">La valeur envoyée à LinkedIn.</param>
/// <param name="Language">La langue de la page : <c>fr</c> ou <c>en</c>.</param>
/// <param name="ExpiresOnUtc">L'heure UTC au-delà de laquelle le rappel est refusé.</param>
internal sealed record PendingState(string State, string Language, DateTime ExpiresOnUtc);

/// <summary>Ce que le rappel apprend du state reçu.</summary>
/// <param name="Status">Valide, inconnu ou expiré.</param>
/// <param name="Pending">Le state retiré, ou null s'il était inconnu.</param>
internal sealed record StateCheck(StateStatus Status, PendingState? Pending);

/// <summary>Le verdict sur un state reçu par le rappel.</summary>
internal enum StateStatus
{
    /// <summary>Tiré par ce processus, pas encore utilisé, pas expiré.</summary>
    Valid,

    /// <summary>Jamais tiré, ou déjà utilisé.</summary>
    Unknown,

    /// <summary>Tiré, mais trop tard.</summary>
    Expired
}

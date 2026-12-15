using DotDojo.Common.Application.Messaging;
using DotDojo.Modules.Diffusion.Domain.Connections;

namespace DotDojo.Modules.Diffusion.Application.Connections.CheckLinkedInTokenExpiry;

/// <summary>
/// La vérification quotidienne du jeton LinkedIn : à sept jours ou moins de l'expiration, un mail d'alerte part, une
/// seule fois par jeton. Lancée chaque jour par l'ordonnanceur.
/// </summary>
public sealed record CheckLinkedInTokenExpiryCommand : ICommand<TokenExpiryCheck>;

/// <summary>Ce qu'a trouvé la vérification quotidienne du jeton.</summary>
/// <param name="Connection">L'état de la connexion, sans le jeton.</param>
/// <param name="Alert">Ce qu'il est advenu de l'alerte d'expiration.</param>
public sealed record TokenExpiryCheck(LinkedInConnectionView Connection, ExpiryAlert Alert)
{
    /// <summary>Vrai quand l'expiration est à sept jours ou moins, ou passée : le journal le signale en avertissement.</summary>
    public bool IsDue => Connection.Connected &&
                         (Connection.Expired || Connection.DaysLeft <= LinkedInConnection.ExpiryAlertNotice.Days);
}

/// <summary>L'alerte d'expiration après une vérification.</summary>
public enum ExpiryAlert
{
    /// <summary>Rien à envoyer : pas de connexion, ou l'expiration est encore loin.</summary>
    NotDue,

    /// <summary>L'alerte vient de partir.</summary>
    Sent,

    /// <summary>L'alerte de ce jeton était déjà partie : elle ne repart pas.</summary>
    AlreadySent,

    /// <summary>L'envoi a échoué : la vérification du lendemain réessaie.</summary>
    Failed
}

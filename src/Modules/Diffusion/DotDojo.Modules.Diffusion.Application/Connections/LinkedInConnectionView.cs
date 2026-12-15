using DotDojo.Modules.Diffusion.Domain.Connections;

namespace DotDojo.Modules.Diffusion.Application.Connections;

/// <summary>L'état de la connexion à LinkedIn, tel que la page de gestion le montre. Jamais le jeton.</summary>
/// <param name="Connected">Vrai quand un jeton est enregistré, expiré ou non.</param>
/// <param name="Author">L'auteur des posts (<c>urn:li:person:…</c>), ou null sans connexion.</param>
/// <param name="ConnectedOnUtc">L'heure UTC de la dernière connexion, ou null.</param>
/// <param name="ExpiresOnUtc">L'heure UTC d'expiration du jeton, ou null.</param>
/// <param name="DaysLeft">Les jours qui restent avant l'expiration ; zéro sans connexion ou une fois expiré.</param>
/// <param name="Expired">Vrai quand le jeton a expiré.</param>
public sealed record LinkedInConnectionView(
    bool Connected,
    string? Author,
    DateTime? ConnectedOnUtc,
    DateTime? ExpiresOnUtc,
    int DaysLeft,
    bool Expired)
{
    /// <summary>Aucune connexion.</summary>
    public static readonly LinkedInConnectionView None = new(false, null, null, null, 0, false);

    /// <summary>L'état de <paramref name="connection"/> à <paramref name="utcNow"/>.</summary>
    public static LinkedInConnectionView Of(LinkedInConnection? connection, DateTime utcNow) =>
        connection is null
            ? None
            : new LinkedInConnectionView(
                true,
                connection.AuthorUrn,
                connection.ConnectedOnUtc,
                connection.ExpiresOnUtc,
                connection.DaysLeft(utcNow),
                connection.IsExpired(utcNow));
}

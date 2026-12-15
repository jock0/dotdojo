using DotDojo.Common.Domain;

namespace DotDojo.Modules.Diffusion.Domain.Connections;

/// <summary>
/// La connexion de DotDojo au profil LinkedIn qui publie : l'auteur des posts et son jeton d'accès, chiffré. Il y en a
/// au plus une par canal (un index unique). Le jeton d'un membre dure 60 jours et LinkedIn ne le renouvelle pas tout
/// seul : il faut se reconnecter, et une alerte part <see cref="ExpiryAlertNotice"/> avant l'échéance, une seule fois
/// par jeton.
/// </summary>
public sealed class LinkedInConnection : Entity
{
    /// <summary>Combien de temps avant l'expiration du jeton part l'alerte : sept jours.</summary>
    public static readonly TimeSpan ExpiryAlertNotice = TimeSpan.FromDays(7);

    /// <summary>La longueur maximale du jeton chiffré, celle de sa colonne.</summary>
    public const int ProtectedTokenMaxLength = 4000;

    private LinkedInConnection()
    {
    }

    /// <summary>L'identifiant de la ligne.</summary>
    public Guid Id { get; private set; }

    /// <summary>Le réseau, <c>linkedin</c>.</summary>
    public string Channel { get; private set; } = string.Empty;

    /// <summary>L'auteur des posts : <c>urn:li:person:{sub}</c>, lu sur <c>/v2/userinfo</c>.</summary>
    public string AuthorUrn { get; private set; } = string.Empty;

    /// <summary>
    /// Le jeton d'accès, chiffré : la base ne le voit jamais en clair. Seule l'infrastructure sait le déchiffrer.
    /// </summary>
    public string ProtectedAccessToken { get; private set; } = string.Empty;

    /// <summary>Les autorisations que le membre a accordées, telles que LinkedIn les renvoie.</summary>
    public string Scope { get; private set; } = string.Empty;

    /// <summary>L'heure UTC de la dernière connexion.</summary>
    public DateTime ConnectedOnUtc { get; private set; }

    /// <summary>L'heure UTC à laquelle le jeton expire.</summary>
    public DateTime ExpiresOnUtc { get; private set; }

    /// <summary>L'heure UTC de l'alerte d'expiration de ce jeton, ou null tant qu'elle n'est pas partie.</summary>
    public DateTime? ExpiryAlertSentOnUtc { get; private set; }

    /// <summary>Une première connexion sur <paramref name="channel"/>.</summary>
    public static LinkedInConnection Connect(
        string channel,
        string author,
        string protectedAccessToken,
        string scope,
        DateTime expiresOnUtc,
        DateTime utcNow)
    {
        var connection = new LinkedInConnection { Id = Guid.CreateVersion7(), Channel = channel };
        connection.Reconnect(author, protectedAccessToken, scope, expiresOnUtc, utcNow);
        return connection;
    }

    /// <summary>
    /// Un nouveau jeton remplace l'ancien. Son alerte d'expiration n'est pas encore partie : une par jeton.
    /// </summary>
    public void Reconnect(string author, string protectedAccessToken, string scope, DateTime expiresOnUtc, DateTime utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(author);
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedAccessToken);
        ArgumentNullException.ThrowIfNull(scope);

        AuthorUrn = author;
        ProtectedAccessToken = protectedAccessToken;
        Scope = scope;
        ConnectedOnUtc = utcNow;
        ExpiresOnUtc = expiresOnUtc;
        ExpiryAlertSentOnUtc = null;
    }

    /// <summary>Vrai quand le jeton a expiré à <paramref name="utcNow"/>.</summary>
    public bool IsExpired(DateTime utcNow) => utcNow >= ExpiresOnUtc;

    /// <summary>Les jours qui restent avant l'expiration, arrondis au jour supérieur ; zéro une fois expiré.</summary>
    public int DaysLeft(DateTime utcNow) =>
        IsExpired(utcNow) ? 0 : (int)Math.Ceiling((ExpiresOnUtc - utcNow).TotalDays);

    /// <summary>
    /// Vrai quand l'alerte doit partir : l'expiration est à <see cref="ExpiryAlertNotice"/> ou moins (ou passée), et
    /// aucune alerte n'est partie pour ce jeton.
    /// </summary>
    public bool NeedsExpiryAlert(DateTime utcNow) =>
        ExpiryAlertSentOnUtc is null && ExpiresOnUtc - utcNow <= ExpiryAlertNotice;

    /// <summary>L'alerte d'expiration de ce jeton est partie : elle ne repart plus avant la prochaine connexion.</summary>
    public void RecordExpiryAlert(DateTime utcNow) => ExpiryAlertSentOnUtc = utcNow;
}

using DotDojo.Common.Domain;

namespace DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;

/// <summary>
/// Le flux OAuth 2.0 de LinkedIn, code d'autorisation (« 3-legged OAuth »). L'infrastructure connaît l'identifiant et
/// le secret de l'application, l'adresse de rappel et les adresses de LinkedIn ; l'application ne voit que le jeton
/// obtenu.
/// </summary>
public interface ILinkedInOAuthClient
{
    /// <summary>
    /// L'adresse de la page d'autorisation de LinkedIn, avec les autorisations <see cref="Scopes"/> et le
    /// <paramref name="state"/> anti-CSRF ; un échec quand l'identifiant ou le secret de l'application manque.
    /// </summary>
    Result<Uri> AuthorizationUrl(string state);

    /// <summary>Échange le code reçu sur l'adresse de rappel contre un jeton d'accès.</summary>
    Task<Result<LinkedInAccessGrant>> ExchangeCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>L'identifiant du membre (<c>sub</c>), lu sur <c>/v2/userinfo</c> avec le jeton donné.</summary>
    Task<Result<string>> GetMemberIdAsync(string accessToken, CancellationToken cancellationToken = default);
}

/// <summary>Les autorisations demandées à LinkedIn.</summary>
public static class Scopes
{
    /// <summary>Publier au nom du membre.</summary>
    public const string MemberSocial = "w_member_social";

    /// <summary>
    /// <c>openid profile w_member_social</c> : <c>openid</c> et <c>profile</c> pour lire l'identifiant du membre,
    /// <c>w_member_social</c> pour publier.
    /// </summary>
    public const string Requested = "openid profile " + MemberSocial;
}

/// <summary>
/// Un jeton d'accès de LinkedIn et sa durée. Sa représentation en texte ne montre jamais le jeton : il ne peut pas
/// arriver dans un journal par mégarde.
/// </summary>
/// <param name="AccessToken">Le jeton, en clair : il ne sort d'ici que chiffré.</param>
/// <param name="ExpiresIn">Sa durée de vie, 60 jours chez LinkedIn pour un membre.</param>
/// <param name="Scope">Les autorisations accordées, telles que LinkedIn les renvoie.</param>
public sealed record LinkedInAccessGrant(string AccessToken, TimeSpan ExpiresIn, string Scope)
{
    /// <summary>Vrai quand le membre a accordé le droit de publier (<see cref="Scopes.MemberSocial"/>).</summary>
    public bool CanPublish =>
        Scope.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(Scopes.MemberSocial, StringComparer.Ordinal);

    /// <summary>La durée et les autorisations, jamais le jeton.</summary>
    public override string ToString() => $"LinkedInAccessGrant {{ ExpiresIn = {ExpiresIn}, Scope = {Scope} }}";
}

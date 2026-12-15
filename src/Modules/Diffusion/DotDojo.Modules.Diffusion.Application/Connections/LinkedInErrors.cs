using System.Globalization;
using DotDojo.Common.Domain;

namespace DotDojo.Modules.Diffusion.Application.Connections;

/// <summary>
/// Pourquoi la connexion à LinkedIn n'a pas abouti, ou pourquoi elle ne permet pas de publier. Aucune de ces erreurs ne
/// cite un jeton, un code ou un secret : elles vont au journal et dans les alertes.
/// </summary>
public static class LinkedInErrors
{
    /// <summary>L'identifiant ou le secret de l'application LinkedIn manque dans l'environnement.</summary>
    public static readonly Error NotConfigured = Error.Problem(
        "Diffusion.LinkedIn.NotConfigured",
        "Diffusion__LinkedIn__ClientId and Diffusion__LinkedIn__ClientSecret must be set in the environment.");

    /// <summary>LinkedIn n'a pas pu être joint.</summary>
    public static readonly Error Unreachable = Error.Failure(
        "Diffusion.LinkedIn.Unreachable",
        "LinkedIn could not be reached.");

    /// <summary>Le membre n'a pas accordé le droit de publier (<c>w_member_social</c>).</summary>
    public static readonly Error PublishScopeMissing = Error.Problem(
        "Diffusion.LinkedIn.PublishScopeMissing",
        "The member did not grant w_member_social: DotDojo could not post.");

    /// <summary>Personne ne s'est encore connecté : il n'y a pas de jeton.</summary>
    public static readonly Error NotConnected = Error.Problem(
        "Diffusion.LinkedIn.NotConnected",
        "No LinkedIn token: connect once through the management page.");

    /// <summary>Le jeton enregistré ne se déchiffre plus (clés de chiffrement perdues).</summary>
    public static readonly Error TokenUnreadable = Error.Problem(
        "Diffusion.LinkedIn.TokenUnreadable",
        "The LinkedIn token can no longer be decrypted: connect again through the management page.");

    /// <summary>Le jeton a expiré : seule une nouvelle connexion en donne un autre.</summary>
    public static Error TokenExpired(DateTime expiresOnUtc) => Error.Problem(
        "Diffusion.LinkedIn.TokenExpired",
        string.Create(
            CultureInfo.InvariantCulture,
            $"The LinkedIn token expired on {expiresOnUtc:yyyy-MM-dd HH:mm} UTC: connect again through the management page."));

    /// <summary>LinkedIn a renvoyé une erreur sur l'adresse de rappel (le membre a refusé, par exemple).</summary>
    public static Error AuthorizationDenied(string error) => Error.Problem(
        "Diffusion.LinkedIn.AuthorizationDenied",
        $"LinkedIn returned the error {error} on the callback.");

    /// <summary>LinkedIn a refusé d'échanger le code contre un jeton.</summary>
    public static Error ExchangeRefused(int status, string? error) => Error.Failure(
        "Diffusion.LinkedIn.ExchangeRefused",
        string.Create(
            CultureInfo.InvariantCulture,
            $"LinkedIn refused the authorization code with status {status} ({error ?? "no error code"})."));

    /// <summary>LinkedIn a refusé de dire qui est le membre (<c>/v2/userinfo</c>).</summary>
    public static Error UserInfoRefused(int status) => Error.Failure(
        "Diffusion.LinkedIn.UserInfoRefused",
        string.Create(CultureInfo.InvariantCulture, $"LinkedIn refused /v2/userinfo with status {status}."));

    /// <summary>La réponse de LinkedIn ne contient pas ce qu'elle devait contenir.</summary>
    public static Error UnexpectedResponse(string what) => Error.Failure(
        "Diffusion.LinkedIn.UnexpectedResponse",
        $"The response of LinkedIn has no {what}.");
}

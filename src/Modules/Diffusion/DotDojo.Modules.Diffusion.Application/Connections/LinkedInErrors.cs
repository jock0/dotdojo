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

    /// <summary>Le code de <see cref="TokenRefused"/>.</summary>
    public const string TokenRefusedCode = "Diffusion.LinkedIn.TokenRefused";

    /// <summary>Le code de <see cref="PostOutcomeUnknown"/>.</summary>
    public const string PostOutcomeUnknownCode = "Diffusion.LinkedIn.PostOutcomeUnknown";

    /// <summary>
    /// LinkedIn a refusé le jeton (401) à l'étape <paramref name="step"/> : il a expiré ou a été révoqué. Seule une
    /// nouvelle connexion en donne un autre ; rien n'est réessayé.
    /// </summary>
    public static Error TokenRefused(string step) => Error.Problem(
        TokenRefusedCode,
        $"LinkedIn refused the token on {step} (401): it expired or was revoked. Connect again through the management page.");

    /// <summary>LinkedIn a limité les appels (429), même après les réessais permis.</summary>
    public static Error RateLimited(string step) => Error.Failure(
        "Diffusion.LinkedIn.RateLimited",
        $"LinkedIn kept limiting the calls on {step} (429), the retries are spent.");

    /// <summary>LinkedIn a renvoyé une erreur serveur (5xx), même après les réessais permis.</summary>
    public static Error ServerError(string step, int status) => Error.Failure(
        "Diffusion.LinkedIn.ServerError",
        string.Create(CultureInfo.InvariantCulture, $"LinkedIn answered {status} on {step}."));

    /// <summary>LinkedIn a refusé la requête de l'étape <paramref name="step"/> (une erreur 4xx autre que 401 et 429).</summary>
    public static Error Refused(string step, int status) => Error.Failure(
        "Diffusion.LinkedIn.Refused",
        string.Create(CultureInfo.InvariantCulture, $"LinkedIn refused {step} with status {status}."));

    /// <summary>L'image n'est pas devenue disponible (<c>AVAILABLE</c>) dans le nombre d'essais permis.</summary>
    public static Error ImageNotAvailable(int attempts, string? status) => Error.Failure(
        "Diffusion.LinkedIn.ImageNotAvailable",
        string.Create(
            CultureInfo.InvariantCulture,
            $"The image was not AVAILABLE after {attempts} checks (last status {status ?? "unknown"})."));

    /// <summary>LinkedIn n'a pas pu traiter l'image (<c>PROCESSING_FAILED</c>).</summary>
    public static readonly Error ImageProcessingFailed = Error.Failure(
        "Diffusion.LinkedIn.ImageProcessingFailed",
        "LinkedIn could not process the image (PROCESSING_FAILED).");

    /// <summary>
    /// La création du post est partie, mais sa réponse n'est pas arrivée (délai dépassé, connexion coupée) ou ne se
    /// lit pas : le post existe peut-être. Il n'est jamais renvoyé, pour ne pas publier deux fois.
    /// </summary>
    public static Error PostOutcomeUnknown(string reason) => Error.Failure(
        PostOutcomeUnknownCode,
        $"The post was sent to LinkedIn but its answer is unknown ({reason}): it may exist. It is not sent again, to avoid a duplicate; check the profile.");
}

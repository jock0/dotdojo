using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.LinkedIn;

namespace DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;

/// <summary>
/// Publie un post sur LinkedIn par l'API officielle : l'image d'abord (Images API : <c>initializeUpload</c>, envoi du
/// PNG, attente de l'état <c>AVAILABLE</c>), puis le post (Posts API : <c>POST /rest/posts</c>). L'infrastructure
/// réessaie les erreurs passagères ; elle ne renvoie jamais la création d'un post dont l'issue est incertaine.
/// </summary>
public interface ILinkedInPublisher
{
    /// <summary>
    /// Publie <paramref name="post"/> au nom de <paramref name="author"/> (<c>urn:li:person:{sub}</c>) avec le jeton
    /// <paramref name="accessToken"/>. Renvoie l'identifiant du post (<c>urn:li:share:…</c>, lu dans l'en-tête
    /// <c>x-restli-id</c>), ou une erreur de <see cref="Connections.LinkedInErrors"/> qui ne cite jamais le jeton.
    /// </summary>
    Task<Result<string>> PublishAsync(
        string accessToken,
        string author,
        LinkedInPostDraft post,
        CancellationToken cancellationToken = default);
}

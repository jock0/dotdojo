using DotDojo.Modules.Diffusion.Application.LinkedIn;

namespace DotDojo.Modules.Diffusion.Application.Abstractions.Publishing;

/// <summary>
/// Remplace LinkedIn pendant un essai : écrit au journal la requête qui aurait été envoyée, sans aucun jeton, et
/// l'image dans un dossier de la configuration.
/// </summary>
public interface IDryRunPublisher
{
    /// <summary>Écrit <paramref name="post"/> au journal et sur disque ; n'envoie rien.</summary>
    Task RecordAsync(LinkedInPostDraft post, CancellationToken cancellationToken = default);
}

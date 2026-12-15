namespace DotDojo.Modules.Diffusion.Domain.Posts;

/// <summary>Les posts de la question du jour, un par jour et par canal.</summary>
public interface IDiffusionPostRepository
{
    /// <summary>Le post du jour <paramref name="questionDay"/> sur <paramref name="channel"/>, ou null si aucun n'a commencé.</summary>
    Task<DiffusionPost?> GetAsync(DateOnly questionDay, string channel, CancellationToken cancellationToken = default);

    /// <summary>Ajoute un post ; l'unité de travail l'enregistre.</summary>
    void Add(DiffusionPost post);

    /// <summary>
    /// Fait passer en une seule mise à jour conditionnelle le post du jour <paramref name="questionDay"/> sur
    /// <paramref name="channel"/> de l'état essai à l'état planifié. Vrai pour une seule de deux exécutions
    /// concurrentes : l'autre trouve la ligne déjà reprise et n'envoie rien.
    /// </summary>
    Task<bool> TryResumeDryRunAsync(
        DateOnly questionDay,
        string channel,
        DateTime utcNow,
        CancellationToken cancellationToken = default);
}

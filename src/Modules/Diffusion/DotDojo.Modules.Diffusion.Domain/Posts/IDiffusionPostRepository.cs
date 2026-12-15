namespace DotDojo.Modules.Diffusion.Domain.Posts;

/// <summary>Les posts de la question du jour, un par jour et par canal.</summary>
public interface IDiffusionPostRepository
{
    /// <summary>Le post du jour <paramref name="questionDay"/> sur <paramref name="channel"/>, ou null si aucun n'a commencé.</summary>
    Task<DiffusionPost?> GetAsync(DateOnly questionDay, string channel, CancellationToken cancellationToken = default);

    /// <summary>Ajoute un post ; l'unité de travail l'enregistre.</summary>
    void Add(DiffusionPost post);
}

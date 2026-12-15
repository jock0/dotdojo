namespace DotDojo.Modules.Diffusion.Domain.Connections;

/// <summary>Les connexions aux réseaux, une par canal.</summary>
public interface ILinkedInConnectionRepository
{
    /// <summary>La connexion du canal <paramref name="channel"/>, ou null tant que personne ne s'est connecté.</summary>
    Task<LinkedInConnection?> GetAsync(string channel, CancellationToken cancellationToken = default);

    /// <summary>Ajoute une connexion ; l'unité de travail l'enregistre.</summary>
    void Add(LinkedInConnection connection);
}

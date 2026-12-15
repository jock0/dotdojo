namespace DotDojo.Modules.Diffusion.Domain.Posts;

/// <summary>L'état d'un post de la question du jour.</summary>
public enum PostStatus
{
    /// <summary>Le jour et le canal sont réservés : le post est en préparation ou en cours d'envoi.</summary>
    Planned,

    /// <summary>Le réseau a accepté le post ; son identifiant est gardé.</summary>
    Published,

    /// <summary>Le post n'a pas pu être préparé ou envoyé ; l'erreur est gardée.</summary>
    Failed,

    /// <summary>Essai : tout a été préparé, écrit au journal et sur disque, rien n'a été envoyé.</summary>
    DryRun
}

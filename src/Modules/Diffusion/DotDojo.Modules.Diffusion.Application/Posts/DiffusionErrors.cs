using DotDojo.Common.Domain;

namespace DotDojo.Modules.Diffusion.Application.Posts;

/// <summary>Pourquoi un post de la question du jour n'a pas été fait.</summary>
public static class DiffusionErrors
{
    /// <summary>
    /// Le jeton est là et valide, mais l'envoi à LinkedIn n'existe pas encore : seul l'essai est disponible. Rien n'est
    /// réservé, une exécution suivante pourra publier.
    /// </summary>
    public static readonly Error PublishingUnavailable = Error.Problem(
        "Diffusion.PublishingUnavailable",
        "Only the dry run is available: set Diffusion:LinkedIn:DryRun to true.");

    /// <summary>L'essai n'a pas pu écrire ses fichiers ; le post est enregistré en échec.</summary>
    public static Error DryRunFailed(string reason) => Error.Failure("Diffusion.DryRunFailed", reason);
}

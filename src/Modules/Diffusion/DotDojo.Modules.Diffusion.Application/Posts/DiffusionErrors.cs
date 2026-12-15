using DotDojo.Common.Domain;

namespace DotDojo.Modules.Diffusion.Application.Posts;

/// <summary>Pourquoi un post de la question du jour n'a pas été fait.</summary>
public static class DiffusionErrors
{
    /// <summary>Seul l'essai existe pour l'instant : la publication réelle viendra avec la connexion à LinkedIn.</summary>
    public static readonly Error PublishingUnavailable = Error.Problem(
        "Diffusion.PublishingUnavailable",
        "Only the dry run is available: set Diffusion:LinkedIn:DryRun to true.");

    /// <summary>L'essai n'a pas pu écrire ses fichiers ; le post est enregistré en échec.</summary>
    public static Error DryRunFailed(string reason) => Error.Failure("Diffusion.DryRunFailed", reason);
}

using DotDojo.Common.Domain;

namespace DotDojo.Modules.Diffusion.Application.Posts;

/// <summary>Pourquoi un post de la question du jour n'a pas été fait.</summary>
public static class DiffusionErrors
{
    /// <summary>L'essai n'a pas pu écrire ses fichiers ; le post est enregistré en échec.</summary>
    public static Error DryRunFailed(string reason) => Error.Failure("Diffusion.DryRunFailed", reason);
}

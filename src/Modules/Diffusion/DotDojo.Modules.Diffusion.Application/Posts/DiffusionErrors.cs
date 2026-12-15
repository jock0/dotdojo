using DotDojo.Common.Domain;

namespace DotDojo.Modules.Diffusion.Application.Posts;

/// <summary>Pourquoi un post de la question du jour n'a pas été fait.</summary>
public static class DiffusionErrors
{
    /// <summary>Pas encore de question du jour : la banque est vide.</summary>
    public static readonly Error NoQuestion = Error.Problem(
        "Diffusion.NoQuestion",
        "There is no question of the day yet: the bank is empty.");

    /// <summary>L'essai n'a pas pu écrire ses fichiers ; le post est enregistré en échec.</summary>
    public static Error DryRunFailed(string reason) => Error.Failure("Diffusion.DryRunFailed", reason);
}

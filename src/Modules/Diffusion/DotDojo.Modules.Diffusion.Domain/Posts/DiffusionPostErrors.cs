using DotDojo.Common.Domain;

namespace DotDojo.Modules.Diffusion.Domain.Posts;

/// <summary>Les règles qu'un post de la question du jour peut enfreindre.</summary>
public static class DiffusionPostErrors
{
    /// <summary>Seul un post planifié change d'état : les autres sont définitifs.</summary>
    public static Error NotPlanned(PostStatus status) =>
        Error.Conflict("Diffusion.NotPlanned", $"The post is {status}: only a planned post changes status.");

    /// <summary>Seul un essai est repris par une publication réelle.</summary>
    public static Error NotDryRun(PostStatus status) =>
        Error.Conflict("Diffusion.NotDryRun", $"The post is {status}: only a dry run is resumed by a real publication.");
}

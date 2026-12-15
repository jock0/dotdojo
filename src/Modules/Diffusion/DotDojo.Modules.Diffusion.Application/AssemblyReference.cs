using System.Reflection;

namespace DotDojo.Modules.Diffusion.Application;

/// <summary>
/// Les cas d'usage de Diffusion : publier la question du jour sur LinkedIn, une fois par jour, ou en faire l'essai.
/// </summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

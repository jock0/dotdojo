using System.Reflection;

namespace DotDojo.Modules.Diffusion.Domain;

/// <summary>
/// Le domaine de Diffusion : les posts de la question du jour sur un réseau social, un par jour et par canal.
/// </summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

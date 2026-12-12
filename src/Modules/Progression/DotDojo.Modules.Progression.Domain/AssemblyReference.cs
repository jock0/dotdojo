using System.Reflection;

namespace DotDojo.Modules.Progression.Domain;

/// <summary>
/// Le domaine de Progression : réponses et katas terminés de chaque apprenant, d'où se calculent les scores.
/// </summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

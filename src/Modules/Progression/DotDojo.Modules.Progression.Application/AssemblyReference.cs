using System.Reflection;

namespace DotDojo.Modules.Progression.Application;

/// <summary>Les cas d'usage de Progression : enregistrer les réponses et les katas, lire la progression.</summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

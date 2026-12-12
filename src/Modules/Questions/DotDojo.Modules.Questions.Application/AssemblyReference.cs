using System.Reflection;

namespace DotDojo.Modules.Questions.Application;

/// <summary>Les cas d'usage de Questions : importer la banque et la republier.</summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

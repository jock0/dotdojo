using System.Reflection;

namespace DotDojo.Modules.Sessions.Presentation;

/// <summary>Les endpoints des katas et les gestionnaires des événements reçus de Questions.</summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

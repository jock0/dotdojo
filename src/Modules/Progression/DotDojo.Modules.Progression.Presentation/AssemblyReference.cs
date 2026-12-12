using System.Reflection;

namespace DotDojo.Modules.Progression.Presentation;

/// <summary>L'endpoint de progression et les gestionnaires des événements reçus de Sessions.</summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

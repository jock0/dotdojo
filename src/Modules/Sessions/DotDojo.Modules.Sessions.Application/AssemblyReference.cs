using System.Reflection;

namespace DotDojo.Modules.Sessions.Application;

/// <summary>Les cas d'usage de Sessions : tenir la copie des questions, démarrer et jouer les katas.</summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

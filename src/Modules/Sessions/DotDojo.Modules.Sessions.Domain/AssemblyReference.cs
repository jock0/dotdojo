using System.Reflection;

namespace DotDojo.Modules.Sessions.Domain;

/// <summary>Le domaine de Sessions : la copie locale des questions et les katas, du tirage jusqu'au score.</summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

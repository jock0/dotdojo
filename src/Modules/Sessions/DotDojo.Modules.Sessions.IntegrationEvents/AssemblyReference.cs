using System.Reflection;

namespace DotDojo.Modules.Sessions.IntegrationEvents;

/// <summary>Les événements publiés par Sessions ; seul projet de Sessions qu'un autre module peut référencer.</summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

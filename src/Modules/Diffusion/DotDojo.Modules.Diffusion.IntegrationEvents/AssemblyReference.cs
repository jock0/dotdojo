using System.Reflection;

namespace DotDojo.Modules.Diffusion.IntegrationEvents;

/// <summary>
/// Les contrats d'événements de Diffusion (aucun pour l'instant) ; seul projet de Diffusion qu'un autre module peut
/// référencer.
/// </summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

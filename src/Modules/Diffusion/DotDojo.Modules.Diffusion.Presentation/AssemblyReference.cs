using System.Reflection;

namespace DotDojo.Modules.Diffusion.Presentation;

/// <summary>
/// La partie Présentation de Diffusion : les pages de gestion de la connexion à LinkedIn, servies seulement sur le port
/// de gestion, jamais sur le site public.
/// </summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

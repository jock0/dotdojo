using System.Reflection;

namespace DotDojo.Modules.Questions.Presentation;

/// <summary>
/// La partie Présentation de Questions, vide pour l'instant : l'import passe par la ligne de commande (voir le README).
/// </summary>
public static class AssemblyReference
{
    /// <summary>
    /// L'assembly de cette couche, que lisent les tests d'architecture et l'enregistrement par réflexion.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}

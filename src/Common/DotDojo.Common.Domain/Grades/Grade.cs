namespace DotDojo.Common.Domain.Grades;

/// <summary>Les six ceintures, dans l'ordre (ADR 0011). Un apprenant commence blanche.</summary>
public enum Grade
{
    /// <summary>Le départ, sans examen.</summary>
    White = 0,

    /// <summary>Premier grade.</summary>
    Yellow = 1,

    /// <summary>Deuxième grade.</summary>
    Green = 2,

    /// <summary>Troisième grade.</summary>
    Blue = 3,

    /// <summary>Quatrième grade.</summary>
    Brown = 4,

    /// <summary>Le dernier grade.</summary>
    Black = 5
}

/// <summary>Les niveaux de question et leurs points (docs/question-format.md).</summary>
public static class QuestionLevels
{
    /// <summary>Une définition ou un fait.</summary>
    public const string Junior = "Junior";

    /// <summary>Choisir entre deux notions, appliquer une règle.</summary>
    public const string Medior = "Medior";

    /// <summary>Un diagnostic ou un arbitrage.</summary>
    public const string Senior = "Senior";

    /// <summary>Le fonctionnement interne ou un cas rare.</summary>
    public const string Expert = "Expert";

    /// <summary>Les quatre niveaux, du plus simple au plus difficile.</summary>
    public static IReadOnlyList<string> All { get; } = [Junior, Medior, Senior, Expert];

    /// <summary>Les points d'un niveau : junior 1, medior 2, senior 3, expert 4 ; 0 pour un niveau inconnu.</summary>
    public static int Points(string level) => level?.ToUpperInvariant() switch
    {
        "JUNIOR" => 1,
        "MEDIOR" => 2,
        "SENIOR" => 3,
        "EXPERT" => 4,
        _ => 0
    };
}

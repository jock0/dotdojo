using DotDojo.Common.Domain;

namespace DotDojo.Modules.Progression.Domain.Questions;

/// <summary>
/// La copie locale d'une question de la banque, réduite à ce que les ceintures demandent : son thème, ses points et
/// si elle est encore proposée (ADR 0010).
/// </summary>
public sealed class ProgressionQuestion : Entity
{
    private static readonly Dictionary<string, int> PointsByLevel = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Junior"] = 1,
        ["Medior"] = 2,
        ["Senior"] = 3,
        ["Expert"] = 4
    };

    private ProgressionQuestion()
    {
    }

    /// <summary>L'identifiant stable de la question, par exemple dotnet.efcore-0001.</summary>
    public string QuestionId { get; private set; } = string.Empty;

    /// <summary>La version de la banque : un message plus ancien que la copie est ignoré.</summary>
    public int Version { get; private set; }

    /// <summary>Le thème de la question.</summary>
    public string ThemeCode { get; private set; } = string.Empty;

    /// <summary>Les points du niveau : junior 1, medior 2, senior 3, expert 4 (docs/question-format.md).</summary>
    public int Points { get; private set; }

    /// <summary>Faux une fois la question retirée de la banque : elle ne compte plus dans les ceintures.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Vrai pour une question de niveau senior ou expert, exigée pour la ceinture noire.</summary>
    public bool IsAdvanced => Points >= PointsByLevel["Senior"];

    /// <summary>Une question publiée par la banque.</summary>
    public static ProgressionQuestion Create(string questionId, int version, string themeCode, string level) =>
        new()
        {
            QuestionId = questionId,
            Version = version,
            ThemeCode = themeCode,
            Points = PointsOf(level),
            IsActive = true
        };

    /// <summary>Applique une version plus récente ; faux si le message est plus ancien que la copie.</summary>
    public bool Update(int version, string themeCode, string level)
    {
        if (version <= Version)
        {
            return false;
        }

        Version = version;
        ThemeCode = themeCode;
        Points = PointsOf(level);
        IsActive = true;
        return true;
    }

    /// <summary>Retire la question des ceintures ; faux si elle l'est déjà ou si le message est plus ancien.</summary>
    public bool Retire(int version)
    {
        if (version < Version || !IsActive)
        {
            return false;
        }

        Version = version;
        IsActive = false;
        return true;
    }

    private static int PointsOf(string level) =>
        PointsByLevel.TryGetValue(level, out int points)
            ? points
            : throw new ArgumentOutOfRangeException(nameof(level), level, "Unknown question level");
}

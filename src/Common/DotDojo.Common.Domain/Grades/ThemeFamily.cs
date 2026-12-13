namespace DotDojo.Common.Domain.Grades;

/// <summary>Les cinq familles de thèmes (docs/question-format.md), avec leur poids dans un examen de grade (ADR 0011).</summary>
public enum ThemeFamily
{
    /// <summary>C# et langage : csharp, async, linq, performance.</summary>
    Language,

    /// <summary>Données : efcore, sql, caching.</summary>
    Data,

    /// <summary>Architecture et web : architecture, aspnetcore, messaging, di, blazor, azure, security.</summary>
    Architecture,

    /// <summary>Pratiques : testing, devops, ai.</summary>
    Practices,

    /// <summary>Scrum : tous les thèmes scrum.*.</summary>
    Scrum
}

/// <summary>La famille d'un thème et son poids dans un examen de grade.</summary>
public static class ThemeFamilies
{
    private static readonly Dictionary<string, ThemeFamily> DotNetThemes = new(StringComparer.Ordinal)
    {
        ["dotnet.csharp"] = ThemeFamily.Language,
        ["dotnet.async"] = ThemeFamily.Language,
        ["dotnet.linq"] = ThemeFamily.Language,
        ["dotnet.performance"] = ThemeFamily.Language,
        ["dotnet.efcore"] = ThemeFamily.Data,
        ["dotnet.sql"] = ThemeFamily.Data,
        ["dotnet.caching"] = ThemeFamily.Data,
        ["dotnet.architecture"] = ThemeFamily.Architecture,
        ["dotnet.aspnetcore"] = ThemeFamily.Architecture,
        ["dotnet.messaging"] = ThemeFamily.Architecture,
        ["dotnet.di"] = ThemeFamily.Architecture,
        ["dotnet.blazor"] = ThemeFamily.Architecture,
        ["dotnet.azure"] = ThemeFamily.Architecture,
        ["dotnet.security"] = ThemeFamily.Architecture,
        ["dotnet.testing"] = ThemeFamily.Practices,
        ["dotnet.devops"] = ThemeFamily.Practices,
        ["dotnet.ai"] = ThemeFamily.Practices
    };

    /// <summary>Les familles dans l'ordre d'affichage et de tirage.</summary>
    public static IReadOnlyList<ThemeFamily> All { get; } =
        [ThemeFamily.Language, ThemeFamily.Architecture, ThemeFamily.Data, ThemeFamily.Scrum, ThemeFamily.Practices];

    /// <summary>La famille d'un thème ; un thème .NET inconnu va dans Pratiques, comme dans l'interface.</summary>
    public static ThemeFamily Of(string themeCode)
    {
        ArgumentNullException.ThrowIfNull(themeCode);

        return themeCode.StartsWith("scrum.", StringComparison.Ordinal)
            ? ThemeFamily.Scrum
            : DotNetThemes.GetValueOrDefault(themeCode, ThemeFamily.Practices);
    }

    /// <summary>
    /// Le poids d'une famille, en pour cent : C# et langage 25, Architecture et web 25, Données 20, Scrum 20,
    /// Pratiques 10.
    /// </summary>
    public static int Weight(ThemeFamily family) => family switch
    {
        ThemeFamily.Language or ThemeFamily.Architecture => 25,
        ThemeFamily.Data or ThemeFamily.Scrum => 20,
        _ => 10
    };
}

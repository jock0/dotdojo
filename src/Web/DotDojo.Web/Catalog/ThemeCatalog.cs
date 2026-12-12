using DotDojo.Web.Api;

namespace DotDojo.Web.Catalog;

/// <summary>Les familles de couleur de <c>docs/reference/interface.md</c> ; la classe CSS d'une famille porte sa teinte.</summary>
internal enum ThemeFamily
{
    Language,
    Data,
    Architecture,
    Practices,
    Scrum
}

/// <summary>Un thème tel que l'interface le présente : libellé en deux langues et famille de couleur.</summary>
internal sealed record ThemeEntry(string Code, Text Label, ThemeFamily Family);

/// <summary>Les libellés et familles des thèmes ; un thème absent de la liste s'affiche sous son code.</summary>
internal static class ThemeCatalog
{
    private static readonly ThemeEntry[] Entries =
    [
        new("dotnet.csharp", new("C#", "C#"), ThemeFamily.Language),
        new("dotnet.async", new("Async and tasks", "Async et tâches"), ThemeFamily.Language),
        new("dotnet.linq", new("LINQ", "LINQ"), ThemeFamily.Language),
        new("dotnet.performance", new("Memory and performance", "Mémoire et performance"), ThemeFamily.Language),
        new("dotnet.efcore", new("EF Core", "EF Core"), ThemeFamily.Data),
        new("dotnet.sql", new("SQL Server", "SQL Server"), ThemeFamily.Data),
        new("dotnet.caching", new("Caching", "Cache"), ThemeFamily.Data),
        new("dotnet.architecture", new("Architecture", "Architecture"), ThemeFamily.Architecture),
        new("dotnet.aspnetcore", new("ASP.NET Core", "ASP.NET Core"), ThemeFamily.Architecture),
        new("dotnet.messaging", new("Messaging", "Messagerie"), ThemeFamily.Architecture),
        new("dotnet.di", new("Dependency injection", "Injection de dépendances"), ThemeFamily.Architecture),
        new("dotnet.blazor", new("Blazor", "Blazor"), ThemeFamily.Architecture),
        new("dotnet.azure", new("Azure and DevOps", "Azure et DevOps"), ThemeFamily.Architecture),
        new("dotnet.security", new("API security", "Sécurité des API"), ThemeFamily.Architecture),
        new("dotnet.testing", new("Testing", "Tests"), ThemeFamily.Practices),
        new("dotnet.devops", new("DevOps", "DevOps"), ThemeFamily.Practices),
        new("dotnet.ai", new("AI for .NET", "IA pour .NET"), ThemeFamily.Practices),
        new("scrum.theory", new("Theory and values", "Théorie et valeurs"), ThemeFamily.Scrum),
        new("scrum.roles", new("Scrum Team", "Scrum Team"), ThemeFamily.Scrum),
        new("scrum.scrum-master", new("Scrum Master", "Scrum Master"), ThemeFamily.Scrum),
        new("scrum.events", new("Events", "Événements"), ThemeFamily.Scrum),
        new("scrum.artifacts", new("Artifacts", "Artefacts"), ThemeFamily.Scrum),
        new("scrum.situations", new("Situations", "Mises en situation"), ThemeFamily.Scrum)
    ];

    private static readonly Dictionary<string, ThemeEntry> ByCode =
        Entries.ToDictionary(e => e.Code, StringComparer.Ordinal);

    public static ThemeEntry Get(string code)
    {
        if (ByCode.TryGetValue(code, out ThemeEntry? entry))
        {
            return entry;
        }

        ThemeFamily family = code.StartsWith("scrum.", StringComparison.Ordinal) ? ThemeFamily.Scrum : ThemeFamily.Practices;
        return new ThemeEntry(code, new Text(code, code), family);
    }

    /// <summary>L'ordre d'affichage des familles : .NET d'abord, puis Scrum.</summary>
    public static IReadOnlyList<ThemeFamily> Families { get; } =
        [ThemeFamily.Language, ThemeFamily.Data, ThemeFamily.Architecture, ThemeFamily.Practices, ThemeFamily.Scrum];

    public static string CssClass(ThemeFamily family) => $"family-{Slug(family)}";

    /// <summary>Le nom d'une famille dans l'adresse de la page Katas (<c>?famille=data</c>).</summary>
    public static string Slug(ThemeFamily family) => family.ToString().ToLowerInvariant();

    /// <summary>La famille d'un nom d'adresse, ou nulle s'il n'en désigne aucune.</summary>
    public static ThemeFamily? FromSlug(string? slug) =>
        Families.Cast<ThemeFamily?>().FirstOrDefault(f => Slug(f!.Value) == slug);
}

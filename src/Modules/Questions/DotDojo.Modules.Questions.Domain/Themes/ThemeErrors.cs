using DotDojo.Common.Domain;

namespace DotDojo.Modules.Questions.Domain.Themes;

/// <summary>Les erreurs possibles sur le code d'un thème.</summary>
public static class ThemeErrors
{
    /// <summary>Le code n'a pas la forme dotnet.sujet ou scrum.sujet.</summary>
    public static Error InvalidCode(string code) => Error.Problem(
        "Themes.InvalidCode",
        $"The theme '{code}' must look like 'dotnet.efcore' or 'scrum.events'");
}

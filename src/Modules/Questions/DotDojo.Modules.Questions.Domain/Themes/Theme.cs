using DotDojo.Common.Domain;

namespace DotDojo.Modules.Questions.Domain.Themes;

/// <summary>
/// Le sujet d'une question (<c>dotnet.efcore</c>, <c>scrum.events</c>…), dont la famille de couleur est donnée par
/// <c>docs/reference/interface.md</c>.
/// </summary>
public sealed class Theme : Entity
{
    private Theme()
    {
    }

    /// <summary>Le code du thème (dotnet.efcore…).</summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>Un nouveau thème, si son code a la bonne forme.</summary>
    public static Result<Theme> Create(string code)
    {
        Result check = ThemeRules.Check(code);

        return check.IsSuccess ? new Theme { Code = code } : Result.Failure<Theme>(check.Error);
    }
}

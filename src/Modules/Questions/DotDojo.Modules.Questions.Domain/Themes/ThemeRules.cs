using System.Text.RegularExpressions;
using DotDojo.Common.Domain;

namespace DotDojo.Modules.Questions.Domain.Themes;

/// <summary>
/// La forme d'un code de thème : <c>dotnet</c> ou <c>scrum</c>, un point, puis un sujet en minuscules
/// (<c>dotnet.efcore</c>).
/// </summary>
public static partial class ThemeRules
{
    /// <summary>Un succès si le code a la bonne forme, sinon l'erreur InvalidCode.</summary>
    public static Result Check(string code) =>
        code is not null && CodePattern().IsMatch(code)
            ? Result.Success()
            : Result.Failure(ThemeErrors.InvalidCode(code ?? string.Empty));

    [GeneratedRegex(@"^(dotnet|scrum)\.[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex CodePattern();
}

namespace DotDojo.Modules.Questions.Domain.Themes;

/// <summary>Les thèmes connus de la banque.</summary>
public interface IThemeRepository
{
    /// <summary>Les codes des thèmes connus.</summary>
    Task<IReadOnlyCollection<string>> GetCodesAsync(CancellationToken cancellationToken = default);

    /// <summary>Ajoute un thème.</summary>
    void Insert(Theme theme);
}

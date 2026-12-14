using DotDojo.Modules.Sessions.Domain.Grades;

namespace DotDojo.Modules.Sessions.Domain.Questions;

/// <summary>La copie locale des questions, où l'on tire celles d'un kata.</summary>
public interface ISessionQuestionRepository
{
    /// <summary>La question de cet identifiant dans la copie locale, ou nul.</summary>
    Task<SessionQuestion?> GetAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Les questions demandées, actives ou non, en un seul aller-retour.</summary>
    Task<IReadOnlyList<SessionQuestion>> GetManyAsync(
        IReadOnlyCollection<string> ids,
        CancellationToken cancellationToken = default);

    /// <summary>Les questions dans lesquelles un nouveau kata peut tirer, aux niveaux donnés (<c>Junior</c>…).</summary>
    Task<IReadOnlyList<string>> GetActiveIdsAsync(
        string themeCode,
        IReadOnlyCollection<string> levels,
        CancellationToken cancellationToken = default);

    /// <summary>Les questions actives d'un niveau, tous thèmes confondus, avec leur thème : le vivier d'un examen de grade.</summary>
    Task<IReadOnlyList<DrawnQuestion>> GetActiveByLevelAsync(
        string level,
        CancellationToken cancellationToken = default);

    /// <summary>Le nombre de questions actives par thème et par niveau.</summary>
    Task<IReadOnlyList<ThemeLevelCount>> GetActiveCountsAsync(CancellationToken cancellationToken = default);

    /// <summary>Ajoute une question à la copie locale.</summary>
    void Insert(SessionQuestion question);
}

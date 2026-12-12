using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Katas.GetThemes;

internal sealed class GetThemesQueryHandler(ISessionQuestionRepository questionRepository)
    : IQueryHandler<GetThemesQuery, IReadOnlyList<ThemeResponse>>
{
    public async Task<Result<IReadOnlyList<ThemeResponse>>> Handle(
        GetThemesQuery request,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<ThemeLevelCount> counts = await questionRepository.GetActiveCountsAsync(cancellationToken);

        ThemeResponse[] themes = [.. counts
            .GroupBy(c => c.ThemeCode, StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new ThemeResponse(
                g.Key,
                g.Sum(c => c.Count),
                g.ToDictionary(c => c.Level, c => c.Count, StringComparer.Ordinal)))];

        return themes;
    }
}

using DotDojo.Modules.Questions.Domain.Themes;
using DotDojo.Modules.Questions.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Questions.Infrastructure.Themes;

internal sealed class ThemeRepository(QuestionsDbContext context) : IThemeRepository
{
    public async Task<IReadOnlyCollection<string>> GetCodesAsync(CancellationToken cancellationToken = default) =>
        await context.Themes.Select(t => t.Code).ToListAsync(cancellationToken);

    public void Insert(Theme theme)
    {
        context.Themes.Add(theme);
    }
}

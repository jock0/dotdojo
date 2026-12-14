using DotDojo.Modules.Sessions.Domain.Grades;
using DotDojo.Modules.Sessions.Domain.Questions;
using DotDojo.Modules.Sessions.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Sessions.Infrastructure.Questions;

internal sealed class SessionQuestionRepository(SessionsDbContext context) : ISessionQuestionRepository
{
    public async Task<SessionQuestion?> GetAsync(string id, CancellationToken cancellationToken = default) =>
        await context.Questions.SingleOrDefaultAsync(q => q.Id == id, cancellationToken);

    public async Task<IReadOnlyList<SessionQuestion>> GetManyAsync(
        IReadOnlyCollection<string> ids,
        CancellationToken cancellationToken = default) =>
        await context.Questions.Where(q => ids.Contains(q.Id)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> GetActiveIdsAsync(
        string themeCode,
        IReadOnlyCollection<string> levels,
        CancellationToken cancellationToken = default) =>
        await context.Questions
            .Where(q => q.ThemeCode == themeCode && q.IsActive && levels.Contains(q.Level))
            .Select(q => q.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DrawnQuestion>> GetActiveByLevelAsync(
        string level,
        CancellationToken cancellationToken = default) =>
        await context.Questions
            .Where(q => q.IsActive && q.Level == level)
            .Select(q => new DrawnQuestion(q.Id, q.ThemeCode))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ThemeLevelCount>> GetActiveCountsAsync(
        CancellationToken cancellationToken = default) =>
        await context.Questions
            .Where(q => q.IsActive)
            .GroupBy(q => new { q.ThemeCode, q.Level })
            .Select(g => new ThemeLevelCount(g.Key.ThemeCode, g.Key.Level, g.Count()))
            .ToListAsync(cancellationToken);

    public void Insert(SessionQuestion question)
    {
        context.Questions.Add(question);
    }
}

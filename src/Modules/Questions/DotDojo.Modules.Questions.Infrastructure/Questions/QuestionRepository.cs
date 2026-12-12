using DotDojo.Modules.Questions.Domain.Questions;
using DotDojo.Modules.Questions.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Questions.Infrastructure.Questions;

internal sealed class QuestionRepository(QuestionsDbContext context) : IQuestionRepository
{
    public async Task<Question?> GetAsync(string id, CancellationToken cancellationToken = default) =>
        await context.Questions.SingleOrDefaultAsync(q => q.Id == id, cancellationToken);

    public async Task<IReadOnlyDictionary<string, Question>> GetManyAsync(
        IReadOnlyCollection<string> ids,
        CancellationToken cancellationToken = default) =>
        await context.Questions
            .Where(q => ids.Contains(q.Id))
            .ToDictionaryAsync(q => q.Id, StringComparer.Ordinal, cancellationToken);

    public async Task<IReadOnlyList<Question>> GetPublishedAsync(CancellationToken cancellationToken = default) =>
        await context.Questions.Where(q => q.Status == QuestionStatus.Published).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> GetPublishedIdsAsync(CancellationToken cancellationToken = default) =>
        await context.Questions
            .Where(q => q.Status == QuestionStatus.Published)
            .OrderBy(q => q.Id)
            .Select(q => q.Id)
            .ToListAsync(cancellationToken);

    public void Insert(Question question)
    {
        context.Questions.Add(question);
    }
}

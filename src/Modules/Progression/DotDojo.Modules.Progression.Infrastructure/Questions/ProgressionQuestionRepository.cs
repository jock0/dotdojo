using DotDojo.Modules.Progression.Domain.Questions;
using DotDojo.Modules.Progression.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Progression.Infrastructure.Questions;

internal sealed class ProgressionQuestionRepository(ProgressionDbContext context) : IProgressionQuestionRepository
{
    public async Task<ProgressionQuestion?> GetAsync(string questionId, CancellationToken cancellationToken = default) =>
        await context.Questions.SingleOrDefaultAsync(q => q.QuestionId == questionId, cancellationToken);

    public void Insert(ProgressionQuestion question)
    {
        context.Questions.Add(question);
    }
}

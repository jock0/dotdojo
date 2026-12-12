using DotDojo.Modules.Progression.Domain.Answers;
using DotDojo.Modules.Progression.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Progression.Infrastructure.Answers;

internal sealed class LearnerAnswerRepository(ProgressionDbContext context) : ILearnerAnswerRepository
{
    public async Task<bool> ExistsAsync(Guid sessionId, string questionId, CancellationToken cancellationToken = default) =>
        await context.Answers.AnyAsync(a => a.SessionId == sessionId && a.QuestionId == questionId, cancellationToken);

    public void Insert(LearnerAnswer answer)
    {
        context.Answers.Add(answer);
    }
}

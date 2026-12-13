using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Sessions.Infrastructure.Katas;

internal sealed class QuizSessionRepository(SessionsDbContext context) : IQuizSessionRepository
{
    public async Task<QuizSession?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.Sessions.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<QuizSession>> GetExpiredExamsAsync(
        DateTime nowUtc,
        int max,
        CancellationToken cancellationToken = default) =>
        await context.Sessions
            .Where(s => s.Mode == SessionMode.Exam && s.CompletedOnUtc == null && s.EndsAtUtc < nowUtc)
            .OrderBy(s => s.EndsAtUtc)
            .Take(max)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<QuizSession>> GetCompletedGradeExamsAsync(
        Guid learnerId,
        CancellationToken cancellationToken = default) =>
        await context.Sessions
            .Where(s => s.LearnerId == learnerId && s.Grade != null && s.CompletedOnUtc != null)
            .ToListAsync(cancellationToken);

    public void Insert(QuizSession session)
    {
        context.Sessions.Add(session);
    }
}

using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Domain.Katas;

namespace DotDojo.Modules.Sessions.Application.Exams.CloseExpiredExams;

internal sealed class CloseExpiredExamsCommandHandler(
    IQuizSessionRepository sessionRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CloseExpiredExamsCommand, int>
{
    // A bounded batch per run: the next run takes the rest.
    internal const int BatchSize = 50;

    public async Task<Result<int>> Handle(CloseExpiredExamsCommand request, CancellationToken cancellationToken)
    {
        DateTime now = dateTimeProvider.UtcNow;
        IReadOnlyList<QuizSession> expired = await sessionRepository.GetExpiredExamsAsync(now, BatchSize, cancellationToken);

        int closed = expired.Count(exam => exam.Finish(now).IsSuccess);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // A learner finished one of them at the same moment; the next run closes whatever is left.
            return 0;
        }

        return closed;
    }
}

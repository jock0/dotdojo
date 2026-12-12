using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Domain.Katas;

namespace DotDojo.Modules.Sessions.Application.Exams.FinishExam;

internal sealed class FinishExamCommandHandler(
    IQuizSessionRepository sessionRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<FinishExamCommand>
{
    public async Task<Result> Handle(FinishExamCommand request, CancellationToken cancellationToken)
    {
        QuizSession? exam = await sessionRepository.GetAsync(request.SessionId, cancellationToken);
        if (exam is null)
        {
            return Result.Failure(KataErrors.NotFound(request.SessionId));
        }

        // Finishing twice is not a failure for the learner: the timer and the button may both ask for it.
        if (exam.IsCompleted)
        {
            return Result.Success();
        }

        Result finished = exam.Finish(dateTimeProvider.UtcNow);
        if (finished.IsFailure)
        {
            return finished;
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // The closing job finished it first: the exam is completed either way.
            return Result.Success();
        }

        return Result.Success();
    }
}

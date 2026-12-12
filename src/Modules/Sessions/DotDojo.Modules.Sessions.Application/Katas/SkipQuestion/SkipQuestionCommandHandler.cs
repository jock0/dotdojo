using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Domain.Katas;

namespace DotDojo.Modules.Sessions.Application.Katas.SkipQuestion;

internal sealed class SkipQuestionCommandHandler(IQuizSessionRepository sessionRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<SkipQuestionCommand>
{
    public async Task<Result> Handle(SkipQuestionCommand request, CancellationToken cancellationToken)
    {
        QuizSession? session = await sessionRepository.GetAsync(request.SessionId, cancellationToken);
        if (session is null)
        {
            return Result.Failure(KataErrors.NotFound(request.SessionId));
        }

        Result skipped = session.Skip(request.QuestionId);
        if (skipped.IsFailure)
        {
            return skipped;
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // An answer or another skip changed the kata first: the screen reloads it.
            return Result.Failure(KataErrors.ConcurrentAnswer);
        }

        return Result.Success();
    }
}

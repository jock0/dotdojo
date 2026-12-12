using System.Security.Cryptography;
using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Katas.StartReviewKata;

internal sealed class StartReviewKataCommandHandler(
    IQuizSessionRepository sessionRepository,
    ISessionQuestionRepository questionRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<StartReviewKataCommand, Guid>
{
    public async Task<Result<Guid>> Handle(StartReviewKataCommand request, CancellationToken cancellationToken)
    {
        QuizSession? source = await sessionRepository.GetAsync(request.SessionId, cancellationToken);
        if (source is null)
        {
            return Result.Failure<Guid>(KataErrors.NotFound(request.SessionId));
        }

        if (!source.IsCompleted)
        {
            return Result.Failure<Guid>(KataErrors.NotCompleted(request.SessionId));
        }

        IReadOnlyList<SessionQuestion> wrong = await questionRepository.GetManyAsync(
            source.WrongQuestionIds,
            cancellationToken);

        string[] drawn = [.. wrong.Where(q => q.IsActive).Select(q => q.Id)];
        if (drawn.Length == 0)
        {
            return Result.Failure<Guid>(KataErrors.NothingToReview(request.SessionId));
        }

        // Shuffled like any kata, so that the review is not learnt by its order.
        RandomNumberGenerator.Shuffle(drawn.AsSpan());

        Result<QuizSession> review = QuizSession.StartKata(
            source.ThemeCode,
            drawn,
            dateTimeProvider.UtcNow,
            source.LearnerId,
            source.Level);

        if (review.IsFailure)
        {
            return Result.Failure<Guid>(review.Error);
        }

        sessionRepository.Insert(review.Value);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return review.Value.Id;
    }
}

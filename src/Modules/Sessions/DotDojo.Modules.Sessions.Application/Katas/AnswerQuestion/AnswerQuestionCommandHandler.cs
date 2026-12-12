using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Application.Katas.GetKata;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Katas.AnswerQuestion;

internal sealed class AnswerQuestionCommandHandler(
    IQuizSessionRepository sessionRepository,
    ISessionQuestionRepository questionRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<AnswerQuestionCommand, AnswerResponse>
{
    public async Task<Result<AnswerResponse>> Handle(AnswerQuestionCommand request, CancellationToken cancellationToken)
    {
        QuizSession? session = await sessionRepository.GetAsync(request.SessionId, cancellationToken);
        if (session is null)
        {
            return Result.Failure<AnswerResponse>(KataErrors.NotFound(request.SessionId));
        }

        SessionQuestion? question = await questionRepository.GetAsync(request.QuestionId, cancellationToken);
        if (question is null)
        {
            return Result.Failure<AnswerResponse>(KataErrors.QuestionNotInSession(request.QuestionId));
        }

        Result<SessionAnswer> answer = session.Answer(question, request.SelectedKeys, dateTimeProvider.UtcNow);
        if (answer.IsFailure)
        {
            return Result.Failure<AnswerResponse>(answer.Error);
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Two answers to the same kata at once (a double click): only the first one is kept.
            return Result.Failure<AnswerResponse>(KataErrors.ConcurrentAnswer);
        }

        return new AnswerResponse(
            answer.Value.IsCorrect,
            question.CorrectKeys,
            new TextResponse(question.Explanation.En, question.Explanation.Fr),
            session.IsCompleted,
            session.CorrectCount,
            session.QuestionIds.Count);
    }
}

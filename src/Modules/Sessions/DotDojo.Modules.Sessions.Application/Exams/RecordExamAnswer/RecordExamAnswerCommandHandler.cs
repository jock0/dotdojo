using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Exams.RecordExamAnswer;

internal sealed class RecordExamAnswerCommandHandler(
    IQuizSessionRepository sessionRepository,
    ISessionQuestionRepository questionRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RecordExamAnswerCommand>
{
    public async Task<Result> Handle(RecordExamAnswerCommand request, CancellationToken cancellationToken)
    {
        QuizSession? exam = await sessionRepository.GetAsync(request.SessionId, cancellationToken);
        if (exam is null)
        {
            return Result.Failure(KataErrors.NotFound(request.SessionId));
        }

        SessionQuestion? question = await questionRepository.GetAsync(request.QuestionId, cancellationToken);
        if (question is null)
        {
            return Result.Failure(KataErrors.QuestionNotInSession(request.QuestionId));
        }

        Result recorded = exam.RecordExamAnswer(question, request.SelectedKeys, dateTimeProvider.UtcNow);
        if (recorded.IsFailure)
        {
            return recorded;
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Two answers saved at once (quick clicks): the screen saves the latest one again.
            return Result.Failure(KataErrors.ConcurrentAnswer);
        }

        return Result.Success();
    }
}

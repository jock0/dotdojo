using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Progression.Application.Abstractions.Data;
using DotDojo.Modules.Progression.Domain.Answers;

namespace DotDojo.Modules.Progression.Application.Answers.RecordAnswer;

internal sealed class RecordAnswerCommandHandler(ILearnerAnswerRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<RecordAnswerCommand>
{
    public async Task<Result> Handle(RecordAnswerCommand request, CancellationToken cancellationToken)
    {
        if (await repository.ExistsAsync(request.SessionId, request.QuestionId, cancellationToken))
        {
            return Result.Success();
        }

        repository.Insert(LearnerAnswer.Record(
            request.LearnerId,
            request.SessionId,
            request.QuestionId,
            request.ThemeCode,
            request.IsCorrect,
            request.AnsweredOnUtc));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

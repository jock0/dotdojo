using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Progression.Application.Abstractions.Data;
using DotDojo.Modules.Progression.Domain.Questions;

namespace DotDojo.Modules.Progression.Application.Questions.UpsertQuestion;

internal sealed class UpsertQuestionCommandHandler(IProgressionQuestionRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<UpsertQuestionCommand>
{
    public async Task<Result> Handle(UpsertQuestionCommand request, CancellationToken cancellationToken)
    {
        ProgressionQuestion? question = await repository.GetAsync(request.QuestionId, cancellationToken);

        if (question is null)
        {
            repository.Insert(ProgressionQuestion.Create(
                request.QuestionId,
                request.Version,
                request.ThemeCode,
                request.Level));
        }
        else if (!question.Update(request.Version, request.ThemeCode, request.Level))
        {
            return Result.Success();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

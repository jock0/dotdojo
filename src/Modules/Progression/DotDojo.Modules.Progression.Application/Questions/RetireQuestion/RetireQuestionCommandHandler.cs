using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Progression.Application.Abstractions.Data;
using DotDojo.Modules.Progression.Domain.Questions;

namespace DotDojo.Modules.Progression.Application.Questions.RetireQuestion;

internal sealed class RetireQuestionCommandHandler(IProgressionQuestionRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<RetireQuestionCommand>
{
    public async Task<Result> Handle(RetireQuestionCommand request, CancellationToken cancellationToken)
    {
        ProgressionQuestion? question = await repository.GetAsync(request.QuestionId, cancellationToken);

        if (question is not null && question.Retire(request.Version))
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}

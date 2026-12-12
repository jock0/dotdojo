using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Questions.RetireQuestion;

internal sealed class RetireQuestionCommandHandler(ISessionQuestionRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<RetireQuestionCommand>
{
    public async Task<Result> Handle(RetireQuestionCommand request, CancellationToken cancellationToken)
    {
        SessionQuestion? question = await repository.GetAsync(request.QuestionId, cancellationToken);

        if (question is not null && question.Retire(request.Version))
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}

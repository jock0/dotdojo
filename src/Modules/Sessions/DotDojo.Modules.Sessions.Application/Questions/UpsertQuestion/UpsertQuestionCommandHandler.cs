using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Questions.UpsertQuestion;

internal sealed class UpsertQuestionCommandHandler(ISessionQuestionRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<UpsertQuestionCommand>
{
    public async Task<Result> Handle(UpsertQuestionCommand request, CancellationToken cancellationToken)
    {
        SessionQuestion? question = await repository.GetAsync(request.Content.Id, cancellationToken);

        if (question is null)
        {
            repository.Insert(SessionQuestion.Create(request.Content));
        }
        else if (!question.Update(request.Content))
        {
            return Result.Success();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

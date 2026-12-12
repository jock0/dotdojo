using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Progression.Application.Abstractions.Data;
using DotDojo.Modules.Progression.Domain.Katas;

namespace DotDojo.Modules.Progression.Application.Katas.RecordCompletedKata;

internal sealed class RecordCompletedKataCommandHandler(ICompletedKataRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<RecordCompletedKataCommand>
{
    public async Task<Result> Handle(RecordCompletedKataCommand request, CancellationToken cancellationToken)
    {
        if (await repository.ExistsAsync(request.SessionId, cancellationToken))
        {
            return Result.Success();
        }

        repository.Insert(CompletedKata.Record(
            request.SessionId,
            request.LearnerId,
            request.Mode,
            request.Correct,
            request.Total,
            request.Duration,
            request.CompletedOnUtc));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

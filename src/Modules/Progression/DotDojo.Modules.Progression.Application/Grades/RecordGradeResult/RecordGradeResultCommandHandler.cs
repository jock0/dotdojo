using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Progression.Application.Abstractions.Data;
using DotDojo.Modules.Progression.Domain.Grades;

namespace DotDojo.Modules.Progression.Application.Grades.RecordGradeResult;

internal sealed class RecordGradeResultCommandHandler(IGradeResultRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<RecordGradeResultCommand>
{
    public async Task<Result> Handle(RecordGradeResultCommand request, CancellationToken cancellationToken)
    {
        if (await repository.ExistsAsync(request.SessionId, cancellationToken))
        {
            return Result.Success();
        }

        repository.Insert(GradeResult.Record(
            request.SessionId,
            request.LearnerId,
            request.Grade,
            request.Passed,
            request.Correct,
            request.Total,
            request.CompletedOnUtc));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

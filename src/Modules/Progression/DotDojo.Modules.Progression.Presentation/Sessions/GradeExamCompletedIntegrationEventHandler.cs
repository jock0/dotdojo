using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Exceptions;
using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;
using DotDojo.Modules.Progression.Application.Grades.RecordGradeResult;
using DotDojo.Modules.Sessions.IntegrationEvents;
using MediatR;

namespace DotDojo.Modules.Progression.Presentation.Sessions;

internal sealed class GradeExamCompletedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<GradeExamCompletedIntegrationEvent>
{
    public override async Task Handle(
        GradeExamCompletedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new RecordGradeResultCommand(
                integrationEvent.SessionId,
                integrationEvent.LearnerId,
                Enum.Parse<Grade>(integrationEvent.Grade),
                integrationEvent.Passed,
                integrationEvent.Correct,
                integrationEvent.Total,
                integrationEvent.CompletedOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new DotDojoException(nameof(RecordGradeResultCommand), result.Error);
        }
    }
}

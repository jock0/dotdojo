using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Exceptions;
using DotDojo.Common.Domain;
using DotDojo.Modules.Progression.Application.Answers.RecordAnswer;
using DotDojo.Modules.Sessions.IntegrationEvents;
using MediatR;

namespace DotDojo.Modules.Progression.Presentation.Sessions;

internal sealed class QuestionAnsweredIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<QuestionAnsweredIntegrationEvent>
{
    public override async Task Handle(
        QuestionAnsweredIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        // A kata played without a learner id keeps no progression (ADR 0007).
        if (integrationEvent.LearnerId is not { } learnerId)
        {
            return;
        }

        Result result = await sender.Send(
            new RecordAnswerCommand(
                learnerId,
                integrationEvent.SessionId,
                integrationEvent.QuestionId,
                integrationEvent.ThemeCode,
                integrationEvent.IsCorrect,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new DotDojoException(nameof(RecordAnswerCommand), result.Error);
        }
    }
}

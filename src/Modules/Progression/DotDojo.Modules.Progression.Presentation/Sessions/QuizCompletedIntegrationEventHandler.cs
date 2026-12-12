using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Exceptions;
using DotDojo.Common.Domain;
using DotDojo.Modules.Progression.Application.Katas.RecordCompletedKata;
using DotDojo.Modules.Sessions.IntegrationEvents;
using MediatR;

namespace DotDojo.Modules.Progression.Presentation.Sessions;

internal sealed class QuizCompletedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<QuizCompletedIntegrationEvent>
{
    public override async Task Handle(
        QuizCompletedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        // A kata played without a learner id keeps no progression (ADR 0007).
        if (integrationEvent.LearnerId is not { } learnerId)
        {
            return;
        }

        Result result = await sender.Send(
            new RecordCompletedKataCommand(
                integrationEvent.SessionId,
                learnerId,
                integrationEvent.Mode,
                integrationEvent.Scores.Sum(s => s.Correct),
                integrationEvent.Scores.Sum(s => s.Total),
                integrationEvent.Duration,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new DotDojoException(nameof(RecordCompletedKataCommand), result.Error);
        }
    }
}

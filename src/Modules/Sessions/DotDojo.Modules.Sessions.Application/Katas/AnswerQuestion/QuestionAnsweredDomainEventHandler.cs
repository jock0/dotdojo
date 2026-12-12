using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Messaging;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.IntegrationEvents;

namespace DotDojo.Modules.Sessions.Application.Katas.AnswerQuestion;

internal sealed class QuestionAnsweredDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<QuestionAnsweredDomainEvent>
{
    public override async Task Handle(
        QuestionAnsweredDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        await eventBus.PublishAsync(
            new QuestionAnsweredIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.SessionId,
                domainEvent.LearnerId,
                domainEvent.QuestionId,
                domainEvent.ThemeCode,
                domainEvent.IsCorrect),
            cancellationToken);
    }
}

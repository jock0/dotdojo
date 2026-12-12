using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Messaging;
using DotDojo.Modules.Questions.Domain.Questions;
using DotDojo.Modules.Questions.IntegrationEvents;

namespace DotDojo.Modules.Questions.Application.Questions.PublishQuestion;

internal sealed class QuestionRetiredDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<QuestionRetiredDomainEvent>
{
    public override async Task Handle(
        QuestionRetiredDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        await eventBus.PublishAsync(
            new QuestionRetiredIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.QuestionId,
                domainEvent.Version),
            cancellationToken);
    }
}

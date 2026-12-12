using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Exceptions;
using DotDojo.Common.Application.Messaging;
using DotDojo.Modules.Questions.Domain.Questions;
using DotDojo.Modules.Questions.IntegrationEvents;

namespace DotDojo.Modules.Questions.Application.Questions.PublishQuestion;

internal sealed class QuestionPublishedDomainEventHandler(IQuestionRepository questionRepository, IEventBus eventBus)
    : DomainEventHandler<QuestionPublishedDomainEvent>
{
    public override async Task Handle(
        QuestionPublishedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        Question question = await questionRepository.GetAsync(domainEvent.QuestionId, cancellationToken)
            ?? throw new DotDojoException(
                nameof(QuestionPublishedDomainEventHandler),
                QuestionErrors.NotFound(domainEvent.QuestionId));

        // The domain event id becomes the message id: a replay of the outbox stays idempotent downstream.
        await eventBus.PublishAsync(
            new QuestionPublishedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                question.Id,
                question.Version,
                question.ThemeCode,
                question.Level.ToString(),
                question.Type.ToString(),
                ToModel(question.Statement),
                [.. question.Options.Select(o => new QuestionOptionModel(o.Key, ToModel(o.Text)))],
                question.CorrectKeys,
                ToModel(question.Explanation)),
            cancellationToken);
    }

    private static LocalizedTextModel ToModel(LocalizedText text) => new(text.En, text.Fr);
}

using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Exceptions;
using DotDojo.Common.Application.Messaging;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.IntegrationEvents;

namespace DotDojo.Modules.Sessions.Application.Katas.AnswerQuestion;

internal sealed class QuizCompletedDomainEventHandler(IQuizSessionRepository sessionRepository, IEventBus eventBus)
    : DomainEventHandler<QuizCompletedDomainEvent>
{
    public override async Task Handle(
        QuizCompletedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        QuizSession session = await sessionRepository.GetAsync(domainEvent.SessionId, cancellationToken)
            ?? throw new DotDojoException(
                nameof(QuizCompletedDomainEventHandler),
                KataErrors.NotFound(domainEvent.SessionId));

        // A session holds one theme; every question counts, so an exam question left unanswered is a miss.
        ThemeScoreModel[] scores = [new ThemeScoreModel(session.ThemeCode, session.CorrectCount, session.QuestionIds.Count)];

        await eventBus.PublishAsync(
            new QuizCompletedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                session.Id,
                session.LearnerId,
                session.Mode.ToString(),
                scores,
                session.CompletedOnUtc!.Value - session.StartedOnUtc),
            cancellationToken);
    }
}

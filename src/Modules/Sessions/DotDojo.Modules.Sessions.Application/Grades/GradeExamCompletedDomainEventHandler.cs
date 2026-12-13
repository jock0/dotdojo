using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Exceptions;
using DotDojo.Common.Application.Messaging;
using DotDojo.Modules.Sessions.Domain.Grades;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.IntegrationEvents;

namespace DotDojo.Modules.Sessions.Application.Grades;

internal sealed class GradeExamCompletedDomainEventHandler(IQuizSessionRepository sessionRepository, IEventBus eventBus)
    : DomainEventHandler<GradeExamCompletedDomainEvent>
{
    public override async Task Handle(
        GradeExamCompletedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        QuizSession exam = await sessionRepository.GetAsync(domainEvent.SessionId, cancellationToken)
            ?? throw new DotDojoException(
                nameof(GradeExamCompletedDomainEventHandler),
                KataErrors.NotFound(domainEvent.SessionId));

        await eventBus.PublishAsync(
            new GradeExamCompletedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                exam.Id,
                exam.LearnerId!.Value,
                exam.Grade!.Value.ToString(),
                exam.Passed!.Value,
                exam.CorrectCount,
                exam.QuestionIds.Count,
                exam.CompletedOnUtc!.Value),
            cancellationToken);
    }
}

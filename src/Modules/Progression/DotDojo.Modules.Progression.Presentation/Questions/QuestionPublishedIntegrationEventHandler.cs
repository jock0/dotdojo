using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Exceptions;
using DotDojo.Common.Domain;
using DotDojo.Modules.Progression.Application.Questions.UpsertQuestion;
using DotDojo.Modules.Questions.IntegrationEvents;
using MediatR;

namespace DotDojo.Modules.Progression.Presentation.Questions;

/// <summary>Keeps the theme and the points of each question, for the belts (ADR 0010).</summary>
internal sealed class QuestionPublishedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<QuestionPublishedIntegrationEvent>
{
    public override async Task Handle(
        QuestionPublishedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new UpsertQuestionCommand(
                integrationEvent.QuestionId,
                integrationEvent.Version,
                integrationEvent.ThemeCode,
                integrationEvent.Level),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new DotDojoException(nameof(UpsertQuestionCommand), result.Error);
        }
    }
}

using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Exceptions;
using DotDojo.Common.Domain;
using DotDojo.Modules.Progression.Application.Questions.RetireQuestion;
using DotDojo.Modules.Questions.IntegrationEvents;
using MediatR;

namespace DotDojo.Modules.Progression.Presentation.Questions;

internal sealed class QuestionRetiredIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<QuestionRetiredIntegrationEvent>
{
    public override async Task Handle(
        QuestionRetiredIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new RetireQuestionCommand(integrationEvent.QuestionId, integrationEvent.Version),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new DotDojoException(nameof(RetireQuestionCommand), result.Error);
        }
    }
}

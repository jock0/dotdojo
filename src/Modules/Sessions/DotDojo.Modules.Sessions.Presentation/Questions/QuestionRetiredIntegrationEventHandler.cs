using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Exceptions;
using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.IntegrationEvents;
using DotDojo.Modules.Sessions.Application.Questions.RetireQuestion;
using MediatR;

namespace DotDojo.Modules.Sessions.Presentation.Questions;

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

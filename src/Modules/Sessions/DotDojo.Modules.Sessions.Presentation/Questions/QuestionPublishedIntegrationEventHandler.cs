using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Exceptions;
using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.IntegrationEvents;
using DotDojo.Modules.Sessions.Application.Questions.UpsertQuestion;
using DotDojo.Modules.Sessions.Domain.Questions;
using MediatR;

namespace DotDojo.Modules.Sessions.Presentation.Questions;

/// <summary>Keeps the local copy of the bank up to date (ADR 0002).</summary>
internal sealed class QuestionPublishedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<QuestionPublishedIntegrationEvent>
{
    // Value of the contract's Type field for a question with several correct answers.
    private const string MultipleAnswers = "MultipleAnswers";

    public override async Task Handle(
        QuestionPublishedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        var content = new SessionQuestionContent(
            integrationEvent.QuestionId,
            integrationEvent.Version,
            integrationEvent.ThemeCode,
            integrationEvent.Level,
            integrationEvent.Type == MultipleAnswers,
            ToText(integrationEvent.Statement),
            [.. integrationEvent.Options.Select(o => new SessionOption(o.Key, ToText(o.Text)))],
            integrationEvent.CorrectKeys,
            ToText(integrationEvent.Explanation));

        Result result = await sender.Send(new UpsertQuestionCommand(content), cancellationToken);

        if (result.IsFailure)
        {
            throw new DotDojoException(nameof(UpsertQuestionCommand), result.Error);
        }
    }

    private static Text ToText(LocalizedTextModel text) => new(text.En, text.Fr);
}

using DotDojo.Common.Application.EventBus;

namespace DotDojo.Modules.Sessions.IntegrationEvents;

/// <summary>Publié à chaque réponse corrigée ; Progression l'ajoute au journal de l'apprenant.</summary>
public sealed record QuestionAnsweredIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    Guid SessionId,
    Guid? LearnerId,
    string QuestionId,
    string ThemeCode,
    bool IsCorrect)
    : IntegrationEvent(Id, OccurredOnUtc);

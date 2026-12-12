using DotDojo.Common.Application.EventBus;

namespace DotDojo.Modules.Questions.IntegrationEvents;

/// <summary>Publié quand une question quitte la banque ; Sessions ne la propose plus dans les nouveaux katas.</summary>
public sealed record QuestionRetiredIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string QuestionId,
    int Version)
    : IntegrationEvent(Id, OccurredOnUtc);

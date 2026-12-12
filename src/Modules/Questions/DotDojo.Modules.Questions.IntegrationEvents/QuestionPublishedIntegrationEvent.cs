using DotDojo.Common.Application.EventBus;

namespace DotDojo.Modules.Questions.IntegrationEvents;

/// <summary>Publié quand une question entre dans la banque ou change ; Sessions met à jour sa copie locale.</summary>
public sealed record QuestionPublishedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string QuestionId,
    int Version,
    string ThemeCode,
    string Level,
    string Type,
    LocalizedTextModel Statement,
    IReadOnlyList<QuestionOptionModel> Options,
    IReadOnlyList<string> CorrectKeys,
    LocalizedTextModel Explanation)
    : IntegrationEvent(Id, OccurredOnUtc);

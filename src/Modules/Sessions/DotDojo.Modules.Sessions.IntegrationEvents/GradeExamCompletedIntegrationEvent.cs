using DotDojo.Common.Application.EventBus;

namespace DotDojo.Modules.Sessions.IntegrationEvents;

/// <summary>
/// Publié à la fin d'un examen de grade (ADR 0011) ; Progression retient les grades réussis (la ceinture) et les échecs
/// (le repassage après 24 heures). <paramref name="Grade"/> vaut Yellow, Green, Blue, Brown ou Black.
/// </summary>
public sealed record GradeExamCompletedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    Guid SessionId,
    Guid LearnerId,
    string Grade,
    bool Passed,
    int Correct,
    int Total,
    DateTime CompletedOnUtc)
    : IntegrationEvent(Id, OccurredOnUtc);

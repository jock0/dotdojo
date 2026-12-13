using DotDojo.Common.Domain;

namespace DotDojo.Modules.Sessions.Domain.Grades;

/// <summary>Levé à la fin d'un examen de grade ; devient l'événement d'intégration <c>GradeExamCompleted</c>.</summary>
public sealed class GradeExamCompletedDomainEvent(Guid sessionId) : DomainEvent
{
    /// <summary>L'examen terminé.</summary>
    public Guid SessionId { get; init; } = sessionId;
}

using DotDojo.Common.Domain;

namespace DotDojo.Modules.Sessions.Domain.Katas;

/// <summary>
/// Levé quand la dernière question d'un kata est répondue ; devient l'événement d'intégration <c>QuizCompleted</c>.
/// </summary>
public sealed class QuizCompletedDomainEvent(Guid sessionId) : DomainEvent
{
    /// <summary>La session terminée.</summary>
    public Guid SessionId { get; init; } = sessionId;
}

using DotDojo.Common.Domain;

namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>
/// Levé quand une question quitte la banque ; devient l'événement d'intégration <c>QuestionRetired</c>.
/// </summary>
public sealed class QuestionRetiredDomainEvent(string questionId, int version) : DomainEvent
{
    /// <summary>La question retirée.</summary>
    public string QuestionId { get; init; } = questionId;

    /// <summary>La version au moment du retrait.</summary>
    public int Version { get; init; } = version;
}

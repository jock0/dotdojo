using DotDojo.Common.Domain;

namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>
/// Levé quand une question entre dans la banque ou change de version ; devient l'événement d'intégration
/// <c>QuestionPublished</c>.
/// </summary>
public sealed class QuestionPublishedDomainEvent(string questionId, int version) : DomainEvent
{
    /// <summary>La question publiée.</summary>
    public string QuestionId { get; init; } = questionId;

    /// <summary>La version publiée ; les copies plus récentes l'ignorent.</summary>
    public int Version { get; init; } = version;
}

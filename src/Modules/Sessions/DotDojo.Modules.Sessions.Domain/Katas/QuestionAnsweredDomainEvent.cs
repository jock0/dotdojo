using DotDojo.Common.Domain;

namespace DotDojo.Modules.Sessions.Domain.Katas;

/// <summary>Levé à chaque réponse corrigée ; devient l'événement d'intégration <c>QuestionAnswered</c>.</summary>
public sealed class QuestionAnsweredDomainEvent(
    Guid sessionId,
    Guid? learnerId,
    string questionId,
    string themeCode,
    bool isCorrect)
    : DomainEvent
{
    /// <summary>La session où la réponse a été donnée.</summary>
    public Guid SessionId { get; init; } = sessionId;

    /// <summary>L'identifiant anonyme de l'apprenant, ou nul sans progression.</summary>
    public Guid? LearnerId { get; init; } = learnerId;

    /// <summary>La question répondue.</summary>
    public string QuestionId { get; init; } = questionId;

    /// <summary>Le thème de la question.</summary>
    public string ThemeCode { get; init; } = themeCode;

    /// <summary>Vrai si la réponse était juste.</summary>
    public bool IsCorrect { get; init; } = isCorrect;
}

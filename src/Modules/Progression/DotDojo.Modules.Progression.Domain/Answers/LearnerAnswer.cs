using DotDojo.Common.Domain;

namespace DotDojo.Modules.Progression.Domain.Answers;

/// <summary>
/// Une réponse d'un apprenant, telle que Sessions l'a transmise ; scores et préparation se calculent à la lecture de ce
/// journal (ADR 0006).
/// </summary>
public sealed class LearnerAnswer : Entity
{
    private LearnerAnswer()
    {
    }

    /// <summary>L'identifiant de la ligne du journal.</summary>
    public Guid Id { get; private set; }

    /// <summary>L'identifiant anonyme du navigateur de l'apprenant (ADR 0007).</summary>
    public Guid LearnerId { get; private set; }

    /// <summary>Le kata ou l'examen où la réponse a été donnée.</summary>
    public Guid SessionId { get; private set; }

    /// <summary>La question répondue.</summary>
    public string QuestionId { get; private set; } = string.Empty;

    /// <summary>Le thème de la question, pour le bilan par thème.</summary>
    public string ThemeCode { get; private set; } = string.Empty;

    /// <summary>Vrai si la réponse était juste.</summary>
    public bool IsCorrect { get; private set; }

    /// <summary>L'heure UTC de la réponse : elle ordonne les 20 dernières réponses d'un thème.</summary>
    public DateTime AnsweredOnUtc { get; private set; }

    /// <summary>Une réponse telle que Sessions l'a transmise.</summary>
    public static LearnerAnswer Record(
        Guid learnerId,
        Guid sessionId,
        string questionId,
        string themeCode,
        bool isCorrect,
        DateTime answeredOnUtc) =>
        new()
        {
            Id = Guid.NewGuid(),
            LearnerId = learnerId,
            SessionId = sessionId,
            QuestionId = questionId,
            ThemeCode = themeCode,
            IsCorrect = isCorrect,
            AnsweredOnUtc = answeredOnUtc
        };
}

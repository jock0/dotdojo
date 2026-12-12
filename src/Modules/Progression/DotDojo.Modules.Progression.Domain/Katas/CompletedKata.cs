using DotDojo.Common.Domain;

namespace DotDojo.Modules.Progression.Domain.Katas;

/// <summary>Un kata terminé par un apprenant, tel que Sessions l'a transmis.</summary>
public sealed class CompletedKata : Entity
{
    private CompletedKata()
    {
    }

    /// <summary>Le kata ou l'examen terminé.</summary>
    public Guid SessionId { get; private set; }

    /// <summary>L'identifiant anonyme du navigateur de l'apprenant (ADR 0007).</summary>
    public Guid LearnerId { get; private set; }

    /// <summary>Kata ou examen.</summary>
    public string Mode { get; private set; } = string.Empty;

    /// <summary>Le nombre de bonnes réponses.</summary>
    public int Correct { get; private set; }

    /// <summary>Le nombre de questions, une question sans réponse comprise.</summary>
    public int Total { get; private set; }

    /// <summary>Le temps passé, du début à la fin.</summary>
    public TimeSpan Duration { get; private set; }

    /// <summary>L'heure UTC de la fin.</summary>
    public DateTime CompletedOnUtc { get; private set; }

    /// <summary>Un kata terminé tel que Sessions l'a transmis.</summary>
    public static CompletedKata Record(
        Guid sessionId,
        Guid learnerId,
        string mode,
        int correct,
        int total,
        TimeSpan duration,
        DateTime completedOnUtc) =>
        new()
        {
            SessionId = sessionId,
            LearnerId = learnerId,
            Mode = mode,
            Correct = correct,
            Total = total,
            Duration = duration,
            CompletedOnUtc = completedOnUtc
        };
}

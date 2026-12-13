using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;

namespace DotDojo.Modules.Progression.Domain.Grades;

/// <summary>Un examen de grade terminé, tel que Sessions l'a transmis : réussi, il donne la ceinture (ADR 0011).</summary>
public sealed class GradeResult : Entity
{
    private GradeResult()
    {
    }

    /// <summary>L'examen.</summary>
    public Guid SessionId { get; private set; }

    /// <summary>L'identifiant anonyme de l'apprenant (ADR 0007).</summary>
    public Guid LearnerId { get; private set; }

    /// <summary>La ceinture visée.</summary>
    public Grade Grade { get; private set; }

    /// <summary>Vrai si l'examen est réussi.</summary>
    public bool Passed { get; private set; }

    /// <summary>Les bonnes réponses.</summary>
    public int Correct { get; private set; }

    /// <summary>Les questions de l'examen, sans réponse comprises.</summary>
    public int Total { get; private set; }

    /// <summary>L'heure UTC de la fin : un échec se repasse 24 heures après.</summary>
    public DateTime CompletedOnUtc { get; private set; }

    /// <summary>Un examen de grade tel que Sessions l'a transmis.</summary>
    public static GradeResult Record(
        Guid sessionId,
        Guid learnerId,
        Grade grade,
        bool passed,
        int correct,
        int total,
        DateTime completedOnUtc) =>
        new()
        {
            SessionId = sessionId,
            LearnerId = learnerId,
            Grade = grade,
            Passed = passed,
            Correct = correct,
            Total = total,
            CompletedOnUtc = completedOnUtc
        };
}

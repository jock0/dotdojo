namespace DotDojo.Modules.Progression.Domain.Grades;

/// <summary>Les examens de grade terminés.</summary>
public interface IGradeResultRepository
{
    /// <summary>Vrai si cet examen est déjà connu : un message rejoué ne le compte pas deux fois.</summary>
    Task<bool> ExistsAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Ajoute un examen terminé.</summary>
    void Insert(GradeResult result);
}

namespace DotDojo.Modules.Progression.Domain.Questions;

/// <summary>La copie locale de la banque de questions.</summary>
public interface IProgressionQuestionRepository
{
    /// <summary>La question, ou null si la banque ne l'a pas encore transmise.</summary>
    Task<ProgressionQuestion?> GetAsync(string questionId, CancellationToken cancellationToken = default);

    /// <summary>Ajoute une question reçue pour la première fois.</summary>
    void Insert(ProgressionQuestion question);
}

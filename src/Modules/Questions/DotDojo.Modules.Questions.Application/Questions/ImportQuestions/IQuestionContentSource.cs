using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Domain.Questions;

namespace DotDojo.Modules.Questions.Application.Questions.ImportQuestions;

/// <summary>Lit la banque de questions dans ses fichiers (<c>content/questions/*.json</c>).</summary>
public interface IQuestionContentSource
{
    /// <summary>Lit toutes les questions des fichiers du dossier, ou l'erreur qui empêche de les lire.</summary>
    Task<Result<IReadOnlyList<QuestionContent>>> ReadAsync(string folder, CancellationToken cancellationToken = default);
}

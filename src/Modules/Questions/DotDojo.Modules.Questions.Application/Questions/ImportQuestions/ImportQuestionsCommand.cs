using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Questions.Application.Questions.ImportQuestions;

/// <summary>
/// Charge les fichiers de questions d'un dossier dans la banque ; relancé, il ne crée aucun doublon et ne met à jour
/// que les questions dont la version augmente.
/// </summary>
public sealed record ImportQuestionsCommand(string Folder) : ICommand<ImportQuestionsReport>;

/// <summary>Le bilan d'un import : questions créées, mises à jour, inchangées, et thèmes créés.</summary>
public sealed record ImportQuestionsReport(int Created, int Updated, int Unchanged, int ThemesCreated);

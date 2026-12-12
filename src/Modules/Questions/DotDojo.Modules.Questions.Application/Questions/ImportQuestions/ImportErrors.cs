using DotDojo.Common.Domain;

namespace DotDojo.Modules.Questions.Application.Questions.ImportQuestions;

/// <summary>Les raisons pour lesquelles un import s'arrête avant d'écrire quoi que ce soit.</summary>
public static class ImportErrors
{
    /// <summary>Le dossier donné n'existe pas.</summary>
    public static Error FolderNotFound(string folder) => Error.NotFound(
        "Import.FolderNotFound",
        $"The folder '{folder}' does not exist");

    /// <summary>Le dossier ne contient aucun fichier de questions.</summary>
    public static Error NoQuestions(string folder) => Error.Problem(
        "Import.NoQuestions",
        $"The folder '{folder}' contains no question file");

    /// <summary>Un fichier n'est pas du JSON au format attendu.</summary>
    public static Error UnreadableFile(string file, string reason) => Error.Problem(
        "Import.UnreadableFile",
        $"The file '{file}' could not be read: {reason}");

    /// <summary>Le même identifiant apparaît deux fois dans les fichiers.</summary>
    public static Error DuplicateId(string id) => Error.Problem(
        "Import.DuplicateId",
        $"The identifier '{id}' appears more than once");
}

using DotDojo.Common.Domain;

namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>
/// Les règles de <c>docs/question-format.md</c> qu'une question peut enfreindre, une erreur par règle.
/// </summary>
public static class QuestionErrors
{
    /// <summary>La banque ne connaît pas cette question.</summary>
    public static Error NotFound(string id) => Error.NotFound(
        "Questions.NotFound",
        $"The question '{id}' was not found");

    /// <summary>L'identifiant n'a pas la forme theme-0001.</summary>
    public static Error InvalidId(string id, string themeCode) => Error.Problem(
        "Questions.InvalidId",
        $"The identifier '{id}' must follow the pattern '{themeCode}-<nnnn>'");

    /// <summary>La version est inférieure à 1.</summary>
    public static Error InvalidVersion(string id) => Error.Problem(
        "Questions.InvalidVersion",
        $"The question '{id}' must have a version of 1 or more");

    /// <summary>Un texte obligatoire manque en anglais.</summary>
    public static Error MissingText(string id, string field) => Error.Problem(
        "Questions.MissingText",
        $"The question '{id}' has no English text for '{field}'");

    /// <summary>Le nombre de réponses possibles sort de l'intervalle permis.</summary>
    public static Error InvalidOptionCount(string id) => Error.Problem(
        "Questions.InvalidOptionCount",
        $"The question '{id}' must have 2 to {QuestionRules.MaxOptions} options");

    /// <summary>Les lettres des réponses ne se suivent pas à partir de A.</summary>
    public static Error InvalidOptionKeys(string id) => Error.Problem(
        "Questions.InvalidOptionKeys",
        $"The options of question '{id}' must be keyed A, B, C… in order");

    /// <summary>Deux réponses possibles ont le même texte.</summary>
    public static Error DuplicateOptions(string id) => Error.Problem(
        "Questions.DuplicateOptions",
        $"The question '{id}' has two options with the same English text");

    /// <summary>Les bonnes réponses ne sont pas des lettres distinctes de la question.</summary>
    public static Error InvalidCorrectKeys(string id) => Error.Problem(
        "Questions.InvalidCorrectKeys",
        $"The correct answers of question '{id}' must be distinct keys of its options");

    /// <summary>Une question à réponse unique n'a pas exactement une bonne réponse.</summary>
    public static Error SingleNeedsOneCorrect(string id) => Error.Problem(
        "Questions.SingleNeedsOneCorrect",
        $"The single-answer question '{id}' must have exactly one correct answer");

    /// <summary>Toutes les réponses sont bonnes : la question n'apprend rien.</summary>
    public static Error AllOptionsCorrect(string id) => Error.Problem(
        "Questions.AllOptionsCorrect",
        $"The question '{id}' has no wrong answer");

    /// <summary>Une révision change l'identifiant ou le thème de la question.</summary>
    public static Error IdChanged(string id) => Error.Problem(
        "Questions.IdChanged",
        $"The question '{id}' cannot change its identifier or theme");

    /// <summary>Une révision n'augmente pas la version.</summary>
    public static Error VersionNotIncreased(string id, int current, int proposed) => Error.Conflict(
        "Questions.VersionNotIncreased",
        $"The question '{id}' is at version {current}; a revision needs a higher version than {proposed}");
}

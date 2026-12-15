using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Domain.Questions;

namespace DotDojo.Modules.Questions.Domain.Answers;

/// <summary>
/// La réponse choisie à une question, telle que le compteur la garde : ses lettres triées (<c>B</c>, ou <c>A,C</c>
/// quand plusieurs réponses sont attendues), et si elle est juste.
/// </summary>
/// <param name="Keys">Les lettres choisies, triées et séparées par une virgule.</param>
/// <param name="IsCorrect">Vrai si les lettres sont exactement celles des bonnes réponses.</param>
public sealed record AnsweredOption(string Keys, bool IsCorrect)
{
    /// <summary>Le séparateur des lettres d'une réponse multiple.</summary>
    public const char Separator = ',';

    /// <summary>
    /// Lit la réponse envoyée (<c>B</c>, <c>a, c</c>) : des lettres de la question, sans doublon, une seule si la
    /// question n'attend qu'une réponse.
    /// </summary>
    public static Result<AnsweredOption> Parse(Question question, string? option)
    {
        ArgumentNullException.ThrowIfNull(question);

        string[] keys = [.. (option ?? string.Empty)
            .Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(k => k.ToUpperInvariant())];

        HashSet<string> known = [.. question.Options.Select(o => o.Key)];
        bool valid = keys.Length > 0
            && keys.Distinct(StringComparer.Ordinal).Count() == keys.Length
            && keys.All(known.Contains)
            && (question.Type == QuestionType.MultipleAnswers || keys.Length == 1);

        if (!valid)
        {
            return Result.Failure<AnsweredOption>(AnswerErrors.InvalidOption(question.Id));
        }

        string[] sorted = [.. keys.Order(StringComparer.Ordinal)];
        bool isCorrect = sorted.SequenceEqual(question.CorrectKeys.Order(StringComparer.Ordinal), StringComparer.Ordinal);

        return new AnsweredOption(string.Join(Separator, sorted), isCorrect);
    }
}

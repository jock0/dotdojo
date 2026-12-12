using System.Text.RegularExpressions;
using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Domain.Themes;

namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>
/// Les règles de <c>docs/question-format.md</c> qu'une question doit respecter pour entrer dans la banque.
/// </summary>
public static partial class QuestionRules
{
    /// <summary>Le nombre minimal de réponses possibles.</summary>
    public const int MinOptions = 2;
    /// <summary>Le nombre maximal de réponses possibles (A à F).</summary>
    public const int MaxOptions = 6;

    private const string Keys = "ABCDEF";

    /// <summary>Renvoie toutes les règles enfreintes, pour qu'un auteur corrige sa question en une fois.</summary>
    public static IReadOnlyList<Error> Check(QuestionContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        List<Error> errors = [];
        string id = content.Id;

        Result theme = ThemeRules.Check(content.ThemeCode);
        if (theme.IsFailure)
        {
            errors.Add(theme.Error);
        }

        if (!IdPattern().IsMatch(id) || !id.StartsWith(content.ThemeCode + "-", StringComparison.Ordinal))
        {
            errors.Add(QuestionErrors.InvalidId(id, content.ThemeCode));
        }

        if (content.Version < 1)
        {
            errors.Add(QuestionErrors.InvalidVersion(id));
        }

        if (string.IsNullOrWhiteSpace(content.Statement.En))
        {
            errors.Add(QuestionErrors.MissingText(id, "statement"));
        }

        if (string.IsNullOrWhiteSpace(content.Explanation.En))
        {
            errors.Add(QuestionErrors.MissingText(id, "explanation"));
        }

        errors.AddRange(CheckOptions(content));

        return errors;
    }

    private static IEnumerable<Error> CheckOptions(QuestionContent content)
    {
        string id = content.Id;
        IReadOnlyList<QuestionOption> options = content.Options;

        if (options.Count is < MinOptions or > MaxOptions)
        {
            yield return QuestionErrors.InvalidOptionCount(id);
            yield break;
        }

        if (!options.Select(o => o.Key).SequenceEqual(Keys[..options.Count].Select(k => k.ToString())))
        {
            yield return QuestionErrors.InvalidOptionKeys(id);
        }

        if (options.Any(o => string.IsNullOrWhiteSpace(o.Text.En)))
        {
            yield return QuestionErrors.MissingText(id, "option");
        }

        if (options.Select(o => o.Text.En).Distinct(StringComparer.Ordinal).Count() != options.Count)
        {
            yield return QuestionErrors.DuplicateOptions(id);
        }

        IReadOnlyList<string> correct = content.CorrectKeys;
        bool keysKnown = correct.All(k => options.Any(o => o.Key == k));
        if (correct.Count == 0 || !keysKnown || correct.Distinct(StringComparer.Ordinal).Count() != correct.Count)
        {
            yield return QuestionErrors.InvalidCorrectKeys(id);
            yield break;
        }

        if (content.Type == QuestionType.SingleAnswer && correct.Count != 1)
        {
            yield return QuestionErrors.SingleNeedsOneCorrect(id);
        }

        if (correct.Count == options.Count)
        {
            yield return QuestionErrors.AllOptionsCorrect(id);
        }
    }

    [GeneratedRegex(@"^[a-z0-9.-]+-\d{4}$")]
    private static partial Regex IdPattern();
}

using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Modules.Questions.Domain.Questions;

namespace DotDojo.Modules.Questions.Infrastructure.Import;

/// <summary>
/// Turns the file representation into domain content. Only the shape is checked here (required fields,
/// known enum values); the content rules belong to <see cref="QuestionRules"/>.
/// </summary>
internal static class QuestionFileMapper
{
    internal static Result<QuestionContent> Map(QuestionFile file, string fileName)
    {
        string label = $"{fileName}: {file.Id ?? "(no id)"}";

        if (file.Id is null || file.Version is null || file.Theme is null || file.Statement is null ||
            file.Options is null || file.Correct is null || file.Explanation is null)
        {
            return Fail(label, "id, version, theme, statement, options, correct and explanation are required");
        }

        if (!TryParseLevel(file.Level, out QuestionLevel level))
        {
            return Fail(label, $"unknown level '{file.Level}'");
        }

        if (!TryParseType(file.Type, out QuestionType type))
        {
            return Fail(label, $"unknown type '{file.Type}'");
        }

        if (!TryParseStatus(file.Status, out QuestionStatus status))
        {
            return Fail(label, $"unknown status '{file.Status}'");
        }

        Uri? sourceUrl = null;
        if (file.Source?.Url is { } url && !Uri.TryCreate(url, UriKind.Absolute, out sourceUrl))
        {
            return Fail(label, $"invalid source url '{url}'");
        }

        return new QuestionContent(
            file.Id,
            file.Version.Value,
            file.Theme,
            level,
            type,
            ToText(file.Statement),
            [.. file.Options.Select(o => new QuestionOption(o.Key ?? string.Empty, new LocalizedText(o.En ?? string.Empty, o.Fr ?? string.Empty)))],
            file.Correct,
            ToText(file.Explanation),
            file.WeakVsSenior is null ? null : ToText(file.WeakVsSenior),
            file.Source?.Title is { } title ? new QuestionSource(title, sourceUrl) : null,
            status);
    }

    private static LocalizedText ToText(TextFile text) => new(text.En ?? string.Empty, text.Fr ?? string.Empty);

    private static bool TryParseLevel(string? value, out QuestionLevel level) =>
        Enum.TryParse(value, ignoreCase: true, out level) && Enum.IsDefined(level) && !int.TryParse(value, out _);

    private static bool TryParseStatus(string? value, out QuestionStatus status) =>
        Enum.TryParse(value, ignoreCase: true, out status) && Enum.IsDefined(status) && !int.TryParse(value, out _);

    private static bool TryParseType(string? value, out QuestionType type)
    {
        (bool known, type) = value switch
        {
            "single" => (true, QuestionType.SingleAnswer),
            "multiple" => (true, QuestionType.MultipleAnswers),
            _ => (false, default)
        };

        return known;
    }

    private static Result<QuestionContent> Fail(string label, string reason) =>
        Result.Failure<QuestionContent>(ImportErrors.UnreadableFile(label, reason));
}

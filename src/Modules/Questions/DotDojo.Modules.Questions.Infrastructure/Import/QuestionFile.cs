namespace DotDojo.Modules.Questions.Infrastructure.Import;

// Shape of content/questions/*.json, as described in docs/question-format.md.
// Every member is nullable: a missing field is reported as an error, not as a crash.

internal sealed record QuestionFile(
    string? Id,
    int? Version,
    string? Theme,
    string? Level,
    string? Type,
    TextFile? Statement,
    IReadOnlyList<OptionFile>? Options,
    IReadOnlyList<string>? Correct,
    TextFile? Explanation,
    TextFile? WeakVsSenior,
    SourceFile? Source,
    string? Status);

internal sealed record TextFile(string? En, string? Fr);

internal sealed record OptionFile(string? Key, string? En, string? Fr);

internal sealed record SourceFile(string? Title, string? Url);

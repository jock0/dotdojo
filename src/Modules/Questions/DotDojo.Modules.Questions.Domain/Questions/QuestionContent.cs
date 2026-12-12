namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>
/// Tout ce que dit une question, tel qu'écrit dans son fichier, vérifié par <see cref="QuestionRules"/> avant de
/// devenir une <see cref="Question"/>.
/// </summary>
public sealed record QuestionContent(
    string Id,
    int Version,
    string ThemeCode,
    QuestionLevel Level,
    QuestionType Type,
    LocalizedText Statement,
    IReadOnlyList<QuestionOption> Options,
    IReadOnlyList<string> CorrectKeys,
    LocalizedText Explanation,
    LocalizedText? WeakVsSenior,
    QuestionSource? Source,
    QuestionStatus Status);

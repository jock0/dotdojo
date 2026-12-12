using DotDojo.Common.Application.Messaging;
using DotDojo.Modules.Sessions.Application.Katas.GetKata;

namespace DotDojo.Modules.Sessions.Application.Katas.AnswerQuestion;

/// <summary>Répond à une question d'un kata et renvoie aussitôt la correction.</summary>
public sealed record AnswerQuestionCommand(Guid SessionId, string QuestionId, IReadOnlyList<string> SelectedKeys)
    : ICommand<AnswerResponse>;

/// <summary>
/// La correction d'une réponse : juste ou non, les bonnes réponses, l'explication et le score du kata.
/// </summary>
public sealed record AnswerResponse(
    bool IsCorrect,
    IReadOnlyList<string> CorrectKeys,
    TextResponse Explanation,
    bool IsKataCompleted,
    int CorrectCount,
    int QuestionCount);

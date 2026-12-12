using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Progression.Application.Answers.RecordAnswer;

/// <summary>
/// Ajoute une réponse au journal de l'apprenant ; la même réponse reçue deux fois n'est comptée qu'une fois.
/// </summary>
public sealed record RecordAnswerCommand(
    Guid LearnerId,
    Guid SessionId,
    string QuestionId,
    string ThemeCode,
    bool IsCorrect,
    DateTime AnsweredOnUtc) : ICommand;

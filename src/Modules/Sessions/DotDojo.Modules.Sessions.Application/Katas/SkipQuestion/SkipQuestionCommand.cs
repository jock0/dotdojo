using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Sessions.Application.Katas.SkipQuestion;

/// <summary>Reporte une question en fin de kata, pour y revenir après les autres.</summary>
public sealed record SkipQuestionCommand(Guid SessionId, string QuestionId) : ICommand;

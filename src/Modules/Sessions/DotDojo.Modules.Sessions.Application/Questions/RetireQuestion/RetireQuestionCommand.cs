using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Sessions.Application.Questions.RetireQuestion;

/// <summary>Ne propose plus une question dans les nouveaux katas ; une question inconnue est ignorée.</summary>
public sealed record RetireQuestionCommand(string QuestionId, int Version) : ICommand;

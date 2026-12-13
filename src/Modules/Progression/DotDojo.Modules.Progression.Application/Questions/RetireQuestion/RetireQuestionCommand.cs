using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Progression.Application.Questions.RetireQuestion;

/// <summary>Sort une question des ceintures ; une question inconnue est ignorée.</summary>
public sealed record RetireQuestionCommand(string QuestionId, int Version) : ICommand;

using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Sessions.Application.Exams.RecordExamAnswer;

/// <summary>Enregistre, remplace ou efface (sélection vide) la réponse à une question d'examen, sans la corriger.</summary>
public sealed record RecordExamAnswerCommand(Guid SessionId, string QuestionId, IReadOnlyList<string> SelectedKeys)
    : ICommand;

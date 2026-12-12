using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Sessions.Application.Exams.FinishExam;

/// <summary>Termine un examen avant l'heure, ou constate qu'elle est passée ; la correction devient visible.</summary>
public sealed record FinishExamCommand(Guid SessionId) : ICommand;

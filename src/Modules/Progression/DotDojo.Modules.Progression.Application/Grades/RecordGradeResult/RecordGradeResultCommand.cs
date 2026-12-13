using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain.Grades;

namespace DotDojo.Modules.Progression.Application.Grades.RecordGradeResult;

/// <summary>Retient un examen de grade terminé ; le même examen reçu deux fois n'est compté qu'une fois.</summary>
public sealed record RecordGradeResultCommand(
    Guid SessionId,
    Guid LearnerId,
    Grade Grade,
    bool Passed,
    int Correct,
    int Total,
    DateTime CompletedOnUtc) : ICommand;

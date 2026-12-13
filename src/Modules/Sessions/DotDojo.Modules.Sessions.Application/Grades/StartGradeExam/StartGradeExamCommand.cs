using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain.Grades;

namespace DotDojo.Modules.Sessions.Application.Grades.StartGradeExam;

/// <summary>
/// Démarre l'examen de grade d'une ceinture (ADR 0011) : la suivante de l'apprenant, ouverte, et pas ratée depuis moins
/// de 24 heures. Rend l'identifiant de l'examen, qui se joue comme un examen de thème.
/// </summary>
public sealed record StartGradeExamCommand(Guid? LearnerId, Grade Grade) : ICommand<Guid>;

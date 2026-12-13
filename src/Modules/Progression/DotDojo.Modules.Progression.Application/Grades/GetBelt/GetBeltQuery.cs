using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Progression.Application.Grades.GetBelt;

/// <summary>La ceinture d'un apprenant, gagnée par examen (ADR 0011) : ce que le sensei porte sur chaque page.</summary>
public sealed record GetBeltQuery(Guid LearnerId) : IQuery<BeltResponse>;

/// <summary>La ceinture : White, Yellow, Green, Blue, Brown ou Black.</summary>
public sealed record BeltResponse(string Belt);

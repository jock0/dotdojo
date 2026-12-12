using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Progression.Application.Progress.GetProgress;

/// <summary>Où en est un apprenant : score et préparation par thème, questions à revoir, katas terminés.</summary>
public sealed record GetProgressQuery(Guid LearnerId) : IQuery<ProgressResponse>;

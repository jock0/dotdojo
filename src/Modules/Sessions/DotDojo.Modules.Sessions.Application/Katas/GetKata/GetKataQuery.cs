using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Sessions.Application.Katas.GetKata;

/// <summary>L'état d'un kata et sa prochaine question, sans jamais les bonnes réponses.</summary>
public sealed record GetKataQuery(Guid SessionId) : IQuery<KataResponse>;

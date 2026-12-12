using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Sessions.Application.Katas.StartReviewKata;

/// <summary>
/// Démarre un nouveau kata avec les questions ratées d'un kata terminé, pour le même apprenant ; les questions
/// retirées depuis sont écartées.
/// </summary>
public sealed record StartReviewKataCommand(Guid SessionId) : ICommand<Guid>;

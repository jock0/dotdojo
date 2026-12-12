using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Progression.Application.Katas.RecordCompletedKata;

/// <summary>Retient un kata terminé ; le même kata reçu deux fois n'est compté qu'une fois.</summary>
public sealed record RecordCompletedKataCommand(
    Guid SessionId,
    Guid LearnerId,
    string Mode,
    int Correct,
    int Total,
    TimeSpan Duration,
    DateTime CompletedOnUtc) : ICommand;

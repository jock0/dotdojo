namespace DotDojo.Common.Application.EventBus;

/// <summary>
/// Base des événements échangés entre modules : un enregistrement immuable, et tout changement cassant devient un
/// nouveau type (<c>QuizCompletedV2</c>), jamais une modification de l'ancien.
/// </summary>
public abstract record IntegrationEvent(Guid Id, DateTime OccurredOnUtc) : IIntegrationEvent;

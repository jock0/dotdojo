namespace DotDojo.Common.Application.EventBus;

/// <summary>Réagit à un type précis d'événement venu d'un autre module.</summary>
public interface IIntegrationEventHandler<in TIntegrationEvent> : IIntegrationEventHandler
    where TIntegrationEvent : IIntegrationEvent
{
    /// <summary>Traite l'événement ; une exception le laisse dans l'inbox, qui le retentera.</summary>
    Task Handle(TIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}

/// <summary>
/// Réagit à un événement venu d'un autre module ; forme non typée, utilisée par le traitement de l'inbox.
/// </summary>
public interface IIntegrationEventHandler
{
    /// <summary>Traite un événement dont le type n'est connu qu'à l'exécution.</summary>
    Task Handle(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}

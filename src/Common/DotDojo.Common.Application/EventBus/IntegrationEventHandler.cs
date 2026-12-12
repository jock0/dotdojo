namespace DotDojo.Common.Application.EventBus;

/// <summary>
/// Base d'un gestionnaire d'événement d'intégration : il n'écrit que la version typée, la forme non typée est fournie.
/// </summary>
public abstract class IntegrationEventHandler<TIntegrationEvent> : IIntegrationEventHandler<TIntegrationEvent>
    where TIntegrationEvent : IIntegrationEvent
{
    /// <summary>Traite l'événement typé ; c'est la seule méthode qu'un gestionnaire écrit.</summary>
    public abstract Task Handle(TIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);

    /// <summary>Passe l'événement non typé à la version typée.</summary>
    public Task Handle(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default) =>
        Handle((TIntegrationEvent)integrationEvent, cancellationToken);
}

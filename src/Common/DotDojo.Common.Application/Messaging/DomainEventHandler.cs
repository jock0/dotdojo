using DotDojo.Common.Domain;

namespace DotDojo.Common.Application.Messaging;

/// <summary>
/// Base d'un gestionnaire d'événement de domaine : il n'écrit que la version typée, la forme non typée est fournie.
/// </summary>
public abstract class DomainEventHandler<TDomainEvent> : IDomainEventHandler<TDomainEvent>
    where TDomainEvent : IDomainEvent
{
    /// <summary>Traite l'événement de domaine typé ; c'est la seule méthode qu'un gestionnaire écrit.</summary>
    public abstract Task Handle(TDomainEvent domainEvent, CancellationToken cancellationToken = default);

    /// <summary>Passe l'événement non typé à la version typée.</summary>
    public Task Handle(IDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        Handle((TDomainEvent)domainEvent, cancellationToken);
}

using DotDojo.Common.Domain;

namespace DotDojo.Common.Application.Messaging;

/// <summary>Réagit à un type précis d'événement de domaine, levé dans le même module.</summary>
public interface IDomainEventHandler<in TDomainEvent> : IDomainEventHandler
    where TDomainEvent : IDomainEvent
{
    /// <summary>Traite l'événement, après l'enregistrement des données qui l'ont levé.</summary>
    Task Handle(TDomainEvent domainEvent, CancellationToken cancellationToken = default);
}

/// <summary>Réagit à un événement de domaine ; forme non typée, utilisée par le traitement de l'outbox.</summary>
public interface IDomainEventHandler
{
    /// <summary>Traite un événement dont le type n'est connu qu'à l'exécution.</summary>
    Task Handle(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}

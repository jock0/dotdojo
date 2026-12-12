namespace DotDojo.Common.Domain;

/// <summary>
/// Base des objets du domaine qui lèvent des événements ; ils sont enregistrés dans l'outbox avec les données.
/// </summary>
public abstract class Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    /// <summary>Une entité sans événement en attente.</summary>
    protected Entity()
    {
    }

    /// <summary>Les événements levés depuis le dernier enregistrement ; l'outbox les recueille.</summary>
    public IReadOnlyCollection<IDomainEvent> DomainEvents => [.. _domainEvents];

    /// <summary>Vide la liste des événements une fois qu'ils sont dans l'outbox.</summary>
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    /// <summary>Lève un événement, qui partira dans l'outbox avec les données.</summary>
    protected void Raise(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }
}

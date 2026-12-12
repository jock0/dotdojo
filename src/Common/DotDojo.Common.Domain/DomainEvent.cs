namespace DotDojo.Common.Domain;

/// <summary>Base d'un événement de domaine : ce qui vient d'arriver, daté et identifié.</summary>
public abstract class DomainEvent : IDomainEvent
{
    /// <summary>Un nouvel événement, avec un identifiant neuf, daté de maintenant.</summary>
    protected DomainEvent()
    {
        Id = Guid.NewGuid();
        OccurredOnUtc = DateTime.UtcNow;
    }

    /// <summary>Un événement relu depuis l'outbox, avec son identifiant et sa date d'origine.</summary>
    protected DomainEvent(Guid id, DateTime occurredOnUtc)
    {
        Id = id;
        OccurredOnUtc = occurredOnUtc;
    }

    /// <summary>L'identifiant de l'événement ; il devient celui du message d'intégration.</summary>
    public Guid Id { get; init; }

    /// <summary>L'heure UTC où l'événement s'est produit.</summary>
    public DateTime OccurredOnUtc { get; init; }
}

namespace DotDojo.Common.Domain;

/// <summary>Un fait survenu dans un module, traité dans ce module après l'enregistrement des données.</summary>
public interface IDomainEvent
{
    /// <summary>L'identifiant de l'événement ; il devient celui du message d'intégration.</summary>
    Guid Id { get; }

    /// <summary>L'heure UTC où l'événement s'est produit.</summary>
    DateTime OccurredOnUtc { get; }
}

namespace DotDojo.Common.Application.EventBus;

/// <summary>
/// Un message qu'un module publie pour les autres, identifié pour que l'inbox ne le traite qu'une fois.
/// </summary>
public interface IIntegrationEvent
{
    /// <summary>L'identifiant du message : l'inbox s'en sert pour ne le traiter qu'une fois.</summary>
    Guid Id { get; }

    /// <summary>L'heure UTC où le fait s'est produit dans le module émetteur.</summary>
    DateTime OccurredOnUtc { get; }
}

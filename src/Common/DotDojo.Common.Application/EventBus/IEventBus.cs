namespace DotDojo.Common.Application.EventBus;

/// <summary>
/// Publie un événement d'intégration vers les autres modules ; seul endroit qui connaît le transport (MassTransit).
/// </summary>
public interface IEventBus
{
    /// <summary>Publie l'événement ; il arrive dans l'inbox de chaque module qui l'écoute.</summary>
    Task PublishAsync<T>(T integrationEvent, CancellationToken cancellationToken = default)
        where T : IIntegrationEvent;
}

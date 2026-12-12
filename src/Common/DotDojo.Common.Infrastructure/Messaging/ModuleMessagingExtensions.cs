using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Infrastructure.Inbox;
using DotDojo.Common.Infrastructure.Outbox;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DotDojo.Common.Infrastructure.Messaging;

public static class ModuleMessagingExtensions
{
    /// <summary>
    /// Wires the outbox and inbox of a module (ADR 0003): its domain and integration event handlers, each
    /// wrapped in an idempotent decorator, and the two Quartz jobs scheduled from "{Module}:Outbox" and
    /// "{Module}:Inbox". The module's DbContext must map the outbox and inbox tables in its schema.
    /// </summary>
    public static IServiceCollection AddModuleMessaging<TModule>(
        this IServiceCollection services,
        IConfiguration configuration)
        where TModule : IModuleMessaging
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddDecoratedHandlers<TModule>(
            TModule.ApplicationAssembly.GetTypes(),
            typeof(IDomainEventHandler),
            typeof(IdempotentDomainEventHandler<,>));

        services.AddDecoratedHandlers<TModule>(
            TModule.PresentationAssembly.GetTypes(),
            typeof(IIntegrationEventHandler),
            typeof(IdempotentIntegrationEventHandler<,>));

        string outbox = MessageProcessingOptions.OutboxName(TModule.Name);
        string inbox = MessageProcessingOptions.InboxName(TModule.Name);

        services.Configure<MessageProcessingOptions>(outbox, configuration.GetSection(outbox));
        services.Configure<MessageProcessingOptions>(inbox, configuration.GetSection(inbox));

        services.ConfigureOptions<ConfigureProcessOutboxJob<TModule>>();
        services.ConfigureOptions<ConfigureProcessInboxJob<TModule>>();

        return services;
    }

    private static void AddDecoratedHandlers<TModule>(
        this IServiceCollection services,
        Type[] candidates,
        Type handlerInterface,
        Type openIdempotentDecorator)
        where TModule : IModuleMessaging
    {
        foreach (Type handler in candidates.Where(t => t.IsAssignableTo(handlerInterface)))
        {
            services.TryAddScoped(handler);

            Type message = handler
                .GetInterfaces()
                .Single(i => i.IsGenericType)
                .GetGenericArguments()
                .Single();

            services.Decorate(handler, openIdempotentDecorator.MakeGenericType(typeof(TModule), message));
        }
    }
}

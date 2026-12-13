using DotDojo.Common.Application.Caching;
using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Data;
using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Infrastructure.Caching;
using DotDojo.Common.Infrastructure.Clock;
using DotDojo.Common.Infrastructure.Data;
using DotDojo.Common.Infrastructure.EventBus;
using DotDojo.Common.Infrastructure.Outbox;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Quartz;

namespace DotDojo.Common.Infrastructure;

public static class InfrastructureConfiguration
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        Action<IRegistrationConfigurator>[] moduleConfigureConsumers,
        string databaseConnectionString,
        MessagingOptions messaging)
    {
        ArgumentNullException.ThrowIfNull(messaging);
        messaging.Validate();

        services.TryAddSingleton<IDateTimeProvider, DateTimeProvider>();

        services.TryAddSingleton<IEventBus, EventBus.EventBus>();

        services.TryAddSingleton<InsertOutboxMessagesInterceptor>();

        services.TryAddSingleton(new DbConnectionFactory(databaseConnectionString));
        services.TryAddSingleton<IDbConnectionFactory>(sp => sp.GetRequiredService<DbConnectionFactory>());

        services.AddQuartz(configurator =>
        {
            var scheduler = Guid.NewGuid();
            configurator.SchedulerId = $"default-id-{scheduler}";
            configurator.SchedulerName = $"default-name-{scheduler}";
        });

        services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);

        // One process, one node: an in-memory cache is enough until a second instance exists.
        services.AddDistributedMemoryCache();

        services.TryAddSingleton<ICacheService, CacheService>();

        services.AddMassTransit(configure =>
        {
            foreach (Action<IRegistrationConfigurator> configureConsumers in moduleConfigureConsumers)
            {
                configureConsumers(configure);
            }

            configure.SetKebabCaseEndpointNameFormatter();

            // The transport is a setting: the modules publish and consume the same way on both (ADR 0003, ADR 0009).
            if (messaging.Transport == MessagingTransport.RabbitMQ)
            {
                RabbitMqOptions rabbit = messaging.RabbitMQ;

                configure.UsingRabbitMq((context, cfg) =>
                {
                    cfg.Host(rabbit.Host, rabbit.Port, rabbit.VirtualHost, host =>
                    {
                        host.Username(rabbit.Username);
                        host.Password(rabbit.Password);

                        if (rabbit.UseTls)
                        {
                            host.UseSsl(ssl => ssl.ServerName = rabbit.Host);
                        }
                    });

                    cfg.ConfigureEndpoints(context);
                });
            }
            else
            {
                configure.UsingInMemory((context, cfg) =>
                {
                    cfg.ConfigureEndpoints(context);
                });
            }
        });

        return services;
    }
}

using DotDojo.Common.Application.Caching;
using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Data;
using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Infrastructure.Caching;
using DotDojo.Common.Infrastructure.Clock;
using DotDojo.Common.Infrastructure.Data;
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
        string databaseConnectionString)
    {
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

            // In-memory transport for the MVP; RabbitMQ replaces it in V1 without touching the modules (ADR 0003).
            configure.UsingInMemory((context, cfg) =>
            {
                cfg.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}

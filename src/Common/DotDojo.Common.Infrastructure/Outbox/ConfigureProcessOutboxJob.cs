using DotDojo.Common.Infrastructure.Messaging;
using Microsoft.Extensions.Options;
using Quartz;

namespace DotDojo.Common.Infrastructure.Outbox;

internal sealed class ConfigureProcessOutboxJob<TModule>(IOptionsMonitor<MessageProcessingOptions> options)
    : IConfigureOptions<QuartzOptions>
    where TModule : IModuleMessaging
{
    public void Configure(QuartzOptions quartzOptions)
    {
        int interval = options.Get(MessageProcessingOptions.OutboxName(TModule.Name)).IntervalInSeconds;
        string jobName = $"{TModule.Name}.{nameof(ProcessOutboxJob<TModule>)}";

        quartzOptions
            .AddJob<ProcessOutboxJob<TModule>>(configure => configure.WithIdentity(jobName))
            .AddTrigger(configure =>
                configure
                    .ForJob(jobName)
                    .WithSimpleSchedule(schedule => schedule.WithIntervalInSeconds(interval).RepeatForever()));
    }
}

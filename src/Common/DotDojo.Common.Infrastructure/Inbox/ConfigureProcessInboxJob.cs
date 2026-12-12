using DotDojo.Common.Infrastructure.Messaging;
using Microsoft.Extensions.Options;
using Quartz;

namespace DotDojo.Common.Infrastructure.Inbox;

internal sealed class ConfigureProcessInboxJob<TModule>(IOptionsMonitor<MessageProcessingOptions> options)
    : IConfigureOptions<QuartzOptions>
    where TModule : IModuleMessaging
{
    public void Configure(QuartzOptions quartzOptions)
    {
        int interval = options.Get(MessageProcessingOptions.InboxName(TModule.Name)).IntervalInSeconds;
        string jobName = $"{TModule.Name}.{nameof(ProcessInboxJob<TModule>)}";

        quartzOptions
            .AddJob<ProcessInboxJob<TModule>>(configure => configure.WithIdentity(jobName))
            .AddTrigger(configure =>
                configure
                    .ForJob(jobName)
                    .WithSimpleSchedule(schedule => schedule.WithIntervalInSeconds(interval).RepeatForever()));
    }
}

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Quartz;

namespace DotDojo.Modules.Sessions.Infrastructure.Exams;

/// <summary>Schedules <see cref="CloseExpiredExamsJob"/> every "Sessions:Exams:CloseIntervalInSeconds".</summary>
internal sealed class ConfigureCloseExpiredExamsJob(IConfiguration configuration) : IConfigureOptions<QuartzOptions>
{
    private const string IntervalKey = "Sessions:Exams:CloseIntervalInSeconds";
    private const int DefaultInterval = 30;

    public void Configure(QuartzOptions options)
    {
        int interval = configuration.GetValue(IntervalKey, DefaultInterval);
        string jobName = $"Sessions.{nameof(CloseExpiredExamsJob)}";

        options
            .AddJob<CloseExpiredExamsJob>(configure => configure.WithIdentity(jobName))
            .AddTrigger(configure =>
                configure
                    .ForJob(jobName)
                    .WithSimpleSchedule(schedule => schedule.WithIntervalInSeconds(interval).RepeatForever()));
    }
}

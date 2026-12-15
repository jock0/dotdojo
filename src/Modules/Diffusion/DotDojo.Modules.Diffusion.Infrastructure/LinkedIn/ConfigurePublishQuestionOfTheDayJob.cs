using Microsoft.Extensions.Options;
using Quartz;

namespace DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;

/// <summary>
/// Schedules <see cref="PublishQuestionOfTheDayJob"/> on "Diffusion:LinkedIn:Schedule" (a cron expression) in
/// "Diffusion:LinkedIn:TimeZone". When "Diffusion:LinkedIn:Enabled" is false, the job is not scheduled at all.
/// </summary>
internal sealed class ConfigurePublishQuestionOfTheDayJob(IOptions<LinkedInOptions> linkedInOptions)
    : IConfigureOptions<QuartzOptions>
{
    public const string JobName = $"Diffusion.{nameof(PublishQuestionOfTheDayJob)}";

    public void Configure(QuartzOptions options)
    {
        LinkedInOptions linkedIn = linkedInOptions.Value;
        if (!linkedIn.Enabled)
        {
            return;
        }

        TimeZoneInfo zone = linkedIn.ScheduleTimeZone;
        options
            .AddJob<PublishQuestionOfTheDayJob>(configure => configure.WithIdentity(JobName))
            .AddTrigger(configure =>
                configure
                    .ForJob(JobName)
                    .WithIdentity($"{JobName}.Trigger")
                    .WithCronSchedule(linkedIn.Schedule, schedule => schedule.InTimeZone(zone)));
    }
}

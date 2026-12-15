using Microsoft.Extensions.Options;
using Quartz;

namespace DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;

/// <summary>
/// Schedules <see cref="CheckLinkedInTokenExpiryJob"/> on "Diffusion:LinkedIn:ExpiryCheckSchedule" (daily, a cron
/// expression) in "Diffusion:LinkedIn:TimeZone". Not scheduled while "Diffusion:LinkedIn:Enabled" is false.
/// </summary>
internal sealed class ConfigureCheckLinkedInTokenExpiryJob(IOptions<LinkedInOptions> linkedInOptions)
    : IConfigureOptions<QuartzOptions>
{
    public const string JobName = $"Diffusion.{nameof(CheckLinkedInTokenExpiryJob)}";

    public void Configure(QuartzOptions options)
    {
        LinkedInOptions linkedIn = linkedInOptions.Value;
        if (!linkedIn.Enabled)
        {
            return;
        }

        TimeZoneInfo zone = linkedIn.ScheduleTimeZone;
        options
            .AddJob<CheckLinkedInTokenExpiryJob>(configure => configure.WithIdentity(JobName))
            .AddTrigger(configure =>
                configure
                    .ForJob(JobName)
                    .WithIdentity($"{JobName}.Trigger")
                    .WithCronSchedule(linkedIn.ExpiryCheckSchedule, schedule => schedule.InTimeZone(zone)));
    }
}

using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Posts.PublishQuestionOfTheDay;
using DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;
using DotDojo.Modules.Diffusion.UnitTests.Abstractions;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Quartz;

namespace DotDojo.Modules.Diffusion.UnitTests.LinkedIn;

public class PublishQuestionOfTheDayJobTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 7, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void ADisabledDiffusion_Should_ScheduleNoJob()
    {
        var quartz = new QuartzOptions();

        new ConfigurePublishQuestionOfTheDayJob(Options.Create(new LinkedInOptions { Enabled = false })).Configure(quartz);

        quartz.JobDetails.Should().BeEmpty();
        quartz.Triggers.Should().BeEmpty();
    }

    [Fact]
    public void AnEnabledDiffusion_Should_ScheduleTheJob_TuesdayAndThursdayAt0830_InBrussels()
    {
        var quartz = new QuartzOptions();

        new ConfigurePublishQuestionOfTheDayJob(Options.Create(new LinkedInOptions { Enabled = true })).Configure(quartz);

        quartz.JobDetails.Should().ContainSingle()
            .Which.Key.Name.Should().Be(ConfigurePublishQuestionOfTheDayJob.JobName);
        ICronTrigger trigger = quartz.Triggers.Should().ContainSingle().Which.Should().BeAssignableTo<ICronTrigger>().Subject;
        trigger.CronExpressionString.Should().Be("0 30 8 ? * TUE,THU");
        trigger.TimeZone.Id.Should().Be("Europe/Brussels");
        trigger.JobKey.Name.Should().Be(ConfigurePublishQuestionOfTheDayJob.JobName);
    }

    [Fact]
    public void TheDefaultSchedule_Should_FireOnTuesdayAndThursdayMorning_InBrussels()
    {
        var cron = new CronExpression(LinkedInOptions.DefaultSchedule)
        {
            TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels")
        };

        // Monday 14/12/2026, 12:00 UTC: the next runs are Tuesday and Thursday at 08:30 in Brussels (07:30 UTC in winter).
        DateTimeOffset? first = cron.GetNextValidTimeAfter(new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero));
        DateTimeOffset? second = cron.GetNextValidTimeAfter(first!.Value);

        first.Should().Be(new DateTimeOffset(2026, 12, 15, 7, 30, 0, TimeSpan.Zero));
        second.Should().Be(new DateTimeOffset(2026, 12, 17, 7, 30, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task ADisabledJob_Should_DoNothing_EvenIfScheduled()
    {
        var sender = new RecordingSender(Result.Success(PublishOutcome.DryRun));

        await Job(sender, new LinkedInOptions { Enabled = false }).Execute(DefaultProxy.Create<IJobExecutionContext>());

        sender.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task AnEnabledJob_Should_AskForTheDryRunOfTheQuestionOfToday()
    {
        var sender = new RecordingSender(Result.Success(PublishOutcome.DryRun));

        await Job(sender, new LinkedInOptions { Enabled = true, Language = "en" }, "https://example.org")
            .Execute(DefaultProxy.Create<IJobExecutionContext>());

        sender.Requests.Should().ContainSingle().Which.Should().Be(
            new PublishQuestionOfTheDayCommand(new DateOnly(2026, 12, 15), "en", new Uri("https://example.org"), DryRun: true));
    }

    private static PublishQuestionOfTheDayJob Job(RecordingSender sender, LinkedInOptions options, string? publicBaseUrl = null)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["DotDojo:PublicBaseUrl"] = publicBaseUrl })
            .Build();

        return new PublishQuestionOfTheDayJob(
            sender,
            new FixedClock(Now),
            Options.Create(options),
            configuration,
            new ListLogger<PublishQuestionOfTheDayJob>());
    }
}

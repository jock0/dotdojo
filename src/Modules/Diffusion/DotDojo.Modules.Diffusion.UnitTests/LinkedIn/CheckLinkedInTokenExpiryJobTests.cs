using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Connections;
using DotDojo.Modules.Diffusion.Application.Connections.CheckLinkedInTokenExpiry;
using DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;
using DotDojo.Modules.Diffusion.UnitTests.Abstractions;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace DotDojo.Modules.Diffusion.UnitTests.LinkedIn;

public class CheckLinkedInTokenExpiryJobTests
{
    private static readonly DateTime ExpiresOn = new(2027, 2, 13, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void AnEnabledDiffusion_Should_CheckTheTokenEveryDayAt0800_InBrussels()
    {
        var quartz = new QuartzOptions();

        new ConfigureCheckLinkedInTokenExpiryJob(Options.Create(new LinkedInOptions { Enabled = true })).Configure(quartz);

        quartz.JobDetails.Should().ContainSingle().Which.Key.Name.Should().Be(ConfigureCheckLinkedInTokenExpiryJob.JobName);
        ICronTrigger trigger = quartz.Triggers.Should().ContainSingle().Which.Should().BeAssignableTo<ICronTrigger>().Subject;
        trigger.CronExpressionString.Should().Be("0 0 8 * * ?");
        trigger.TimeZone.Id.Should().Be("Europe/Brussels");
    }

    [Fact]
    public void ADisabledDiffusion_Should_NotCheckTheToken()
    {
        var quartz = new QuartzOptions();

        new ConfigureCheckLinkedInTokenExpiryJob(Options.Create(new LinkedInOptions { Enabled = false })).Configure(quartz);

        quartz.JobDetails.Should().BeEmpty();
    }

    [Fact]
    public async Task ATokenSevenDaysFromItsEnd_Should_LogAWarning_WithTheDaysLeft()
    {
        var check = new TokenExpiryCheck(
            new LinkedInConnectionView(true, "urn:li:person:member", ExpiresOn.AddDays(-60), ExpiresOn, 7, false),
            ExpiryAlert.Sent);
        var logger = new ListLogger<CheckLinkedInTokenExpiryJob>();

        await new CheckLinkedInTokenExpiryJob(
                new RecordingSender(Result.Success(check)),
                Options.Create(new LinkedInOptions { Enabled = true }),
                logger)
            .Execute(DefaultProxy.Create<IJobExecutionContext>());

        (LogLevel level, string line, IReadOnlyDictionary<string, object?> values) = logger.Entries.Should().ContainSingle().Subject;
        level.Should().Be(LogLevel.Warning);
        values["DaysLeft"].Should().Be(7);
        line.Should().Contain("expires in 7 days");
    }

    [Fact]
    public async Task ATokenFarFromItsEnd_Should_LogAnInformation()
    {
        var check = new TokenExpiryCheck(
            new LinkedInConnectionView(true, "urn:li:person:member", ExpiresOn.AddDays(-60), ExpiresOn, 30, false),
            ExpiryAlert.NotDue);
        var logger = new ListLogger<CheckLinkedInTokenExpiryJob>();

        await new CheckLinkedInTokenExpiryJob(
                new RecordingSender(Result.Success(check)),
                Options.Create(new LinkedInOptions { Enabled = true }),
                logger)
            .Execute(DefaultProxy.Create<IJobExecutionContext>());

        logger.Entries.Should().ContainSingle().Which.Level.Should().Be(LogLevel.Information);
    }

    [Fact]
    public async Task ADisabledJob_Should_DoNothing()
    {
        var sender = new RecordingSender(Result.Success(new TokenExpiryCheck(LinkedInConnectionView.None, ExpiryAlert.NotDue)));

        await new CheckLinkedInTokenExpiryJob(
                sender,
                Options.Create(new LinkedInOptions { Enabled = false }),
                new ListLogger<CheckLinkedInTokenExpiryJob>())
            .Execute(DefaultProxy.Create<IJobExecutionContext>());

        sender.Requests.Should().BeEmpty();
    }
}

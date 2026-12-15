using DotDojo.Common.Application.Clock;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Posts.PublishQuestionOfTheDay;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;

/// <summary>
/// Posts the question of the day (UTC, as the widget) on LinkedIn, or rehearses it in a dry run. Does nothing while
/// "Diffusion:LinkedIn:Enabled" is false, even if something scheduled it.
/// </summary>
[DisallowConcurrentExecution]
internal sealed partial class PublishQuestionOfTheDayJob(
    ISender sender,
    IDateTimeProvider clock,
    IOptions<LinkedInOptions> options,
    IConfiguration configuration,
    ILogger<PublishQuestionOfTheDayJob> logger) : IJob
{
    // The setting of DotDojo.Web (PublicSite), read here as plain configuration: Diffusion knows nothing of the site.
    internal const string PublicBaseUrlKey = "DotDojo:PublicBaseUrl";
    internal const string DefaultPublicBaseUrl = "https://dotdojo.maconsult.ltd";

    public async Task Execute(IJobExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        LinkedInOptions linkedIn = options.Value;
        if (!linkedIn.Enabled)
        {
            LogDisabled(logger);
            return;
        }

        var day = DateOnly.FromDateTime(clock.UtcNow);
        var publicBaseUrl = new Uri(
            configuration[PublicBaseUrlKey] is { Length: > 0 } url ? url : DefaultPublicBaseUrl,
            UriKind.Absolute);

        Result<PublishOutcome> result = await sender.Send(
            new PublishQuestionOfTheDayCommand(day, linkedIn.Language, publicBaseUrl, linkedIn.DryRun),
            context.CancellationToken);

        if (result.IsSuccess)
        {
            LogOutcome(logger, day, result.Value);
        }
        else
        {
            LogFailure(logger, day, result.Error.Code, result.Error.Description);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "LinkedIn post skipped: Diffusion:LinkedIn:Enabled is false")]
    private static partial void LogDisabled(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "LinkedIn post of {Day}: {Outcome}")]
    private static partial void LogOutcome(ILogger logger, DateOnly day, PublishOutcome outcome);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn post of {Day} failed: {Code} {Description}")]
    private static partial void LogFailure(ILogger logger, DateOnly day, string code, string description);
}

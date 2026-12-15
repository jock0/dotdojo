using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Connections;
using DotDojo.Modules.Diffusion.Application.Connections.CheckLinkedInTokenExpiry;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;

/// <summary>
/// The daily check of the LinkedIn token: mails the alert seven days before it expires (once per token) and logs a
/// structured warning with the days left every day from then on. Does nothing while "Diffusion:LinkedIn:Enabled" is
/// false.
/// </summary>
[DisallowConcurrentExecution]
internal sealed partial class CheckLinkedInTokenExpiryJob(
    ISender sender,
    IOptions<LinkedInOptions> options,
    ILogger<CheckLinkedInTokenExpiryJob> logger) : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!options.Value.Enabled)
        {
            return;
        }

        Result<TokenExpiryCheck> result = await sender.Send(new CheckLinkedInTokenExpiryCommand(), context.CancellationToken);
        if (result.IsFailure)
        {
            LogCheckFailed(logger, result.Error.Code);
            return;
        }

        TokenExpiryCheck check = result.Value;
        LinkedInConnectionView connection = check.Connection;
        if (!connection.Connected)
        {
            LogNotConnected(logger);
        }
        else if (connection.Expired)
        {
            LogExpired(logger, connection.Author!, connection.ExpiresOnUtc!.Value, check.Alert);
        }
        else if (check.IsDue)
        {
            LogExpiresSoon(logger, connection.DaysLeft, connection.Author!, connection.ExpiresOnUtc!.Value, check.Alert);
        }
        else
        {
            LogValid(logger, connection.DaysLeft, connection.ExpiresOnUtc!.Value);
        }

        if (check.Alert == ExpiryAlert.Failed)
        {
            LogAlertFailed(logger);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "LinkedIn not connected: no token, the posts cannot go out")]
    private static partial void LogNotConnected(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "LinkedIn token valid for {DaysLeft} days, until {ExpiresOnUtc:u}")]
    private static partial void LogValid(ILogger logger, int daysLeft, DateTime expiresOnUtc);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LinkedIn token of {AuthorUrn} expires in {DaysLeft} days, on {ExpiresOnUtc:u}: connect again (alert {Alert})")]
    private static partial void LogExpiresSoon(ILogger logger, int daysLeft, string authorUrn, DateTime expiresOnUtc, ExpiryAlert alert);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LinkedIn token of {AuthorUrn} expired on {ExpiresOnUtc:u}: connect again (alert {Alert})")]
    private static partial void LogExpired(ILogger logger, string authorUrn, DateTime expiresOnUtc, ExpiryAlert alert);

    [LoggerMessage(Level = LogLevel.Error, Message = "The LinkedIn expiry alert could not be mailed: tried again tomorrow")]
    private static partial void LogAlertFailed(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "The check of the LinkedIn token failed: {Code}")]
    private static partial void LogCheckFailed(ILogger logger, string code);
}

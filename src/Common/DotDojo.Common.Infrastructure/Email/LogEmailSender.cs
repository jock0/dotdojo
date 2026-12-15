using DotDojo.Common.Application.Email;
using DotDojo.Common.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DotDojo.Common.Infrastructure.Email;

/// <summary>
/// The default provider: writes the recipient and the subject to the log and sends nothing. Never the body, which
/// could one day quote something private.
/// </summary>
public sealed partial class LogEmailSender(IOptions<EmailOptions> options, ILogger<LogEmailSender> logger) : IEmailSender
{
    /// <inheritdoc />
    public Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        LogNotSent(logger, message.To ?? options.Value.DefaultTo, message.Subject);
        return Task.FromResult(Result.Success());
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Email not sent (Email:Provider is Log) to {To}: {Subject}")]
    private static partial void LogNotSent(ILogger logger, string to, string subject);
}

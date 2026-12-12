using Microsoft.Extensions.Logging;

namespace DotDojo.Common.Infrastructure.Messaging;

internal static partial class MessagingLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "{Module} - Beginning to process {Box} messages")]
    internal static partial void Beginning(ILogger logger, string module, string box);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Module} - Exception while processing {Box} message {MessageId}")]
    internal static partial void Failure(ILogger logger, Exception exception, string module, string box, Guid messageId);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Module} - Completed processing {Box} messages")]
    internal static partial void Completed(ILogger logger, string module, string box);
}

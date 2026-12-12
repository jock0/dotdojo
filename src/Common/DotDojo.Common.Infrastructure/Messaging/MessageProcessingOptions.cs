namespace DotDojo.Common.Infrastructure.Messaging;

/// <summary>
/// Schedule of an outbox or inbox job, read from "{Module}:Outbox" or "{Module}:Inbox"
/// (modules.{module}.json, overridable by environment variables).
/// </summary>
public sealed class MessageProcessingOptions
{
    public int IntervalInSeconds { get; init; }

    public int BatchSize { get; init; }

    internal static string OutboxName(string module) => $"{module}:Outbox";

    internal static string InboxName(string module) => $"{module}:Inbox";
}

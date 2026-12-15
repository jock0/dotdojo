using System.Collections.Concurrent;
using DotDojo.Common.Application.Email;
using DotDojo.Common.Domain;

namespace DotDojo.Common.Infrastructure.Email;

/// <summary>
/// The provider of the tests: keeps every message in memory, so that a test reads what would have been sent. Never
/// chosen by the configuration; a test registers it in place of the configured provider.
/// </summary>
public sealed class InMemoryEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _messages = new();

    /// <summary>The messages sent so far, in order.</summary>
    public IReadOnlyList<EmailMessage> Messages => [.. _messages];

    /// <inheritdoc />
    public Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        _messages.Enqueue(message);
        return Task.FromResult(Result.Success());
    }
}

using System.Net.Http.Json;
using System.Text.Json.Serialization;
using DotDojo.Common.Application.Email;
using DotDojo.Common.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DotDojo.Common.Infrastructure.Email;

/// <summary>
/// Sends through the Brevo transactional API: <c>POST /v3/smtp/email</c>, the key in the <c>api-key</c> header.
/// The key never reaches the log: this class never writes it, and the HTTP client logging is removed for this client.
/// </summary>
public sealed partial class BrevoEmailSender(
    HttpClient httpClient,
    IOptions<EmailOptions> options,
    ILogger<BrevoEmailSender> logger) : IEmailSender
{
    /// <summary>The path of the send call, relative to <see cref="BrevoOptions.BaseAddress"/>.</summary>
    public const string SendPath = "v3/smtp/email";

    /// <summary>The header that carries the API key.</summary>
    public const string ApiKeyHeader = "api-key";

    /// <inheritdoc />
    public async Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        EmailOptions settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Brevo.ApiKey))
        {
            LogMissingKey(logger);
            return Result.Failure(EmailErrors.NotConfigured);
        }

        string to = message.To ?? settings.DefaultTo;
        var body = new BrevoEmail(
            new BrevoContact(settings.From, settings.FromName),
            [new BrevoContact(to, null)],
            message.Subject,
            message.TextBody);

        using var request = new HttpRequestMessage(HttpMethod.Post, SendPath)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add(ApiKeyHeader, settings.Brevo.ApiKey);
        request.Headers.Accept.ParseAdd("application/json");

        try
        {
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                LogRefused(logger, to, message.Subject, (int)response.StatusCode);
                return Result.Failure(EmailErrors.Refused((int)response.StatusCode));
            }
        }
        catch (HttpRequestException exception)
        {
            LogUnreachable(logger, exception, to, message.Subject);
            return Result.Failure(EmailErrors.Unreachable);
        }

        LogSent(logger, to, message.Subject);
        return Result.Success();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Email sent through Brevo to {To}: {Subject}")]
    private static partial void LogSent(ILogger logger, string to, string subject);

    [LoggerMessage(Level = LogLevel.Error, Message = "Brevo refused the email to {To} ({Subject}) with status {Status}")]
    private static partial void LogRefused(ILogger logger, string to, string subject, int status);

    [LoggerMessage(Level = LogLevel.Error, Message = "Brevo could not be reached for the email to {To} ({Subject})")]
    private static partial void LogUnreachable(ILogger logger, Exception exception, string to, string subject);

    [LoggerMessage(Level = LogLevel.Error, Message = "Email:Provider is Brevo but Email:Brevo:ApiKey is empty: nothing sent")]
    private static partial void LogMissingKey(ILogger logger);

    // The body of POST /v3/smtp/email (Brevo API reference, « Send a transactional email »).
    private sealed record BrevoEmail(
        [property: JsonPropertyName("sender")] BrevoContact Sender,
        [property: JsonPropertyName("to")] IReadOnlyList<BrevoContact> To,
        [property: JsonPropertyName("subject")] string Subject,
        [property: JsonPropertyName("textContent")] string TextContent);

    private sealed record BrevoContact(
        [property: JsonPropertyName("email")] string Email,
        [property: JsonPropertyName("name"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Name);
}

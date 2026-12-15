using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Application.Connections;
using DotDojo.Modules.Diffusion.Infrastructure.Management;
using DotDojo.Modules.Diffusion.Presentation.Management;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly.Timeout;

namespace DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;

/// <summary>
/// The authorization code flow of LinkedIn (« LinkedIn 3-Legged OAuth Flow ») over a typed HTTP client, retried by
/// Polly on transient errors only (see <c>DiffusionModule</c>). The client secret goes in the form body of the token
/// request, the token in the Authorization header of userinfo: neither is ever logged, here or by the HTTP client
/// logging (removed for this client).
/// </summary>
internal sealed partial class LinkedInOAuthClient(
    HttpClient httpClient,
    IOptions<LinkedInOptions> linkedInOptions,
    IOptions<ManagementOptions> managementOptions,
    ILogger<LinkedInOAuthClient> logger) : ILinkedInOAuthClient
{
    internal const string AuthorizationEndpoint = "https://www.linkedin.com/oauth/v2/authorization";
    internal const string TokenEndpoint = "https://www.linkedin.com/oauth/v2/accessToken";
    internal const string UserInfoEndpoint = "https://api.linkedin.com/v2/userinfo";

    public Result<Uri> AuthorizationUrl(string state)
    {
        ArgumentException.ThrowIfNullOrEmpty(state);

        LinkedInOptions linkedIn = linkedInOptions.Value;
        if (!linkedIn.HasClientCredentials || RedirectUri() is not { } redirectUri)
        {
            LogNotConfigured(logger);
            return Result.Failure<Uri>(LinkedInErrors.NotConfigured);
        }

        string url = QueryHelpers.AddQueryString(
            AuthorizationEndpoint,
            new Dictionary<string, string?>
            {
                ["response_type"] = "code",
                ["client_id"] = linkedIn.ClientId,
                ["redirect_uri"] = redirectUri,
                ["state"] = state,
                ["scope"] = Scopes.Requested
            });

        return new Uri(url, UriKind.Absolute);
    }

    public async Task<Result<LinkedInAccessGrant>> ExchangeCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(code);

        LinkedInOptions linkedIn = linkedInOptions.Value;
        if (!linkedIn.HasClientCredentials || RedirectUri() is not { } redirectUri)
        {
            LogNotConfigured(logger);
            return Result.Failure<LinkedInAccessGrant>(LinkedInErrors.NotConfigured);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, TokenEndpoint)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["client_id"] = linkedIn.ClientId,
                ["client_secret"] = linkedIn.ClientSecret,
                ["redirect_uri"] = redirectUri
            })
        };

        try
        {
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                // Only the error code of LinkedIn: its description could one day echo part of the request.
                string? error = await ErrorCodeAsync(response, cancellationToken);
                LogExchangeRefused(logger, (int)response.StatusCode, error ?? "none");
                return Result.Failure<LinkedInAccessGrant>(LinkedInErrors.ExchangeRefused((int)response.StatusCode, error));
            }

            TokenResponse? token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
            if (string.IsNullOrEmpty(token?.AccessToken) || token.ExpiresIn <= 0)
            {
                LogUnexpected(logger, "access_token or expires_in");
                return Result.Failure<LinkedInAccessGrant>(LinkedInErrors.UnexpectedResponse("access_token or expires_in"));
            }

            return new LinkedInAccessGrant(token.AccessToken, TimeSpan.FromSeconds(token.ExpiresIn), token.Scope ?? string.Empty);
        }
        catch (Exception exception) when (IsUnreachable(exception, cancellationToken))
        {
            LogUnreachable(logger, TokenEndpoint, exception.GetType().Name);
            return Result.Failure<LinkedInAccessGrant>(LinkedInErrors.Unreachable);
        }
    }

    public async Task<Result<string>> GetMemberIdAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(accessToken);

        using var request = new HttpRequestMessage(HttpMethod.Get, UserInfoEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        try
        {
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                LogUserInfoRefused(logger, (int)response.StatusCode);
                return Result.Failure<string>(LinkedInErrors.UserInfoRefused((int)response.StatusCode));
            }

            UserInfoResponse? member = await response.Content.ReadFromJsonAsync<UserInfoResponse>(cancellationToken);
            if (string.IsNullOrWhiteSpace(member?.Sub))
            {
                LogUnexpected(logger, "sub");
                return Result.Failure<string>(LinkedInErrors.UnexpectedResponse("sub"));
            }

            return member.Sub;
        }
        catch (Exception exception) when (IsUnreachable(exception, cancellationToken))
        {
            LogUnreachable(logger, UserInfoEndpoint, exception.GetType().Name);
            return Result.Failure<string>(LinkedInErrors.Unreachable);
        }
    }

    /// <summary>
    /// The callback address: <c>Diffusion:LinkedIn:RedirectUri</c>, or the callback page on localhost and the
    /// management port. Null when neither is set: there is nowhere for LinkedIn to come back to.
    /// </summary>
    internal string? RedirectUri()
    {
        string configured = linkedInOptions.Value.RedirectUri;
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        return managementOptions.Value.Port is { } port
            ? string.Create(CultureInfo.InvariantCulture, $"http://localhost:{port}{LinkedInManagement.CallbackPath}")
            : null;
    }

    // Network errors, a body that is not JSON and timeouts (the HTTP client's or Polly's), once the retries are spent;
    // never the cancellation of the caller.
    private static bool IsUnreachable(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or JsonException or TimeoutRejectedException
        || exception is TaskCanceledException && !cancellationToken.IsCancellationRequested;

    private static async Task<string?> ErrorCodeAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            ErrorResponse? error = await response.Content.ReadFromJsonAsync<ErrorResponse>(cancellationToken);
            return error?.Error is { Length: > 0 and <= 64 } code && code.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')
                ? code
                : null;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException)
        {
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn app not configured: Diffusion__LinkedIn__ClientId, Diffusion__LinkedIn__ClientSecret and a callback address (Diffusion:Management:Port or Diffusion:LinkedIn:RedirectUri) are required")]
    private static partial void LogNotConfigured(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn refused the authorization code with status {Status} and error {Error}")]
    private static partial void LogExchangeRefused(ILogger logger, int status, string error);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn refused /v2/userinfo with status {Status}")]
    private static partial void LogUserInfoRefused(ILogger logger, int status);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn answered without {Field}")]
    private static partial void LogUnexpected(ILogger logger, string field);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn could not be reached at {Endpoint} ({Exception})")]
    private static partial void LogUnreachable(ILogger logger, string endpoint, string exception);

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("expires_in")] long ExpiresIn,
        [property: JsonPropertyName("scope")] string? Scope);

    private sealed record UserInfoResponse([property: JsonPropertyName("sub")] string? Sub);

    private sealed record ErrorResponse([property: JsonPropertyName("error")] string? Error);
}

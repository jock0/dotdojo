using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Application.Connections;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Timeout;

namespace DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;

/// <summary>
/// Publishes a post with its image through the official API (Images API, then Posts API) over a typed HTTP client.
/// Polly (see <c>DiffusionModule</c>) retries a 429 or a 5xx answer only, honouring <c>Retry-After</c>; it never
/// retries a network error or a timeout, and the creation of the post (<c>POST /rest/posts</c>) only on a 429, the one
/// answer that says LinkedIn did not handle it. A creation whose answer is lost is reported as unknown, never sent
/// again. The token goes in the Authorization header and nowhere else: it is never logged, here or by the HTTP client
/// logging (removed for this client).
/// </summary>
internal sealed partial class LinkedInPublisher(
    HttpClient httpClient,
    IOptions<LinkedInOptions> options,
    ILogger<LinkedInPublisher> logger) : ILinkedInPublisher
{
    internal const string ImagesEndpoint = "https://api.linkedin.com/rest/images";
    internal const string InitializeUploadEndpoint = ImagesEndpoint + "?action=initializeUpload";
    internal const string PostsEndpoint = "https://api.linkedin.com/rest/posts";
    internal const string RestliProtocolVersion = "2.0.0";

    /// <summary>The retries Polly makes after a 429 or a 5xx: four calls at most per request.</summary>
    internal const int MaxRetryAttempts = 3;

    /// <summary>A Retry-After longer than this is not waited for: the request fails at once.</summary>
    internal static readonly TimeSpan MaxRetryAfter = TimeSpan.FromSeconds(60);

    /// <summary>The longest wait for one call of LinkedIn, the upload of the image included.</summary>
    internal static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Set on the request that creates the post: Polly retries it on a 429 only.</summary>
    internal static readonly HttpRequestOptionsKey<bool> CreatesPost = new("DotDojo.Diffusion.LinkedIn.CreatesPost");

    private const string InitializeStep = "POST /rest/images?action=initializeUpload";
    private const string UploadStep = "PUT of the image";
    private const string StatusStep = "GET /rest/images";
    private const string CreateStep = "POST /rest/posts";

    public async Task<Result<string>> PublishAsync(
        string accessToken,
        string author,
        LinkedInPostDraft post,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(accessToken);
        ArgumentException.ThrowIfNullOrEmpty(author);
        ArgumentNullException.ThrowIfNull(post);

        Result<ImageUpload> upload = await TryStepAsync(
            InitializeStep,
            () => InitializeUploadAsync(accessToken, author, cancellationToken),
            cancellationToken);
        if (upload.IsFailure)
        {
            return Result.Failure<string>(upload.Error);
        }

        string image = upload.Value.Image;
        Result<string> uploaded = await TryStepAsync(
            UploadStep,
            () => UploadAsync(accessToken, upload.Value.UploadUrl, post.Image, cancellationToken),
            cancellationToken);
        if (uploaded.IsFailure)
        {
            return uploaded;
        }

        Result<string> available = await TryStepAsync(
            StatusStep,
            () => WaitUntilAvailableAsync(accessToken, image, cancellationToken),
            cancellationToken);
        if (available.IsFailure)
        {
            return available;
        }

        return await CreatePostAsync(accessToken, post.RequestBody(author, image), cancellationToken);
    }

    /// <summary>
    /// The retry rule of Polly: a 429 or a 5xx answer, never an exception. The creation of the post is retried on a
    /// 429 only: a 5xx may come after LinkedIn created it. A 429 whose Retry-After asks for more than
    /// <see cref="MaxRetryAfter"/> is not retried at all, rather than called back too early.
    /// </summary>
    internal static bool ShouldRetry(Outcome<HttpResponseMessage> outcome, ResilienceContext context)
    {
        if (outcome.Result is not { } response)
        {
            return false;
        }

        bool createsPost = context.GetRequestMessage()?.Options.TryGetValue(CreatesPost, out bool creates) == true && creates;
        return response.StatusCode switch
        {
            HttpStatusCode.TooManyRequests => RetryAfter(response) is not { } wait || wait <= MaxRetryAfter,
            >= HttpStatusCode.InternalServerError => !createsPost,
            _ => false
        };
    }

    private static TimeSpan? RetryAfter(HttpResponseMessage response) =>
        response.Headers.RetryAfter switch
        {
            { Delta: { } delta } => delta,
            { Date: { } date } => date - DateTimeOffset.UtcNow,
            _ => null
        };

    private async Task<Result<ImageUpload>> InitializeUploadAsync(string accessToken, string author, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = Rest(HttpMethod.Post, InitializeUploadEndpoint, accessToken);
        request.Content = JsonContent.Create(new { initializeUploadRequest = new { owner = author } });

        using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return Result.Failure<ImageUpload>(Refusal(InitializeStep, response.StatusCode));
        }

        InitializeUploadResponse? body = await response.Content.ReadFromJsonAsync<InitializeUploadResponse>(cancellationToken);
        if (string.IsNullOrWhiteSpace(body?.Value?.Image) || string.IsNullOrWhiteSpace(body.Value.UploadUrl))
        {
            LogUnexpected(logger, InitializeStep, "value.image or value.uploadUrl");
            return Result.Failure<ImageUpload>(LinkedInErrors.UnexpectedResponse("value.image or value.uploadUrl"));
        }

        LogImageInitialized(logger, body.Value.Image);
        return new ImageUpload(body.Value.Image, body.Value.UploadUrl);
    }

    private async Task<Result<string>> UploadAsync(
        string accessToken,
        string uploadUrl,
        ReadOnlyMemory<byte> png,
        CancellationToken cancellationToken)
    {
        // The token goes with the upload (the Images API asks for it): only ever to an https address of LinkedIn.
        if (!Uri.TryCreate(uploadUrl, UriKind.Absolute, out Uri? target) || !IsLinkedIn(target))
        {
            LogUploadAddressRefused(logger, target?.Host ?? "invalid");
            return Result.Failure<string>(LinkedInErrors.UnexpectedResponse("upload address on linkedin.com"));
        }

        using var request = new HttpRequestMessage(HttpMethod.Put, target);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = new ReadOnlyMemoryContent(png);

        using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return Result.Failure<string>(Refusal(UploadStep, response.StatusCode));
        }

        return string.Empty;
    }

    private async Task<Result<string>> WaitUntilAvailableAsync(string accessToken, string image, CancellationToken cancellationToken)
    {
        LinkedInOptions linkedIn = options.Value;
        int attempts = Math.Clamp(
            linkedIn.ImageAvailabilityAttempts,
            LinkedInOptions.MinImageAvailabilityAttempts,
            LinkedInOptions.MaxImageAvailabilityAttempts);
        var delay = TimeSpan.FromTicks(Math.Clamp(
            linkedIn.ImageAvailabilityDelay.Ticks,
            0,
            LinkedInOptions.MaxImageAvailabilityDelay.Ticks));
        string url = $"{ImagesEndpoint}/{Uri.EscapeDataString(image)}";

        string? status = null;
        for (int attempt = 1; attempt <= attempts; attempt++)
        {
            if (attempt > 1)
            {
                await Task.Delay(delay, cancellationToken);
            }

            using HttpRequestMessage request = Rest(HttpMethod.Get, url, accessToken);
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                // The Images API: a token with w_member_social only cannot read rest/images through the versioned
                // gateway. The status stays unknown: wait a fixed delay for the processing, then post.
                int seconds = Math.Clamp(linkedIn.ImageReadyFallbackDelaySeconds, 0, LinkedInOptions.MaxImageReadyFallbackDelaySeconds);
                LogImageStatusUnreadable(logger, image, seconds);
                await Task.Delay(TimeSpan.FromSeconds(seconds), cancellationToken);
                return image;
            }

            if (!response.IsSuccessStatusCode)
            {
                return Result.Failure<string>(Refusal(StatusStep, response.StatusCode));
            }

            status = (await response.Content.ReadFromJsonAsync<ImageResponse>(cancellationToken))?.Status;
            if (status == "AVAILABLE")
            {
                LogImageAvailable(logger, image, attempt);
                return image;
            }

            if (status == "PROCESSING_FAILED")
            {
                LogImageFailed(logger, image);
                return Result.Failure<string>(LinkedInErrors.ImageProcessingFailed);
            }
        }

        LogImageNotAvailable(logger, image, attempts, status ?? "unknown");
        return Result.Failure<string>(LinkedInErrors.ImageNotAvailable(attempts, status));
    }

    private async Task<Result<string>> CreatePostAsync(string accessToken, string body, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = Rest(HttpMethod.Post, PostsEndpoint, accessToken);
        request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        request.Options.Set(CreatesPost, true);

        try
        {
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode >= HttpStatusCode.InternalServerError)
            {
                // A 5xx may come after the post was created: it is never sent again.
                LogPostOutcomeUnknown(logger, $"status {(int)response.StatusCode}");
                return Result.Failure<string>(LinkedInErrors.PostOutcomeUnknown(
                    string.Create(CultureInfo.InvariantCulture, $"status {(int)response.StatusCode}")));
            }

            if (!response.IsSuccessStatusCode)
            {
                return Result.Failure<string>(Refusal(CreateStep, response.StatusCode));
            }

            if (!response.Headers.TryGetValues("x-restli-id", out IEnumerable<string>? ids) ||
                ids.FirstOrDefault() is not { Length: > 0 } postUrn)
            {
                LogPostOutcomeUnknown(logger, "no x-restli-id header");
                return Result.Failure<string>(LinkedInErrors.PostOutcomeUnknown("no x-restli-id header"));
            }

            LogPostCreated(logger, postUrn);
            return postUrn;
        }
        catch (Exception exception) when (IsLost(exception, cancellationToken))
        {
            // Sent, maybe received: the answer is lost. Never sent again, so that nothing is posted twice.
            LogPostOutcomeUnknown(logger, exception.GetType().Name);
            return Result.Failure<string>(LinkedInErrors.PostOutcomeUnknown(exception.GetType().Name));
        }
    }

    // Runs one step before the creation of the post: a lost answer there is harmless, the step is simply failed.
    private async Task<Result<T>> TryStepAsync<T>(string step, Func<Task<Result<T>>> run, CancellationToken cancellationToken)
    {
        try
        {
            return await run();
        }
        catch (Exception exception) when (IsLost(exception, cancellationToken) || exception is JsonException)
        {
            LogUnreachable(logger, step, exception.GetType().Name);
            return Result.Failure<T>(LinkedInErrors.Unreachable);
        }
    }

    private HttpRequestMessage Rest(HttpMethod method, string url, string accessToken)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Add("LinkedIn-Version", options.Value.ApiVersion);
        request.Headers.Add("X-Restli-Protocol-Version", RestliProtocolVersion);
        return request;
    }

    private Error Refusal(string step, HttpStatusCode status)
    {
        LogRefused(logger, step, (int)status);
        return (int)status switch
        {
            401 => LinkedInErrors.TokenRefused(step),
            429 => LinkedInErrors.RateLimited(step),
            >= 500 => LinkedInErrors.ServerError(step, (int)status),
            _ => LinkedInErrors.Refused(step, (int)status)
        };
    }

    private static bool IsLinkedIn(Uri address) =>
        address.Scheme == Uri.UriSchemeHttps &&
        (address.Host.Equals("linkedin.com", StringComparison.OrdinalIgnoreCase) ||
         address.Host.EndsWith(".linkedin.com", StringComparison.OrdinalIgnoreCase));

    // Network errors and timeouts (the HTTP client's or Polly's); never the cancellation of the caller.
    private static bool IsLost(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or TimeoutRejectedException
        || exception is TaskCanceledException && !cancellationToken.IsCancellationRequested;

    [LoggerMessage(Level = LogLevel.Information, Message = "LinkedIn image {ImageUrn} registered for upload")]
    private static partial void LogImageInitialized(ILogger logger, string imageUrn);

    [LoggerMessage(Level = LogLevel.Information, Message = "LinkedIn image {ImageUrn} available after {Attempts} checks")]
    private static partial void LogImageAvailable(ILogger logger, string imageUrn, int attempts);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn could not process the image {ImageUrn} (PROCESSING_FAILED)")]
    private static partial void LogImageFailed(ILogger logger, string imageUrn);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn image {ImageUrn} not available after {Attempts} checks (last status {Status})")]
    private static partial void LogImageNotAvailable(ILogger logger, string imageUrn, int attempts, string status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LinkedIn image {ImageUrn}: image status not readable (403), fallback delay of {Seconds} s before posting")]
    private static partial void LogImageStatusUnreadable(ILogger logger, string imageUrn, int seconds);

    [LoggerMessage(Level = LogLevel.Information, Message = "LinkedIn post created: {PostUrn}")]
    private static partial void LogPostCreated(ILogger logger, string postUrn);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn post sent but its answer is unknown ({Reason}): not sent again")]
    private static partial void LogPostOutcomeUnknown(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn refused {Step} with status {Status}")]
    private static partial void LogRefused(ILogger logger, string step, int status);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn could not be reached on {Step} ({Exception})")]
    private static partial void LogUnreachable(ILogger logger, string step, string exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn answered on {Step} without {Field}")]
    private static partial void LogUnexpected(ILogger logger, string step, string field);

    [LoggerMessage(Level = LogLevel.Error, Message = "The upload address of the image is not an https address of LinkedIn (host {Host}): nothing sent")]
    private static partial void LogUploadAddressRefused(ILogger logger, string host);

    private sealed record ImageUpload(string Image, string UploadUrl);

    private sealed record InitializeUploadResponse([property: JsonPropertyName("value")] UploadValue? Value);

    private sealed record UploadValue(
        [property: JsonPropertyName("image")] string? Image,
        [property: JsonPropertyName("uploadUrl")] string? UploadUrl);

    private sealed record ImageResponse([property: JsonPropertyName("status")] string? Status);
}

using DotDojo.Modules.Diffusion.Application.Abstractions.Publishing;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;

/// <summary>
/// The dry run: logs the request that would go to <c>POST /rest/posts</c>, with its version headers and its body,
/// and writes the image and the body to "Diffusion:LinkedIn:DryRunOutputDirectory". No HTTP client, no token: the
/// authorization header does not exist here.
/// </summary>
internal sealed partial class DryRunPublisher(IOptions<LinkedInOptions> options, ILogger<DryRunPublisher> logger)
    : IDryRunPublisher
{
    internal const string PostsEndpoint = "https://api.linkedin.com/rest/posts";
    internal const string RestliProtocolVersion = "2.0.0";

    public async Task RecordAsync(LinkedInPostDraft post, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(post);

        LinkedInOptions linkedIn = options.Value;
        string folder = linkedIn.OutputDirectory;
        Directory.CreateDirectory(folder);

        string body = post.RequestBody();
        string image = Path.Combine(folder, $"{post.FileName}.png");
        string request = Path.Combine(folder, $"{post.FileName}.json");

        await File.WriteAllBytesAsync(image, post.Image, cancellationToken);
        await File.WriteAllTextAsync(request, body, cancellationToken);

        LogDryRun(logger, post.Day, PostsEndpoint, linkedIn.ApiVersion, RestliProtocolVersion, body, image);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "LinkedIn dry run for {Day}, nothing sent: POST {Endpoint} with LinkedIn-Version {ApiVersion} and " +
                  "X-Restli-Protocol-Version {RestliVersion}, body {Body}; image written to {ImagePath}")]
    private static partial void LogDryRun(
        ILogger logger,
        DateOnly day,
        string endpoint,
        string apiVersion,
        string restliVersion,
        string body,
        string imagePath);
}

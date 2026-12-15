using DotDojo.Modules.Diffusion.Application.Abstractions.Publishing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;

/// <summary>
/// The settings the management page reads for its « Dry run » and « Publish for real » buttons: <c>Diffusion:LinkedIn:Enabled</c> and
/// <c>Diffusion:LinkedIn:Language</c>, and the public address of the site (<c>DotDojo:PublicBaseUrl</c>, read as plain
/// configuration, as the job does).
/// </summary>
internal sealed class PublicationSettings(IOptions<LinkedInOptions> options, IConfiguration configuration)
    : IPublicationSettings
{
    public bool Enabled => options.Value.Enabled;

    public string Language => options.Value.Language;

    public Uri PublicBaseUrl => PublicBaseUrlOf(configuration);

    /// <summary>The public address of the site, or <see cref="PublishQuestionOfTheDayJob.DefaultPublicBaseUrl"/>.</summary>
    internal static Uri PublicBaseUrlOf(IConfiguration configuration) =>
        new(
            configuration[PublishQuestionOfTheDayJob.PublicBaseUrlKey] is { Length: > 0 } url
                ? url
                : PublishQuestionOfTheDayJob.DefaultPublicBaseUrl,
            UriKind.Absolute);
}

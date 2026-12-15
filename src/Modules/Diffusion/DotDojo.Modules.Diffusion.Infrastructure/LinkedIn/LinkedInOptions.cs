using System.Globalization;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using Microsoft.Extensions.Options;
using Quartz;

namespace DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;

/// <summary>
/// The settings of <c>Diffusion:LinkedIn</c>. Off by default; once on, a dry run by default. <see cref="ClientId"/>
/// and <see cref="ClientSecret"/> come from the environment only (<c>Diffusion__LinkedIn__ClientId</c>,
/// <c>Diffusion__LinkedIn__ClientSecret</c>), never from a file of the repository.
/// </summary>
internal sealed class LinkedInOptions
{
    public const string Section = "Diffusion:LinkedIn";

    /// <summary>Tuesday and Thursday at 08:30 (Quartz cron: seconds, minutes, hours, day, month, weekday).</summary>
    public const string DefaultSchedule = "0 30 8 ? * TUE,THU";

    /// <summary>Every day at 08:00.</summary>
    public const string DefaultExpiryCheckSchedule = "0 0 8 * * ?";

    public const string DefaultTimeZone = "Europe/Brussels";

    /// <summary>The monthly version of the LinkedIn API (header <c>LinkedIn-Version</c>), AAAAMM.</summary>
    public const string DefaultApiVersion = "202611";

    /// <summary>The folder of the dry runs when none is set: a subfolder of the temporary folder.</summary>
    public static readonly string DefaultDryRunOutputDirectory = Path.Combine(Path.GetTempPath(), "dotdojo-diffusion");

    /// <summary>The switch: off, the job is not even scheduled.</summary>
    public bool Enabled { get; set; }

    /// <summary>On (the default), the job prepares the post, logs it and writes the image, and sends nothing.</summary>
    public bool DryRun { get; set; } = true;

    public string Schedule { get; set; } = DefaultSchedule;

    public string TimeZone { get; set; } = DefaultTimeZone;

    public string Language { get; set; } = Languages.French;

    public string ApiVersion { get; set; } = DefaultApiVersion;

    /// <summary>Where a dry run writes the image and the request; empty for <see cref="DefaultDryRunOutputDirectory"/>.</summary>
    public string DryRunOutputDirectory { get; set; } = string.Empty;

    /// <summary>
    /// The daily check of the token expiry (Quartz cron, in <see cref="TimeZone"/>): 08:00 by default, before the
    /// posts of 08:30.
    /// </summary>
    public string ExpiryCheckSchedule { get; set; } = DefaultExpiryCheckSchedule;

    /// <summary>
    /// The callback address declared in the LinkedIn app; empty for
    /// <c>http://localhost:{Diffusion:Management:Port}/diffusion/linkedin/callback</c>, reached through an SSH tunnel.
    /// </summary>
    public string RedirectUri { get; set; } = string.Empty;

    /// <summary>
    /// How many times the status of an uploaded image is read before giving up (the post then fails), between
    /// <see cref="MinImageAvailabilityAttempts"/> and <see cref="MaxImageAvailabilityAttempts"/>.
    /// </summary>
    public int ImageAvailabilityAttempts { get; set; } = 10;

    /// <summary>The wait between two reads of the image status, at most <see cref="MaxImageAvailabilityDelay"/>.</summary>
    public TimeSpan ImageAvailabilityDelay { get; set; } = TimeSpan.FromSeconds(3);

    /// <summary>
    /// The fixed wait before posting when LinkedIn refuses to read the image status (403: a token with
    /// <c>w_member_social</c> only), between 0 and <see cref="MaxImageReadyFallbackDelaySeconds"/> seconds.
    /// </summary>
    public int ImageReadyFallbackDelaySeconds { get; set; } = 10;

    public const int MaxImageReadyFallbackDelaySeconds = 120;

    public const int MinImageAvailabilityAttempts = 1;

    public const int MaxImageAvailabilityAttempts = 60;

    public static readonly TimeSpan MaxImageAvailabilityDelay = TimeSpan.FromSeconds(60);

    /// <summary>The identifier of the LinkedIn app, read from the environment only.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>The secret of the LinkedIn app, read from the environment only and never logged.</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>True when both the identifier and the secret of the LinkedIn app are set.</summary>
    public bool HasClientCredentials =>
        !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);

    public string OutputDirectory =>
        string.IsNullOrWhiteSpace(DryRunOutputDirectory) ? DefaultDryRunOutputDirectory : DryRunOutputDirectory;

    /// <summary>The time zone of <see cref="Schedule"/>; throws when the system does not know it.</summary>
    public TimeZoneInfo ScheduleTimeZone => TimeZoneInfo.FindSystemTimeZoneById(TimeZone);

    /// <summary>Never prints the client identifier nor the secret.</summary>
    public override string ToString() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"Enabled={Enabled}, DryRun={DryRun}, Schedule={Schedule}, TimeZone={TimeZone}, Language={Language}, ApiVersion={ApiVersion}, ExpiryCheckSchedule={ExpiryCheckSchedule}, ImageAvailabilityAttempts={ImageAvailabilityAttempts}, ImageAvailabilityDelay={ImageAvailabilityDelay}, ImageReadyFallbackDelaySeconds={ImageReadyFallbackDelaySeconds}, Credentials={(HasClientCredentials ? "set" : "missing")}");
}

/// <summary>Checks <c>Diffusion:LinkedIn</c> at start-up, once it is enabled: a wrong value stops the host.</summary>
internal sealed class LinkedInOptionsValidator : IValidateOptions<LinkedInOptions>
{
    public ValidateOptionsResult Validate(string? name, LinkedInOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!options.Enabled)
        {
            return ValidateOptionsResult.Success;
        }

        List<string> failures = [];
        if (!CronExpression.IsValidExpression(options.Schedule))
        {
            failures.Add($"Diffusion:LinkedIn:Schedule is not a Quartz cron expression: '{options.Schedule}'.");
        }

        if (!CronExpression.IsValidExpression(options.ExpiryCheckSchedule))
        {
            failures.Add($"Diffusion:LinkedIn:ExpiryCheckSchedule is not a Quartz cron expression: '{options.ExpiryCheckSchedule}'.");
        }

        if (options.RedirectUri.Length > 0 && !Uri.TryCreate(options.RedirectUri, UriKind.Absolute, out _))
        {
            failures.Add($"Diffusion:LinkedIn:RedirectUri must be an absolute address: '{options.RedirectUri}'.");
        }

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZone, out _))
        {
            failures.Add($"Diffusion:LinkedIn:TimeZone is not a time zone of this system: '{options.TimeZone}'.");
        }

        if (!Languages.IsSupported(options.Language))
        {
            failures.Add("Diffusion:LinkedIn:Language must be fr or en.");
        }

        if (options.ApiVersion.Length != 6 || !options.ApiVersion.All(char.IsAsciiDigit))
        {
            failures.Add("Diffusion:LinkedIn:ApiVersion must be a month written AAAAMM (yyyyMM).");
        }

        if (options.ImageAvailabilityAttempts is < LinkedInOptions.MinImageAvailabilityAttempts or > LinkedInOptions.MaxImageAvailabilityAttempts)
        {
            failures.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"Diffusion:LinkedIn:ImageAvailabilityAttempts must be between {LinkedInOptions.MinImageAvailabilityAttempts} and {LinkedInOptions.MaxImageAvailabilityAttempts}."));
        }

        if (options.ImageAvailabilityDelay < TimeSpan.Zero || options.ImageAvailabilityDelay > LinkedInOptions.MaxImageAvailabilityDelay)
        {
            failures.Add("Diffusion:LinkedIn:ImageAvailabilityDelay must be between 00:00:00 and 00:01:00.");
        }

        if (options.ImageReadyFallbackDelaySeconds is < 0 or > LinkedInOptions.MaxImageReadyFallbackDelaySeconds)
        {
            failures.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"Diffusion:LinkedIn:ImageReadyFallbackDelaySeconds must be between 0 and {LinkedInOptions.MaxImageReadyFallbackDelaySeconds}."));
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}

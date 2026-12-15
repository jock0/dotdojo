using System.Text.Json;
using DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;
using FluentAssertions;
using Microsoft.Extensions.Configuration;

namespace DotDojo.Modules.Diffusion.UnitTests.LinkedIn;

public class LinkedInOptionsTests
{
    private static readonly LinkedInOptionsValidator Validator = new();

    private static string ApiFolder { get; } = Path.Combine(FindRepositoryRoot(), "src", "API", "DotDojo.Api");

    [Fact]
    public void Defaults_Should_BeOff_ThenADryRun()
    {
        var options = new LinkedInOptions();

        options.Enabled.Should().BeFalse();
        options.DryRun.Should().BeTrue();
        options.Language.Should().Be("fr");
        options.TimeZone.Should().Be("Europe/Brussels");
        options.Schedule.Should().Be("0 30 8 ? * TUE,THU");
        options.OutputDirectory.Should().Be(LinkedInOptions.DefaultDryRunOutputDirectory);
    }

    [Theory]
    [InlineData(0, "00:00:03")]
    [InlineData(61, "00:00:03")]
    [InlineData(10, "-00:00:01")]
    [InlineData(10, "00:01:01")]
    public void TheWaitForTheImage_Should_StayBounded(int attempts, string delay)
    {
        var options = new LinkedInOptions
        {
            Enabled = true,
            ImageAvailabilityAttempts = attempts,
            ImageAvailabilityDelay = TimeSpan.Parse(delay, System.Globalization.CultureInfo.InvariantCulture)
        };

        Validator.Validate(null, options).Failed.Should().BeTrue();
        Validator.Validate(null, new LinkedInOptions { Enabled = true }).Succeeded.Should().BeTrue();
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(10, true)]
    [InlineData(120, true)]
    [InlineData(121, false)]
    public void TheFallbackDelayOfTheImage_Should_StayBounded(int seconds, bool valid)
    {
        var options = new LinkedInOptions { Enabled = true, ImageReadyFallbackDelaySeconds = seconds };

        Validator.Validate(null, options).Succeeded.Should().Be(valid);
        new LinkedInOptions().ImageReadyFallbackDelaySeconds.Should().Be(10);
    }

    [Fact]
    public void ThePublicationSettings_Should_ReadTheSwitch_TheLanguage_AndThePublicAddress()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["DotDojo:PublicBaseUrl"] = "https://example.org" })
            .Build();
        var settings = new PublicationSettings(
            Microsoft.Extensions.Options.Options.Create(new LinkedInOptions { Enabled = true, Language = "en" }),
            configuration);

        settings.Enabled.Should().BeTrue();
        settings.Language.Should().Be("en");
        settings.PublicBaseUrl.Should().Be(new Uri("https://example.org"));
        new PublicationSettings(
                Microsoft.Extensions.Options.Options.Create(new LinkedInOptions()),
                new ConfigurationBuilder().Build())
            .PublicBaseUrl.Should().Be(new Uri("https://dotdojo.maconsult.ltd"));
    }

    [Fact]
    public void TheModuleFile_Should_KeepDiffusionOff_AndInDryRun()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(ApiFolder, "modules.diffusion.json"))
            .Build();

        LinkedInOptions options = configuration.GetSection(LinkedInOptions.Section).Get<LinkedInOptions>()!;

        options.Enabled.Should().BeFalse();
        options.DryRun.Should().BeTrue();
        Validator.Validate(null, new LinkedInOptions
        {
            Enabled = true,
            Schedule = options.Schedule,
            TimeZone = options.TimeZone,
            Language = options.Language,
            ApiVersion = options.ApiVersion
        }).Succeeded.Should().BeTrue();
    }

    [Fact]
    public void NoSettingsFile_Should_HoldASecret()
    {
        // ClientId, ClientSecret and the Brevo key come from the environment only.
        foreach (string file in Directory.GetFiles(ApiFolder, "*.json"))
        {
            using var json = JsonDocument.Parse(File.ReadAllText(file));
            string[] names = [.. Names(json.RootElement)];

            names.Should().NotContain(["ClientId", "ClientSecret", "ApiKey"], file);
        }
    }

    [Fact]
    public void ToString_Should_NeverPrintTheSecrets()
    {
        var options = new LinkedInOptions { ClientId = "client-id-value", ClientSecret = "client-secret-value" };

        options.ToString().Should().NotContain("client-id-value").And.NotContain("client-secret-value");
    }

    [Fact]
    public void ADisabledDiffusion_Should_NotBeChecked()
    {
        Validator.Validate(null, new LinkedInOptions { Enabled = false, Schedule = "never", Language = "de" })
            .Succeeded.Should().BeTrue();
    }

    [Theory]
    [InlineData("Schedule", "every tuesday")]
    [InlineData("TimeZone", "Europe/Nowhere")]
    [InlineData("Language", "de")]
    [InlineData("ApiVersion", "2026-11")]
    [InlineData("ExpiryCheckSchedule", "every day")]
    [InlineData("RedirectUri", "diffusion/linkedin/callback")]
    public void AnEnabledDiffusion_Should_RefuseAWrongSetting(string setting, string value)
    {
        var options = new LinkedInOptions { Enabled = true };
        typeof(LinkedInOptions).GetProperty(setting)!.SetValue(options, value);

        Microsoft.Extensions.Options.ValidateOptionsResult result = Validator.Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain($"Diffusion:LinkedIn:{setting}");
    }

    private static IEnumerable<string> Names(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                yield return property.Name;
                foreach (string name in Names(property.Value))
                {
                    yield return name;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (string name in element.EnumerateArray().SelectMany(Names))
            {
                yield return name;
            }
        }
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);

        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "DotDojo.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("DotDojo.slnx not found above the test folder");
    }
}

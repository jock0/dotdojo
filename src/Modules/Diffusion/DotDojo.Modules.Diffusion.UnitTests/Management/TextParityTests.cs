using System.Collections;
using System.Globalization;
using System.Resources;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using DotDojo.Modules.Diffusion.Presentation.Management;
using FluentAssertions;

namespace DotDojo.Modules.Diffusion.UnitTests.Management;

/// <summary>Every visible text exists in French and in English, and the two say it with the same placeholders.</summary>
public class TextParityTests
{
    public static TheoryData<string> Resources => new()
    {
        "DotDojo.Modules.Diffusion.Presentation.Management.ManagementTexts",
        "DotDojo.Modules.Diffusion.Application.LinkedIn.AlertTemplates"
    };

    [Theory]
    [MemberData(nameof(Resources))]
    public void FrenchAndEnglish_Should_HaveTheSameTexts_AndTheSamePlaceholders(string baseName)
    {
        var manager = new ResourceManager(
            baseName,
            baseName.Contains("Presentation", StringComparison.Ordinal)
                ? typeof(LinkedInManagement).Assembly
                : typeof(LinkedInAlerts).Assembly);

        Dictionary<string, string> english = Texts(manager, CultureInfo.InvariantCulture);
        Dictionary<string, string> french = Texts(manager, CultureInfo.GetCultureInfo("fr"));

        english.Should().NotBeEmpty();
        french.Keys.Should().BeEquivalentTo(english.Keys);
        foreach ((string key, string text) in english)
        {
            Placeholders(french[key]).Should().BeEquivalentTo(Placeholders(text), key);
            french[key].Should().NotBe(text, $"{key} is translated");
        }
    }

    private static Dictionary<string, string> Texts(ResourceManager manager, CultureInfo culture)
    {
        ResourceSet set = manager.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!;
        return set.Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);
    }

    private static string[] Placeholders(string text) =>
        [.. System.Text.RegularExpressions.Regex.Matches(text, @"\{(\d+)").Select(m => m.Groups[1].Value).Distinct().Order()];
}

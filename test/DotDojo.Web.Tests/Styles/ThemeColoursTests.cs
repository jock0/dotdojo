using System.Globalization;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace DotDojo.Web.Tests.Styles;

/// <summary>
/// The colour themes of wwwroot/app.css: every theme defines every colour, and the writing on the family tints, on the
/// call to action and in the family words reaches WCAG AA (4.5:1) in each of them.
/// </summary>
public sealed partial class ThemeColoursTests
{
    private static readonly string[] Families = ["langage", "donnees", "architecture", "pratiques", "scrum"];

    private static readonly Dictionary<string, Dictionary<string, string>> Themes = ReadThemes();

    [Fact]
    public void EveryTheme_Should_DefineEveryColour()
    {
        Themes.Keys.Should().BeEquivalentTo("dojo", "gruvbox-light", "gruvbox-dark", "dracula");
        foreach ((string theme, Dictionary<string, string> colours) in Themes)
        {
            colours.Keys.Should().BeEquivalentTo(Themes["dojo"].Keys, $"the theme {theme} sets its own value of each");
        }
    }

    [Fact]
    public void Writing_Should_ReachAA_InEveryTheme()
    {
        List<(string Text, string Ground)> pairs =
        [
            ("sur-cta", "cta"),
            ("cta", "blanc"),
            ("cta", "fond"),
            ("accent", "fond"),
            ("accent", "blanc"),
            ("accent", "encart"),
            ("bleu", "fond"),
            ("bleu", "blanc"),
            ("blanc", "bleu"),
            ("gris", "fond"),
            ("gris", "blanc"),
            ("encre", "blanc"),
        ];
        foreach (string family in Families)
        {
            pairs.Add(("sur-famille", $"fam-{family}"));
            pairs.Add(($"fam-{family}-texte", "blanc"));
            pairs.Add(($"fam-{family}-texte", "fond"));
            pairs.Add(($"fam-{family}-texte", "encart"));
        }

        List<string> failures = [];
        foreach ((string theme, Dictionary<string, string> colours) in Themes)
        {
            foreach ((string text, string ground) in pairs)
            {
                double ratio = Contrast(colours[text], colours[ground]);
                if (ratio < 4.5)
                {
                    failures.Add(string.Create(CultureInfo.InvariantCulture, $"{theme}: --{text} on --{ground} {ratio:F2}"));
                }
            }
        }

        failures.Should().BeEmpty();
    }

    // The default theme on :root, then each data-theme block over it.
    private static Dictionary<string, Dictionary<string, string>> ReadThemes()
    {
        string css = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Web", "DotDojo.Web", "wwwroot", "app.css"));
        Dictionary<string, Dictionary<string, string>> themes = [];
        foreach (Match block in ThemeBlock().Matches(css))
        {
            string name = block.Groups["name"].Success ? block.Groups["name"].Value : "dojo";
            themes[name] = ColourToken().Matches(block.Groups["body"].Value)
                .ToDictionary(m => m.Groups["token"].Value, m => m.Groups["hex"].Value, StringComparer.Ordinal);
        }

        return themes;
    }

    private static double Contrast(string first, string second)
    {
        double a = Luminance(first);
        double b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    // Relative luminance of WCAG 2: sRGB channels made linear, weighted.
    private static double Luminance(string hex)
    {
        double Channel(int start)
        {
            double c = int.Parse(hex.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(0) + 0.7152 * Channel(2) + 0.0722 * Channel(4);
    }

    private static string RepositoryRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "DotDojo.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("DotDojo.slnx not found above the test folder");
    }

    [GeneratedRegex("""^:root(?:\[data-theme="(?<name>[\w-]+)"\])?\s*\{(?<body>.*?)^\}""", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex ThemeBlock();

    [GeneratedRegex("--(?<token>[\\w-]+):\\s*#(?<hex>[0-9A-Fa-f]{6});")]
    private static partial Regex ColourToken();
}

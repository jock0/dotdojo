using System.Text.Json.Nodes;
using DotDojo.Web.Api;
using DotDojo.Web.QuestionImage;
using DotDojo.Web.Tests.Abstractions;
using FluentAssertions;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace DotDojo.Web.Tests.QuestionImage;

/// <summary>
/// The image of a post: drawn by the same engine as the image endpoint, landscape unless the engine recommends the
/// square, with the theme as the site writes it.
/// </summary>
public sealed class QuestionPostImagesTests
{
    private const string Site = "dotdojo.maconsult.ltd";

    private static readonly DateOnly Day = new(2026, 12, 15);

    private readonly FakeDojoApi _api = new();

    [Fact]
    public async Task AShortQuestion_Should_BeDrawnInLandscape_WithItsThemeInTheLanguageAsked()
    {
        _api.QuestionOfTheDay = FakeDojoApi.OneAnswer with { ThemeCode = "dotnet.async" };

        QuestionPostImage? fr = await Images().DrawAsync(Day, "fr");
        QuestionPostImage? en = await Images().DrawAsync(Day, "en");

        fr!.IsSquare.Should().BeFalse();
        fr.ThemeCode.Should().Be("dotnet.async");
        fr.ThemeLabel.Should().Be("Async et tâches");
        fr.Level.Should().Be("Medior");
        en!.ThemeLabel.Should().Be("Async and tasks");
        Size(fr.Png).Should().Be((1200, 627));
    }

    [Fact]
    public async Task AQuestionTooLongForTheLandscape_Should_BeDrawnSquare()
    {
        // The question of the bank whose statement shrinks the most in landscape, below its readable size: the
        // endpoint sends it with the carre-recommande hint (as in QuestionCardLayoutTests).
        _api.QuestionOfTheDay = PublishedQuestions()
            .MinBy(q => QuestionCardLayout.Compute(QuestionImageContent.From(q, "fr", Site), QuestionImageFormat.Landscape).Statement.Size)!;
        DrawnCard landscape = QuestionCardDrawing.Draw(_api.QuestionOfTheDay, "fr", Site, QuestionImageFormat.Landscape);

        QuestionPostImage? image = await Images().DrawAsync(Day, "fr");

        landscape.IsSquareRecommended.Should().BeTrue("the endpoint would send the carre-recommande hint");
        image!.IsSquare.Should().BeTrue();
        Size(image.Png).Should().Be((1080, 1080));
    }

    [Fact]
    public async Task AnEmptyBank_Should_GiveNoImage()
    {
        _api.QuestionOfTheDay = null;

        (await Images().DrawAsync(Day, "fr")).Should().BeNull();
    }

    private QuestionPostImages Images() => new(_api, Options.Create(new PublicSite()));

    private static (int Width, int Height) Size(ReadOnlyMemory<byte> png)
    {
        using var bitmap = SKBitmap.Decode(png.ToArray());
        return (bitmap.Width, bitmap.Height);
    }

    private static IEnumerable<QuestionView> PublishedQuestions()
    {
        string folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "DotDojo.slnx")))
        {
            folder = Path.GetDirectoryName(folder) ?? throw new InvalidOperationException("DotDojo.slnx not found");
        }

        foreach (string file in Directory.GetFiles(Path.Combine(folder, "content", "questions"), "*.json"))
        {
            foreach (JsonNode question in JsonNode.Parse(File.ReadAllText(file))!.AsArray()
                .Select(q => q!)
                .Where(q => q["status"]!.GetValue<string>() == "published"))
            {
                yield return new QuestionView(
                    question["id"]!.GetValue<string>(),
                    question["level"]!.GetValue<string>(),
                    question["type"]!.GetValue<string>() == "multiple",
                    question["correct"]!.AsArray().Count,
                    TextOf(question["statement"]!),
                    [.. question["options"]!.AsArray().Select(o => new OptionView(o!["key"]!.GetValue<string>(), TextOf(o)))],
                    Path.GetFileNameWithoutExtension(file));
            }
        }
    }

    private static Text TextOf(JsonNode node) =>
        new(node["en"]!.GetValue<string>(), node["fr"]?.GetValue<string>() ?? string.Empty);
}

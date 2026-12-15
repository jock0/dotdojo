using System.Text.Json.Nodes;
using DotDojo.Web.Api;
using DotDojo.Web.QuestionImage;
using FluentAssertions;
using SkiaSharp;

namespace DotDojo.Web.Tests.QuestionImage;

/// <summary>
/// The layout of the card: every text it draws, nothing else; everything inside the card; the largest size that fits,
/// an ellipsis only in last resort. Checked on every published question of the bank, in both languages and formats.
/// </summary>
public sealed class QuestionCardLayoutTests
{
    private const string Site = "dotdojo.maconsult.ltd";

    private static readonly QuestionView Short = new(
        "dotnet.csharp-0001",
        "Junior",
        HasSeveralAnswers: false,
        AnswerCount: 1,
        new Text("What does a record class add?", "Qu'apporte un record class ?"),
        [
            new("C", new("Value equality", "L'égalité par valeur")),
            new("A", new("Nothing", "Rien")),
            new("D", new("Immutability", "L'immuabilité")),
            new("B", new("A stack", "Une pile"))
        ]);

    [Theory]
    [InlineData("paysage")]
    [InlineData("carre")]
    public void Layout_Should_DrawTheCard_AndNothingElse(string format)
    {
        var layout = QuestionCardLayout.Compute(QuestionImageContent.From(Short, "fr", Site), QuestionImageFormat.Of(format)!);

        layout.Texts.Should().Equal(
            "Question du jour",
            "Junior",
            "Qu'apporte un record class ?",
            "A", "L'égalité par valeur",
            "B", "Rien",
            "C", "L'immuabilité",
            "D", "Une pile",
            "Dot", "Dojo",
            "dotdojo.maconsult.ltd/question-du-jour");
        layout.Statement.Size.Should().Be(layout.Format.LargestStatement, "a short question takes the largest size");
        layout.IsTruncated.Should().BeFalse();
    }

    [Fact]
    public void Layout_Should_LetterTheOptionsByPosition_AsTheWidget()
    {
        var layout = QuestionCardLayout.Compute(QuestionImageContent.From(Short, "en", Site), QuestionImageFormat.Landscape);

        layout.Options.Select(o => o.Letter).Should().Equal("A", "B", "C", "D");
        layout.Options.Select(o => o.Text.Lines[0].Text).Should().Equal("Value equality", "Nothing", "Immutability", "A stack");
        layout.Texts.Last().Should().Be("dotdojo.maconsult.ltd/en/question-du-jour");
    }

    [Fact]
    public void Layout_Should_SayHowManyAnswers_ForAQuestionWithSeveral()
    {
        QuestionView several = Short with { HasSeveralAnswers = true, AnswerCount = 2 };

        QuestionCardLayout.Compute(QuestionImageContent.From(several, "fr", Site), QuestionImageFormat.Square)
            .AnswerCount!.Lines.Single().Text.Should().Be("2 réponses à cocher");
        QuestionCardLayout.Compute(QuestionImageContent.From(several, "en", Site), QuestionImageFormat.Square)
            .AnswerCount!.Lines.Single().Text.Should().Be("Pick 2 answers");
        QuestionCardLayout.Compute(QuestionImageContent.From(Short, "en", Site), QuestionImageFormat.Square)
            .AnswerCount.Should().BeNull();
    }

    [Theory]
    // The options are cut first: in the square, the whole statement then fits; in landscape, it is cut too.
    [InlineData("paysage", true)]
    [InlineData("carre", false)]
    public void Layout_Should_CutWithAnEllipsis_OnlyWhatCannotFit(string format, bool statementCut)
    {
        string sentence = string.Concat(Enumerable.Repeat("The outbox stores the event in the same transaction. ", 20));
        QuestionView huge = Short with
        {
            Statement = new Text(sentence + "Which design fixes both?", string.Empty),
            Options = [.. "ABCDE".Select(k => new OptionView(new string(k, 1), new Text(sentence, string.Empty)))]
        };

        var layout = QuestionCardLayout.Compute(QuestionImageContent.From(huge, "en", Site), QuestionImageFormat.Of(format)!);

        layout.IsTruncated.Should().BeTrue();
        layout.Statement.Size.Should().Be(layout.Format.SmallestStatement);
        layout.Statement.Lines[^1].Text.EndsWith(TextWrap.Ellipsis, StringComparison.Ordinal).Should().Be(statementCut);
        if (!statementCut)
        {
            string.Join(' ', layout.Statement.Lines.Select(l => l.Text)).Should().Be(huge.Statement.En.Trim());
        }

        layout.Options.Should().OnlyContain(o => o.Text.Lines.Count == 1 && o.Text.Lines[0].Text.EndsWith(TextWrap.Ellipsis));
        ShouldStayInsideTheCard(layout);
    }

    [Fact]
    public void Bank_Should_FitTheCard_WithoutCuts_InBothLanguagesAndFormats()
    {
        var problems = new List<string>();
        foreach (QuestionView question in PublishedQuestions())
        {
            foreach (string language in new[] { Languages.French, Languages.English })
            {
                foreach (QuestionImageFormat format in QuestionImageFormat.All)
                {
                    var layout = QuestionCardLayout.Compute(QuestionImageContent.From(question, language, Site), format);
                    if (layout.IsTruncated)
                    {
                        problems.Add($"{question.Id} {language} {format.Name}: cut");
                    }

                    ShouldStayInsideTheCard(layout);
                }
            }
        }

        // Joined so that the failure lists every question, not only the first one.
        string.Join(Environment.NewLine, problems).Should().BeEmpty("the bank fits the card at the smallest size or above");
    }

    [Fact]
    public void Fonts_Should_HaveAGlyph_ForEveryCharacterOfTheBank()
    {
        var characters = new HashSet<char>();
        foreach (QuestionView question in PublishedQuestions())
        {
            foreach (string language in new[] { Languages.French, Languages.English })
            {
                var content = QuestionImageContent.From(question, language, Site);
                characters.UnionWith(content.Statement);
                characters.UnionWith(content.Options.SelectMany(o => o));
            }
        }

        string missing = string.Concat(characters.Where(c =>
            !QuestionImageFonts.Covers(FontFace.SemiBold, new string(c, 1)) || !QuestionImageFonts.Covers(FontFace.ExtraBold, new string(c, 1))));

        missing.Should().BeEmpty("a character without a glyph would be drawn as an empty box");
    }

    private static void ShouldStayInsideTheCard(QuestionCardLayout layout)
    {
        float bottom = layout.Card.Bottom - layout.Border;
        layout.Options.Should().OnlyContain(o => layout.Body.Contains(o.Box) && o.Box.Bottom <= bottom);

        foreach (TextRun run in layout.Options.Select(o => o.Text).Append(layout.Statement))
        {
            using SKFont font = QuestionImageFonts.Font(run.Face, run.Size);
            foreach (TextLine line in run.Lines)
            {
                (line.X + font.MeasureText(line.Text)).Should().BeLessThanOrEqualTo(layout.Body.Right + 0.5f, line.Text);
                line.Baseline.Should().BeLessThanOrEqualTo(layout.Body.Bottom, line.Text);
            }
        }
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
                    [.. question["options"]!.AsArray().Select(o => new OptionView(o!["key"]!.GetValue<string>(), TextOf(o)))]);
            }
        }
    }

    private static Text TextOf(JsonNode node) =>
        new(node["en"]!.GetValue<string>(), node["fr"]?.GetValue<string>() ?? string.Empty);
}

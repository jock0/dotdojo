using System.Buffers.Binary;
using DotDojo.Web.Api;
using DotDojo.Web.QuestionImage;
using FluentAssertions;
using SkiaSharp;

namespace DotDojo.Web.Tests.QuestionImage;

/// <summary>
/// The drawing: a PNG of the size of the format, the same bytes for the same layout, and text broken like the
/// browser breaks it.
/// </summary>
public sealed class QuestionImageRendererTests
{
    private static readonly QuestionView Question = new(
        "dotnet.async-0001",
        "Senior",
        HasSeveralAnswers: true,
        AnswerCount: 2,
        new Text("Which calls block a thread?", "Quels appels bloquent un thread ?"),
        [new("A", new(".Result", ".Result")), new("B", new("await", "await")), new("C", new(".Wait()", ".Wait()"))]);

    [Theory]
    [InlineData("paysage", 1200, 627)]
    [InlineData("carre", 1080, 1080)]
    public void Render_Should_GiveAPng_OfTheSizeOfTheFormat(string format, int width, int height)
    {
        byte[] png = Render("fr", QuestionImageFormat.Of(format)!);

        png.AsSpan(0, 8).ToArray().Should().Equal(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A);
        // The first chunk, IHDR, holds the width and the height, big-endian.
        BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4)).Should().Be(width);
        BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4)).Should().Be(height);
    }

    [Fact]
    public void Render_Should_DrawOnlyTheLayout_TheSameBytesEachTime()
    {
        Render("fr", QuestionImageFormat.Landscape).Should().Equal(Render("fr", QuestionImageFormat.Landscape));
        Render("fr", QuestionImageFormat.Landscape).Should().NotEqual(Render("en", QuestionImageFormat.Landscape));
    }

    [Fact]
    public void Wrap_Should_BreakAtSpaces_ButKeepNoBreakSpaces()
    {
        using SKFont font = QuestionImageFonts.Font(FontFace.SemiBold, 20);
        float width = font.MeasureText("Quels appels bloquent");

        IReadOnlyList<string> lines = TextWrap.Lines("Quels appels bloquent un thread ?", font, width);

        lines.Should().Equal("Quels appels bloquent", "un thread ?");
    }

    [Fact]
    public void Wrap_Should_BreakAWordWiderThanTheLine()
    {
        using SKFont font = QuestionImageFonts.Font(FontFace.SemiBold, 20);
        float width = font.MeasureText("IEnumerable");

        IReadOnlyList<string> lines = TextWrap.Lines("IEnumerable<KeyValuePair<string,int>>", font, width);

        lines.Should().HaveCountGreaterThan(2);
        string.Concat(lines).Should().Be("IEnumerable<KeyValuePair<string,int>>");
        lines.Should().OnlyContain(line => font.MeasureText(line) <= width);
    }

    [Fact]
    public void Truncate_Should_EndWithAnEllipsis_ThatFits()
    {
        using SKFont font = QuestionImageFonts.Font(FontFace.SemiBold, 20);
        float width = font.MeasureText("one two three four");
        IReadOnlyList<string> lines = TextWrap.Lines("one two three four, five six seven eight nine ten", font, width);

        IReadOnlyList<string> kept = TextWrap.Truncate(lines, 1, font, width);

        lines[0].Should().Be("one two three", "\"four,\" with its comma no longer fits");
        kept.Should().Equal("one two three" + TextWrap.Ellipsis);
        font.MeasureText(kept[0]).Should().BeLessThanOrEqualTo(width);
        TextWrap.Truncate(lines, lines.Count, font, width).Should().BeSameAs(lines);
    }

    [Fact]
    public void Fonts_Should_LackTheArrow_WhichIsReplaced()
    {
        QuestionImageFonts.Covers(FontFace.SemiBold, "→").Should().BeFalse("the latin subset has no arrow");
        QuestionImageFonts.Drawable("IEnumerable<T> → IList<T>").Should().Be("IEnumerable<T> -> IList<T>");
        QuestionImageFonts.Covers(FontFace.SemiBold, "àéèêëîïôùûçœ«»… ").Should().BeTrue();
    }

    private static byte[] Render(string language, QuestionImageFormat format) =>
        QuestionImageRenderer.Render(
            QuestionCardLayout.Compute(QuestionImageContent.From(Question, language, "dotdojo.maconsult.ltd"), format));
}

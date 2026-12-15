using SkiaSharp;

namespace DotDojo.Web.QuestionImage;

/// <summary>
/// Draws a <see cref="QuestionCardLayout"/> into a PNG, in the colours of the Dojo theme (wwwroot/app.css): dotted
/// page, card with an ink border and a flat shadow, header band, options in rounded boxes, the black belt of the
/// logo. Draws only what the layout holds.
/// </summary>
internal static class QuestionImageRenderer
{
    private static readonly SKColor Page = SKColor.Parse("#F8FAFC");
    private static readonly SKColor Dot = SKColor.Parse("#D5DBE3");
    private static readonly SKColor Paper = SKColor.Parse("#FFFFFF");
    private static readonly SKColor Ink = SKColor.Parse("#0F172A");
    private static readonly SKColor Band = SKColor.Parse("#EEF2F6");
    private static readonly SKColor Muted = SKColor.Parse("#64748B");
    private static readonly SKColor Blue = SKColor.Parse("#0F75A0");
    private static readonly SKColor Belt = SKColor.Parse("#111111");

    /// <summary>The image of the layout, encoded as PNG.</summary>
    public static byte[] Render(QuestionCardLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        var info = new SKImageInfo(layout.Format.Width, layout.Format.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        SKCanvas canvas = surface.Canvas;

        DrawPage(canvas, layout);
        DrawCard(canvas, layout);
        DrawBelt(canvas, layout.HeaderLogo);
        DrawText(canvas, layout.Title, Ink);
        using (SKPaint pill = Fill(Ink))
        {
            canvas.DrawRoundRect(layout.LevelPill, layout.LevelPill.Height / 2, layout.LevelPill.Height / 2, pill);
        }

        DrawText(canvas, layout.Level, Page);
        DrawText(canvas, layout.Statement, Ink);
        if (layout.AnswerCount is { } count)
        {
            DrawText(canvas, count, Muted);
        }

        foreach (OptionBox option in layout.Options)
        {
            DrawOption(canvas, layout, option);
        }

        DrawBelt(canvas, layout.FooterLogo);
        DrawText(canvas, layout.BrandStart, Ink);
        DrawText(canvas, layout.BrandEnd, Blue);
        DrawText(canvas, layout.Address, Ink);

        using SKImage image = surface.Snapshot();
        using SKData png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    // The page of the site: its ground, dotted every 18 px as in the template.
    private static void DrawPage(SKCanvas canvas, QuestionCardLayout layout)
    {
        canvas.Clear(Page);
        float step = 18 * layout.Format.Unit;
        float radius = 1.4f * layout.Format.Unit;
        using SKPaint dot = Fill(Dot);
        for (float y = step / 2; y < layout.Format.Height; y += step)
        {
            for (float x = step / 2; x < layout.Format.Width; x += step)
            {
                canvas.DrawCircle(x, y, radius, dot);
            }
        }
    }

    private static void DrawCard(SKCanvas canvas, QuestionCardLayout layout)
    {
        SKRect card = layout.Card;
        using SKPaint ink = Fill(Ink);
        canvas.DrawRoundRect(Offset(card, layout.Shadow), layout.Radius, layout.Radius, ink);

        using SKPaint paper = Fill(Paper);
        canvas.DrawRoundRect(card, layout.Radius, layout.Radius, paper);

        // The header band follows the rounded corners of the card, then an ink line closes it.
        canvas.Save();
        using (var clip = new SKRoundRect(card, layout.Radius))
        {
            canvas.ClipRoundRect(clip, antialias: true);
        }

        using (SKPaint band = Fill(Band))
        {
            canvas.DrawRect(layout.Header, band);
        }

        canvas.DrawRect(new SKRect(card.Left, layout.Header.Bottom, card.Right, layout.Header.Bottom + layout.Border), ink);
        canvas.Restore();

        using SKPaint border = Stroke(Ink, layout.Border);
        float inset = layout.Border / 2;
        canvas.DrawRoundRect(Inflate(card, -inset), layout.Radius - inset, layout.Radius - inset, border);
    }

    private static void DrawOption(SKCanvas canvas, QuestionCardLayout layout, OptionBox option)
    {
        float inset = layout.Border / 2;
        SKRect box = Inflate(option.Box, -inset);
        using SKPaint paper = Fill(Paper);
        using SKPaint border = Stroke(Ink, layout.Border);
        canvas.DrawRoundRect(box, layout.OptionRadius, layout.OptionRadius, paper);
        canvas.DrawRoundRect(box, layout.OptionRadius, layout.OptionRadius, border);
        canvas.DrawCircle(option.KeyCentre, option.KeyRadius - inset, border);

        DrawText(canvas, option.Letters, Ink);
        DrawText(canvas, option.Text, Ink);
    }

    private static void DrawText(SKCanvas canvas, TextRun run, SKColor colour)
    {
        using SKFont font = QuestionImageFonts.Font(run.Face, run.Size);
        using SKPaint paint = Fill(colour);
        foreach (TextLine line in run.Lines)
        {
            canvas.DrawText(line.Text, line.X, line.Baseline, SKTextAlign.Left, font, paint);
        }
    }

    // The belt of the logo (Components/BeltIcon.razor, black belt), drawn in its 64 × 64 box scaled to the square.
    private static void DrawBelt(SKCanvas canvas, SKRect square)
    {
        canvas.Save();
        canvas.Translate(square.Left, square.Top);
        canvas.Scale(square.Width / 64);

        var loop = new SKRect(7, 11, 57, 37);
        using (SKPaint outline = Stroke(Ink, 10))
        using (SKPaint band = Stroke(Belt, 6.5f))
        {
            canvas.DrawOval(loop, outline);
            canvas.DrawOval(loop, band);
        }

        using SKPaint part = Fill(Belt);
        using SKPaint edge = Stroke(Ink, 2);
        edge.StrokeJoin = SKStrokeJoin.Round;
        foreach (string data in new[] { "M27 34 L17 59 L25 60 L31 37 Z", "M37 34 L47 59 L39 60 L33 37 Z" })
        {
            using var end = SKPath.ParseSvgPathData(data);
            canvas.DrawPath(end, part);
            canvas.DrawPath(end, edge);
        }

        var knot = SKRect.Create(23, 26, 18, 14);
        canvas.DrawRoundRect(knot, 4, 4, part);
        edge.StrokeWidth = 2.2f;
        canvas.DrawRoundRect(knot, 4, 4, edge);

        using SKPaint fold = Stroke(Ink.WithAlpha(140), 1.4f);
        canvas.DrawLine(28, 28, 36, 38, fold);
        canvas.Restore();
    }

    private static SKPaint Fill(SKColor colour) => new() { Color = colour, IsAntialias = true, Style = SKPaintStyle.Fill };

    private static SKPaint Stroke(SKColor colour, float width) =>
        new() { Color = colour, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width };

    private static SKRect Offset(SKRect rect, float by) => new(rect.Left + by, rect.Top + by, rect.Right + by, rect.Bottom + by);

    private static SKRect Inflate(SKRect rect, float by) => new(rect.Left - by, rect.Top - by, rect.Right + by, rect.Bottom + by);
}

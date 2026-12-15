using SkiaSharp;

namespace DotDojo.Web.QuestionImage;

/// <summary>A line of text to draw, from the left of its first letter, on its baseline.</summary>
internal sealed record TextLine(string Text, float X, float Baseline);

/// <summary>Lines of text in one face and size.</summary>
internal sealed record TextRun(FontFace Face, float Size, IReadOnlyList<TextLine> Lines);

/// <summary>An option of the question: its box, its letter in a circle, its text.</summary>
internal sealed record OptionBox(SKRect Box, string Letter, SKPoint KeyCentre, float KeyRadius, TextRun Letters, TextRun Text);

/// <summary>
/// Where every part of the card goes, computed before anything is drawn, so that tests can read it: the card of the
/// question as in the template of the page (header with the belt, the title and the level; statement; options A to
/// D), the footer with the DotDojo logo and the address. The texts take the largest size at which the question fits,
/// in the preferred number of columns, then in the other. Failing that, at the smallest size of the format, the
/// options are cut to three lines, then two, then one, with an ellipsis; the statement, which is the question, is cut
/// last (<see cref="IsTruncated"/>).
/// </summary>
internal sealed class QuestionCardLayout
{
    private const float OptionRatio = 0.85f;
    private const float StatementLineHeight = 1.28f;
    private const float OptionLineHeight = 1.3f;
    private const float SizeStep = 1f;

    private QuestionCardLayout(QuestionImageFormat format)
    {
        Format = format;
        float u = format.Unit;
        Border = 3 * u;
        Radius = 18 * u;
        Shadow = 8 * u;
        OptionRadius = 14 * u;

        float footerBottom = format.Height - 24 * u;
        float footerTop = footerBottom - 44 * u;
        Footer = new SKRect(format.Margin, footerTop, format.Width - format.Margin, footerBottom);
        Card = new SKRect(format.Margin, format.Top, format.Width - format.Margin - Shadow, footerTop - 20 * u - Shadow);
        Header = new SKRect(Card.Left, Card.Top, Card.Right, Card.Top + 68 * u);
        Body = new SKRect(
            Card.Left + Border + 28 * u,
            Header.Bottom + Border + 22 * u,
            Card.Right - Border - 28 * u,
            Card.Bottom - Border - 22 * u);
    }

    /// <summary>The format the layout is for.</summary>
    public QuestionImageFormat Format { get; }

    /// <summary>The width of the ink lines: card, header, options, letters.</summary>
    public float Border { get; }

    /// <summary>The radius of the corners of the card.</summary>
    public float Radius { get; }

    /// <summary>The offset of the flat shadow of the card, right and down.</summary>
    public float Shadow { get; }

    /// <summary>The radius of the corners of an option.</summary>
    public float OptionRadius { get; }

    /// <summary>The card, without its shadow.</summary>
    public SKRect Card { get; }

    /// <summary>The band at the top of the card.</summary>
    public SKRect Header { get; }

    /// <summary>The room for the statement and the options.</summary>
    public SKRect Body { get; }

    /// <summary>The band under the card: logo and name on the left, address on the right.</summary>
    public SKRect Footer { get; }

    /// <summary>The square of the belt in the header.</summary>
    public SKRect HeaderLogo { get; private set; }

    /// <summary>The title of the card.</summary>
    public TextRun Title { get; private set; } = Empty;

    /// <summary>The pill of the level, on the right of the header.</summary>
    public SKRect LevelPill { get; private set; }

    /// <summary>The level, in its pill.</summary>
    public TextRun Level { get; private set; } = Empty;

    /// <summary>The statement.</summary>
    public TextRun Statement { get; private set; } = Empty;

    /// <summary>How many answers to pick, for a question with several; otherwise null.</summary>
    public TextRun? AnswerCount { get; private set; }

    /// <summary>The options, in the order of the day.</summary>
    public IReadOnlyList<OptionBox> Options { get; private set; } = [];

    /// <summary>The square of the belt in the footer.</summary>
    public SKRect FooterLogo { get; private set; }

    /// <summary>"Dot", in ink, then <see cref="BrandEnd"/>.</summary>
    public TextRun BrandStart { get; private set; } = Empty;

    /// <summary>"Dojo", in blue, as in the header of the site.</summary>
    public TextRun BrandEnd { get; private set; } = Empty;

    /// <summary>The address of the page, on the right of the footer.</summary>
    public TextRun Address { get; private set; } = Empty;

    /// <summary>The number of columns of options.</summary>
    public int Columns { get; private set; }

    /// <summary>True when a text had to be cut with an ellipsis.</summary>
    public bool IsTruncated { get; private set; }

    /// <summary>
    /// True when the statement had to go below the readable size of the format to fit
    /// (<see cref="QuestionImageFormat.ReadableStatement"/>, 22 px in landscape): the square shows it larger.
    /// </summary>
    public bool IsSquareRecommended => Format.ReadableStatement is { } readable && Statement.Size < readable;

    /// <summary>Every text the image draws, in drawing order: nothing else reaches the picture.</summary>
    public IEnumerable<string> Texts =>
        new[] { Title, Level, Statement }
            .Concat(AnswerCount is null ? [] : [AnswerCount])
            .Concat(Options.SelectMany(o => new[] { o.Letters, o.Text }))
            .Concat([BrandStart, BrandEnd, Address])
            .SelectMany(run => run.Lines)
            .Select(line => line.Text);

    private static TextRun Empty { get; } = new(FontFace.Regular, 0, []);

    /// <summary>Lays out the card of the question in the format.</summary>
    public static QuestionCardLayout Compute(QuestionImageContent content, QuestionImageFormat format)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(format);

        var layout = new QuestionCardLayout(format);
        layout.PlaceHeader(content);
        layout.PlaceFooter(content);
        layout.PlaceBody(layout.Fit(content));

        return layout;
    }

    // The preferred number of columns at the largest size at which everything fits, then the other number; failing
    // both, the smallest size with texts cut.
    private Plan Fit(QuestionImageContent content)
    {
        foreach (int columns in Format.Columns)
        {
            for (float size = Format.LargestStatement; size >= Format.SmallestStatement; size -= SizeStep)
            {
                var plan = Plan.Make(this, content, size, columns, int.MaxValue, int.MaxValue);
                if (plan.Height <= Body.Height)
                {
                    return plan;
                }
            }
        }

        // The statement is the question: the options are cut first, down to one line each, before it is.
        foreach (int optionLines in new[] { 3, 2, 1 })
        {
            foreach (int columns in Format.Columns)
            {
                var plan = Plan.Make(this, content, Format.SmallestStatement, columns, optionLines, int.MaxValue);
                if (plan.Height <= Body.Height)
                {
                    return plan;
                }
            }
        }

        int preferred = Format.Columns[0];
        var oneLine = Plan.Make(this, content, Format.SmallestStatement, preferred, 1, int.MaxValue);
        float room = Body.Height - (oneLine.Height - oneLine.StatementHeight);
        int statementLines = Math.Max(1, (int)MathF.Floor(room / oneLine.StatementLeading));

        return Plan.Make(this, content, Format.SmallestStatement, preferred, 1, statementLines);
    }

    private void PlaceHeader(QuestionImageContent content)
    {
        float u = Format.Unit;
        float centre = Header.MidY;
        float logo = 40 * u;
        HeaderLogo = SKRect.Create(Header.Left + Border + 20 * u, centre - logo / 2, logo, logo);
        Title = SingleLine(FontFace.Title, 26 * u, content.Title, HeaderLogo.Right + 12 * u, centre);

        float levelSize = 18 * u;
        float padding = 14 * u;
        using SKFont levelFont = QuestionImageFonts.Font(FontFace.ExtraBold, levelSize);
        float pillWidth = levelFont.MeasureText(content.Level) + 2 * padding;
        float pillHeight = 34 * u;
        float pillRight = Header.Right - Border - 20 * u;
        LevelPill = new SKRect(pillRight - pillWidth, centre - pillHeight / 2, pillRight, centre + pillHeight / 2);
        Level = SingleLine(FontFace.ExtraBold, levelSize, content.Level, LevelPill.Left + padding, centre);
    }

    private void PlaceFooter(QuestionImageContent content)
    {
        float u = Format.Unit;
        float centre = Footer.MidY;
        float logo = 44 * u;
        FooterLogo = SKRect.Create(Footer.Left, centre - logo / 2, logo, logo);

        float brandSize = 28 * u;
        BrandStart = SingleLine(FontFace.Title, brandSize, "Dot", FooterLogo.Right + 10 * u, centre);
        using SKFont brandFont = QuestionImageFonts.Font(FontFace.Title, brandSize);
        BrandEnd = SingleLine(FontFace.Title, brandSize, "Dojo", BrandStart.Lines[0].X + brandFont.MeasureText("Dot"), centre);

        float addressSize = 21 * u;
        using SKFont addressFont = QuestionImageFonts.Font(FontFace.SemiBold, addressSize);
        Address = SingleLine(
            FontFace.SemiBold,
            addressSize,
            content.Address,
            Footer.Right - addressFont.MeasureText(content.Address),
            centre);
    }

    private void PlaceBody(Plan plan)
    {
        Columns = plan.Columns;
        IsTruncated = plan.IsTruncated;

        // The content sits in the middle of the room left: a short question does not leave the bottom empty.
        float top = Body.Top + MathF.Max(0, (Body.Height - plan.Height) / 2);

        Statement = Block(FontFace.ExtraBold, plan.StatementSize, plan.StatementLines, Body.Left, top, plan.StatementLeading);
        top += plan.StatementHeight;

        if (plan.AnswerCount is { } count)
        {
            top += plan.CountGap;
            AnswerCount = Block(FontFace.SemiBold, plan.OptionSize, [count], Body.Left, top, plan.OptionLeading);
            top += plan.OptionLeading;
        }

        top += plan.OptionsGap;
        float columnWidth = plan.ColumnWidth(Body.Width);
        var options = new List<OptionBox>();
        foreach (IGrouping<int, int> row in Enumerable.Range(0, plan.OptionLines.Count).GroupBy(i => i / plan.Columns))
        {
            float rowHeight = row.Max(plan.BoxHeight);
            foreach (int index in row)
            {
                float left = Body.Left + index % plan.Columns * (columnWidth + plan.ColumnGap);
                var box = new SKRect(left, top, left + columnWidth, top + rowHeight);
                var key = new SKPoint(box.Left + Border + plan.OptionPadding + plan.KeyRadius, box.MidY);
                string letter = QuestionImageContent.Letter(index);

                IReadOnlyList<string> lines = plan.OptionLines[index];
                float textTop = box.MidY - lines.Count * plan.OptionLeading / 2;
                float textLeft = key.X + plan.KeyRadius + plan.KeyGap;
                options.Add(new OptionBox(
                    box,
                    letter,
                    key,
                    plan.KeyRadius,
                    Centred(FontFace.ExtraBold, plan.OptionSize * 0.9f, letter, key),
                    Block(FontFace.SemiBold, plan.OptionSize, lines, textLeft, textTop, plan.OptionLeading)));
            }

            top += rowHeight + plan.RowGap;
        }

        Options = options;
    }

    // Lines from a top, each in a band of its leading, the glyphs in the middle of the band.
    private static TextRun Block(FontFace face, float size, IReadOnlyList<string> lines, float left, float top, float leading)
    {
        using SKFont font = QuestionImageFonts.Font(face, size);
        SKFontMetrics metrics = font.Metrics;
        float inBand = (leading - (metrics.Descent - metrics.Ascent)) / 2 - metrics.Ascent;

        return new TextRun(face, size, [.. lines.Select((text, i) => new TextLine(text, left, top + i * leading + inBand))]);
    }

    // One line whose capitals sit in the middle of the height given: a title, a level, a letter.
    private static TextRun SingleLine(FontFace face, float size, string text, float left, float middle)
    {
        using SKFont font = QuestionImageFonts.Font(face, size);
        return new TextRun(face, size, [new TextLine(text, left, middle + font.Metrics.CapHeight / 2)]);
    }

    private static TextRun Centred(FontFace face, float size, string text, SKPoint centre)
    {
        using SKFont font = QuestionImageFonts.Font(face, size);
        float left = centre.X - font.MeasureText(text) / 2;
        return new TextRun(face, size, [new TextLine(text, left, centre.Y + font.Metrics.CapHeight / 2)]);
    }

    /// <summary>The texts broken into lines at one size, and the height they take.</summary>
    private sealed record Plan(
        float StatementSize,
        float OptionSize,
        int Columns,
        IReadOnlyList<string> StatementLines,
        string? AnswerCount,
        List<IReadOnlyList<string>> OptionLines,
        bool IsTruncated,
        float Unit,
        float Border)
    {
        public float StatementLeading => StatementSize * StatementLineHeight;

        public float OptionLeading => OptionSize * OptionLineHeight;

        public float StatementHeight => StatementLines.Count * StatementLeading;

        public float KeyRadius => OptionSize * 0.78f;

        public float KeyGap => 14 * Unit;

        public float OptionPadding => 14 * Unit;

        public float OptionPaddingY => 10 * Unit;

        public float RowGap => 12 * Unit;

        public float ColumnGap => 16 * Unit;

        public float CountGap => 6 * Unit;

        public float OptionsGap => 18 * Unit;

        public float Height
        {
            get
            {
                int rows = (OptionLines.Count + Columns - 1) / Columns;
                float options = Enumerable.Range(0, rows)
                    .Sum(row => Enumerable.Range(row * Columns, Math.Min(Columns, OptionLines.Count - row * Columns)).Max(BoxHeight));

                return StatementHeight
                    + (AnswerCount is null ? 0 : CountGap + OptionLeading)
                    + OptionsGap
                    + options
                    + Math.Max(0, rows - 1) * RowGap;
            }
        }

        public float ColumnWidth(float width) => (width - (Columns - 1) * ColumnGap) / Columns;

        // The room left for the text of an option, between the letter and the right border.
        public float TextWidth(float width) =>
            ColumnWidth(width) - 2 * (Border + OptionPadding) - 2 * KeyRadius - KeyGap;

        public float BoxHeight(int index) =>
            MathF.Max(OptionLines[index].Count * OptionLeading, 2 * KeyRadius) + 2 * (OptionPaddingY + Border);

        public static Plan Make(
            QuestionCardLayout layout,
            QuestionImageContent content,
            float statementSize,
            int columns,
            int optionLines,
            int statementLines)
        {
            float optionSize = MathF.Round(statementSize * OptionRatio);
            var empty = new Plan(statementSize, optionSize, columns, [], content.AnswerCount, [], false, layout.Format.Unit, layout.Border);
            using SKFont statementFont = QuestionImageFonts.Font(FontFace.ExtraBold, statementSize);
            using SKFont optionFont = QuestionImageFonts.Font(FontFace.SemiBold, optionSize);

            float width = layout.Body.Width;
            float textWidth = empty.TextWidth(width);

            IReadOnlyList<string> statement = TextWrap.Lines(content.Statement, statementFont, width);
            IReadOnlyList<string> shortStatement = TextWrap.Truncate(statement, statementLines, statementFont, width);
            bool truncated = shortStatement.Count < statement.Count;

            var options = new List<IReadOnlyList<string>>();
            foreach (string option in content.Options)
            {
                IReadOnlyList<string> lines = TextWrap.Lines(option, optionFont, textWidth);
                IReadOnlyList<string> kept = TextWrap.Truncate(lines, optionLines, optionFont, textWidth);
                truncated |= kept.Count < lines.Count;
                options.Add(kept);
            }

            return empty with { StatementLines = shortStatement, OptionLines = options, IsTruncated = truncated };
        }
    }
}

using SkiaSharp;

namespace DotDojo.Web.QuestionImage;

/// <summary>
/// Breaks a text into lines no wider than a width, like the browser: at ordinary spaces (a no-break space keeps
/// "jour ?" together), and anywhere inside a word wider than the line (a long generic type), as
/// <c>overflow-wrap: anywhere</c> does in the widget.
/// </summary>
internal static class TextWrap
{
    /// <summary>The ellipsis that ends a text cut short.</summary>
    public const string Ellipsis = "…";

    /// <summary>The lines of the text in this font, none wider than <paramref name="width"/>.</summary>
    public static IReadOnlyList<string> Lines(string text, SKFont font, float width)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(font);

        var lines = new List<string>();
        foreach (string paragraph in text.Split('\n'))
        {
            string current = string.Empty;
            foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string candidate = current.Length == 0 ? word : $"{current} {word}";
                if (font.MeasureText(candidate) <= width)
                {
                    current = candidate;
                    continue;
                }

                if (current.Length > 0)
                {
                    lines.Add(current);
                }

                current = word;
                while (font.MeasureText(current) > width)
                {
                    int fit = Math.Max(1, LongestPrefix(current, font, width));
                    lines.Add(current[..fit]);
                    current = current[fit..];
                }
            }

            lines.Add(current);
        }

        return lines;
    }

    /// <summary>
    /// The first <paramref name="maxLines"/> lines; when some are left out, the last one kept ends with an ellipsis,
    /// after a whole word when there is room.
    /// </summary>
    public static IReadOnlyList<string> Truncate(IReadOnlyList<string> lines, int maxLines, SKFont font, float width)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLines, 1);

        if (lines.Count <= maxLines)
        {
            return lines;
        }

        string last = lines[maxLines - 1];
        while (last.Length > 0 && font.MeasureText(last + Ellipsis) > width)
        {
            int space = last.LastIndexOf(' ');
            last = space > 0 ? last[..space] : last[..^1];
        }

        // No mark of punctuation or space just before the ellipsis: "le modèle…", not "le modèle,…".
        last = last.TrimEnd(' ', ' ', ',', ';', ':', '.');

        return [.. lines.Take(maxLines - 1), last + Ellipsis];
    }

    private static int LongestPrefix(string word, SKFont font, float width)
    {
        int fit = 0;
        while (fit < word.Length && font.MeasureText(word[..(fit + 1)]) <= width)
        {
            fit++;
        }

        return fit;
    }
}

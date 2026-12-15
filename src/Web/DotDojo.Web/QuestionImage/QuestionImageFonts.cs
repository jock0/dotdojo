using SkiaSharp;

namespace DotDojo.Web.QuestionImage;

/// <summary>The faces of the image, in the weights of the site.</summary>
internal enum FontFace
{
    /// <summary>Inter 400: the address in the footer.</summary>
    Regular,

    /// <summary>Inter 600: the options and the count of answers.</summary>
    SemiBold,

    /// <summary>Inter 800: the statement, the letters and the level.</summary>
    ExtraBold,

    /// <summary>Plus Jakarta Sans 800: the title of the card and the DotDojo name.</summary>
    Title
}

/// <summary>
/// The fonts of the image, embedded in the assembly (QuestionImage/Fonts, SIL Open Font License): the server needs
/// none installed. They are the files the site serves (Inter, latin subset) and Plus Jakarta Sans, decompressed from
/// WOFF2 to TrueType, which Skia reads. Loaded once for the process.
/// </summary>
internal static class QuestionImageFonts
{
    // The latin subset of the fonts has no arrow: the bank writes one in a chain of types (IEnumerable<T> → IList<T>).
    private static readonly Dictionary<char, string> Substitutes = new() { ['→'] = "->" };

    private static readonly Dictionary<FontFace, SKTypeface> Faces = new()
    {
        [FontFace.Regular] = Load("inter-latin-400-normal.ttf"),
        [FontFace.SemiBold] = Load("inter-latin-600-normal.ttf"),
        [FontFace.ExtraBold] = Load("inter-latin-800-normal.ttf"),
        [FontFace.Title] = Load("plus-jakarta-sans-latin-800-normal.ttf")
    };

    /// <summary>A font of the given face and size, antialiased, without hinting (the same shapes at every size).</summary>
    public static SKFont Font(FontFace face, float size) =>
        new(Faces[face], size) { Edging = SKFontEdging.Antialias, Subpixel = true, Hinting = SKFontHinting.None };

    /// <summary>The text with the characters the fonts lack replaced by a drawable equivalent.</summary>
    public static string Drawable(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!text.Any(Substitutes.ContainsKey))
        {
            return text;
        }

        return string.Concat(text.Select(c => Substitutes.TryGetValue(c, out string? substitute) ? substitute : new string(c, 1)));
    }

    /// <summary>True when every character of the text has a glyph in the face.</summary>
    public static bool Covers(FontFace face, string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        using SKFont font = Font(face, 12);
        return font.ContainsGlyphs(text);
    }

    private static SKTypeface Load(string file)
    {
        string name = $"DotDojo.Web.QuestionImage.Fonts.{file}";
        using Stream stream = typeof(QuestionImageFonts).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The font {name} is not embedded in DotDojo.Web.");
        using var data = SKData.Create(stream);

        return SKTypeface.FromData(data)
            ?? throw new InvalidOperationException($"Skia cannot read the font {name}.");
    }
}

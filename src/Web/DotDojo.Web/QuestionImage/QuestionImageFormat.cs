namespace DotDojo.Web.QuestionImage;

/// <summary>
/// A size of the image for LinkedIn and the measures of its card: landscape (1200 × 627, the link preview size) or
/// square (1080 × 1080). The chrome (borders, header, footer) grows with <see cref="Unit"/>; the texts take the largest
/// size, between <see cref="LargestStatement"/> and <see cref="SmallestStatement"/>, at which the question fits.
/// </summary>
internal sealed class QuestionImageFormat
{
    /// <summary>1200 × 627, the default: the size LinkedIn shows for a link or an image in landscape.</summary>
    public static readonly QuestionImageFormat Landscape = new()
    {
        Name = "paysage",
        Width = 1200,
        Height = 627,
        Unit = 1f,
        Margin = 40,
        Top = 30,
        LargestStatement = 34,
        SmallestStatement = 18,
        ReadableStatement = 22,
        // Two columns first: the four options then take two rows, which leaves the statement room.
        Columns = [2, 1]
    };

    /// <summary>1080 × 1080: a square post.</summary>
    public static readonly QuestionImageFormat Square = new()
    {
        Name = "carre",
        Width = 1080,
        Height = 1080,
        Unit = 1.2f,
        Margin = 48,
        Top = 48,
        LargestStatement = 46,
        SmallestStatement = 24,
        Columns = [1, 2]
    };

    /// <summary>Every format, by the name the address uses.</summary>
    public static IReadOnlyList<QuestionImageFormat> All { get; } = [Landscape, Square];

    /// <summary>The name in the address: <c>paysage</c> or <c>carre</c>.</summary>
    public required string Name { get; init; }

    /// <summary>The width of the image, in pixels.</summary>
    public required int Width { get; init; }

    /// <summary>The height of the image, in pixels.</summary>
    public required int Height { get; init; }

    /// <summary>The scale of the chrome: borders, header, footer, paddings.</summary>
    public required float Unit { get; init; }

    /// <summary>The space left and right of the card.</summary>
    public required float Margin { get; init; }

    /// <summary>The space above the card.</summary>
    public required float Top { get; init; }

    /// <summary>The size of the statement when the question is short.</summary>
    public required float LargestStatement { get; init; }

    /// <summary>The smallest size of the statement: below it, the texts are cut with an ellipsis instead.</summary>
    public required float SmallestStatement { get; init; }

    /// <summary>
    /// The smallest size of the statement still comfortable to read in a feed, when the other format would do better:
    /// 22 px in landscape, where a long question shrinks fast; none in the square, the format to fall back on.
    /// </summary>
    public float? ReadableStatement { get; init; }

    /// <summary>The numbers of columns of options to try, the preferred first.</summary>
    public required IReadOnlyList<int> Columns { get; init; }

    /// <summary>The format of a name, or <see langword="null"/> when no format has it.</summary>
    public static QuestionImageFormat? Of(string name) => All.FirstOrDefault(f => f.Name == name);
}

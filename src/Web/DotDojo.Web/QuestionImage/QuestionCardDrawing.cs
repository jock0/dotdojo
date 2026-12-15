using DotDojo.Web.Api;

namespace DotDojo.Web.QuestionImage;

/// <summary>A card drawn as PNG, with its format and whether the square would show the question larger.</summary>
internal sealed record DrawnCard(byte[] Png, QuestionImageFormat Format, bool IsSquareRecommended);

/// <summary>
/// The one place that turns a question into a PNG: texts, layout, drawing. The image endpoint draws the format asked;
/// a post takes the landscape, unless the layout recommends the square (<see cref="QuestionCardLayout.IsSquareRecommended"/>,
/// the <c>carre-recommande</c> hint of the endpoint).
/// </summary>
internal static class QuestionCardDrawing
{
    /// <summary>The card of <paramref name="question"/> in <paramref name="format"/>; <paramref name="address"/> has no scheme.</summary>
    public static DrawnCard Draw(QuestionView question, string language, string address, QuestionImageFormat format)
    {
        var layout = QuestionCardLayout.Compute(QuestionImageContent.From(question, language, address), format);
        return new DrawnCard(QuestionImageRenderer.Render(layout), format, layout.IsSquareRecommended);
    }

    /// <summary>
    /// The card of a post: landscape by default, square when the landscape would draw the statement below its
    /// readable size.
    /// </summary>
    public static DrawnCard DrawForPost(QuestionView question, string language, string address)
    {
        var content = QuestionImageContent.From(question, language, address);
        var landscape = QuestionCardLayout.Compute(content, QuestionImageFormat.Landscape);
        if (!landscape.IsSquareRecommended)
        {
            return new DrawnCard(QuestionImageRenderer.Render(landscape), QuestionImageFormat.Landscape, false);
        }

        var square = QuestionCardLayout.Compute(content, QuestionImageFormat.Square);
        return new DrawnCard(QuestionImageRenderer.Render(square), QuestionImageFormat.Square, square.IsSquareRecommended);
    }
}

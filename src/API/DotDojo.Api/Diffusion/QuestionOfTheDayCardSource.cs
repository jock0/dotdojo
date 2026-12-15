using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using DotDojo.Web.QuestionImage;

namespace DotDojo.Api.Diffusion;

/// <summary>
/// The image of the question of the day for Diffusion, drawn by the engine of the site, in memory. The host is the
/// only place that knows both sides: Diffusion references neither the user interface nor the Questions module.
/// </summary>
internal sealed class QuestionOfTheDayCardSource(QuestionPostImages images) : IQuestionOfTheDayCardSource
{
    public async Task<QuestionOfTheDayCard?> GetAsync(
        DateOnly day,
        string language,
        CancellationToken cancellationToken = default)
    {
        QuestionPostImage? image = await images.DrawAsync(day, language, cancellationToken);
        if (image is null)
        {
            return null;
        }

        CardFormat format = image.IsSquare ? CardFormat.Square : CardFormat.Landscape;
        return new QuestionOfTheDayCard(image.Png, image.ThemeCode, image.ThemeLabel, image.Level, format);
    }
}

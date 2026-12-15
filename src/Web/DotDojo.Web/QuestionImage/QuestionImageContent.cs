using System.Globalization;
using DotDojo.Web.Api;
using DotDojo.Web.Localization;

namespace DotDojo.Web.QuestionImage;

/// <summary>
/// Every text the image draws, in one language, already set for print (French no-break spaces, characters the fonts
/// lack replaced). Built from a <see cref="QuestionView"/>, which carries neither the right answers nor the
/// explanation: the image cannot show them.
/// </summary>
/// <param name="Title">The title of the card: « Question du jour ».</param>
/// <param name="Level">The level of the question, Junior to Expert.</param>
/// <param name="Statement">The statement.</param>
/// <param name="AnswerCount">For a question with several answers, how many to pick (never which); otherwise null.</param>
/// <param name="Options">The options, in the order of the day: the letter drawn is the position, as in the widget.</param>
/// <param name="Address">The address of the page, in the footer.</param>
internal sealed record QuestionImageContent(
    string Title,
    string Level,
    string Statement,
    string? AnswerCount,
    IReadOnlyList<string> Options,
    string Address)
{
    private static readonly Text PickCount = new("Pick {0} answers", "{0} réponses à cocher");

    /// <summary>The texts of the question in the language asked; <paramref name="siteAddress"/> has no scheme.</summary>
    public static QuestionImageContent From(QuestionView question, string language, string siteAddress)
    {
        ArgumentNullException.ThrowIfNull(question);

        string Print(Text text) => QuestionImageFonts.Drawable(Typography.Display(text, language));

        return new QuestionImageContent(
            UiText.QuestionOfTheDay.In(language),
            question.Level,
            Print(question.Statement),
            question.HasSeveralAnswers
                ? string.Format(CultureInfo.InvariantCulture, PickCount.In(language), question.AnswerCount)
                : null,
            [.. question.Options.Select(o => Print(o.Text))],
            language == Languages.English ? $"{siteAddress}/en/question-du-jour" : $"{siteAddress}/question-du-jour");
    }

    /// <summary>The letter of an option from its position: A, B, C…</summary>
    public static string Letter(int position) => new((char)('A' + position), 1);
}

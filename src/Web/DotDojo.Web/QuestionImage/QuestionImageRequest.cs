using System.Globalization;
using DotDojo.Web.Api;

namespace DotDojo.Web.QuestionImage;

/// <summary>
/// What <c>GET /question-du-jour/image?lang=fr|en&amp;format=paysage|carre&amp;date=AAAA-MM-JJ</c> asks for, once
/// checked: the day (UTC, like the widget), the language and the format.
/// </summary>
/// <param name="Day">The day of the question, today when the address gives none.</param>
/// <param name="Language">The language of the texts, <c>fr</c> by default.</param>
/// <param name="Format">The size of the image, landscape by default.</param>
internal sealed record QuestionImageRequest(DateOnly Day, string Language, QuestionImageFormat Format)
{
    /// <summary>The day DotDojo went online: no question of the day before it.</summary>
    public static readonly DateOnly FirstDay = new(2026, 12, 13);

    /// <summary>
    /// How far ahead an image can be asked for: posts are prepared a few weeks ahead, and the bank may change before
    /// a later day comes.
    /// </summary>
    public const int DaysAhead = 60;

    /// <summary>A past day stays in cache this long: only a change of the bank could change its question.</summary>
    public static readonly TimeSpan PastDayLifetime = TimeSpan.FromDays(1);

    /// <summary>
    /// Checks the parameters of the address; an absent one takes its default, a wrong one gives the message of the
    /// 400 answer.
    /// </summary>
    public static ApiResult<QuestionImageRequest> Parse(string? lang, string? format, string? date, DateOnly today)
    {
        string language = lang ?? Languages.French;
        if (language is not (Languages.French or Languages.English))
        {
            return ApiResult<QuestionImageRequest>.Failure("lang must be fr or en.");
        }

        QuestionImageFormat? size = format is null ? QuestionImageFormat.Landscape : QuestionImageFormat.Of(format);
        if (size is null)
        {
            return ApiResult<QuestionImageRequest>.Failure("format must be paysage or carre.");
        }

        DateOnly day = today;
        if (date is not null
            && !DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day))
        {
            return ApiResult<QuestionImageRequest>.Failure("date must be a day written AAAA-MM-JJ (yyyy-MM-dd).");
        }

        DateOnly last = today.AddDays(DaysAhead);
        if (day < FirstDay || day > last)
        {
            return ApiResult<QuestionImageRequest>.Failure(string.Create(
                CultureInfo.InvariantCulture,
                $"date must be between {FirstDay:yyyy-MM-dd} and {last:yyyy-MM-dd} ({DaysAhead} days ahead)."));
        }

        return ApiResult<QuestionImageRequest>.Success(new QuestionImageRequest(day, language, size));
    }

    /// <summary>
    /// Until when the image of this day holds, from <paramref name="now"/>. Today or later: until midnight in
    /// Brussels, and never past midnight UTC, when the widget takes the question of the next day (between midnight in
    /// Brussels and midnight UTC). A past day: <see cref="PastDayLifetime"/>.
    /// </summary>
    public DateTimeOffset ExpiresAt(DateTimeOffset now, TimeZoneInfo brussels)
    {
        ArgumentNullException.ThrowIfNull(brussels);

        var today = DateOnly.FromDateTime(now.UtcDateTime);
        if (Day < today)
        {
            return now + PastDayLifetime;
        }

        var nextUtcMidnight = new DateTimeOffset(today.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        DateTime nextLocalMidnight = TimeZoneInfo.ConvertTime(now, brussels).Date.AddDays(1);
        var nextBrusselsMidnight = new DateTimeOffset(nextLocalMidnight, brussels.GetUtcOffset(nextLocalMidnight));

        return nextBrusselsMidnight < nextUtcMidnight ? nextBrusselsMidnight : nextUtcMidnight;
    }

    /// <summary>The name of the file, for whoever saves the image: <c>dotdojo-question-du-jour-2026-12-15-fr-paysage.png</c>.</summary>
    public string FileName =>
        string.Create(CultureInfo.InvariantCulture, $"dotdojo-question-du-jour-{Day:yyyy-MM-dd}-{Language}-{Format.Name}.png");
}

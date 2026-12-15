using System.Globalization;
using DotDojo.Web.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace DotDojo.Web.QuestionImage;

/// <summary>
/// L'image de la question du jour pour LinkedIn (ADR 0013) : <c>GET /question-du-jour/image?lang=fr|en&amp;format=paysage|carre&amp;date=AAAA-MM-JJ</c>
/// rend un PNG de la carte de la question, sans la bonne réponse ni l'explication.
/// </summary>
public static class QuestionImageEndpoint
{
    /// <summary>
    /// The header that says the landscape image of a long question is drawn below the readable size
    /// (<see cref="QuestionCardLayout.IsSquareRecommended"/>): the image is served all the same.
    /// </summary>
    public const string HintHeader = "X-DotDojo-Hint";

    /// <summary>The value of <see cref="HintHeader"/>: the square format shows the question larger.</summary>
    public const string SquareRecommended = "carre-recommande";

    // The question changes at midnight UTC (the widget); the cache also stops at midnight in Brussels.
    private static readonly TimeZoneInfo Brussels =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Brussels", out TimeZoneInfo? zone) ? zone : TimeZoneInfo.Utc;

    /// <summary>
    /// La route <c>GET /question-du-jour/image</c> : 400 sur un paramètre invalide, 404 tant que la banque est vide ;
    /// l'image reste en mémoire et en cache HTTP jusqu'à minuit (Bruxelles) pour aujourd'hui, un jour pour une date
    /// passée. Un énoncé trop long pour le paysage y est dessiné quand même, avec l'en-tête
    /// <c>X-DotDojo-Hint: carre-recommande</c>.
    /// </summary>
    public static IEndpointConventionBuilder MapQuestionOfTheDayImage(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        return endpoints.MapGet("question-du-jour/image", ServeAsync).ExcludeFromDescription();
    }

    private static async Task<IResult> ServeAsync(
        string? lang,
        string? format,
        string? date,
        HttpContext context,
        IDojoApi api,
        IMemoryCache cache,
        TimeProvider clock,
        IOptions<PublicSite> site,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = clock.GetUtcNow();
        ApiResult<QuestionImageRequest> parsed =
            QuestionImageRequest.Parse(lang, format, date, DateOnly.FromDateTime(now.UtcDateTime));
        if (!parsed.IsSuccess)
        {
            return Results.Problem(parsed.Error, statusCode: StatusCodes.Status400BadRequest, title: "Invalid parameter");
        }

        QuestionImageRequest request = parsed.Value!;
        string key = string.Create(
            CultureInfo.InvariantCulture,
            $"question-image:{request.Day:yyyy-MM-dd}:{request.Language}:{request.Format.Name}");

        if (!cache.TryGetValue(key, out CachedImage? image) || image is null)
        {
            QuestionView? question = await api.GetQuestionOfTheDayAsync(request.Day, cancellationToken);
            if (question is null)
            {
                return Results.NotFound();
            }

            var content = QuestionImageContent.From(question, request.Language, site.Value.Address);
            var layout = QuestionCardLayout.Compute(content, request.Format);
            image = new CachedImage(
                QuestionImageRenderer.Render(layout),
                request.ExpiresAt(now, Brussels),
                layout.IsSquareRecommended);
            cache.Set(key, image, image.ExpiresAt);
        }

        long seconds = Math.Max(0, (long)(image.ExpiresAt - now).TotalSeconds);
        context.Response.Headers.CacheControl = string.Create(CultureInfo.InvariantCulture, $"public, max-age={seconds}");
        context.Response.Headers.ContentDisposition = $"inline; filename=\"{request.FileName}\"";
        if (image.IsSquareRecommended)
        {
            context.Response.Headers[HintHeader] = SquareRecommended;
        }

        return Results.File(image.Png, "image/png");
    }

    private sealed record CachedImage(byte[] Png, DateTimeOffset ExpiresAt, bool IsSquareRecommended);
}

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
    // The question changes at midnight UTC (the widget); the cache also stops at midnight in Brussels.
    private static readonly TimeZoneInfo Brussels =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Brussels", out TimeZoneInfo? zone) ? zone : TimeZoneInfo.Utc;

    /// <summary>
    /// La route <c>GET /question-du-jour/image</c> : 400 sur un paramètre invalide, 404 tant que la banque est vide ;
    /// l'image reste en mémoire et en cache HTTP jusqu'à minuit (Bruxelles) pour aujourd'hui, un jour pour une date
    /// passée.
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
        IOptions<SiteLinks> links,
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

            var content = QuestionImageContent.From(question, request.Language, links.Value.SiteAddress);
            image = new CachedImage(
                QuestionImageRenderer.Render(QuestionCardLayout.Compute(content, request.Format)),
                request.ExpiresAt(now, Brussels));
            cache.Set(key, image, image.ExpiresAt);
        }

        long seconds = Math.Max(0, (long)(image.ExpiresAt - now).TotalSeconds);
        context.Response.Headers.CacheControl = string.Create(CultureInfo.InvariantCulture, $"public, max-age={seconds}");
        context.Response.Headers.ContentDisposition = $"inline; filename=\"{request.FileName}\"";

        return Results.File(image.Png, "image/png");
    }

    private sealed record CachedImage(byte[] Png, DateTimeOffset ExpiresAt);
}

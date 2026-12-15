using System.Globalization;
using DotDojo.Common.Application.Caching;

namespace DotDojo.Modules.Questions.Application.Answers;

/// <summary>
/// The one cache of the totals of the counter, read by the HTTP API (<c>GET /api/widget/stats</c>) and by the page
/// rendered on the server alike, so that both show the same numbers. An answer makes every cached period stale at once:
/// the key carries a version, which the answer changes.
/// </summary>
internal static class QuestionOfTheDayStatsCache
{
    /// <summary>How long a period stays cached without a new answer.</summary>
    internal static readonly TimeSpan Expiration = TimeSpan.FromMinutes(5);

    private const string VersionKey = "questions:question-of-the-day-stats:version";

    // Longer than an entry: an entry never outlives the version it was stored under.
    private static readonly TimeSpan VersionExpiration = TimeSpan.FromDays(1);

    /// <summary>The key of a period that ends today, in the current version.</summary>
    internal static async Task<string> KeyAsync(ICacheService cache, DateOnly today, int days, CancellationToken cancellationToken)
    {
        string version = await cache.GetAsync<string>(VersionKey, cancellationToken) ?? "0";

        return string.Create(
            CultureInfo.InvariantCulture,
            $"questions:question-of-the-day-stats:{version}:{today:yyyy-MM-dd}:{days}");
    }

    /// <summary>Makes every cached period stale: called once an answer is stored.</summary>
    internal static Task InvalidateAsync(ICacheService cache, CancellationToken cancellationToken) =>
        cache.SetAsync(VersionKey, Guid.NewGuid().ToString("N"), VersionExpiration, cancellationToken);
}

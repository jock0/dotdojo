using System.Data.Common;
using Dapper;
using DotDojo.Common.Application.Data;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Progression.Domain.Belts;

namespace DotDojo.Modules.Progression.Application.Progress.GetProgress;

/// <summary>
/// Read side in SQL with Dapper (ADR 0006): window functions compute the readiness and the questions to
/// review directly from the answer log, in one round trip.
/// </summary>
internal sealed class GetProgressQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetProgressQuery, ProgressResponse>
{
    /// <summary>Nombre de dernières réponses d'un thème qui font le score de préparation.</summary>
    internal const int ReadinessWindow = 20;

    // Senior (3) and expert (4): one of them mastered is required for the black belt.
    private const int AdvancedPoints = 3;

    public async Task<Result<ProgressResponse>> Handle(GetProgressQuery request, CancellationToken cancellationToken)
    {
        const string sql =
            $"""
             WITH ranked AS (
                 SELECT theme_code,
                        is_correct,
                        ROW_NUMBER() OVER (PARTITION BY theme_code ORDER BY answered_on_utc DESC) AS recency
                 FROM progression.learner_answers
                 WHERE learner_id = @LearnerId
             )
             SELECT theme_code AS {nameof(ThemeRow.ThemeCode)},
                    COUNT(*) AS {nameof(ThemeRow.Answered)},
                    SUM(CASE WHEN is_correct = 1 THEN 1 ELSE 0 END) AS {nameof(ThemeRow.Correct)},
                    SUM(CASE WHEN recency <= @Window AND is_correct = 1 THEN 1 ELSE 0 END) * 100
                        / SUM(CASE WHEN recency <= @Window THEN 1 ELSE 0 END) AS {nameof(ThemeRow.ReadinessPercent)}
             FROM ranked
             GROUP BY theme_code
             ORDER BY theme_code;

             WITH latest AS (
                 SELECT question_id,
                        is_correct,
                        ROW_NUMBER() OVER (PARTITION BY question_id ORDER BY answered_on_utc DESC) AS recency
                 FROM progression.learner_answers
                 WHERE learner_id = @LearnerId
             )
             SELECT q.theme_code AS {nameof(BeltRow.ThemeCode)},
                    SUM(q.points) AS {nameof(BeltRow.TotalPoints)},
                    SUM(CASE WHEN l.is_correct = 1 THEN q.points ELSE 0 END) AS {nameof(BeltRow.MasteredPoints)},
                    MAX(CASE WHEN l.is_correct = 1 AND q.points >= @AdvancedPoints THEN 1 ELSE 0 END)
                        AS {nameof(BeltRow.AdvancedMastered)}
             FROM progression.questions q
             LEFT JOIN latest l ON l.question_id = q.question_id AND l.recency = 1
             WHERE q.is_active = 1
               AND q.theme_code IN (SELECT theme_code FROM progression.learner_answers WHERE learner_id = @LearnerId)
             GROUP BY q.theme_code;

             WITH latest AS (
                 SELECT question_id,
                        theme_code,
                        is_correct,
                        answered_on_utc,
                        ROW_NUMBER() OVER (PARTITION BY question_id ORDER BY answered_on_utc DESC) AS recency
                 FROM progression.learner_answers
                 WHERE learner_id = @LearnerId
             )
             SELECT question_id AS {nameof(QuestionToReviewResponse.QuestionId)},
                    theme_code AS {nameof(QuestionToReviewResponse.ThemeCode)},
                    answered_on_utc AS {nameof(QuestionToReviewResponse.LastAnsweredOnUtc)}
             FROM latest
             WHERE recency = 1 AND is_correct = 0
             ORDER BY answered_on_utc DESC;

             SELECT COUNT(*)
             FROM progression.completed_katas
             WHERE learner_id = @LearnerId;
             """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        await using SqlMapper.GridReader results = await connection.QueryMultipleAsync(
            new CommandDefinition(
                sql,
                new { request.LearnerId, Window = ReadinessWindow, AdvancedPoints },
                cancellationToken: cancellationToken));

        ThemeRow[] rows = [.. await results.ReadAsync<ThemeRow>()];
        var belts = (await results.ReadAsync<BeltRow>()).ToDictionary(b => b.ThemeCode);
        ThemeProgressResponse[] themes = [.. rows.Select(row => WithBelt(row, belts.GetValueOrDefault(row.ThemeCode)))];
        QuestionToReviewResponse[] toReview = [.. await results.ReadAsync<QuestionToReviewResponse>()];
        int katasCompleted = await results.ReadSingleAsync<int>();

        return new ProgressResponse(request.LearnerId, katasCompleted, themes, toReview);
    }

    // A theme whose questions have not reached Progression yet has no points: white belt, 0 %.
    private static ThemeProgressResponse WithBelt(ThemeRow row, BeltRow? belt)
    {
        int total = belt?.TotalPoints ?? 0;
        int mastered = belt?.MasteredPoints ?? 0;

        return new ThemeProgressResponse(
            row.ThemeCode,
            row.Answered,
            row.Correct,
            row.ReadinessPercent,
            BeltRule.MasteredPercent(mastered, total),
            BeltRule.For(mastered, total, belt?.AdvancedMastered == 1).ToString());
    }

    private sealed record ThemeRow(string ThemeCode, int Answered, int Correct, int ReadinessPercent);

    private sealed record BeltRow(string ThemeCode, int TotalPoints, int MasteredPoints, int AdvancedMastered);
}

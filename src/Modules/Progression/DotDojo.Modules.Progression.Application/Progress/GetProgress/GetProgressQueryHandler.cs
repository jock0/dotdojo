using System.Data.Common;
using Dapper;
using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Data;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;
using DotDojo.Modules.Progression.Domain.Grades;

namespace DotDojo.Modules.Progression.Application.Progress.GetProgress;

/// <summary>
/// Read side in SQL with Dapper (ADR 0006): window functions compute the readiness, the mastery and the questions to
/// review directly from the answer log, in one round trip. Belt and grades come from GradeBoard (ADR 0011).
/// </summary>
internal sealed class GetProgressQueryHandler(IDbConnectionFactory dbConnectionFactory, IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetProgressQuery, ProgressResponse>
{
    /// <summary>Nombre de dernières réponses d'un thème qui font le score de préparation.</summary>
    internal const int ReadinessWindow = 20;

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
             SELECT q.theme_code AS {nameof(ThemeLevelMastery.ThemeCode)},
                    q.points AS {nameof(ThemeLevelMastery.Points)},
                    COUNT(*) AS {nameof(ThemeLevelMastery.Questions)},
                    SUM(CASE WHEN l.is_correct = 1 THEN q.points ELSE 0 END) AS {nameof(ThemeLevelMastery.MasteredPoints)},
                    SUM(CASE WHEN l.is_correct = 1 THEN 1 ELSE 0 END) AS {nameof(ThemeLevelMastery.MasteredQuestions)}
             FROM progression.questions q
             LEFT JOIN latest l ON l.question_id = q.question_id AND l.recency = 1
             WHERE q.is_active = 1
             GROUP BY q.theme_code, q.points;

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

             SELECT a.theme_code AS {nameof(RecentAnswer.ThemeCode)},
                    q.points AS {nameof(RecentAnswer.Points)},
                    a.is_correct AS {nameof(RecentAnswer.IsCorrect)},
                    a.answered_on_utc AS {nameof(RecentAnswer.AnsweredOnUtc)}
             FROM progression.learner_answers a
             JOIN progression.questions q ON q.question_id = a.question_id
             WHERE a.learner_id = @LearnerId;

             SELECT session_id AS {nameof(GradeRow.SessionId)},
                    grade AS {nameof(GradeRow.Grade)},
                    passed AS {nameof(GradeRow.Passed)},
                    correct AS {nameof(GradeRow.Correct)},
                    total AS {nameof(GradeRow.Total)},
                    completed_on_utc AS {nameof(GradeRow.CompletedOnUtc)}
             FROM progression.grade_results
             WHERE learner_id = @LearnerId;
             """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();
        await using SqlMapper.GridReader results = await connection.QueryMultipleAsync(
            new CommandDefinition(
                sql,
                new { request.LearnerId, Window = ReadinessWindow },
                cancellationToken: cancellationToken));

        ThemeRow[] themeRows = [.. await results.ReadAsync<ThemeRow>()];
        ThemeLevelMastery[] mastery = [.. await results.ReadAsync<ThemeLevelMastery>()];
        QuestionToReviewResponse[] toReview = [.. await results.ReadAsync<QuestionToReviewResponse>()];
        int katasCompleted = await results.ReadSingleAsync<int>();
        RecentAnswer[] answers = [.. await results.ReadAsync<RecentAnswer>()];
        GradeResult[] grades =
        [
            .. (await results.ReadAsync<GradeRow>()).Select(g => GradeResult.Record(
                g.SessionId,
                request.LearnerId,
                Enum.Parse<Grade>(g.Grade),
                g.Passed,
                g.Correct,
                g.Total,
                g.CompletedOnUtc))
        ];

        ThemeProgressResponse[] themes =
        [
            .. themeRows.Select(row => new ThemeProgressResponse(
                row.ThemeCode,
                row.Answered,
                row.Correct,
                row.ReadinessPercent,
                GradeBoard.Percent(
                    mastery.Where(m => m.ThemeCode == row.ThemeCode).Sum(m => m.MasteredPoints),
                    mastery.Where(m => m.ThemeCode == row.ThemeCode).Sum(m => m.TotalPoints)),
                mastery.Where(m => m.ThemeCode == row.ThemeCode).Sum(m => m.MasteredQuestions),
                mastery.Where(m => m.ThemeCode == row.ThemeCode).Sum(m => m.Questions)))
        ];

        FamilyMasteryResponse[] families =
        [
            .. GradeBoard.FamilyMastery(mastery).Select(f => new FamilyMasteryResponse(
                f.Key.ToString(),
                f.Value,
                mastery.Where(m => ThemeFamilies.Of(m.ThemeCode) == f.Key).Sum(m => m.MasteredQuestions),
                mastery.Where(m => ThemeFamilies.Of(m.ThemeCode) == f.Key).Sum(m => m.Questions)))
        ];

        GradeResponse[] outlook =
        [
            .. GradeBoard.Outlook(mastery, answers, grades, dateTimeProvider.UtcNow).Select(g => new GradeResponse(
                g.Grade.ToString(),
                g.State.ToString(),
                g.PassPercent,
                g.ReadinessPercent,
                g.Ready,
                g.RetakeAvailableOnUtc,
                g.PriorityThemes,
                [.. g.FamiliesNeedingAnswers.Select(f => f.ToString())],
                [.. (g.Families ?? []).Select(f => new FamilyReadinessResponse(f.Family.ToString(), f.Weight, f.Answers, f.Percent))]))
        ];

        return new ProgressResponse(
            request.LearnerId,
            katasCompleted,
            GradeBoard.Belt(grades).ToString(),
            families,
            themes,
            outlook,
            toReview);
    }

    private sealed record ThemeRow(string ThemeCode, int Answered, int Correct, int ReadinessPercent);

    private sealed record GradeRow(
        Guid SessionId,
        string Grade,
        bool Passed,
        int Correct,
        int Total,
        DateTime CompletedOnUtc);
}

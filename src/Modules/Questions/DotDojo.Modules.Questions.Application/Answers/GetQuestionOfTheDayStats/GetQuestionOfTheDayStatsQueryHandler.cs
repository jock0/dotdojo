using DotDojo.Common.Application.Caching;
using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Application.Answers.AnswerQuestionOfTheDay;
using DotDojo.Modules.Questions.Application.Questions.GetQuestionOfTheDay;
using DotDojo.Modules.Questions.Domain.Answers;
using DotDojo.Modules.Questions.Domain.Questions;

namespace DotDojo.Modules.Questions.Application.Answers.GetQuestionOfTheDayStats;

internal sealed class GetQuestionOfTheDayStatsQueryHandler(
    IQuestionRepository questionRepository,
    IDailyAnswerCountRepository answerRepository,
    IDateTimeProvider clock,
    ICacheService cache)
    : IQueryHandler<GetQuestionOfTheDayStatsQuery, QuestionOfTheDayStatsResponse>
{
    public async Task<Result<QuestionOfTheDayStatsResponse>> Handle(
        GetQuestionOfTheDayStatsQuery request,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow);
        int days = Math.Clamp(request.Days, 1, GetQuestionOfTheDayStatsQuery.MaxDays);

        // The API and the page read the same cached totals; an answer makes them stale (QuestionOfTheDayStatsCache).
        string key = await QuestionOfTheDayStatsCache.KeyAsync(cache, today, days, cancellationToken);
        QuestionOfTheDayStatsResponse? cached = await cache.GetAsync<QuestionOfTheDayStatsResponse>(key, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        QuestionOfTheDayStatsResponse stats = await ReadAsync(today, days, cancellationToken);
        await cache.SetAsync(key, stats, QuestionOfTheDayStatsCache.Expiration, cancellationToken);

        return stats;
    }

    private async Task<QuestionOfTheDayStatsResponse> ReadAsync(DateOnly today, int days, CancellationToken cancellationToken)
    {
        DateOnly from = today.AddDays(1 - days);

        IReadOnlyList<DailyAnswerCount> counts = await answerRepository.GetBetweenAsync(from, today, cancellationToken);
        var total = AnswerTally.Of(counts);

        Question? question = await QuestionOfTheDayPicker.PickAsync(questionRepository, today, cancellationToken);
        DailyAnswerCount[] todays = [.. counts.Where(c => c.Day == today && c.QuestionId == question?.Id)];
        var todayTally = AnswerTally.Of(todays);

        QuestionTally? missed = AnswerStatistics.MostMissed(counts);
        Question? missedQuestion = missed is null ? null : await questionRepository.GetAsync(missed.QuestionId, cancellationToken);

        return new QuestionOfTheDayStatsResponse(
            from,
            today,
            new TodayResponse(
                today,
                question?.Id,
                question?.ThemeCode,
                todayTally.Answers,
                todayTally.Correct,
                [.. AnswerStatistics.BySite(todays).Select(s => new SiteCountResponse(s.Source, s.Tally.Answers, s.Tally.Correct))]),
            total.Answers,
            total.Correct,
            [.. AnswerStatistics.ByDay(counts, from, today)
                .Select(d => new DayCountResponse(d.Day, d.Tally.Answers, d.Tally.Correct))],
            [.. AnswerStatistics.BySource(counts)
                .Select(s => new SourceCountResponse(s.Source, s.Channel.ToString(), s.Tally.Answers, s.Tally.Correct))],
            AnswerStatistics.Sites(counts),
            missed is null || missedQuestion is null
                ? null
                : new MostMissedResponse(
                    missed.QuestionId,
                    new QuestionOfTheDayText(missedQuestion.Statement.En, missedQuestion.Statement.Fr),
                    missed.Tally.Answers,
                    missed.Tally.Correct));
    }
}

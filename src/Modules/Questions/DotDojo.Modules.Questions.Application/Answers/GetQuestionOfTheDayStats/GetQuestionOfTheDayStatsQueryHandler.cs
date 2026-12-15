using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Application.Questions.GetQuestionOfTheDay;
using DotDojo.Modules.Questions.Domain.Answers;
using DotDojo.Modules.Questions.Domain.Questions;

namespace DotDojo.Modules.Questions.Application.Answers.GetQuestionOfTheDayStats;

internal sealed class GetQuestionOfTheDayStatsQueryHandler(
    IQuestionRepository questionRepository,
    IDailyAnswerCountRepository answerRepository,
    IDateTimeProvider clock)
    : IQueryHandler<GetQuestionOfTheDayStatsQuery, QuestionOfTheDayStatsResponse>
{
    public async Task<Result<QuestionOfTheDayStatsResponse>> Handle(
        GetQuestionOfTheDayStatsQuery request,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow);
        DateOnly from = today.AddDays(1 - Math.Clamp(request.Days, 1, GetQuestionOfTheDayStatsQuery.MaxDays));

        IReadOnlyList<DailyAnswerCount> counts = await answerRepository.GetBetweenAsync(from, today, cancellationToken);
        var total = AnswerTally.Of(counts);

        Question? question = await QuestionOfTheDayPicker.PickAsync(questionRepository, today, cancellationToken);
        var todays = AnswerTally.Of(counts.Where(c => c.Day == today && c.QuestionId == question?.Id));

        QuestionTally? missed = AnswerStatistics.MostMissed(counts);
        Question? missedQuestion = missed is null ? null : await questionRepository.GetAsync(missed.QuestionId, cancellationToken);

        return new QuestionOfTheDayStatsResponse(
            from,
            today,
            new TodayResponse(today, question?.Id, question?.ThemeCode, todays.Answers, todays.Correct),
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

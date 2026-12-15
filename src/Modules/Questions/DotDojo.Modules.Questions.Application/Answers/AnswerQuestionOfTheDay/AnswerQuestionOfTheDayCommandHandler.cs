using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Application.Questions.GetQuestionOfTheDay;
using DotDojo.Modules.Questions.Domain.Answers;
using DotDojo.Modules.Questions.Domain.Questions;

namespace DotDojo.Modules.Questions.Application.Answers.AnswerQuestionOfTheDay;

internal sealed class AnswerQuestionOfTheDayCommandHandler(
    IQuestionRepository questionRepository,
    IDailyAnswerCountRepository answerRepository,
    IDateTimeProvider clock)
    : ICommandHandler<AnswerQuestionOfTheDayCommand, QuestionOfTheDayTallyResponse>
{
    public async Task<Result<QuestionOfTheDayTallyResponse>> Handle(
        AnswerQuestionOfTheDayCommand request,
        CancellationToken cancellationToken)
    {
        // Yesterday's question stays open: a page loaded before midnight (UTC) still counts its answer.
        var today = DateOnly.FromDateTime(clock.UtcNow);
        if (request.Day != today && request.Day != today.AddDays(-1))
        {
            return Result.Failure<QuestionOfTheDayTallyResponse>(AnswerErrors.DayOutOfRange(request.Day));
        }

        Question? question = await QuestionOfTheDayPicker.PickAsync(questionRepository, request.Day, cancellationToken);
        if (question is null || question.Id != request.QuestionId)
        {
            return Result.Failure<QuestionOfTheDayTallyResponse>(AnswerErrors.NotTheQuestionOfTheDay(request.QuestionId));
        }

        Result<AnsweredOption> option = AnsweredOption.Parse(question, request.Option);
        if (option.IsFailure)
        {
            return Result.Failure<QuestionOfTheDayTallyResponse>(option.Error);
        }

        await answerRepository.AddOneAsync(
            DailyAnswerCount.One(request.Day, question.Id, request.Source, option.Value),
            cancellationToken);

        DailyAnswerCount[] counts = [.. (await answerRepository.GetBetweenAsync(request.Day, request.Day, cancellationToken))
            .Where(c => c.QuestionId == question.Id)];
        var tally = AnswerTally.Of(counts);
        IReadOnlyDictionary<string, int> byKey = AnswerStatistics.ByKey(counts);

        return new QuestionOfTheDayTallyResponse(
            request.Day,
            question.Id,
            tally.Answers,
            tally.Correct,
            [.. question.Options.Select(o => new KeyCountResponse(o.Key, byKey.GetValueOrDefault(o.Key)))],
            // One line per site: the channel does not matter to a visitor.
            [.. counts
                .GroupBy(c => c.Source, StringComparer.Ordinal)
                .Select(g => (Source: g.Key, Tally: AnswerTally.Of(g)))
                .OrderByDescending(s => s.Tally.Answers)
                .ThenBy(s => s.Source, StringComparer.Ordinal)
                .Select(s => new SiteCountResponse(s.Source, s.Tally.Answers, s.Tally.Correct))]);
    }
}

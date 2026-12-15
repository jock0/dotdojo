using System.Globalization;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Domain.Questions;

namespace DotDojo.Modules.Questions.Application.Questions.GetQuestionOfTheDay;

internal sealed class GetQuestionOfTheDayQueryHandler(IQuestionRepository questionRepository)
    : IQueryHandler<GetQuestionOfTheDayQuery, QuestionOfTheDayResponse>
{
    public async Task<Result<QuestionOfTheDayResponse>> Handle(
        GetQuestionOfTheDayQuery request,
        CancellationToken cancellationToken)
    {
        Question? question = await QuestionOfTheDayPicker.PickAsync(questionRepository, request.Day, cancellationToken);
        if (question is null)
        {
            return Result.Failure<QuestionOfTheDayResponse>(QuestionErrors.NotFound("question-of-the-day"));
        }

        return new QuestionOfTheDayResponse(
            request.Day,
            question.Id,
            question.ThemeCode,
            question.Level.ToString(),
            question.Type == QuestionType.MultipleAnswers,
            ToText(question.Statement),
            // Shuffled, the same for every visitor of the day (and the output cache).
            [.. OptionOrder.Shuffle(
                    question.Options,
                    o => o.Key,
                    $"{request.Day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}:{question.Id}")
                .Select(o => new QuestionOfTheDayOption(o.Key, ToText(o.Text)))],
            question.CorrectKeys,
            ToText(question.Explanation));
    }

    private static QuestionOfTheDayText ToText(LocalizedText text) => new(text.En, text.Fr);
}

using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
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
        IReadOnlyList<string> published = await questionRepository.GetPublishedIdsAsync(cancellationToken);
        if (published.Count == 0)
        {
            return Result.Failure<QuestionOfTheDayResponse>(QuestionErrors.NotFound("question-of-the-day"));
        }

        string id = published[PickIndex(request.Day, published.Count)];
        Question question = (await questionRepository.GetAsync(id, cancellationToken))!;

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

    /// <summary>
    /// The same index for every visitor of a day, spread over the bank: a hash of the date, never string.GetHashCode,
    /// which changes from one process to the next.
    /// </summary>
    internal static int PickIndex(DateOnly day, int count)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        return (int)(BinaryPrimitives.ReadUInt32BigEndian(hash) % (uint)count);
    }

    private static QuestionOfTheDayText ToText(LocalizedText text) => new(text.En, text.Fr);
}

using DotDojo.Modules.Questions.Domain.Answers;
using DotDojo.Modules.Questions.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Questions.Infrastructure.Answers;

internal sealed class DailyAnswerCountRepository(QuestionsDbContext context) : IDailyAnswerCountRepository
{
    public async Task AddOneAsync(DailyAnswerCount answer, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(answer);

        // One statement, under a key-range lock: two answers at the same moment add up instead of racing to insert.
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
             MERGE questions.question_of_the_day_answers WITH (HOLDLOCK) AS t
             USING (SELECT {answer.Day} AS day, {answer.QuestionId} AS question_id, {answer.Source} AS source,
                           {answer.Channel.ToString()} AS channel, {answer.Option} AS [option], {answer.IsCorrect} AS is_correct) AS a
             ON t.day = a.day AND t.question_id = a.question_id AND t.source = a.source AND t.channel = a.channel
                AND t.[option] = a.[option] AND t.is_correct = a.is_correct
             WHEN MATCHED THEN UPDATE SET t.[count] = t.[count] + {answer.Count}
             WHEN NOT MATCHED THEN INSERT (day, question_id, source, channel, [option], is_correct, [count])
                VALUES (a.day, a.question_id, a.source, a.channel, a.[option], a.is_correct, {answer.Count});
             """,
            cancellationToken);
    }

    public async Task<IReadOnlyList<DailyAnswerCount>> GetBetweenAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default) =>
        await context.DailyAnswerCounts
            .AsNoTracking()
            .Where(c => c.Day >= from && c.Day <= to)
            .ToListAsync(cancellationToken);
}

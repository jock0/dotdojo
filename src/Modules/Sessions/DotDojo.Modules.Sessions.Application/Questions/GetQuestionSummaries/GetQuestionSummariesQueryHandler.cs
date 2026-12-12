using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Application.Katas.GetKata;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Questions.GetQuestionSummaries;

internal sealed class GetQuestionSummariesQueryHandler(ISessionQuestionRepository questionRepository)
    : IQueryHandler<GetQuestionSummariesQuery, IReadOnlyList<QuestionSummaryResponse>>
{
    // Enough for the questions to review of a learner; the bound keeps the query small whatever the caller sends.
    internal const int MaxQuestions = 100;

    public async Task<Result<IReadOnlyList<QuestionSummaryResponse>>> Handle(
        GetQuestionSummariesQuery request,
        CancellationToken cancellationToken)
    {
        string[] ids = [.. request.QuestionIds.Distinct(StringComparer.Ordinal).Take(MaxQuestions)];

        IReadOnlyList<SessionQuestion> questions = await questionRepository.GetManyAsync(ids, cancellationToken);

        // Unknown identifiers are simply absent; the order follows the request.
        var byId = questions.ToDictionary(q => q.Id, StringComparer.Ordinal);

        QuestionSummaryResponse[] summaries = [.. ids
            .Where(byId.ContainsKey)
            .Select(id => byId[id])
            .Select(q => new QuestionSummaryResponse(
                q.Id,
                q.ThemeCode,
                q.Level,
                new TextResponse(q.Statement.En, q.Statement.Fr)))];

        return summaries;
    }
}

using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Katas.GetKata;

internal sealed class GetKataQueryHandler(
    IQuizSessionRepository sessionRepository,
    ISessionQuestionRepository questionRepository)
    : IQueryHandler<GetKataQuery, KataResponse>
{
    public async Task<Result<KataResponse>> Handle(GetKataQuery request, CancellationToken cancellationToken)
    {
        QuizSession? session = await sessionRepository.GetAsync(request.SessionId, cancellationToken);

        // An exam is read through GetExam: its answers must not be judged before the end.
        if (session is null || session.Mode != SessionMode.Kata)
        {
            return Result.Failure<KataResponse>(KataErrors.NotFound(request.SessionId));
        }

        KataQuestionResponse? next = null;
        if (session.NextQuestionId is { } nextId &&
            await questionRepository.GetAsync(nextId, cancellationToken) is { } question)
        {
            next = new KataQuestionResponse(
                question.Id,
                question.Level,
                question.HasSeveralAnswers,
                question.CorrectKeys.Count,
                ToResponse(question.Statement),
                [.. OptionOrder.Shuffle(question.Options, o => o.Key, $"{session.Id}:{question.Id}")
                    .Select(o => new OptionResponse(o.Key, ToResponse(o.Text)))]);
        }

        IReadOnlyList<SessionQuestion> answered = await questionRepository.GetManyAsync(
            [.. session.Answers.Select(a => a.QuestionId)],
            cancellationToken);
        var statements = answered.ToDictionary(q => q.Id, q => q.Statement, StringComparer.Ordinal);
        var levels = answered.ToDictionary(q => q.Id, q => q.Level, StringComparer.Ordinal);

        // Retired questions stay in the local copy; the id only stands in for a statement the copy lacks.
        KataAnswerResponse[] answers = [.. session.Answers.Select(a => new KataAnswerResponse(
            a.QuestionId,
            statements.TryGetValue(a.QuestionId, out Text? statement)
                ? ToResponse(statement)
                : new TextResponse(a.QuestionId, a.QuestionId),
            a.IsCorrect,
            levels.GetValueOrDefault(a.QuestionId, string.Empty)))];

        return new KataResponse(
            session.Id,
            session.ThemeCode,
            session.Level,
            session.QuestionIds.Count,
            session.Answers.Count,
            session.CorrectCount,
            session.IsCompleted,
            next,
            answers,
            session.LearnerId is not null);
    }

    private static TextResponse ToResponse(Text text) => new(text.En, text.Fr);
}

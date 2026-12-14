using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Application.Katas.GetKata;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Exams.GetExam;

internal sealed class GetExamQueryHandler(
    IQuizSessionRepository sessionRepository,
    ISessionQuestionRepository questionRepository,
    IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetExamQuery, ExamResponse>
{
    public async Task<Result<ExamResponse>> Handle(GetExamQuery request, CancellationToken cancellationToken)
    {
        QuizSession? exam = await sessionRepository.GetAsync(request.SessionId, cancellationToken);
        if (exam is null || exam.Mode != SessionMode.Exam)
        {
            return Result.Failure<ExamResponse>(KataErrors.NotFound(request.SessionId));
        }

        IReadOnlyList<SessionQuestion> questions = await questionRepository.GetManyAsync(exam.QuestionIds, cancellationToken);
        var byId = questions.ToDictionary(q => q.Id, StringComparer.Ordinal);
        var answers = exam.Answers.ToDictionary(a => a.QuestionId, StringComparer.Ordinal);

        // The screen counts down from the server's figure, so a wrong clock in the browser changes nothing. A grade exam
        // without a clock has no end and no countdown.
        int? remaining = null;
        if (exam.EndsAtUtc is { } endsAt)
        {
            remaining = exam.IsCompleted ? 0 : (int)Math.Max(0, Math.Ceiling((endsAt - dateTimeProvider.UtcNow).TotalSeconds));
        }

        ExamQuestionResponse[] items = [.. exam.QuestionIds
            .Where(byId.ContainsKey)
            .Select(id => ToResponse(byId[id], answers.GetValueOrDefault(id), exam.IsCompleted, $"{exam.Id}:{id}"))];

        return new ExamResponse(
            exam.Id,
            exam.ThemeCode,
            exam.Level,
            exam.EndsAtUtc,
            remaining,
            exam.IsCompleted,
            exam.QuestionIds.Count,
            exam.Answers.Count,
            exam.IsCompleted ? exam.CorrectCount : null,
            items,
            exam.Grade?.ToString(),
            exam.Passed);
    }

    // The options are shuffled per exam and question, the same on every reading of the exam.
    private static ExamQuestionResponse ToResponse(
        SessionQuestion question,
        SessionAnswer? answer,
        bool showCorrection,
        string optionSeed) =>
        new(
            question.Id,
            question.Level,
            question.HasSeveralAnswers,
            question.CorrectKeys.Count,
            ToResponse(question.Statement),
            [.. OptionOrder.Shuffle(question.Options, o => o.Key, optionSeed)
                .Select(o => new OptionResponse(o.Key, ToResponse(o.Text)))],
            answer?.SelectedKeys ?? [],
            showCorrection
                ? new ExamCorrectionResponse(answer?.IsCorrect ?? false, question.CorrectKeys, ToResponse(question.Explanation))
                : null,
            question.ThemeCode);

    private static TextResponse ToResponse(Text text) => new(text.En, text.Fr);
}

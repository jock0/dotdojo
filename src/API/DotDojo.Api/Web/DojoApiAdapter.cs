using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;
using DotDojo.Modules.Progression.Application.Progress.GetProgress;
using DotDojo.Modules.Questions.Application.Answers.GetQuestionOfTheDayStats;
using DotDojo.Modules.Questions.Application.Questions.GetQuestionOfTheDay;
using DotDojo.Modules.Sessions.Application.Grades.StartGradeExam;
using DotDojo.Modules.Sessions.Application.Exams.FinishExam;
using DotDojo.Modules.Sessions.Application.Exams.GetExam;
using DotDojo.Modules.Sessions.Application.Exams.RecordExamAnswer;
using DotDojo.Modules.Sessions.Application.Katas.AnswerQuestion;
using DotDojo.Modules.Sessions.Application.Katas.GetKata;
using DotDojo.Modules.Sessions.Application.Katas.GetThemes;
using DotDojo.Modules.Sessions.Application.Katas.SkipQuestion;
using DotDojo.Modules.Sessions.Application.Katas.StartKata;
using DotDojo.Modules.Sessions.Application.Katas.StartReviewKata;
using DotDojo.Modules.Sessions.Application.Questions.GetQuestionSummaries;
using DotDojo.Web.Api;
using MediatR;
using KataText = DotDojo.Modules.Sessions.Application.Katas.GetKata.TextResponse;
using WebText = DotDojo.Web.Api.Text;

namespace DotDojo.Api.Web;

/// <summary>
/// Implements the contract of the user interface on top of the modules' commands and queries. The host is the
/// only place that knows both sides: the components stay free of any module reference. Failures carry the error
/// code; the interface turns it into a message in the reader's language.
/// </summary>
internal sealed class DojoApiAdapter(ISender sender) : IDojoApi
{
    public async Task<IReadOnlyList<ThemeInfo>> GetThemesAsync(CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<ThemeResponse>> result = await sender.Send(new GetThemesQuery(), cancellationToken);

        return result.IsSuccess
            ? [.. result.Value.Select(t => new ThemeInfo(t.ThemeCode, t.QuestionCount, t.QuestionCountByLevel))]
            : [];
    }

    public IReadOnlyDictionary<string, string> GetLevelUnlocks() =>
        QuestionLevels.All.ToDictionary(level => level, level => GradeExams.UnlockedAt(level).ToString());

    public async Task<ApiResult<Guid>> StartKataAsync(
        string themeCode,
        int questionCount,
        Guid? learnerId,
        string? level = null,
        CancellationToken cancellationToken = default)
    {
        Result<Guid> result = await sender.Send(
            new StartKataCommand(themeCode, questionCount, learnerId, level),
            cancellationToken);

        return ToApiResult(result);
    }

    public async Task<ApiResult<KataView>> GetKataAsync(Guid kataId, CancellationToken cancellationToken = default)
    {
        Result<KataResponse> result = await sender.Send(new GetKataQuery(kataId), cancellationToken);
        if (result.IsFailure)
        {
            return ApiResult<KataView>.Failure(result.Error.Code);
        }

        KataResponse kata = result.Value;
        QuestionView? next = kata.NextQuestion is { } q
            ? new QuestionView(
                q.Id,
                q.Level,
                q.HasSeveralAnswers,
                q.AnswerCount,
                ToText(q.Statement),
                [.. q.Options.Select(o => new OptionView(o.Key, ToText(o.Text)))])
            : null;

        return ApiResult<KataView>.Success(new KataView(
            kata.SessionId,
            kata.ThemeCode,
            kata.Level,
            kata.QuestionCount,
            kata.AnsweredCount,
            kata.CorrectCount,
            kata.IsCompleted,
            next,
            [.. kata.Answers.Select(a => new KataAnswerView(a.QuestionId, ToText(a.Statement), a.IsCorrect, a.Level))],
            kata.Counted));
    }

    public async Task<ApiResult<AnswerView>> AnswerAsync(
        Guid kataId,
        string questionId,
        IReadOnlyList<string> selectedKeys,
        CancellationToken cancellationToken = default)
    {
        Result<AnswerResponse> result = await sender.Send(
            new AnswerQuestionCommand(kataId, questionId, selectedKeys),
            cancellationToken);
        if (result.IsFailure)
        {
            return ApiResult<AnswerView>.Failure(result.Error.Code);
        }

        AnswerResponse answer = result.Value;
        return ApiResult<AnswerView>.Success(new AnswerView(
            answer.IsCorrect,
            answer.CorrectKeys,
            ToText(answer.Explanation),
            answer.IsKataCompleted,
            answer.CorrectCount,
            answer.QuestionCount));
    }

    public async Task<ApiResult<bool>> SkipAsync(Guid kataId, string questionId, CancellationToken cancellationToken = default) =>
        ToApiResult(await sender.Send(new SkipQuestionCommand(kataId, questionId), cancellationToken));

    public async Task<ApiResult<Guid>> StartReviewAsync(Guid kataId, CancellationToken cancellationToken = default) =>
        ToApiResult(await sender.Send(new StartReviewKataCommand(kataId), cancellationToken));

    public async Task<ProgressView> GetProgressAsync(Guid learnerId, CancellationToken cancellationToken = default)
    {
        Result<ProgressResponse> result = await sender.Send(new GetProgressQuery(learnerId), cancellationToken);
        if (result.IsFailure)
        {
            return new ProgressView(0, [], []);
        }

        ProgressResponse progress = result.Value;
        Dictionary<string, WebText> statements = await StatementsAsync(
            [.. progress.ToReview.Select(r => r.QuestionId)],
            cancellationToken);

        return new ProgressView(
            progress.KatasCompleted,
            [.. progress.Themes.Select(t => new ThemeProgressView(
                t.ThemeCode, t.Answered, t.Correct, t.ReadinessPercent, t.MasteredPercent, t.MasteredQuestions, t.Questions))],
            [.. progress.ToReview.Select(r => new ReviewView(
                r.QuestionId,
                r.ThemeCode,
                r.LastAnsweredOnUtc,
                statements.GetValueOrDefault(r.QuestionId)))],
            progress.Belt,
            [.. progress.Families.Select(f => new FamilyMasteryView(f.Family, f.MasteredPercent, f.MasteredQuestions, f.Questions))],
            [.. progress.Grades.Select(g => new GradeView(
                g.Grade,
                g.State,
                g.PassPercent,
                g.ReadinessPercent,
                g.Ready,
                g.RetakeAvailableOnUtc,
                g.PriorityThemes,
                g.FamiliesNeedingAnswers,
                [.. g.Families.Select(f => new FamilyReadinessView(f.Family, f.Weight, f.Answers, f.Percent))]))]);
    }

    public async Task<ApiResult<Guid>> StartGradeExamAsync(
        Guid learnerId,
        string grade,
        CancellationToken cancellationToken = default) =>
        Enum.TryParse(grade, ignoreCase: true, out Grade parsed) && Enum.IsDefined(parsed)
            ? ToApiResult(await sender.Send(new StartGradeExamCommand(learnerId, parsed), cancellationToken))
            : ApiResult<Guid>.Failure("Grades.Unknown");

    public async Task<ApiResult<ExamView>> GetExamAsync(Guid examId, CancellationToken cancellationToken = default)
    {
        Result<ExamResponse> result = await sender.Send(new GetExamQuery(examId), cancellationToken);
        if (result.IsFailure)
        {
            return ApiResult<ExamView>.Failure(result.Error.Code);
        }

        ExamResponse exam = result.Value;
        return ApiResult<ExamView>.Success(new ExamView(
            exam.SessionId,
            exam.ThemeCode,
            exam.Level,
            exam.RemainingSeconds,
            exam.IsCompleted,
            exam.QuestionCount,
            exam.CorrectCount,
            [.. exam.Questions.Select(q => new ExamQuestionView(
                new QuestionView(
                    q.Id,
                    q.Level,
                    q.HasSeveralAnswers,
                    q.AnswerCount,
                    ToText(q.Statement),
                    [.. q.Options.Select(o => new OptionView(o.Key, ToText(o.Text)))]),
                q.SelectedKeys,
                q.Correction is { } c
                    ? new AnswerView(c.IsCorrect, c.CorrectKeys, ToText(c.Explanation), true, exam.CorrectCount ?? 0, exam.QuestionCount)
                    : null,
                q.ThemeCode))],
            exam.Grade,
            exam.Passed));
    }

    public async Task<ApiResult<bool>> RecordExamAnswerAsync(
        Guid examId,
        string questionId,
        IReadOnlyList<string> selectedKeys,
        CancellationToken cancellationToken = default) =>
        ToApiResult(await sender.Send(new RecordExamAnswerCommand(examId, questionId, selectedKeys), cancellationToken));

    public async Task<ApiResult<bool>> FinishExamAsync(Guid examId, CancellationToken cancellationToken = default) =>
        ToApiResult(await sender.Send(new FinishExamCommand(examId), cancellationToken));

    public async Task<QuestionOfTheDayStatsView> GetQuestionOfTheDayStatsAsync(
        int days,
        CancellationToken cancellationToken = default)
    {
        Result<QuestionOfTheDayStatsResponse> result = await sender.Send(new GetQuestionOfTheDayStatsQuery(days), cancellationToken);
        if (result.IsFailure)
        {
            return QuestionOfTheDayStatsView.Empty(DateOnly.FromDateTime(DateTime.UtcNow));
        }

        QuestionOfTheDayStatsResponse stats = result.Value;
        return new QuestionOfTheDayStatsView(
            stats.Today.Day,
            stats.Today.QuestionId,
            stats.Today.ThemeCode,
            stats.Today.Answers,
            stats.Today.Correct,
            [.. stats.Today.Sources.Select(s => new SiteCountView(s.Source, s.Answers, s.Correct))],
            stats.Answers,
            stats.Correct,
            [.. stats.Days.Select(d => new DayCountView(d.Day, d.Answers, d.Correct))],
            [.. stats.Sources.Select(s => new SourceCountView(s.Source, s.Channel, s.Answers, s.Correct))],
            stats.Sites,
            stats.MostMissed is { } missed
                ? new MostMissedView(missed.QuestionId, new WebText(missed.Statement.En, missed.Statement.Fr), missed.Answers, missed.Correct)
                : null);
    }

    public async Task<QuestionView?> GetQuestionOfTheDayAsync(DateOnly day, CancellationToken cancellationToken = default)
    {
        Result<QuestionOfTheDayResponse> result = await sender.Send(new GetQuestionOfTheDayQuery(day), cancellationToken);
        if (result.IsFailure)
        {
            return null;
        }

        // What shows before the answer: the options in the order of the day, the number of right answers, never which
        // ones, and never the explanation.
        QuestionOfTheDayResponse question = result.Value;
        return new QuestionView(
            question.Id,
            question.Level,
            question.HasSeveralAnswers,
            question.CorrectKeys.Count,
            ToText(question.Statement),
            [.. question.Options.Select(o => new OptionView(o.Key, ToText(o.Text)))],
            question.ThemeCode);
    }

    // The statements live in Sessions, the answers in Progression: the host joins them for the screen.
    private async Task<Dictionary<string, WebText>> StatementsAsync(
        IReadOnlyList<string> questionIds,
        CancellationToken cancellationToken)
    {
        if (questionIds.Count == 0)
        {
            return [];
        }

        Result<IReadOnlyList<QuestionSummaryResponse>> summaries = await sender.Send(
            new GetQuestionSummariesQuery(questionIds),
            cancellationToken);

        return summaries.IsSuccess
            ? summaries.Value.ToDictionary(s => s.Id, s => ToText(s.Statement), StringComparer.Ordinal)
            : [];
    }

    private static ApiResult<bool> ToApiResult(Result result) =>
        result.IsSuccess ? ApiResult<bool>.Success(true) : ApiResult<bool>.Failure(result.Error.Code);

    private static ApiResult<Guid> ToApiResult(Result<Guid> result) =>
        result.IsSuccess ? ApiResult<Guid>.Success(result.Value) : ApiResult<Guid>.Failure(result.Error.Code);

    private static WebText ToText(KataText text) => new(text.En, text.Fr);

    private static WebText ToText(QuestionOfTheDayText text) => new(text.En, text.Fr);
}

using DotDojo.Web.Api;

namespace DotDojo.Web.Tests.Abstractions;

/// <summary>An in-memory kata of two questions; the right answer is B, then A and C.</summary>
public sealed class FakeDojoApi : IDojoApi
{
    public static readonly Guid KataId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static readonly Guid ReviewId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static readonly QuestionView OneAnswer = new(
        "dotnet.efcore-0001",
        "Medior",
        HasSeveralAnswers: false,
        AnswerCount: 1,
        new Text("What does AsNoTracking() do?", "Que fait AsNoTracking() ?"),
        [new("A", new("Caches results", "Met en cache")), new("B", new("Skips the tracker", "Saute le suivi"))]);

    public static readonly QuestionView SeveralAnswers = new(
        "dotnet.efcore-0002",
        "Senior",
        HasSeveralAnswers: true,
        AnswerCount: 2,
        new Text("Which are true?", "Lesquelles sont vraies ?"),
        [new("A", new("One", "Un")), new("B", new("Two", "Deux")), new("C", new("Three", "Trois"))]);

    private static readonly Dictionary<string, string[]> CorrectKeys = new()
    {
        [OneAnswer.Id] = ["B"],
        [SeveralAnswers.Id] = ["A", "C"]
    };

    private readonly List<QuestionView> order = [OneAnswer, SeveralAnswers];
    private readonly List<KataAnswerView> answers = [];

    public Guid? StartedForLearner { get; private set; }

    public string? StartedAtLevel { get; private set; }

    public Guid? ReviewedKata { get; private set; }

    public static readonly Guid ExamId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private readonly Dictionary<string, string[]> examAnswers = [];

    private bool examFinished;

    /// <summary>The seconds left that the next reading of the exam reports.</summary>
    public int ExamRemainingSeconds { get; set; } = 1800;

    public int ExamAnswersRecorded { get; private set; }

    public Task<IReadOnlyList<ThemeInfo>> GetThemesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ThemeInfo>>(
            [new ThemeInfo("dotnet.efcore", 2, new Dictionary<string, int> { ["Medior"] = 1, ["Senior"] = 1 })]);

    // As the domain decides it (GradeExams.UnlockedAt): Junior and Medior from the start.
    public IReadOnlyDictionary<string, string> GetLevelUnlocks() =>
        new Dictionary<string, string> { ["Junior"] = "White", ["Medior"] = "White", ["Senior"] = "Green", ["Expert"] = "Blue" };

    /// <summary>The question of every day: the one with several answers.</summary>
    public Task<QuestionView?> GetQuestionOfTheDayAsync(DateOnly day, CancellationToken cancellationToken = default) =>
        Task.FromResult(QuestionOfTheDay);

    /// <summary>The question every day returns; null stands for an empty bank.</summary>
    public QuestionView? QuestionOfTheDay { get; set; } = SeveralAnswers;

    public Task<ApiResult<Guid>> StartKataAsync(
        string themeCode,
        int questionCount,
        Guid? learnerId,
        string? level = null,
        CancellationToken cancellationToken = default)
    {
        StartedForLearner = learnerId;
        StartedAtLevel = level;

        // As the application answers it: a theme without questions, or one that does not exist, has none to draw.
        return Task.FromResult(themeCode == "dotnet.efcore"
            ? ApiResult<Guid>.Success(KataId)
            : ApiResult<Guid>.Failure("Katas.NoQuestions"));
    }

    /// <summary>An id no kata has.</summary>
    public static readonly Guid MissingKataId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    public Task<ApiResult<KataView>> GetKataAsync(Guid kataId, CancellationToken cancellationToken = default)
    {
        if (kataId == MissingKataId)
        {
            return Task.FromResult(ApiResult<KataView>.Failure("Katas.NotFound"));
        }

        QuestionView? next = order.FirstOrDefault(q => answers.All(a => a.QuestionId != q.Id));

        return Task.FromResult(ApiResult<KataView>.Success(new KataView(
            KataId,
            "dotnet.efcore",
            null,
            2,
            answers.Count,
            answers.Count(a => a.IsCorrect),
            next is null,
            next,
            [.. answers],
            KataCounted)));
    }

    /// <summary>False for a kata played in free mode.</summary>
    public bool KataCounted { get; set; } = true;

    public Task<ApiResult<AnswerView>> AnswerAsync(
        Guid kataId,
        string questionId,
        IReadOnlyList<string> selectedKeys,
        CancellationToken cancellationToken = default)
    {
        string[] correct = CorrectKeys[questionId];
        bool isCorrect = selectedKeys.Order().SequenceEqual(correct);
        QuestionView question = order.Single(q => q.Id == questionId);
        answers.Add(new KataAnswerView(questionId, question.Statement, isCorrect, question.Level));

        return Task.FromResult(ApiResult<AnswerView>.Success(new AnswerView(
            isCorrect,
            correct,
            new Text("Because.", "Parce que."),
            answers.Count == 2,
            answers.Count(a => a.IsCorrect),
            2)));
    }

    public Task<ApiResult<bool>> SkipAsync(Guid kataId, string questionId, CancellationToken cancellationToken = default)
    {
        QuestionView skipped = order.Single(q => q.Id == questionId);
        order.Remove(skipped);
        order.Add(skipped);
        return Task.FromResult(ApiResult<bool>.Success(true));
    }

    public Task<ApiResult<Guid>> StartReviewAsync(Guid kataId, CancellationToken cancellationToken = default)
    {
        ReviewedKata = kataId;
        return Task.FromResult(ApiResult<Guid>.Success(ReviewId));
    }

    public Task<ApiResult<ExamView>> GetExamAsync(Guid examId, CancellationToken cancellationToken = default)
    {
        int correct = order.Count(q => examAnswers.TryGetValue(q.Id, out string[]? keys)
            && keys.Order().SequenceEqual(CorrectKeys[q.Id]));

        ExamQuestionView[] questions = [.. order.Select(q =>
        {
            string[] keys = examAnswers.GetValueOrDefault(q.Id, []);
            AnswerView? correction = examFinished
                ? new AnswerView(keys.Order().SequenceEqual(CorrectKeys[q.Id]), CorrectKeys[q.Id], new Text("Because.", "Parce que."), true, correct, 2)
                : null;
            return new ExamQuestionView(q, keys, correction, q == order[0] ? "dotnet.efcore" : "dotnet.csharp");
        })];

        // The black belt exam: the only timed one (ADR 0011), one question in Data, one in Language.
        return Task.FromResult(ApiResult<ExamView>.Success(new ExamView(
            ExamId,
            "grade",
            null,
            examFinished ? 0 : ExamRemainingSeconds,
            examFinished,
            2,
            examFinished ? correct : null,
            questions,
            "Black",
            examFinished ? correct == 2 : null)));
    }

    public Task<ApiResult<bool>> RecordExamAnswerAsync(
        Guid examId,
        string questionId,
        IReadOnlyList<string> selectedKeys,
        CancellationToken cancellationToken = default)
    {
        ExamAnswersRecorded++;
        examAnswers[questionId] = [.. selectedKeys];
        return Task.FromResult(ApiResult<bool>.Success(true));
    }

    public Task<ApiResult<bool>> FinishExamAsync(Guid examId, CancellationToken cancellationToken = default)
    {
        examFinished = true;
        return Task.FromResult(ApiResult<bool>.Success(true));
    }

    /// <summary>The next grade as the Progress page receives it: ready or not, with a retake time or none.</summary>
    public GradeView NextGrade { get; set; } =
        new("Green", "Next", 75, 60, false, null, ["dotnet.efcore", "scrum.events"], ["Practices", "Scrum"],
        [
            new("Language", 25, 20, 80),
            new("Architecture", 25, 12, 70),
            new("Data", 20, 20, 80),
            new("Scrum", 20, 3, 0),
            new("Practices", 10, 1, 0)
        ]);

    public string? StartedGrade { get; private set; }

    public Task<ApiResult<Guid>> StartGradeExamAsync(
        Guid learnerId,
        string grade,
        CancellationToken cancellationToken = default)
    {
        StartedGrade = grade;
        return Task.FromResult(ApiResult<Guid>.Success(ExamId));
    }

    public Task<ProgressView> GetProgressAsync(Guid learnerId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new ProgressView(
            1,
            [new ThemeProgressView("dotnet.efcore", 2, 1, 50, 45, 1, 29), new ThemeProgressView("dotnet.sql", 6, 5, 83, 30, 5, 14)],
            [new ReviewView(SeveralAnswers.Id, "dotnet.efcore", DateTime.UnixEpoch, SeveralAnswers.Statement)],
            "Yellow",
            [new FamilyMasteryView("Language", 30, 20, 76), new FamilyMasteryView("Data", 45, 6, 51)],
            [
                new GradeView("Yellow", "Earned", 70, 100, true, null, []),
                NextGrade,
                new GradeView("Blue", "Later", 75, 0, false, null, []),
                new GradeView("Brown", "Soon", 80, 0, false, null, []),
                new GradeView("Black", "Soon", 85, 0, false, null, [])
            ]));

    /// <summary>The counter that the next reading of the question of the day page reports: none by default.</summary>
    public QuestionOfTheDayStatsView QuestionOfTheDayStats { get; set; } =
        QuestionOfTheDayStatsView.Empty(new DateOnly(2026, 12, 15));

    /// <summary>The number of days the page asked for.</summary>
    public int? StatsDays { get; private set; }

    public Task<QuestionOfTheDayStatsView> GetQuestionOfTheDayStatsAsync(int days, CancellationToken cancellationToken = default)
    {
        StatsDays = days;
        return Task.FromResult(QuestionOfTheDayStats);
    }
}

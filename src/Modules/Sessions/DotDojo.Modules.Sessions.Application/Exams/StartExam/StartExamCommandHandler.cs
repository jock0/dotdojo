using System.Security.Cryptography;
using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Exams.StartExam;

internal sealed class StartExamCommandHandler(
    ISessionQuestionRepository questionRepository,
    IQuizSessionRepository sessionRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<StartExamCommand, Guid>
{
    // The pace of an exam: when a theme has fewer questions than asked, the time shrinks with them.
    internal static readonly TimeSpan TimePerQuestion = TimeSpan.FromSeconds(90);

    public async Task<Result<Guid>> Handle(StartExamCommand request, CancellationToken cancellationToken)
    {
        IReadOnlyList<string> available = await questionRepository.GetActiveIdsAsync(
            request.ThemeCode,
            request.Level,
            cancellationToken);

        string[] drawn = [.. available];
        RandomNumberGenerator.Shuffle(drawn.AsSpan());

        string[] questions = [.. drawn.Take(request.QuestionCount)];
        var asked = TimeSpan.FromMinutes(request.DurationInMinutes);
        TimeSpan paced = TimePerQuestion * questions.Length;

        Result<QuizSession> exam = QuizSession.StartExam(
            request.ThemeCode,
            questions,
            dateTimeProvider.UtcNow,
            paced < asked ? paced : asked,
            request.LearnerId,
            request.Level);

        if (exam.IsFailure)
        {
            return Result.Failure<Guid>(exam.Error);
        }

        sessionRepository.Insert(exam.Value);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return exam.Value.Id;
    }
}

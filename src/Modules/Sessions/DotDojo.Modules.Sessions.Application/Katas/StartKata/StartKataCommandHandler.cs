using System.Security.Cryptography;
using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Katas.StartKata;

internal sealed class StartKataCommandHandler(
    ISessionQuestionRepository questionRepository,
    IQuizSessionRepository sessionRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<StartKataCommand, Guid>
{
    public async Task<Result<Guid>> Handle(StartKataCommand request, CancellationToken cancellationToken)
    {
        // A counted kata (Mode Dojo) stays within the levels of the learner's belt; without a learner id nothing is
        // counted (free mode, ADR 0011), so every level is open.
        IReadOnlyList<string> open = QuestionLevels.All;
        if (request.LearnerId is { } learnerId)
        {
            IReadOnlyList<QuizSession> exams = await sessionRepository.GetCompletedGradeExamsAsync(learnerId, cancellationToken);
            Grade belt = exams.Where(s => s.Passed == true).Select(s => s.Grade!.Value).DefaultIfEmpty(Grade.White).Max();
            open = GradeExams.KataLevels(belt);
        }

        if (request.Level is { } level && !open.Contains(level))
        {
            return Result.Failure<Guid>(KataErrors.LevelLocked(level, GradeExams.UnlockedAt(level)));
        }

        IReadOnlyList<string> available = await questionRepository.GetActiveIdsAsync(
            request.ThemeCode,
            request.Level is null ? open : [request.Level],
            cancellationToken);

        // A fresh draw for every kata: the questions and their order change from one run to the next.
        string[] drawn = [.. available];
        RandomNumberGenerator.Shuffle(drawn.AsSpan());

        Result<QuizSession> session = QuizSession.StartKata(
            request.ThemeCode,
            [.. drawn.Take(request.QuestionCount)],
            dateTimeProvider.UtcNow,
            request.LearnerId,
            request.Level);

        if (session.IsFailure)
        {
            return Result.Failure<Guid>(session.Error);
        }

        sessionRepository.Insert(session.Value);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return session.Value.Id;
    }
}

using System.Security.Cryptography;
using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Domain.Grades;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Grades.StartGradeExam;

internal sealed class StartGradeExamCommandHandler(
    ISessionQuestionRepository questionRepository,
    IQuizSessionRepository sessionRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<StartGradeExamCommand, Guid>
{
    public async Task<Result<Guid>> Handle(StartGradeExamCommand request, CancellationToken cancellationToken)
    {
        if (request.LearnerId is not { } learnerId || learnerId == Guid.Empty)
        {
            return Result.Failure<Guid>(GradeErrors.LearnerRequired);
        }

        if (GradeExams.For(request.Grade) is not { } exam)
        {
            return Result.Failure<Guid>(GradeErrors.NoExam);
        }

        IReadOnlyList<QuizSession> done = await sessionRepository.GetCompletedGradeExamsAsync(learnerId, cancellationToken);
        Grade current = done.Where(s => s.Passed == true).Select(s => s.Grade!.Value).DefaultIfEmpty(Grade.White).Max();

        if (request.Grade <= current)
        {
            return Result.Failure<Guid>(GradeErrors.AlreadyEarned(request.Grade));
        }

        Grade next = GradeExams.Next(current)!.Value;
        if (request.Grade != next)
        {
            return Result.Failure<Guid>(GradeErrors.NotNext(request.Grade, next));
        }

        DateTime now = dateTimeProvider.UtcNow;
        DateTime? lastFailure = done
            .Where(s => s.Grade == request.Grade && s.Passed == false)
            .Max(s => s.CompletedOnUtc);
        if (lastFailure is { } failedOnUtc && failedOnUtc + GradeExams.RetakeDelay > now)
        {
            return Result.Failure<Guid>(GradeErrors.RetakeTooSoon(request.Grade, failedOnUtc + GradeExams.RetakeDelay));
        }

        Dictionary<string, IReadOnlyList<DrawnQuestion>> pools = [];
        foreach (LevelShare share in exam.Levels)
        {
            pools[share.Level] = await questionRepository.GetActiveByLevelAsync(share.Level, cancellationToken);
        }

        if (!GradeExams.IsOpen(exam, (family, level) => pools[level].Count(q => ThemeFamilies.Of(q.ThemeCode) == family)))
        {
            return Result.Failure<Guid>(GradeErrors.NotOpen(request.Grade));
        }

        List<DrawnQuestion> drawn = [];
        foreach (ExamSlot slot in exam.Slots())
        {
            DrawnQuestion[] candidates = [.. pools[slot.Level].Where(q => ThemeFamilies.Of(q.ThemeCode) == slot.Family)];
            RandomNumberGenerator.Shuffle(candidates.AsSpan());
            drawn.AddRange(candidates.Take(slot.Count));
        }

        // Families and levels mixed, not in blocks.
        DrawnQuestion[] questions = [.. drawn];
        RandomNumberGenerator.Shuffle(questions.AsSpan());

        Result<QuizSession> started = QuizSession.StartGradeExam(exam, questions, now, learnerId);
        if (started.IsFailure)
        {
            return Result.Failure<Guid>(started.Error);
        }

        sessionRepository.Insert(started.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return started.Value.Id;
    }
}

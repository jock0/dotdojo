using DotDojo.Modules.Sessions.Domain.Katas;
using FluentValidation;

namespace DotDojo.Modules.Sessions.Application.Exams.StartExam;

internal sealed class StartExamCommandValidator : AbstractValidator<StartExamCommand>
{
    // The level names carried by QuestionPublished (docs/question-format.md).
    private static readonly string[] Levels = ["Junior", "Medior", "Senior", "Expert"];

    public StartExamCommandValidator()
    {
        RuleFor(c => c.ThemeCode).NotEmpty().MaximumLength(64);
        RuleFor(c => c.LearnerId).NotEqual(Guid.Empty);
        RuleFor(c => c.Level)
            .Must(level => level is null || Levels.Contains(level))
            .WithMessage("The level must be one of Junior, Medior, Senior, Expert");
        RuleFor(c => c.QuestionCount).InclusiveBetween(QuizSession.MinQuestions, QuizSession.MaxQuestions);

        // From a quick check to the 60-minute mock exam of PSM I.
        RuleFor(c => c.DurationInMinutes).InclusiveBetween(1, 120);
    }
}

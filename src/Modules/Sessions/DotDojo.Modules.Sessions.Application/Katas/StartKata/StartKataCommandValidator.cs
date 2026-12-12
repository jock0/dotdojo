using DotDojo.Modules.Sessions.Domain.Katas;
using FluentValidation;

namespace DotDojo.Modules.Sessions.Application.Katas.StartKata;

internal sealed class StartKataCommandValidator : AbstractValidator<StartKataCommand>
{
    // The level names carried by QuestionPublished (docs/question-format.md).
    private static readonly string[] Levels = ["Junior", "Medior", "Senior", "Expert"];

    public StartKataCommandValidator()
    {
        RuleFor(c => c.ThemeCode).NotEmpty().MaximumLength(64);
        RuleFor(c => c.QuestionCount).InclusiveBetween(QuizSession.MinQuestions, QuizSession.MaxQuestions);
        RuleFor(c => c.LearnerId).NotEqual(Guid.Empty);
        RuleFor(c => c.Level)
            .Must(level => level is null || Levels.Contains(level))
            .WithMessage("The level must be one of Junior, Medior, Senior, Expert");
    }
}

using FluentValidation;

namespace DotDojo.Modules.Sessions.Application.Katas.SkipQuestion;

internal sealed class SkipQuestionCommandValidator : AbstractValidator<SkipQuestionCommand>
{
    public SkipQuestionCommandValidator()
    {
        RuleFor(c => c.SessionId).NotEmpty();
        RuleFor(c => c.QuestionId).NotEmpty().MaximumLength(64);
    }
}

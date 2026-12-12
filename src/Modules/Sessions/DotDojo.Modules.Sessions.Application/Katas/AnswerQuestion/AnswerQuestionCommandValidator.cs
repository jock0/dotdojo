using FluentValidation;

namespace DotDojo.Modules.Sessions.Application.Katas.AnswerQuestion;

internal sealed class AnswerQuestionCommandValidator : AbstractValidator<AnswerQuestionCommand>
{
    public AnswerQuestionCommandValidator()
    {
        RuleFor(c => c.SessionId).NotEmpty();
        RuleFor(c => c.QuestionId).NotEmpty().MaximumLength(64);
        RuleFor(c => c.SelectedKeys).NotEmpty();
        RuleForEach(c => c.SelectedKeys).NotEmpty().MaximumLength(1);
    }
}

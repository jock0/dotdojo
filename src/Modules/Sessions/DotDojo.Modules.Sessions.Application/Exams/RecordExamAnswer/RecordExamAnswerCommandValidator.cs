using FluentValidation;

namespace DotDojo.Modules.Sessions.Application.Exams.RecordExamAnswer;

internal sealed class RecordExamAnswerCommandValidator : AbstractValidator<RecordExamAnswerCommand>
{
    public RecordExamAnswerCommandValidator()
    {
        RuleFor(c => c.SessionId).NotEmpty();
        RuleFor(c => c.QuestionId).NotEmpty().MaximumLength(64);
        // An empty selection is allowed: it clears the answer.
        RuleFor(c => c.SelectedKeys).NotNull();
    }
}

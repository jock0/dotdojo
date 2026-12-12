using FluentValidation;

namespace DotDojo.Modules.Questions.Application.Questions.ImportQuestions;

internal sealed class ImportQuestionsCommandValidator : AbstractValidator<ImportQuestionsCommand>
{
    public ImportQuestionsCommandValidator()
    {
        RuleFor(c => c.Folder).NotEmpty();
    }
}

using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Application.Abstractions.Data;
using DotDojo.Modules.Questions.Domain.Questions;
using DotDojo.Modules.Questions.Domain.Themes;

namespace DotDojo.Modules.Questions.Application.Questions.ImportQuestions;

internal sealed class ImportQuestionsCommandHandler(
    IQuestionContentSource contentSource,
    IQuestionRepository questionRepository,
    IThemeRepository themeRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ImportQuestionsCommand, ImportQuestionsReport>
{
    public async Task<Result<ImportQuestionsReport>> Handle(
        ImportQuestionsCommand request,
        CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<QuestionContent>> read = await contentSource.ReadAsync(request.Folder, cancellationToken);
        if (read.IsFailure)
        {
            return Result.Failure<ImportQuestionsReport>(read.Error);
        }

        IReadOnlyList<QuestionContent> contents = read.Value;

        Error[] errors = CheckAll(contents);
        if (errors.Length > 0)
        {
            return Result.Failure<ImportQuestionsReport>(new ValidationError(errors));
        }

        int themesCreated = await AddMissingThemesAsync(contents, cancellationToken);

        IReadOnlyDictionary<string, Question> stored = await questionRepository.GetManyAsync(
            [.. contents.Select(c => c.Id)],
            cancellationToken);

        int created = 0, updated = 0, unchanged = 0;

        foreach (QuestionContent content in contents)
        {
            if (!stored.TryGetValue(content.Id, out Question? question))
            {
                questionRepository.Insert(Question.Create(content).Value);
                created++;
            }
            else if (content.Version > question.Version)
            {
                Result revised = question.Revise(content);
                if (revised.IsFailure)
                {
                    return Result.Failure<ImportQuestionsReport>(revised.Error);
                }

                updated++;
            }
            else
            {
                unchanged++;
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ImportQuestionsReport(created, updated, unchanged, themesCreated);
    }

    private static Error[] CheckAll(IReadOnlyList<QuestionContent> contents)
    {
        IEnumerable<Error> duplicates = contents
            .GroupBy(c => c.Id, StringComparer.Ordinal)
            .Where(g => g.Count() > 1)
            .Select(g => ImportErrors.DuplicateId(g.Key));

        return [.. duplicates, .. contents.SelectMany(QuestionRules.Check)];
    }

    private async Task<int> AddMissingThemesAsync(
        IReadOnlyList<QuestionContent> contents,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<string> known = await themeRepository.GetCodesAsync(cancellationToken);

        string[] missing = [.. contents.Select(c => c.ThemeCode).Distinct(StringComparer.Ordinal).Except(known)];

        foreach (string code in missing)
        {
            themeRepository.Insert(Theme.Create(code).Value);
        }

        return missing.Length;
    }
}

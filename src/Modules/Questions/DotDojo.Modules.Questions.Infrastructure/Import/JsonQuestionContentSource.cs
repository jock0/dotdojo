using System.Text.Json;
using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Modules.Questions.Domain.Questions;

namespace DotDojo.Modules.Questions.Infrastructure.Import;

/// <summary>Reads every <c>*.json</c> file of a folder; each file holds an array of questions.</summary>
internal sealed class JsonQuestionContentSource : IQuestionContentSource
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<IReadOnlyList<QuestionContent>>> ReadAsync(
        string folder,
        CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(folder))
        {
            return Result.Failure<IReadOnlyList<QuestionContent>>(ImportErrors.FolderNotFound(folder));
        }

        string[] files = [.. Directory.EnumerateFiles(folder, "*.json").Order(StringComparer.Ordinal)];
        if (files.Length == 0)
        {
            return Result.Failure<IReadOnlyList<QuestionContent>>(ImportErrors.NoQuestions(folder));
        }

        List<QuestionContent> contents = [];
        List<Error> errors = [];

        foreach (string file in files)
        {
            string name = Path.GetFileName(file);
            IReadOnlyList<QuestionFile>? questions;

            try
            {
                await using FileStream stream = File.OpenRead(file);
                questions = await JsonSerializer.DeserializeAsync<IReadOnlyList<QuestionFile>>(
                    stream,
                    JsonOptions,
                    cancellationToken);
            }
            catch (JsonException exception)
            {
                errors.Add(ImportErrors.UnreadableFile(name, exception.Message));
                continue;
            }

            foreach (QuestionFile question in questions ?? [])
            {
                Result<QuestionContent> mapped = QuestionFileMapper.Map(question, name);
                if (mapped.IsSuccess)
                {
                    contents.Add(mapped.Value);
                }
                else
                {
                    errors.Add(mapped.Error);
                }
            }
        }

        return errors.Count > 0
            ? Result.Failure<IReadOnlyList<QuestionContent>>(new ValidationError([.. errors]))
            : contents;
    }
}

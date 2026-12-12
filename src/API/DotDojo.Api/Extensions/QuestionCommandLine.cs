using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Modules.Questions.Application.Questions.RepublishQuestions;
using MediatR;

namespace DotDojo.Api.Extensions;

/// <summary>
/// Command line verbs of the question bank, run with <c>dotnet run --project src/API/DotDojo.Api -- &lt;verb&gt;</c>:
/// <list type="bullet">
/// <item><c>import-questions &lt;folder&gt;</c> loads content/questions into the bank;</item>
/// <item><c>republish-questions</c> announces every published question again, for a module that started
/// listening after the import. The events wait in the outbox until the API runs.</item>
/// </list>
/// There are no accounts in the MVP, so none of this is exposed over HTTP.
/// </summary>
internal static partial class QuestionCommandLine
{
    private const string ImportVerb = "import-questions";
    private const string RepublishVerb = "republish-questions";

    internal static bool IsRequested(string[] args) => args is [ImportVerb, ..] or [RepublishVerb, ..];

    internal static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        ILogger logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(QuestionCommandLine));

        using IServiceScope scope = app.Services.CreateScope();
        ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();

        return args switch
        {
            [ImportVerb, string folder] => await ImportAsync(sender, logger, Path.GetFullPath(folder)),
            [RepublishVerb] => await RepublishAsync(sender, logger),
            _ => Usage(logger)
        };
    }

    private static async Task<int> ImportAsync(ISender sender, ILogger logger, string folder)
    {
        Result<ImportQuestionsReport> result = await sender.Send(new ImportQuestionsCommand(folder));

        if (result.IsFailure)
        {
            return Rejected(logger, result.Error);
        }

        ImportQuestionsReport report = result.Value;
        LogImported(logger, folder, report.Created, report.Updated, report.Unchanged, report.ThemesCreated);
        return 0;
    }

    private static async Task<int> RepublishAsync(ISender sender, ILogger logger)
    {
        Result<int> result = await sender.Send(new RepublishQuestionsCommand());

        if (result.IsFailure)
        {
            return Rejected(logger, result.Error);
        }

        LogRepublished(logger, result.Value);
        return 0;
    }

    private static int Rejected(ILogger logger, Error error)
    {
        Error[] errors = error is ValidationError validation ? validation.Errors : [error];
        foreach (Error each in errors)
        {
            LogRejected(logger, each.Code, each.Description);
        }

        return 1;
    }

    private static int Usage(ILogger logger)
    {
        LogUsage(logger, ImportVerb, RepublishVerb);
        return 2;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Usage: {ImportVerb} <folder of question files> | {RepublishVerb}")]
    private static partial void LogUsage(ILogger logger, string importVerb, string republishVerb);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Imported {Folder}: {Created} created, {Updated} updated, {Unchanged} unchanged, {ThemesCreated} new themes")]
    private static partial void LogImported(
        ILogger logger,
        string folder,
        int created,
        int updated,
        int unchanged,
        int themesCreated);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Republished {Count} questions: the events leave the outbox when the API runs")]
    private static partial void LogRepublished(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Rejected: {Code} {Description}")]
    private static partial void LogRejected(ILogger logger, string code, string description);
}

using System.Globalization;
using System.Security.Cryptography;
using DotDojo.Common.Application.Clock;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Publishing;
using DotDojo.Modules.Diffusion.Application.Connections;
using DotDojo.Modules.Diffusion.Application.Connections.GetLinkedInConnection;
using DotDojo.Modules.Diffusion.Application.Posts.GetPostPreview;
using DotDojo.Modules.Diffusion.Application.Posts.PublishQuestionOfTheDay;
using MediatR;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DotDojo.Modules.Diffusion.Presentation.Management;

/// <summary>
/// Les deux boutons du jour sur la page de gestion. « Essai » fait le mode essai pour la question du jour, quel que
/// soit <c>Diffusion:LinkedIn:DryRun</c>. « Publier pour de vrai » publie, quel que soit <c>DryRun</c>, après une page
/// de confirmation qui rappelle le jour, la langue et le texte du post ; il exige <c>Diffusion:LinkedIn:Enabled</c> et
/// une connexion valide. Chaque formulaire porte son jeton antiforgery ; la confirmation porte en plus une preuve
/// chiffrée, liée au jour et valable dix minutes, que seule l'étape précédente délivre.
/// </summary>
public static partial class LinkedInManagement
{
    /// <summary>« Essai » (POST) ; <c>/en</c> devant pour l'anglais.</summary>
    public const string DryRunPath = "/diffusion/linkedin/dry-run";

    /// <summary>« Publier pour de vrai » (POST), qui mène à la confirmation ; <c>/en</c> devant pour l'anglais.</summary>
    public const string PublishPath = "/diffusion/linkedin/publish";

    /// <summary>La confirmation de « Publier pour de vrai » (POST), qui publie ; <c>/en</c> devant pour l'anglais.</summary>
    public const string ConfirmPath = "/diffusion/linkedin/publish/confirm";

    /// <summary>Le champ caché de la confirmation : le jour chiffré, valable <see cref="ConfirmationLifetime"/>.</summary>
    public const string ConfirmationField = "confirmation";

    /// <summary>Combien de temps la page de confirmation reste valable : dix minutes.</summary>
    public static readonly TimeSpan ConfirmationLifetime = TimeSpan.FromMinutes(10);

    private const string ConfirmationPurpose = "DotDojo.Diffusion.LinkedIn.PublishConfirmation";

    private static void MapPublication(RouteGroupBuilder group)
    {
        foreach (string language in new[] { French, English })
        {
            group.MapPost(In(language, DryRunPath), (HttpContext context, ISender sender) => DryRunAsync(context, sender, language));
            group.MapPost(In(language, PublishPath), (HttpContext context, ISender sender) => ConfirmAsync(context, sender, language));
            group.MapPost(In(language, ConfirmPath), (HttpContext context, ISender sender) => PublishAsync(context, sender, language));
        }
    }

    // A one-button form, with the antiforgery token of this browser.
    private static PageForm ActionForm(
        HttpContext context,
        string language,
        string path,
        string button,
        IReadOnlyList<(string Name, string Value)>? fields = null)
    {
        AntiforgeryTokenSet tokens = context.RequestServices.GetRequiredService<IAntiforgery>().GetAndStoreTokens(context);
        return new PageForm(In(language, path), tokens.FormFieldName, tokens.RequestToken!, ManagementPage.Text(button, language), fields);
    }

    // « Dry run »: the dry run of the day, whatever Diffusion:LinkedIn:DryRun says, once per day like the job's.
    private static async Task<IResult> DryRunAsync(HttpContext context, ISender sender, string language)
    {
        ILogger logger = Logger(context);
        if (!await ValidFormAsync(context, logger))
        {
            return Message(context, StatusCodes.Status400BadRequest, language, "FormInvalid");
        }

        IPublicationSettings settings = context.RequestServices.GetRequiredService<IPublicationSettings>();
        DateOnly day = Today(context);
        Result<PublishOutcome> result = await sender.Send(
            new PublishQuestionOfTheDayCommand(day, settings.Language, settings.PublicBaseUrl, DryRun: true),
            context.RequestAborted);

        if (result.IsFailure)
        {
            LogActionFailed(logger, "dry run", day, result.Error.Code);
            return Message(context, StatusCodes.Status502BadGateway, language, "DryRunFailed", result.Error.Code);
        }

        LogActionDone(logger, "dry run", day, result.Value);
        return result.Value switch
        {
            PublishOutcome.DryRun => Message(context, StatusCodes.Status200OK, language, "DryRunDone"),
            PublishOutcome.NoQuestion => Message(context, StatusCodes.Status409Conflict, language, "PublishNoQuestion"),
            _ => Message(context, StatusCodes.Status409Conflict, language, "DryRunAlreadyHandled")
        };
    }

    // « Publish for real », first step: nothing is sent; the page recalls the post and asks for a confirmation.
    private static async Task<IResult> ConfirmAsync(HttpContext context, ISender sender, string language)
    {
        ILogger logger = Logger(context);
        if (!await ValidFormAsync(context, logger))
        {
            return Message(context, StatusCodes.Status400BadRequest, language, "FormInvalid");
        }

        if (await RefusalAsync(context, sender, logger, language) is { } refused)
        {
            return refused;
        }

        IPublicationSettings settings = context.RequestServices.GetRequiredService<IPublicationSettings>();
        DateOnly day = Today(context);
        Result<PostPreview> preview = await sender.Send(
            new GetPostPreviewQuery(day, settings.Language, settings.PublicBaseUrl),
            context.RequestAborted);
        if (preview.IsFailure)
        {
            return Message(context, StatusCodes.Status409Conflict, language, "PublishNoQuestion");
        }

        string confirmation = Confirmations(context).Protect(Stamp(day), ConfirmationLifetime);
        PostPreview post = preview.Value;
        return Page(
            context,
            StatusCodes.Status200OK,
            language,
            PagePath,
            [
                ManagementPage.Text("ConfirmIntro", language, post.Day.ToDateTime(TimeOnly.MinValue), post.Language),
                ManagementPage.Text("ConfirmQuestion", language, post.Theme, post.Level),
                ManagementPage.Text("ConfirmText", language, post.Commentary)
            ],
            [(ManagementPage.Text("Cancel", language), In(language, PagePath))],
            [ActionForm(context, language, ConfirmPath, "ConfirmButton", [(ConfirmationField, confirmation)])]);
    }

    // « Publish for real », confirmed: the real post of the day, whatever Diffusion:LinkedIn:DryRun says.
    private static async Task<IResult> PublishAsync(HttpContext context, ISender sender, string language)
    {
        ILogger logger = Logger(context);
        if (!await ValidFormAsync(context, logger))
        {
            return Message(context, StatusCodes.Status400BadRequest, language, "FormInvalid");
        }

        DateOnly day = Today(context);
        if (!await ConfirmedAsync(context, day))
        {
            LogActionRefused(logger, "the confirmation is missing, expired or of another day");
            return Message(context, StatusCodes.Status400BadRequest, language, "ConfirmExpired");
        }

        if (await RefusalAsync(context, sender, logger, language) is { } refused)
        {
            return refused;
        }

        IPublicationSettings settings = context.RequestServices.GetRequiredService<IPublicationSettings>();
        Result<PublishOutcome> result = await sender.Send(
            new PublishQuestionOfTheDayCommand(day, settings.Language, settings.PublicBaseUrl, DryRun: false),
            context.RequestAborted);

        if (result.IsFailure)
        {
            LogActionFailed(logger, "real post", day, result.Error.Code);
            int status = result.Error.Type == ErrorType.Failure
                ? StatusCodes.Status502BadGateway
                : StatusCodes.Status409Conflict;
            return Message(context, status, language, "PublishFailed", result.Error.Code);
        }

        LogActionDone(logger, "real post", day, result.Value);
        return result.Value switch
        {
            PublishOutcome.Published => Message(context, StatusCodes.Status200OK, language, "PublishedNow"),
            PublishOutcome.NoQuestion => Message(context, StatusCodes.Status409Conflict, language, "PublishNoQuestion"),
            _ => Message(context, StatusCodes.Status409Conflict, language, "PublishAlreadyHandled")
        };
    }

    // A real post needs the switch on and a usable connection: otherwise nothing is reserved, nothing is sent.
    private static async Task<IResult?> RefusalAsync(HttpContext context, ISender sender, ILogger logger, string language)
    {
        if (!context.RequestServices.GetRequiredService<IPublicationSettings>().Enabled)
        {
            LogActionRefused(logger, "Diffusion:LinkedIn:Enabled is false");
            return Message(context, StatusCodes.Status409Conflict, language, "PublishDisabled");
        }

        Result<LinkedInConnectionView> connection = await sender.Send(new GetLinkedInConnectionQuery(), context.RequestAborted);
        if (connection is not { IsSuccess: true, Value: { Connected: true, Expired: false } })
        {
            LogActionRefused(logger, "no usable LinkedIn token");
            return Message(context, StatusCodes.Status409Conflict, language, "PublishNotConnected");
        }

        return null;
    }

    private static async Task<bool> ValidFormAsync(HttpContext context, ILogger logger)
    {
        if (await context.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(context))
        {
            return true;
        }

        LogActionRefused(logger, "the antiforgery token is missing or invalid");
        return false;
    }

    private static async Task<bool> ConfirmedAsync(HttpContext context, DateOnly day)
    {
        IFormCollection form = await context.Request.ReadFormAsync(context.RequestAborted);
        string? confirmation = form[ConfirmationField];
        if (string.IsNullOrEmpty(confirmation))
        {
            return false;
        }

        try
        {
            return Confirmations(context).Unprotect(confirmation) == Stamp(day);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private static ITimeLimitedDataProtector Confirmations(HttpContext context) =>
        context.RequestServices.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector(ConfirmationPurpose)
            .ToTimeLimitedDataProtector();

    private static string Stamp(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateOnly Today(HttpContext context) =>
        DateOnly.FromDateTime(context.RequestServices.GetRequiredService<IDateTimeProvider>().UtcNow);

    private static ILogger Logger(HttpContext context) =>
        context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(LogCategory);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LinkedIn management action refused: {Reason}")]
    private static partial void LogActionRefused(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn {Action} of {Day} from the management page failed: {Code}")]
    private static partial void LogActionFailed(ILogger logger, string action, DateOnly day, string code);

    [LoggerMessage(Level = LogLevel.Information, Message = "LinkedIn {Action} of {Day} from the management page: {Outcome}")]
    private static partial void LogActionDone(ILogger logger, string action, DateOnly day, PublishOutcome outcome);
}

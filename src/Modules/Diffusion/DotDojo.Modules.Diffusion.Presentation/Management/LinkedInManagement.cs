using System.Security.Cryptography;
using System.Text;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Connections;
using DotDojo.Modules.Diffusion.Application.Connections.ConnectLinkedIn;
using DotDojo.Modules.Diffusion.Application.Connections.GetLinkedInAuthorizationUrl;
using DotDojo.Modules.Diffusion.Application.Connections.GetLinkedInConnection;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace DotDojo.Modules.Diffusion.Presentation.Management;

/// <summary>
/// Les pages de gestion de la connexion à LinkedIn : l'état de la connexion, le départ vers LinkedIn, l'adresse de
/// rappel, et les deux boutons du jour, « Essai » et « Publier pour de vrai ». Elles ne répondent que sur le port de
/// gestion, deux fois gardé : la route exige ce port dans l'en-tête <c>Host</c> (<c>RequireHost</c>), et un filtre
/// vérifie le port local de la connexion TCP, qu'aucun en-tête ne peut imiter. Sur le port public, elles n'existent pas
/// (404). Le <c>state</c> anti-CSRF est aléatoire, à usage unique, expire après dix minutes et reste lié au navigateur
/// par un cookie chiffré (Data Protection), HttpOnly. Chaque bouton est un POST qui exige le jeton antiforgery d'ASP.NET
/// Core posé par la page de gestion.
/// </summary>
public static partial class LinkedInManagement
{
    /// <summary>La page de gestion, en français ; <c>/en</c> devant pour l'anglais.</summary>
    public const string PagePath = "/diffusion/linkedin";

    /// <summary>Le départ vers la page d'autorisation de LinkedIn ; <c>/en</c> devant pour l'anglais.</summary>
    public const string ConnectPath = "/diffusion/linkedin/connect";

    /// <summary>L'adresse de rappel, celle que l'application LinkedIn déclare.</summary>
    public const string CallbackPath = "/diffusion/linkedin/callback";

    /// <summary>Le cookie qui lie le <c>state</c> au navigateur qui a lancé la connexion.</summary>
    public const string StateCookie = "dotdojo.linkedin.state";

    // Nothing but the document itself: no script, no style, never in a frame; a form only to the page's own origin.
    internal const string PagePolicy = "default-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";

    private const string StatePurpose = "DotDojo.Diffusion.LinkedIn.State";
    private const string English = "en";
    private const string French = "fr";
    private const string LogCategory = "DotDojo.Modules.Diffusion.Presentation.Management";

    /// <summary>Enregistre ce que les pages de gestion utilisent : les <c>state</c> en attente de leur rappel.</summary>
    public static IServiceCollection AddLinkedInManagement(this IServiceCollection services)
    {
        services.TryAddSingleton<LinkedInStates>();
        return services;
    }

    /// <summary>
    /// Publie les pages de gestion sur le port <paramref name="port"/> seulement : sur tout autre port, aucune ne
    /// répond.
    /// </summary>
    public static RouteGroupBuilder MapLinkedInManagement(this IEndpointRouteBuilder app, int port)
    {
        RouteGroupBuilder group = app.MapGroup(string.Empty)
            .RequireHost($"*:{port}")
            .AddEndpointFilter(async (context, next) =>
                context.HttpContext.Connection.LocalPort == port ? await next(context) : Results.NotFound())
            .ExcludeFromDescription();

        group.MapGet(PagePath, (HttpContext context, ISender sender) => ShowAsync(context, sender, French));
        group.MapGet($"/en{PagePath}", (HttpContext context, ISender sender) => ShowAsync(context, sender, English));
        group.MapGet(ConnectPath, (HttpContext context, ISender sender) => ConnectAsync(context, sender, French));
        group.MapGet($"/en{ConnectPath}", (HttpContext context, ISender sender) => ConnectAsync(context, sender, English));
        group.MapGet(CallbackPath, CallbackAsync);
        MapPublication(group);

        return group;
    }

    private static async Task<IResult> ShowAsync(HttpContext context, ISender sender, string language)
    {
        Result<LinkedInConnectionView> result = await sender.Send(new GetLinkedInConnectionQuery(), context.RequestAborted);
        LinkedInConnectionView view = result.IsSuccess ? result.Value : LinkedInConnectionView.None;

        List<string> paragraphs = [ManagementPage.Text("Intro", language)];
        if (context.Request.Query["result"] == "connected")
        {
            paragraphs.Add(ManagementPage.Text("JustConnected", language));
        }

        paragraphs.Add(view switch
        {
            { Connected: false } => ManagementPage.Text("NotConnected", language),
            { Expired: true } => ManagementPage.Text("Expired", language, view.Author!, view.ExpiresOnUtc!.Value),
            _ => ManagementPage.Text("Connected", language, view.Author!, view.ExpiresOnUtc!.Value, view.DaysLeft)
        });
        paragraphs.Add(ManagementPage.Text("Limit", language));

        // The two buttons of the day: a dry run always, a real post with a usable connection only.
        paragraphs.Add(ManagementPage.Text("ActionsIntro", language));
        List<PageForm> forms = [ActionForm(context, language, DryRunPath, "DryRunButton")];
        if (view is { Connected: true, Expired: false })
        {
            forms.Add(ActionForm(context, language, PublishPath, "PublishButton"));
        }

        return Page(
            context,
            StatusCodes.Status200OK,
            language,
            PagePath,
            paragraphs,
            [(ManagementPage.Text(view.Connected ? "Reconnect" : "Connect", language), In(language, ConnectPath))],
            forms);
    }

    private static async Task<IResult> ConnectAsync(HttpContext context, ISender sender, string language)
    {
        LinkedInStates states = context.RequestServices.GetRequiredService<LinkedInStates>();
        PendingState pending = states.Issue(language);

        Result<Uri> authorization = await sender.Send(new GetLinkedInAuthorizationUrlQuery(pending.State), context.RequestAborted);
        if (authorization.IsFailure)
        {
            states.Consume(pending.State);
            return Message(context, StatusCodes.Status503ServiceUnavailable, language, "NotConfigured");
        }

        context.Response.Cookies.Append(StateCookie, Protector(context).Protect(pending.State), StateCookieOptions());
        Secure(context);
        return Results.Redirect(authorization.Value.AbsoluteUri);
    }

    private static async Task<IResult> CallbackAsync(HttpContext context, ISender sender)
    {
        ILogger logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(LogCategory);
        IQueryCollection query = context.Request.Query;
        string? state = query["state"];
        string? bound = Unprotect(context, context.Request.Cookies[StateCookie]);

        // The state is single use whatever happens next: the cookie goes at once.
        context.Response.Cookies.Delete(StateCookie, StateCookieOptions());

        if (string.IsNullOrEmpty(state) || bound is null || !SameValue(state, bound))
        {
            LogStateRefused(logger, "missing, or not the one of this browser");
            return Message(context, StatusCodes.Status400BadRequest, French, "StateInvalid");
        }

        StateCheck check = context.RequestServices.GetRequiredService<LinkedInStates>().Consume(state);
        if (check.Status != StateStatus.Valid)
        {
            LogStateRefused(logger, check.Status == StateStatus.Expired ? "expired" : "unknown or already used");
            return Message(
                context,
                StatusCodes.Status400BadRequest,
                check.Pending?.Language ?? French,
                check.Status == StateStatus.Expired ? "StateExpired" : "StateInvalid");
        }

        string language = check.Pending!.Language;
        string? error = query["error"];
        if (!string.IsNullOrEmpty(error))
        {
            string code = ErrorCode(error);
            LogDenied(logger, code);
            return Message(context, StatusCodes.Status400BadRequest, language, "Denied", code);
        }

        string? authorizationCode = query["code"];
        if (string.IsNullOrEmpty(authorizationCode))
        {
            LogConnectionFailed(logger, "Diffusion.LinkedIn.MissingCode");
            return Message(context, StatusCodes.Status400BadRequest, language, "Failed", "Diffusion.LinkedIn.MissingCode");
        }

        Result<LinkedInConnectionView> connected =
            await sender.Send(new ConnectLinkedInCommand(authorizationCode), context.RequestAborted);
        if (connected.IsFailure)
        {
            LogConnectionFailed(logger, connected.Error.Code);
            int status = connected.Error.Type == ErrorType.Failure
                ? StatusCodes.Status502BadGateway
                : StatusCodes.Status400BadRequest;
            return Message(context, status, language, "Failed", connected.Error.Code);
        }

        LogConnected(logger, connected.Value.Author!, connected.Value.ExpiresOnUtc!.Value);
        Secure(context);
        return Results.Redirect($"{In(language, PagePath)}?result=connected");
    }

    private static IResult Message(HttpContext context, int status, string language, string text, params object[] values) =>
        Page(
            context,
            status,
            language,
            PagePath,
            [ManagementPage.Text(text, language, values)],
            [(ManagementPage.Text("Back", language), In(language, PagePath))]);

    private static IResult Page(
        HttpContext context,
        int status,
        string language,
        string path,
        IEnumerable<string> paragraphs,
        IEnumerable<(string Text, string Path)> links,
        IEnumerable<PageForm>? forms = null)
    {
        Secure(context);
        string otherLanguage = language == English ? French : English;
        string html = ManagementPage.Render(language, In(otherLanguage, path), paragraphs, links, forms ?? []);
        return Results.Content(html, "text/html; charset=utf-8", Encoding.UTF8, status);
    }

    // Never cached, never indexed, never sent as a referrer (the callback address carries the code), and a policy of
    // its own: the one of the site upgrades http to https, which the address through the tunnel is not.
    private static void Secure(HttpContext context)
    {
        IHeaderDictionary headers = context.Response.Headers;
        headers.CacheControl = "no-store";
        headers.ContentSecurityPolicy = PagePolicy;
        headers["Referrer-Policy"] = "no-referrer";
        headers["X-Robots-Tag"] = "noindex, nofollow";
    }

    private static CookieOptions StateCookieOptions() =>
        new()
        {
            HttpOnly = true,
            // Lax, not Strict: the callback is a navigation from linkedin.com, which must carry the cookie.
            SameSite = SameSiteMode.Lax,
            // Secure even over http: browsers treat http://localhost, the end of the SSH tunnel, as a secure context.
            Secure = true,
            Path = PagePath,
            MaxAge = LinkedInStates.Lifetime,
            IsEssential = true
        };

    private static IDataProtector Protector(HttpContext context) =>
        context.RequestServices.GetRequiredService<IDataProtectionProvider>().CreateProtector(StatePurpose);

    private static string? Unprotect(HttpContext context, string? cookie)
    {
        if (string.IsNullOrEmpty(cookie))
        {
            return null;
        }

        try
        {
            return Protector(context).Unprotect(cookie);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private static bool SameValue(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(left), Encoding.UTF8.GetBytes(right));

    // The error code of LinkedIn goes back to the page and the log: only a short word of letters and underscores.
    private static string ErrorCode(string error) =>
        error.Length <= 64 && error.All(c => char.IsAsciiLetterLower(c) || c == '_') ? error : "unknown_error";

    private static string In(string language, string path) => language == English ? $"/en{path}" : path;

    [LoggerMessage(Level = LogLevel.Warning, Message = "LinkedIn callback refused: the state is {Reason}")]
    private static partial void LogStateRefused(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LinkedIn refused the connection: {Error}")]
    private static partial void LogDenied(ILogger logger, string error);

    [LoggerMessage(Level = LogLevel.Error, Message = "LinkedIn connection failed: {Code}")]
    private static partial void LogConnectionFailed(ILogger logger, string code);

    [LoggerMessage(Level = LogLevel.Information, Message = "LinkedIn connected as {AuthorUrn}, token valid until {ExpiresOnUtc:u}")]
    private static partial void LogConnected(ILogger logger, string authorUrn, DateTime expiresOnUtc);
}

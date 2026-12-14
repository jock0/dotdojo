using Microsoft.AspNetCore.Diagnostics;

namespace DotDojo.Api.Extensions;

/// <summary>
/// An address no endpoint answers: instead of an empty 404, the not-found page of the site (Pages/NotFoundPage), with
/// its header, footer, theme and language, and still status 404. Only for a page a browser asks for: the API, the
/// files and the forms keep their bare status codes.
/// </summary>
internal static class NotFoundPageExtensions
{
    private const string NotFoundPath = "/introuvable";

    internal static WebApplication UseNotFoundPage(this WebApplication app)
    {
        app.UseStatusCodePagesWithReExecute(NotFoundPath, createScopeForStatusCodePages: true);

        // Runs twice for an unknown page: on the request, then on its re-execution, after routing chose the page.
        app.Use(async (context, next) =>
        {
            IStatusCodeReExecuteFeature? reExecuted = context.Features.Get<IStatusCodeReExecuteFeature>();
            if (reExecuted is null)
            {
                if (!IsPage(context.Request) && context.Features.Get<IStatusCodePagesFeature>() is { } statusCodePages)
                {
                    statusCodePages.Enabled = false;
                }

                await next(context);
                return;
            }

            // Another error (a 400, a 405…) keeps its status and its empty body: "not found" would be wrong.
            if (reExecuted.OriginalStatusCode != StatusCodes.Status404NotFound)
            {
                return;
            }

            // The page renders under the address asked for: its language (/en/…), the language switch and the theme
            // links follow it, as on any other page. Routing has already chosen the not-found page.
            context.Request.PathBase = reExecuted.OriginalPathBase;
            context.Request.Path = reExecuted.OriginalPath;
            context.Request.QueryString = new QueryString(reExecuted.OriginalQueryString);

            await next(context);
        });

        return app;
    }

    // A page: read with GET or HEAD, outside the API, the framework and the static files (/_framework, /_content…).
    private static bool IsPage(HttpRequest request) =>
        (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
        && !request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
        && !request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase)
        && !(request.Path.Value ?? string.Empty).StartsWith("/_", StringComparison.Ordinal);
}

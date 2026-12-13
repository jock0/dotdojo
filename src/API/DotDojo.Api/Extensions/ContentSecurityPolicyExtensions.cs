using System.Security.Cryptography;

namespace DotDojo.Api.Extensions;

/// <summary>
/// The Content-Security-Policy of every response, sent as an HTTP header (never a meta tag): only what DotDojo serves
/// itself, no 'unsafe-inline'. A fresh nonce per response allows one inline script, the one the CDN in front of the
/// site injects (it copies the nonce of the header); DotDojo itself writes no inline script and no inline style.
/// </summary>
internal static class ContentSecurityPolicyExtensions
{
    internal const string Header = "Content-Security-Policy";

    internal static WebApplication UseContentSecurityPolicy(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            context.Response.Headers[Header] = Policy(NewNonce());
            await next();
        });

        return app;
    }

    internal static string Policy(string nonce) =>
        "default-src 'self'; " +
        $"script-src 'self' 'nonce-{nonce}'; " +
        "style-src 'self'; " +
        "img-src 'self' data:; " +
        "font-src 'self'; " +
        // Blazor Interactive Server: its WebSocket goes back to the same origin, which 'self' covers.
        "connect-src 'self'; " +
        "form-action 'self'; " +
        "base-uri 'self'; " +
        "frame-ancestors 'none'; " +
        "object-src 'none'; " +
        "upgrade-insecure-requests";

    private static string NewNonce() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
}

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;

namespace DotDojo.Modules.Diffusion.IntegrationTests.Abstractions;

/// <summary>
/// A GET request to the site under test as it arrives on a given TCP port: the local port of the connection (what the
/// management filter reads) and the Host header (what RequireHost reads) are both set, apart when a test forges one.
/// </summary>
public static class ManagementRequests
{
    public static async Task<Answer> GetAsync(
        this TestServer server,
        string pathAndQuery,
        int localPort,
        int? hostPort = null,
        string? cookie = null)
    {
        ArgumentNullException.ThrowIfNull(server);

        string[] parts = pathAndQuery.Split('?', 2);
        HttpContext context = await server.SendAsync(request =>
        {
            request.Request.Method = HttpMethods.Get;
            request.Request.Scheme = "http";
            request.Request.Host = new HostString("localhost", hostPort ?? localPort);
            request.Request.Path = parts[0];
            request.Request.QueryString = parts.Length > 1 ? new QueryString($"?{parts[1]}") : QueryString.Empty;
            request.Request.Headers.Accept = "text/html";
            request.Connection.LocalPort = localPort;
            if (cookie is not null)
            {
                request.Request.Headers.Cookie = cookie;
            }
        });

        using var reader = new StreamReader(context.Response.Body);
        string body = await reader.ReadToEndAsync();

        return new Answer(context.Response.StatusCode, context.Response.Headers, body);
    }
}

/// <summary>The status, the headers and the body of an answer.</summary>
public sealed record Answer(int Status, IHeaderDictionary Headers, string Body)
{
    public string? Location => Headers.Location.ToString() is { Length: > 0 } location ? location : null;

    /// <summary>The <c>name=value</c> part of the cookie <paramref name="name"/> set by this answer, or null.</summary>
    public string? Cookie(string name) =>
        Headers.SetCookie
            .Select(header => header!.Split(';')[0])
            .FirstOrDefault(pair => pair.StartsWith($"{name}=", StringComparison.Ordinal) && pair.Length > name.Length + 1);
}

using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace DotDojo.Modules.Diffusion.IntegrationTests.Abstractions;

/// <summary>
/// LinkedIn as the primary handler of the OAuth client: the token endpoint and userinfo answer what the test set; any
/// other address is a 404. No call ever leaves the test.
/// </summary>
public sealed class FakeLinkedIn : HttpMessageHandler
{
    public const string AccessToken = "integration-access-token-value";

    private readonly ConcurrentQueue<string> _calls = new();

    /// <summary>The status of the token endpoint: 200 with a 60-day token, or an error with invalid_request.</summary>
    public HttpStatusCode TokenStatus { get; set; } = HttpStatusCode.OK;

    /// <summary>The member that userinfo returns.</summary>
    public string Sub { get; set; } = "member-sub";

    /// <summary>The paths called, in order.</summary>
    public IReadOnlyList<string> Calls => [.. _calls];

    public int TokenCalls => Calls.Count(path => path == "/oauth/v2/accessToken");

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string path = request.RequestUri!.AbsolutePath;
        _calls.Enqueue(path);

        return Task.FromResult(path switch
        {
            "/oauth/v2/accessToken" when TokenStatus == HttpStatusCode.OK => Json(
                HttpStatusCode.OK,
                $$"""{"access_token":"{{AccessToken}}","expires_in":5184000,"scope":"openid,profile,w_member_social"}"""),
            "/oauth/v2/accessToken" => Json(TokenStatus, """{"error":"invalid_request","error_description":"authorization code not found"}"""),
            "/v2/userinfo" when request.Headers.Authorization?.Parameter == AccessToken => Json(
                HttpStatusCode.OK,
                $$"""{"sub":"{{Sub}}","name":"Someone"}"""),
            "/v2/userinfo" => Json(HttpStatusCode.Unauthorized, "{}"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        });
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}

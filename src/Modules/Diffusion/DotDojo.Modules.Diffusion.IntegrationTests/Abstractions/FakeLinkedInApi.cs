using WireMock;
using WireMock.Logging;
using WireMock.Matchers;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using WireMock.Settings;

namespace DotDojo.Modules.Diffusion.IntegrationTests.Abstractions;

/// <summary>
/// The REST API of LinkedIn (Images API, Posts API) as a WireMock server on a local port. The publisher of the site
/// still calls https://api.linkedin.com and https://www.linkedin.com: <see cref="Redirect"/>, its primary handler,
/// sends every request here instead. No call ever leaves the machine.
/// </summary>
public sealed class FakeLinkedInApi : IDisposable
{
    public const string Image = "urn:li:image:C4E10AQFakeImage";
    public const string PostUrn = "urn:li:share:7000000000000000042";
    public const string UploadPath = "/dms-uploads/C4E10AQFakeImage/uploaded-image/0";

    private WireMockServer? _server;

    private WireMockServer Server => _server ?? throw new InvalidOperationException("The fake LinkedIn is not started.");

    /// <summary>The requests received, oldest first.</summary>
    public IReadOnlyList<IRequestMessage> Requests =>
        [.. Server.LogEntries.Select(e => e.RequestMessage!).OrderBy(r => r.DateTime)];

    public void Start() =>
        _server = WireMockServer.Start(new WireMockServerSettings { Logger = new WireMockNullLogger() });

    /// <summary>Forgets the answers and the requests of the previous test.</summary>
    public void Reset()
    {
        Server.ResetMappings();
        Server.ResetLogEntries();
        Server.ResetScenarios();
    }

    public int CallsTo(string method, string pathPrefix) =>
        Requests.Count(r => r.Method == method && r.AbsolutePath.StartsWith(pathPrefix, StringComparison.Ordinal));

    /// <summary>initializeUpload answers <paramref name="responses"/> in turn, the last one for good.</summary>
    public FakeLinkedInApi InitializeUpload(params Func<IResponseBuilder>[] responses) =>
        InTurn("initialize", Request.Create().WithPath("/rest/images").WithParam("action", "initializeUpload").UsingPost(), responses);

    public FakeLinkedInApi Upload(int status = 201)
    {
        Server.Given(Request.Create().WithPath(UploadPath).UsingPut())
            .RespondWith(Response.Create().WithStatusCode(status));
        return this;
    }

    public FakeLinkedInApi ImageStatus(string status)
    {
        Server.Given(Request.Create().WithPath(new WildcardMatcher("/rest/images/*")).UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithHeader("Content-Type", "application/json")
                .WithBody($$"""{"id":"{{Image}}","status":"{{status}}"}"""));
        return this;
    }

    /// <summary>The image status refused (403), as for a token with w_member_social only.</summary>
    public FakeLinkedInApi ImageStatusRefused()
    {
        Server.Given(Request.Create().WithPath(new WildcardMatcher("/rest/images/*")).UsingGet())
            .RespondWith(Response.Create().WithStatusCode(403).WithHeader("Content-Type", "application/json")
                .WithBody("""{"message":"Accessing this image resource is forbidden.","status":403}"""));
        return this;
    }

    public FakeLinkedInApi Posts(int status = 201)
    {
        IResponseBuilder response = Response.Create().WithStatusCode(status);
        if (status == 201)
        {
            response = response.WithHeader("x-restli-id", PostUrn);
        }

        Server.Given(Request.Create().WithPath("/rest/posts").UsingPost()).RespondWith(response);
        return this;
    }

    /// <summary>Every step answers as LinkedIn does when all goes well.</summary>
    public FakeLinkedInApi Succeeding() => InitializeUpload(Initialized).Upload().ImageStatus("AVAILABLE").Posts();

    public static IResponseBuilder Initialized() =>
        Response.Create().WithStatusCode(200).WithHeader("Content-Type", "application/json")
            .WithBody($$$"""{"value":{"uploadUrlExpiresAt":1650567510704,"uploadUrl":"https://www.linkedin.com{{{UploadPath}}}?ca=vector_ads&sync=0","image":"{{{Image}}}"}}""");

    public static IResponseBuilder Status(int status) => Response.Create().WithStatusCode(status);

    public static IResponseBuilder TooManyRequests(int retryAfterSeconds) =>
        Response.Create().WithStatusCode(429).WithHeader("Retry-After", retryAfterSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>The primary handler of the publisher: LinkedIn's addresses, sent to this server.</summary>
    public HttpMessageHandler Redirect() => new RedirectingHandler(new Uri(Server.Url!));

    public void Dispose() => _server?.Stop();

    private FakeLinkedInApi InTurn(string scenario, IRequestBuilder request, Func<IResponseBuilder>[] responses)
    {
        for (int i = 0; i < responses.Length; i++)
        {
            bool last = i == responses.Length - 1;
            IRespondWithAProvider mapping = Server.Given(request).InScenario(scenario);
            if (i > 0)
            {
                mapping = mapping.WhenStateIs($"step-{i}");
            }

            if (!last)
            {
                mapping = mapping.WillSetStateTo($"step-{i + 1}");
            }

            mapping.RespondWith(responses[i]());
        }

        return this;
    }

    private sealed class RedirectingHandler : DelegatingHandler
    {
        private readonly Uri _server;

        public RedirectingHandler(Uri server)
        {
            _server = server;
            InnerHandler = new SocketsHttpHandler();
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uri original = request.RequestUri!;

            // Polly sends the same request again on a retry: it already points here.
            if (original.Authority == _server.Authority)
            {
                return base.SendAsync(request, cancellationToken);
            }

            if (!original.Host.EndsWith("linkedin.com", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Unexpected call to {original.Host}.");
            }

            request.RequestUri = new Uri(_server, original.PathAndQuery);
            return base.SendAsync(request, cancellationToken);
        }
    }
}

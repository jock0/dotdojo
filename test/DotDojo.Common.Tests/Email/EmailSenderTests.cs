using System.Net;
using System.Text.Json;
using DotDojo.Common.Application.Email;
using DotDojo.Common.Domain;
using DotDojo.Common.Infrastructure.Email;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DotDojo.Common.Tests.Email;

public sealed class EmailSenderTests : IDisposable
{
    private readonly List<HttpClient> _clients = [];

    // Not a real key: a value the tests look for in every log line.
    private const string ApiKey = "test-api-key-0123456789";

    private static readonly EmailMessage Alert = new("LinkedIn token expires in 7 days", "Reconnect DotDojo to LinkedIn.");

    [Fact]
    public async Task Brevo_Should_PostTheMessage_ToTheSendEndpoint_WithTheKeyInItsHeader()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Created);

        Result result = await Brevo(handler, new ListLogger<BrevoEmailSender>()).SendAsync(Alert);

        result.IsSuccess.Should().BeTrue();
        HttpRequestMessage request = handler.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be(HttpMethod.Post);
        request.RequestUri.Should().Be(new Uri("https://api.brevo.com/v3/smtp/email"));
        request.Headers.GetValues("api-key").Should().Equal(ApiKey);
        request.Headers.Accept.ToString().Should().Be("application/json");
    }

    [Fact]
    public async Task Brevo_Should_SendTheJsonBody_FromAndToInfoByDefault()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Created);

        await Brevo(handler, new ListLogger<BrevoEmailSender>()).SendAsync(Alert);

        using var body = JsonDocument.Parse(handler.Bodies.Single());
        JsonElement root = body.RootElement;
        root.GetProperty("sender").GetProperty("email").GetString().Should().Be("info@maconsult.ltd");
        root.GetProperty("sender").GetProperty("name").GetString().Should().Be("DotDojo");
        root.GetProperty("to").EnumerateArray().Single().GetProperty("email").GetString().Should().Be("info@maconsult.ltd");
        root.GetProperty("subject").GetString().Should().Be(Alert.Subject);
        root.GetProperty("textContent").GetString().Should().Be(Alert.TextBody);
        handler.Bodies.Single().Should().NotContain(ApiKey);
    }

    [Fact]
    public async Task Brevo_Should_SendToTheRecipientOfTheMessage_WhenItNamesOne()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Created);

        await Brevo(handler, new ListLogger<BrevoEmailSender>()).SendAsync(Alert with { To = "someone@example.org" });

        using var body = JsonDocument.Parse(handler.Bodies.Single());
        body.RootElement.GetProperty("to").EnumerateArray().Single().GetProperty("email").GetString().Should().Be("someone@example.org");
    }

    [Theory]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task Brevo_Should_NeverWriteTheKey_ToTheLog(HttpStatusCode status)
    {
        var logger = new ListLogger<BrevoEmailSender>();

        using var handler = new RecordingHandler(status);

        await Brevo(handler, logger).SendAsync(Alert);

        logger.Lines.Should().NotBeEmpty().And.NotContain(line => line.Contains(ApiKey, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Brevo_Should_ReturnAFailure_WhenRefused()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Unauthorized);

        Result result = await Brevo(handler, new ListLogger<BrevoEmailSender>()).SendAsync(Alert);

        result.Error.Code.Should().Be("Email.Refused");
    }

    [Fact]
    public async Task Brevo_Should_ReturnAFailure_WhenUnreachable()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK) { Failure = new HttpRequestException("no route") };

        Result result = await Brevo(handler, new ListLogger<BrevoEmailSender>()).SendAsync(Alert);

        result.Error.Code.Should().Be("Email.Unreachable");
    }

    [Fact]
    public async Task Brevo_Should_SendNothing_WithoutAKey()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Created);

        Result result = await Brevo(handler, new ListLogger<BrevoEmailSender>(), apiKey: string.Empty).SendAsync(Alert);

        result.Error.Code.Should().Be("Email.NotConfigured");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Log_Should_WriteTheRecipientAndTheSubject_NeverTheBody()
    {
        var logger = new ListLogger<LogEmailSender>();

        Result result = await new LogEmailSender(Options.Create(new EmailOptions()), logger).SendAsync(Alert);

        result.IsSuccess.Should().BeTrue();
        string line = logger.Lines.Should().ContainSingle().Subject;
        line.Should().Contain("info@maconsult.ltd").And.Contain(Alert.Subject).And.NotContain(Alert.TextBody);
    }

    [Fact]
    public async Task InMemory_Should_KeepTheMessages_InOrder()
    {
        var sender = new InMemoryEmailSender();

        await sender.SendAsync(Alert);
        await sender.SendAsync(Alert with { Subject = "second" });

        sender.Messages.Select(m => m.Subject).Should().Equal(Alert.Subject, "second");
    }

    [Fact]
    public void AddEmail_Should_LogOnly_ByDefault()
    {
        using ServiceProvider provider = Services(new Dictionary<string, string?>());

        provider.GetRequiredService<IEmailSender>().Should().BeOfType<LogEmailSender>();
    }

    [Fact]
    public void AddEmail_Should_UseBrevo_WhenTheProviderSaysSo()
    {
        using ServiceProvider provider = Services(new Dictionary<string, string?>
        {
            ["Email:Provider"] = "Brevo",
            ["Email:Brevo:ApiKey"] = ApiKey
        });

        provider.GetRequiredService<IEmailSender>().Should().BeOfType<BrevoEmailSender>();
    }

    [Fact]
    public void BrevoOptions_Should_NeverPrintTheKey()
    {
        new BrevoOptions { ApiKey = ApiKey }.ToString().Should().NotContain(ApiKey).And.Contain("set");
    }

    public void Dispose()
    {
        foreach (HttpClient client in _clients)
        {
            client.Dispose();
        }
    }

    private BrevoEmailSender Brevo(RecordingHandler handler, ListLogger<BrevoEmailSender> logger, string apiKey = ApiKey)
    {
        var options = new EmailOptions { Brevo = { ApiKey = apiKey } };
        // The handler belongs to the test, which disposes it; the client only borrows it.
        var client = new HttpClient(handler, disposeHandler: false) { BaseAddress = options.Brevo.BaseAddress };
        _clients.Add(client);

        return new BrevoEmailSender(client, Options.Create(options), logger);
    }

    private static ServiceProvider Services(Dictionary<string, string?> settings)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEmail(configuration);
        return services.BuildServiceProvider();
    }

    /// <summary>Answers every request with one status, keeps the requests and their bodies; never reaches the network.</summary>
    private sealed class RecordingHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        public List<string> Bodies { get; } = [];

        public HttpRequestException? Failure { get; init; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Failure is not null)
            {
                throw Failure;
            }

            Requests.Add(request);
            Bodies.Add(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(status) { Content = new StringContent("""{"messageId":"<1@smtp-relay>"}""") };
        }
    }

    private sealed class ListLogger<T> : ILogger<T>
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull =>
            null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Lines.Add(formatter(state, exception) + exception);
        }
    }
}

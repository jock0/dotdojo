using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;

namespace DotDojo.Modules.Diffusion.UnitTests.Abstractions;

/// <summary>
/// LinkedIn as an HTTP handler: no call ever leaves the test. Each address answers from its own queue of responses
/// (the last one repeats); every request is recorded with its body.
/// </summary>
internal sealed class StubLinkedIn : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, Queue<Func<HttpResponseMessage>>> _answers = new(StringComparer.Ordinal);

    public List<(HttpMethod Method, Uri Uri, string? Authorization, string Body)> Requests { get; } = [];

    /// <summary>When each request arrived, in the order of <see cref="Requests"/>.</summary>
    public List<DateTimeOffset> Times { get; } = [];

    /// <summary>The headers of each request, in the order of <see cref="Requests"/>.</summary>
    public List<IReadOnlyDictionary<string, string>> Headers { get; } = [];

    public StubLinkedIn Answer(string url, HttpStatusCode status, string json = "{}") =>
        Answer(url, () => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

    public StubLinkedIn Answer(string url, Func<HttpResponseMessage> response)
    {
        _answers.GetOrAdd(url, _ => new Queue<Func<HttpResponseMessage>>()).Enqueue(response);
        return this;
    }

    public StubLinkedIn Fail(string url)
    {
        _answers.GetOrAdd(url, _ => new Queue<Func<HttpResponseMessage>>())
            .Enqueue(() => throw new HttpRequestException("connection refused"));
        return this;
    }

    public int CallsTo(string url) => Requests.Count(r => r.Uri.GetLeftPart(UriPartial.Path) == url);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request.Method, request.RequestUri!, request.Headers.Authorization?.ToString(), body));
        Times.Add(DateTimeOffset.UtcNow);
        Headers.Add(request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase));

        string url = request.RequestUri!.GetLeftPart(UriPartial.Path);
        if (!_answers.TryGetValue(url, out Queue<Func<HttpResponseMessage>>? answers) || answers.Count == 0)
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        Func<HttpResponseMessage> answer = answers.Count > 1 ? answers.Dequeue() : answers.Peek();
        return answer();
    }
}

/// <summary>Keeps every log line of every category and level, with its values and exception, as text.</summary>
internal sealed class CapturingLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _lines = new();

    public IReadOnlyList<string> Lines => [.. _lines];

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, _lines);

    public void Dispose()
    {
    }

    private sealed class CapturingLogger(string category, ConcurrentQueue<string> lines) : ILogger
    {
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
            // The values as a structured logger (Serilog) keeps them: a collection with each of its items.
            string values = state is IEnumerable<KeyValuePair<string, object?>> pairs
                ? string.Join(", ", pairs.Select(p => $"{p.Key}={Render(p.Value)}"))
                : string.Empty;
            lines.Enqueue($"{logLevel} {category}: {formatter(state, exception)} [{values}] {exception}");
        }

        private static string Render(object? value) =>
            value is System.Collections.IEnumerable items and not string
                ? $"[{string.Join(", ", items.Cast<object?>().Select(Render))}]"
                : value?.ToString() ?? string.Empty;
    }
}

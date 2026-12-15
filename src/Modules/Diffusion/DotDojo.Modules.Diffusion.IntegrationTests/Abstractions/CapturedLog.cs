using System.Collections.Concurrent;
using System.Globalization;
using Serilog;
using Serilog.Configuration;
using Serilog.Core;
using Serilog.Events;

namespace DotDojo.Modules.Diffusion.IntegrationTests.Abstractions;

/// <summary>
/// Every log event of the site under test, rendered with its properties and its exception. The sink is added through
/// the configuration (Serilog:Using, Serilog:WriteTo), next to the console: the site logs through the same pipeline as
/// in production, its filters included. The frameworks that see the requests and the HTTP calls log at every level.
/// </summary>
public static class CapturedLog
{
    private static readonly ConcurrentQueue<string> Events = new();

    public static IReadOnlyList<string> Lines => [.. Events];

    public static void Install()
    {
        Environment.SetEnvironmentVariable("Serilog__Using__1", typeof(CapturedLog).Assembly.GetName().Name);
        Environment.SetEnvironmentVariable("Serilog__WriteTo__1__Name", nameof(CapturedLogSinkExtensions.CapturedLog));
        foreach (string source in new[] { "Microsoft.AspNetCore", "System.Net.Http", "Polly", "DotDojo" })
        {
            Environment.SetEnvironmentVariable($"Serilog__MinimumLevel__Override__{source}", "Verbose");
        }
    }

    internal static void Add(LogEvent logEvent) =>
        Events.Enqueue(string.Join(
            " | ",
            logEvent.Level,
            logEvent.RenderMessage(CultureInfo.InvariantCulture),
            string.Join(", ", logEvent.Properties.Select(p => $"{p.Key}={p.Value}")),
            logEvent.Exception?.ToString() ?? string.Empty));
}

public static class CapturedLogSinkExtensions
{
    /// <summary>Named in Serilog:WriteTo: the sink of <see cref="CapturedLog"/>.</summary>
    public static LoggerConfiguration CapturedLog(this LoggerSinkConfiguration writeTo)
    {
        ArgumentNullException.ThrowIfNull(writeTo);
        return writeTo.Sink(new CapturedLogSink());
    }

    private sealed class CapturedLogSink : ILogEventSink
    {
        public void Emit(LogEvent logEvent) => Abstractions.CapturedLog.Add(logEvent);
    }
}

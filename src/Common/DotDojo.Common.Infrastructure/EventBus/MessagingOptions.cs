namespace DotDojo.Common.Infrastructure.EventBus;

/// <summary>The transport of the integration events, chosen by configuration: section <c>Messaging</c> (ADR 0009).</summary>
public sealed class MessagingOptions
{
    public const string SectionName = "Messaging";

    /// <summary>In memory by default: a developer machine needs no broker.</summary>
    public MessagingTransport Transport { get; init; } = MessagingTransport.InMemory;

    public RabbitMqOptions RabbitMQ { get; init; } = new();

    /// <summary>Fails at startup, naming every missing setting, rather than at the first published event.</summary>
    public void Validate()
    {
        if (Transport != MessagingTransport.RabbitMQ)
        {
            return;
        }

        string[] missing = new (string Name, string Value)[]
            {
                ("Host", RabbitMQ.Host),
                ("VirtualHost", RabbitMQ.VirtualHost),
                ("Username", RabbitMQ.Username),
                ("Password", RabbitMQ.Password)
            }
            .Where(setting => string.IsNullOrWhiteSpace(setting.Value))
            .Select(setting => $"{SectionName}:RabbitMQ:{setting.Name}")
            .ToArray();

        if (missing.Length > 0)
        {
            throw new InvalidOperationException(
                $"Messaging:Transport is RabbitMQ but these settings are empty: {string.Join(", ", missing)}");
        }
    }
}

public enum MessagingTransport
{
    InMemory,
    RabbitMQ
}

/// <summary>A RabbitMQ broker; TLS on 5671 unless told otherwise (a local test container listens in clear on 5672).</summary>
public sealed class RabbitMqOptions
{
    public string Host { get; init; } = string.Empty;

    public ushort Port { get; init; } = 5671;

    public string VirtualHost { get; init; } = "/";

    public string Username { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    /// <summary>The certificate is checked against the host name and the trust store of the machine.</summary>
    public bool UseTls { get; init; } = true;
}

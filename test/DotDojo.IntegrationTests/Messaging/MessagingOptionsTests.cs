using DotDojo.Common.Infrastructure;
using DotDojo.Common.Infrastructure.EventBus;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.IntegrationTests.Messaging;

/// <summary>
/// The transport switch of ADR 0009: Messaging:Transport picks in-memory or RabbitMQ, and a RabbitMQ transport with
/// a missing setting stops the application at startup. No container: nothing here connects to a broker.
/// </summary>
public sealed class MessagingOptionsTests
{
    [Fact]
    public void Transport_Should_BeInMemory_WhenNotConfigured()
    {
        MessagingOptions options = Bind([]);

        options.Transport.Should().Be(MessagingTransport.InMemory);
        options.Invoking(o => o.Validate()).Should().NotThrow();
    }

    [Fact]
    public void RabbitMq_Should_BeBound_FromConfiguration()
    {
        MessagingOptions options = Bind(new Dictionary<string, string?>
        {
            ["Messaging:Transport"] = "RabbitMQ",
            ["Messaging:RabbitMQ:Host"] = "broker.example",
            ["Messaging:RabbitMQ:VirtualHost"] = "dotdojo",
            ["Messaging:RabbitMQ:Username"] = "dotdojo",
            ["Messaging:RabbitMQ:Password"] = "secret-from-the-environment"
        });

        options.Transport.Should().Be(MessagingTransport.RabbitMQ);
        options.RabbitMQ.Port.Should().Be(5671, "TLS is the default port");
        options.RabbitMQ.UseTls.Should().BeTrue();
        options.Invoking(o => o.Validate()).Should().NotThrow();
    }

    [Fact]
    public void RabbitMq_WithMissingSettings_Should_FailAndNameThem()
    {
        MessagingOptions options = Bind(new Dictionary<string, string?>
        {
            ["Messaging:Transport"] = "RabbitMQ",
            ["Messaging:RabbitMQ:Host"] = "broker.example"
        });

        options.Invoking(o => o.Validate()).Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("Messaging:RabbitMQ:Username").And.Contain("Messaging:RabbitMQ:Password")
            .And.NotContain("Messaging:RabbitMQ:Host");
    }

    [Theory]
    [InlineData("InMemory", "loopback://")]
    [InlineData("RabbitMQ", "rabbitmqs://broker.example/dotdojo/")]
    public async Task Bus_Should_UseTheConfiguredTransport(string transport, string addressScheme)
    {
        MessagingOptions options = Bind(new Dictionary<string, string?>
        {
            ["Messaging:Transport"] = transport,
            ["Messaging:RabbitMQ:Host"] = "broker.example",
            ["Messaging:RabbitMQ:VirtualHost"] = "dotdojo",
            ["Messaging:RabbitMQ:Username"] = "dotdojo",
            ["Messaging:RabbitMQ:Password"] = "secret-from-the-environment"
        });
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddInfrastructure([], "Server=unused", options);

        // The bus is built, not started: its address tells the transport without opening a connection.
        await using ServiceProvider provider = services.BuildServiceProvider();
        provider.GetRequiredService<IBus>().Address.ToString().Should().StartWith(addressScheme);
    }

    private static MessagingOptions Bind(Dictionary<string, string?> settings) =>
        new ConfigurationBuilder().AddInMemoryCollection(settings).Build()
            .GetSection(MessagingOptions.SectionName).Get<MessagingOptions>() ?? new MessagingOptions();
}

using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DotDojo.IntegrationTests.Abstractions;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.IntegrationTests.Messaging;

/// <summary>The flows of this suite cross modules through the RabbitMQ container, not the in-memory bus.</summary>
[Collection(nameof(IntegrationTestCollection))]
public sealed class IntegrationSuiteTransportTests(IntegrationTestWebAppFactory factory)
{
    [Fact]
    public void Bus_Should_BeTheRabbitMqContainer()
    {
        ArgumentNullException.ThrowIfNull(factory);

        Uri address = factory.Services.GetRequiredService<IBus>().Address;

        address.Scheme.Should().Be("rabbitmq", "the suite runs on RabbitMQ, in clear to a local test container");
    }

    [Fact]
    public async Task Health_Should_FollowTheBus()
    {
        ArgumentNullException.ThrowIfNull(factory);
        using HttpClient client = factory.CreateClient();

        JsonNode health = (await client.GetFromJsonAsync<JsonNode>("health"))!;

        health["entries"]!.AsObject().Select(entry => entry.Key)
            .Should().Contain(key => key.Contains("masstransit", StringComparison.OrdinalIgnoreCase),
                "a broker out of reach must turn /health red (ADR 0009)");
    }
}

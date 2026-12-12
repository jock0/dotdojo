using System.Data.Common;
using Dapper;
using DotDojo.Common.Application.Data;
using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Infrastructure.Messaging;
using DotDojo.Common.Infrastructure.Serialization;
using MassTransit;
using Newtonsoft.Json;

namespace DotDojo.Common.Infrastructure.Inbox;

/// <summary>
/// Stores an integration event in the inbox of <typeparamref name="TModule"/>; its ProcessInboxJob handles it
/// later. Registered by each consuming module in its ConfigureConsumers.
/// </summary>
public sealed class IntegrationEventConsumer<TModule, TIntegrationEvent>(IDbConnectionFactory dbConnectionFactory)
    : IConsumer<TIntegrationEvent>
    where TModule : IModuleMessaging
    where TIntegrationEvent : IntegrationEvent
{
    // T-SQL (ADR 0005): the content is plain nvarchar(max), no ::json cast.
    private static readonly string InsertSql =
        $"""
         INSERT INTO {TModule.Schema}.inbox_messages(id, type, content, occurred_on_utc)
         VALUES (@Id, @Type, @Content, @OccurredOnUtc)
         """;

    public async Task Consume(ConsumeContext<TIntegrationEvent> context)
    {
        ArgumentNullException.ThrowIfNull(context);

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        TIntegrationEvent integrationEvent = context.Message;

        var inboxMessage = new InboxMessage
        {
            Id = integrationEvent.Id,
            Type = integrationEvent.GetType().Name,
            Content = JsonConvert.SerializeObject(integrationEvent, SerializerSettings.Instance),
            OccurredOnUtc = integrationEvent.OccurredOnUtc
        };

        await connection.ExecuteAsync(InsertSql, inboxMessage);
    }
}

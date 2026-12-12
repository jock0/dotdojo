using System.Data.Common;
using Dapper;
using DotDojo.Common.Application.Data;
using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Infrastructure.Messaging;

namespace DotDojo.Common.Infrastructure.Inbox;

/// <summary>
/// Runs an integration event handler at most once per message: the pair (message id, handler name) is
/// recorded in the module's inbox_message_consumers table after a successful run.
/// </summary>
internal sealed class IdempotentIntegrationEventHandler<TModule, TIntegrationEvent>(
    IIntegrationEventHandler<TIntegrationEvent> decorated,
    IDbConnectionFactory dbConnectionFactory)
    : IntegrationEventHandler<TIntegrationEvent>
    where TModule : IModuleMessaging
    where TIntegrationEvent : IIntegrationEvent
{
    private static readonly string ExistsSql =
        $"""
         SELECT CASE WHEN EXISTS (
             SELECT 1
             FROM {TModule.Schema}.inbox_message_consumers
             WHERE inbox_message_id = @InboxMessageId AND
                   name = @Name
         ) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END
         """;

    private static readonly string InsertSql =
        $"""
         INSERT INTO {TModule.Schema}.inbox_message_consumers(inbox_message_id, name)
         VALUES (@InboxMessageId, @Name)
         """;

    public override async Task Handle(
        TIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        var inboxMessageConsumer = new InboxMessageConsumer(integrationEvent.Id, decorated.GetType().Name);

        if (await connection.ExecuteScalarAsync<bool>(ExistsSql, inboxMessageConsumer))
        {
            return;
        }

        await decorated.Handle(integrationEvent, cancellationToken);

        await connection.ExecuteAsync(InsertSql, inboxMessageConsumer);
    }
}

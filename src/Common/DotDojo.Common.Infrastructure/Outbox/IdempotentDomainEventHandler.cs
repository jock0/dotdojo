using System.Data.Common;
using Dapper;
using DotDojo.Common.Application.Data;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Common.Infrastructure.Messaging;

namespace DotDojo.Common.Infrastructure.Outbox;

/// <summary>
/// Runs a domain event handler at most once per message: the pair (message id, handler name) is recorded
/// in the module's outbox_message_consumers table after a successful run.
/// </summary>
internal sealed class IdempotentDomainEventHandler<TModule, TDomainEvent>(
    IDomainEventHandler<TDomainEvent> decorated,
    IDbConnectionFactory dbConnectionFactory)
    : DomainEventHandler<TDomainEvent>
    where TModule : IModuleMessaging
    where TDomainEvent : IDomainEvent
{
    // T-SQL (ADR 0005): no boolean expression in a SELECT list, so EXISTS goes through CASE.
    private static readonly string ExistsSql =
        $"""
         SELECT CASE WHEN EXISTS (
             SELECT 1
             FROM {TModule.Schema}.outbox_message_consumers
             WHERE outbox_message_id = @OutboxMessageId AND
                   name = @Name
         ) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END
         """;

    private static readonly string InsertSql =
        $"""
         INSERT INTO {TModule.Schema}.outbox_message_consumers(outbox_message_id, name)
         VALUES (@OutboxMessageId, @Name)
         """;

    public override async Task Handle(TDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        var outboxMessageConsumer = new OutboxMessageConsumer(domainEvent.Id, decorated.GetType().Name);

        if (await connection.ExecuteScalarAsync<bool>(ExistsSql, outboxMessageConsumer))
        {
            return;
        }

        await decorated.Handle(domainEvent, cancellationToken);

        await connection.ExecuteAsync(InsertSql, outboxMessageConsumer);
    }
}

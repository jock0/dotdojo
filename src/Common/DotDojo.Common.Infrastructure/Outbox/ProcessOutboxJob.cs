using System.Data;
using System.Data.Common;
using Dapper;
using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Data;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Common.Infrastructure.Messaging;
using DotDojo.Common.Infrastructure.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Quartz;

namespace DotDojo.Common.Infrastructure.Outbox;

/// <summary>Publishes the domain events a module wrote to its outbox, by calling their handlers.</summary>
[DisallowConcurrentExecution]
internal sealed class ProcessOutboxJob<TModule>(
    IDbConnectionFactory dbConnectionFactory,
    IServiceScopeFactory serviceScopeFactory,
    IDateTimeProvider dateTimeProvider,
    IOptionsMonitor<MessageProcessingOptions> options,
    ILogger<ProcessOutboxJob<TModule>> logger) : IJob
    where TModule : IModuleMessaging
{
    private const string Box = "outbox";

    // T-SQL (ADR 0005): TOP instead of LIMIT; UPDLOCK + READPAST lock the batch for this run and let
    // another instance skip it instead of waiting, which FOR UPDATE alone did in PostgreSQL.
    // The schema comes from the module's IModuleMessaging, never from input.
    private static readonly string SelectSql =
        $"""
         SELECT TOP (@BatchSize)
            id AS {nameof(OutboxMessageResponse.Id)},
            content AS {nameof(OutboxMessageResponse.Content)}
         FROM {TModule.Schema}.outbox_messages WITH (UPDLOCK, READPAST, ROWLOCK)
         WHERE processed_on_utc IS NULL
         ORDER BY occurred_on_utc
         """;

    private static readonly string UpdateSql =
        $"""
         UPDATE {TModule.Schema}.outbox_messages
         SET processed_on_utc = @ProcessedOnUtc,
             error = @Error
         WHERE id = @Id
         """;

    public async Task Execute(IJobExecutionContext context)
    {
        MessagingLog.Beginning(logger, TModule.Name, Box);

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();
        await using DbTransaction transaction = await connection.BeginTransactionAsync(context.CancellationToken);

        IReadOnlyList<OutboxMessageResponse> outboxMessages = await GetOutboxMessagesAsync(connection, transaction);

        foreach (OutboxMessageResponse outboxMessage in outboxMessages)
        {
            Exception? exception = null;

            try
            {
                IDomainEvent domainEvent = JsonConvert.DeserializeObject<IDomainEvent>(
                    outboxMessage.Content,
                    SerializerSettings.Instance)!;

                using IServiceScope scope = serviceScopeFactory.CreateScope();

                IEnumerable<IDomainEventHandler> handlers = DomainEventHandlersFactory.GetHandlers(
                    domainEvent.GetType(),
                    scope.ServiceProvider,
                    TModule.ApplicationAssembly);

                foreach (IDomainEventHandler domainEventHandler in handlers)
                {
                    await domainEventHandler.Handle(domainEvent, context.CancellationToken);
                }
            }
#pragma warning disable CA1031 // A failing message is recorded with its error and must not stop the batch.
            catch (Exception caughtException)
#pragma warning restore CA1031
            {
                MessagingLog.Failure(logger, caughtException, TModule.Name, Box, outboxMessage.Id);

                exception = caughtException;
            }

            await UpdateOutboxMessageAsync(connection, transaction, outboxMessage, exception);
        }

        await transaction.CommitAsync(context.CancellationToken);

        MessagingLog.Completed(logger, TModule.Name, Box);
    }

    private async Task<IReadOnlyList<OutboxMessageResponse>> GetOutboxMessagesAsync(
        IDbConnection connection,
        IDbTransaction transaction)
    {
        int batchSize = options.Get(MessageProcessingOptions.OutboxName(TModule.Name)).BatchSize;

        IEnumerable<OutboxMessageResponse> outboxMessages = await connection.QueryAsync<OutboxMessageResponse>(
            SelectSql,
            new { BatchSize = batchSize },
            transaction: transaction);

        return outboxMessages.AsList();
    }

    private async Task UpdateOutboxMessageAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        OutboxMessageResponse outboxMessage,
        Exception? exception)
    {
        await connection.ExecuteAsync(
            UpdateSql,
            new
            {
                outboxMessage.Id,
                ProcessedOnUtc = dateTimeProvider.UtcNow,
                Error = exception?.ToString()
            },
            transaction: transaction);
    }

    internal sealed record OutboxMessageResponse(Guid Id, string Content);
}

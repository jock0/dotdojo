using System.Data;
using System.Data.Common;
using Dapper;
using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Data;
using DotDojo.Common.Application.EventBus;
using DotDojo.Common.Infrastructure.Messaging;
using DotDojo.Common.Infrastructure.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Quartz;

namespace DotDojo.Common.Infrastructure.Inbox;

/// <summary>Hands the integration events a module received in its inbox to their handlers.</summary>
[DisallowConcurrentExecution]
internal sealed class ProcessInboxJob<TModule>(
    IDbConnectionFactory dbConnectionFactory,
    IServiceScopeFactory serviceScopeFactory,
    IDateTimeProvider dateTimeProvider,
    IOptionsMonitor<MessageProcessingOptions> options,
    ILogger<ProcessInboxJob<TModule>> logger) : IJob
    where TModule : IModuleMessaging
{
    private const string Box = "inbox";

    // T-SQL (ADR 0005): same batch locking as the outbox. The schema comes from the module, never from input.
    private static readonly string SelectSql =
        $"""
         SELECT TOP (@BatchSize)
            id AS {nameof(InboxMessageResponse.Id)},
            content AS {nameof(InboxMessageResponse.Content)}
         FROM {TModule.Schema}.inbox_messages WITH (UPDLOCK, READPAST, ROWLOCK)
         WHERE processed_on_utc IS NULL
         ORDER BY occurred_on_utc
         """;

    private static readonly string UpdateSql =
        $"""
         UPDATE {TModule.Schema}.inbox_messages
         SET processed_on_utc = @ProcessedOnUtc,
             error = @Error
         WHERE id = @Id
         """;

    public async Task Execute(IJobExecutionContext context)
    {
        MessagingLog.Beginning(logger, TModule.Name, Box);

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();
        await using DbTransaction transaction = await connection.BeginTransactionAsync(context.CancellationToken);

        IReadOnlyList<InboxMessageResponse> inboxMessages = await GetInboxMessagesAsync(connection, transaction);

        foreach (InboxMessageResponse inboxMessage in inboxMessages)
        {
            Exception? exception = null;

            try
            {
                IIntegrationEvent integrationEvent = JsonConvert.DeserializeObject<IIntegrationEvent>(
                    inboxMessage.Content,
                    SerializerSettings.Instance)!;

                using IServiceScope scope = serviceScopeFactory.CreateScope();

                IEnumerable<IIntegrationEventHandler> handlers = IntegrationEventHandlersFactory.GetHandlers(
                    integrationEvent.GetType(),
                    scope.ServiceProvider,
                    TModule.PresentationAssembly);

                foreach (IIntegrationEventHandler integrationEventHandler in handlers)
                {
                    await integrationEventHandler.Handle(integrationEvent, context.CancellationToken);
                }
            }
#pragma warning disable CA1031 // A failing message is recorded with its error and must not stop the batch.
            catch (Exception caughtException)
#pragma warning restore CA1031
            {
                MessagingLog.Failure(logger, caughtException, TModule.Name, Box, inboxMessage.Id);

                exception = caughtException;
            }

            await UpdateInboxMessageAsync(connection, transaction, inboxMessage, exception);
        }

        await transaction.CommitAsync(context.CancellationToken);

        MessagingLog.Completed(logger, TModule.Name, Box);
    }

    private async Task<IReadOnlyList<InboxMessageResponse>> GetInboxMessagesAsync(
        IDbConnection connection,
        IDbTransaction transaction)
    {
        int batchSize = options.Get(MessageProcessingOptions.InboxName(TModule.Name)).BatchSize;

        IEnumerable<InboxMessageResponse> inboxMessages = await connection.QueryAsync<InboxMessageResponse>(
            SelectSql,
            new { BatchSize = batchSize },
            transaction: transaction);

        return inboxMessages.AsList();
    }

    private async Task UpdateInboxMessageAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        InboxMessageResponse inboxMessage,
        Exception? exception)
    {
        await connection.ExecuteAsync(
            UpdateSql,
            new
            {
                inboxMessage.Id,
                ProcessedOnUtc = dateTimeProvider.UtcNow,
                Error = exception?.ToString()
            },
            transaction: transaction);
    }

    internal sealed record InboxMessageResponse(Guid Id, string Content);
}

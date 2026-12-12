using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Application.Exams.CloseExpiredExams;
using MediatR;
using Microsoft.Extensions.Logging;
using Quartz;

namespace DotDojo.Modules.Sessions.Infrastructure.Exams;

/// <summary>Closes the exams whose time is up although nobody finished them (a tab closed before the end).</summary>
[DisallowConcurrentExecution]
internal sealed partial class CloseExpiredExamsJob(ISender sender, ILogger<CloseExpiredExamsJob> logger) : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        Result<int> closed = await sender.Send(new CloseExpiredExamsCommand(), context.CancellationToken);

        if (closed.IsSuccess && closed.Value > 0)
        {
            LogClosed(logger, closed.Value);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Closed {Count} expired exams")]
    private static partial void LogClosed(ILogger logger, int count);
}

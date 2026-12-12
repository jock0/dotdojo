using System.Diagnostics;
using DotDojo.Common.Domain;
using MediatR;
using Microsoft.Extensions.Logging;
using Serilog.Context;

namespace DotDojo.Common.Application.Behaviors;

internal sealed class RequestLoggingPipelineBehavior<TRequest, TResponse>(
    ILogger<RequestLoggingPipelineBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : class
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        string moduleName = GetModuleName(typeof(TRequest).FullName!);
        string requestName = typeof(TRequest).Name;

        Activity.Current?.SetTag("request.module", moduleName);
        Activity.Current?.SetTag("request.name", requestName);

        using (LogContext.PushProperty("Module", moduleName))
        {
            logger.ProcessingRequest(requestName);

            TResponse result = await next(cancellationToken);

            if (result.IsSuccess)
            {
                logger.CompletedRequest(requestName);
            }
            else
            {
                using (LogContext.PushProperty("Error", result.Error, true))
                {
                    logger.CompletedRequestWithError(requestName);
                }
            }

            return result;
        }
    }

    private static string GetModuleName(string requestName) => requestName.Split('.')[2];
}

internal static partial class RequestLoggingLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Processing request {RequestName}")]
    internal static partial void ProcessingRequest(this ILogger logger, string requestName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Completed request {RequestName}")]
    internal static partial void CompletedRequest(this ILogger logger, string requestName);

    [LoggerMessage(Level = LogLevel.Error, Message = "Completed request {RequestName} with error")]
    internal static partial void CompletedRequestWithError(this ILogger logger, string requestName);
}

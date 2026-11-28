using Mediator;
using Microsoft.Extensions.Logging;
using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Application.Behaviors;

public sealed partial class LoggingPipelineBehavior<TMessage, TResponse>(
    ILogger<LoggingPipelineBehavior<TMessage, TResponse>> logger)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
    where TResponse : Result
{
    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TMessage).Name;
        LogProcessingRequest(logger, requestName);

        var result = await next(message, cancellationToken);

        if (result.IsSuccess)
        {
            LogCompletedRequest(logger, requestName);
        }
        else
        {
            LogFailedRequest(logger, requestName, result.Error.Code);
        }

        return result;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Processing request {RequestName}")]
    private static partial void LogProcessingRequest(ILogger logger, string requestName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Completed request {RequestName}")]
    private static partial void LogCompletedRequest(ILogger logger, string requestName);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Completed request {RequestName} with error {ErrorCode}")]
    private static partial void LogFailedRequest(ILogger logger, string requestName, string errorCode);
}

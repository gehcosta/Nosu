using System.Diagnostics;
using Nosu.BuildingBlocks.Application.Abstractions;
using Serilog.Context;

namespace Nosu.Api.Middleware;

internal sealed class UserLogContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ICurrentUser currentUser)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            await next(context);
            return;
        }

        var userIdText = userId.Value.ToString();
        Activity.Current?.SetTag("enduser.id", userIdText);

        using (LogContext.PushProperty("UserId", userIdText))
        using (currentUser.SessionId is { } sessionId
            ? LogContext.PushProperty("SessionId", sessionId.ToString())
            : null)
        {
            await next(context);
        }
    }
}

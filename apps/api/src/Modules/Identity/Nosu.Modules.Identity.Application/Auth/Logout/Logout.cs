using System.Text;
using Nosu.BuildingBlocks.Application.Messaging;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Application.Auth.Logout;

public sealed record LogoutCommand(
    string? RawRefreshToken,
    string? RawBearerToken) : ICommand
{
    public override string ToString() =>
        "LogoutCommand { RawRefreshToken = [REDACTED], RawBearerToken = [REDACTED] }";
}

public sealed class LogoutCommandHandler(
    IRefreshTokenGenerator refreshTokenGenerator,
    IAccessTokenSessionResolver accessTokenSessionResolver,
    IUserSessionRepository sessionRepository,
    ISecurityEventRepository securityEventRepository,
    IIdentityUnitOfWork unitOfWork,
    IClientContext clientContext,
    TimeProvider timeProvider)
    : ICommandHandler<LogoutCommand>
{
    public async ValueTask<Result> Handle(
        LogoutCommand command,
        CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow();
        var targets = new Dictionary<UserSessionId, UserId>();

        if (!string.IsNullOrWhiteSpace(command.RawRefreshToken))
        {
            var tokenHash = refreshTokenGenerator.ComputeHash(command.RawRefreshToken);
            var lookup = await sessionRepository.FindByRefreshTokenHashAsync(tokenHash, cancellationToken);
            if (lookup is not null && lookup.Session.RevokedAt is null)
            {
                targets[lookup.Session.Id] = lookup.Session.UserId;
            }
        }

        if (!string.IsNullOrWhiteSpace(command.RawBearerToken) &&
            accessTokenSessionResolver.TryResolveSessionId(command.RawBearerToken, out var bearerSessionId) &&
            !targets.ContainsKey(bearerSessionId))
        {
            var session = await sessionRepository.FindByIdAsync(bearerSessionId, cancellationToken);
            if (session is not null && session.RevokedAt is null)
            {
                targets[session.Id] = session.UserId;
            }
        }

        if (targets.Count == 0)
        {
            return Result.Success();
        }

        foreach (var (sessionId, userId) in targets)
        {
            await sessionRepository.RevokeSessionAsync(
                sessionId,
                SessionRevocationReason.Logout,
                utcNow,
                cancellationToken);

            securityEventRepository.Add(SecurityEvent.Create(
                SecurityEventType.LoggedOut,
                utcNow,
                userId: userId,
                sessionId: sessionId,
                ipAddress: clientContext.IpAddress,
                userAgent: clientContext.UserAgent,
                correlationId: clientContext.CorrelationId));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

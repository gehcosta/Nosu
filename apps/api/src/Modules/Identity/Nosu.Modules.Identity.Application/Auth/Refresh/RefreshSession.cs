using System.Text;
using Nosu.BuildingBlocks.Application.Messaging;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Application.Auth.Refresh;

public sealed record RefreshSessionCommand(string? RawRefreshToken) : ICommand<RefreshSessionResult>
{
    public override string ToString() => "RefreshSessionCommand { RawRefreshToken = [REDACTED] }";
}

public sealed record RefreshSessionResult(
    string AccessToken,
    string TokenType,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt)
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("TokenType = ");
        builder.Append(TokenType);
        builder.Append(", AccessTokenExpiresAt = ");
        builder.Append(AccessTokenExpiresAt);
        builder.Append(", AccessToken = [REDACTED], RefreshToken = [REDACTED]");
        return true;
    }
}

public sealed class RefreshSessionCommandHandler(
    IRefreshTokenGenerator refreshTokenGenerator,
    IUserSessionRepository sessionRepository,
    IRefreshTokenConsumer refreshTokenConsumer,
    IAccessTokenIssuer accessTokenIssuer,
    ISecurityEventRepository securityEventRepository,
    IIdentityUnitOfWork unitOfWork,
    IClientContext clientContext,
    TimeProvider timeProvider)
    : ICommandHandler<RefreshSessionCommand, RefreshSessionResult>
{
    public async ValueTask<Result<RefreshSessionResult>> Handle(
        RefreshSessionCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.RawRefreshToken))
        {
            return Result.Failure<RefreshSessionResult>(IdentityErrors.Auth.InvalidRefreshToken);
        }

        var utcNow = timeProvider.GetUtcNow();
        var tokenHash = refreshTokenGenerator.ComputeHash(command.RawRefreshToken);
        var lookup = await sessionRepository.FindByRefreshTokenHashAsync(tokenHash, cancellationToken);

        if (lookup is null)
        {
            return Result.Failure<RefreshSessionResult>(IdentityErrors.Auth.InvalidRefreshToken);
        }

        var (token, session, user) = lookup;

        if (token.UsedAt is not null)
        {
            await HandleTokenReuseAsync(session.Id, user.Id, utcNow, cancellationToken);
            return Result.Failure<RefreshSessionResult>(IdentityErrors.Auth.InvalidRefreshToken);
        }

        if (!user.IsActive())
        {
            await sessionRepository.RevokeSessionAsync(
                session.Id,
                SessionRevocationReason.UserDisabled,
                utcNow,
                cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Failure<RefreshSessionResult>(IdentityErrors.Auth.InvalidRefreshToken);
        }

        if (!session.IsActive(utcNow) || token.RevokedAt is not null || token.ExpiresAt <= utcNow)
        {
            return Result.Failure<RefreshSessionResult>(IdentityErrors.Auth.InvalidRefreshToken);
        }

        var nextRefresh = refreshTokenGenerator.Generate();
        var nextExpiresAt = utcNow.Add(UserSession.RefreshTokenLifetime);
        var nextToken = RefreshToken.Create(session.Id, nextRefresh.TokenHash, utcNow, nextExpiresAt);

        var consumed = false;
        await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                consumed = await refreshTokenConsumer.TryConsumeAsync(
                    token.Id,
                    nextToken.Id,
                    utcNow,
                    ct);

                if (!consumed)
                {
                    return;
                }

                session.RecordRefreshExtension(utcNow, nextExpiresAt);
                sessionRepository.AddRefreshToken(nextToken);
                securityEventRepository.Add(SecurityEvent.Create(
                    SecurityEventType.SessionRefreshed,
                    utcNow,
                    userId: user.Id,
                    sessionId: session.Id,
                    ipAddress: clientContext.IpAddress,
                    userAgent: clientContext.UserAgent,
                    correlationId: clientContext.CorrelationId));

                await unitOfWork.SaveChangesAsync(ct);
            },
            cancellationToken);

        if (!consumed)
        {
            await HandleTokenReuseAsync(session.Id, user.Id, utcNow, cancellationToken);
            return Result.Failure<RefreshSessionResult>(IdentityErrors.Auth.InvalidRefreshToken);
        }

        var accessToken = accessTokenIssuer.Issue(user.Id, user.Email, session.Id);

        return Result.Success(new RefreshSessionResult(
            accessToken.Token,
            "Bearer",
            accessToken.ExpiresAt,
            nextRefresh.RawToken,
            nextToken.ExpiresAt));
    }

    private async Task HandleTokenReuseAsync(
        UserSessionId sessionId,
        UserId userId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        await sessionRepository.RevokeSessionAsync(
            sessionId,
            SessionRevocationReason.RefreshTokenReuse,
            utcNow,
            cancellationToken);

        securityEventRepository.Add(SecurityEvent.Create(
            SecurityEventType.RefreshTokenReuseDetected,
            utcNow,
            userId: userId,
            sessionId: sessionId,
            ipAddress: clientContext.IpAddress,
            userAgent: clientContext.UserAgent,
            correlationId: clientContext.CorrelationId));

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

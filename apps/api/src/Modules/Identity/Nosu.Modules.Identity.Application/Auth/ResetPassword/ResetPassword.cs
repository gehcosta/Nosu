using FluentValidation;
using Nosu.BuildingBlocks.Application.Messaging;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Application.Auth.ResetPassword;

public sealed record ResetPasswordCommand(
    string Token,
    string NewPassword) : ICommand
{
    public override string ToString() =>
        "ResetPasswordCommand { Token = [REDACTED], NewPassword = [REDACTED] }";
}

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator(ICommonPasswordList commonPasswordList)
    {
        RuleFor(x => x.Token)
            .Must(token => !string.IsNullOrWhiteSpace(token) && token.Trim().Length <= 512)
            .WithErrorCode(IdentityErrors.Auth.InvalidPasswordResetToken.Code)
            .WithMessage(IdentityErrors.Auth.InvalidPasswordResetToken.Description);

        RuleFor(x => x.NewPassword)
            .MustSatisfyPasswordPolicy(commonPasswordList);
    }
}

public sealed class ResetPasswordCommandHandler(
    IIdentityUserService identityUserService,
    IRefreshTokenGenerator tokenGenerator,
    IPasswordResetTokenRepository passwordResetTokenRepository,
    IUserSessionRepository sessionRepository,
    ISecurityEventRepository securityEventRepository,
    IIdentityUnitOfWork unitOfWork,
    IClientContext clientContext,
    TimeProvider timeProvider)
    : ICommandHandler<ResetPasswordCommand>
{
    public async ValueTask<Result> Handle(
        ResetPasswordCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Token))
        {
            return Result.Failure(IdentityErrors.Auth.InvalidPasswordResetToken);
        }

        var utcNow = timeProvider.GetUtcNow();
        var tokenHash = tokenGenerator.ComputeHash(command.Token.Trim());
        var lookup = await passwordResetTokenRepository.FindByTokenHashAsync(tokenHash, cancellationToken);

        if (lookup is null || !lookup.User.IsActive() || !lookup.Token.IsUsable(utcNow))
        {
            return Result.Failure(IdentityErrors.Auth.InvalidPasswordResetToken);
        }

        var consumed = false;
        var resetResult = Result.Success();

        await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                consumed = await passwordResetTokenRepository.TryConsumeAsync(lookup.Token.Id, utcNow, ct);
                if (!consumed)
                {
                    return;
                }

                resetResult = await identityUserService.ResetPasswordAsync(
                    lookup.User,
                    command.NewPassword,
                    ct);

                if (resetResult.IsFailure)
                {
                    return;
                }

                var revokedCount = await sessionRepository.RevokeAllSessionsAsync(
                    lookup.User.Id,
                    SessionRevocationReason.PasswordReset,
                    utcNow,
                    ct);

                securityEventRepository.Add(SecurityEvent.Create(
                    SecurityEventType.PasswordResetCompleted,
                    utcNow,
                    userId: lookup.User.Id,
                    ipAddress: clientContext.IpAddress,
                    userAgent: clientContext.UserAgent,
                    correlationId: clientContext.CorrelationId));

                if (revokedCount > 0)
                {
                    securityEventRepository.Add(SecurityEvent.Create(
                        SecurityEventType.SessionsRevoked,
                        utcNow,
                        userId: lookup.User.Id,
                        ipAddress: clientContext.IpAddress,
                        userAgent: clientContext.UserAgent,
                        correlationId: clientContext.CorrelationId,
                        metadata: $"{{\"reason\":\"password_reset\",\"revokedCount\":{revokedCount}}}"));
                }

                await unitOfWork.SaveChangesAsync(ct);
            },
            cancellationToken);

        if (!consumed)
        {
            return Result.Failure(IdentityErrors.Auth.InvalidPasswordResetToken);
        }

        return resetResult;
    }
}

using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.BuildingBlocks.Application.Messaging;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Application.Auth.ChangePassword;

public sealed record ChangePasswordCommand(
    string CurrentPassword,
    string NewPassword) : ICommand
{
    public override string ToString() =>
        "ChangePasswordCommand { CurrentPassword = [REDACTED], NewPassword = [REDACTED] }";
}

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator(ICommonPasswordList commonPasswordList)
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .MaximumLength(4096)
            .WithErrorCode(IdentityErrors.User.InvalidCurrentPassword.Code);

        RuleFor(x => x.NewPassword)
            .MustSatisfyPasswordPolicy(commonPasswordList);
    }
}

public sealed class ChangePasswordCommandHandler(
    ICurrentUser currentUser,
    IIdentityUserService identityUserService,
    IUserSessionRepository sessionRepository,
    ISecurityEventRepository securityEventRepository,
    IIdentityUnitOfWork unitOfWork,
    IClientContext clientContext,
    TimeProvider timeProvider)
    : ICommandHandler<ChangePasswordCommand>
{
    public async ValueTask<Result> Handle(
        ChangePasswordCommand command,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is not { } userId ||
            currentUser.SessionId is not { } currentSessionGuid)
        {
            return Result.Failure(IdentityErrors.Auth.InvalidCredentials);
        }

        var user = await identityUserService.FindByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive())
        {
            return Result.Failure(IdentityErrors.Auth.InvalidCredentials);
        }

        if (command.CurrentPassword.Length > PasswordPolicy.MaxLength)
        {
            return Result.Failure(IdentityErrors.User.InvalidCurrentPassword);
        }

        var verifyCurrent = await identityUserService.CheckPasswordAsync(
            user,
            command.CurrentPassword,
            cancellationToken);

        if (verifyCurrent == PasswordVerificationOutcome.Failed)
        {
            return Result.Failure(IdentityErrors.User.InvalidCurrentPassword);
        }

        if (AreEqualConstantTime(command.CurrentPassword, command.NewPassword))
        {
            return Result.Failure(IdentityErrors.Password.SameAsCurrent);
        }

        var changeResult = await identityUserService.ChangePasswordAsync(
            user,
            command.CurrentPassword,
            command.NewPassword,
            cancellationToken);

        if (changeResult.IsFailure)
        {
            return changeResult;
        }

        var utcNow = timeProvider.GetUtcNow();
        var currentSessionId = new UserSessionId(currentSessionGuid);

        var revokedOtherSessionsCount = await sessionRepository.RevokeAllOtherSessionsAsync(
            userId,
            currentSessionId,
            SessionRevocationReason.PasswordChanged,
            utcNow,
            cancellationToken);

        securityEventRepository.Add(SecurityEvent.Create(
            SecurityEventType.PasswordChanged,
            utcNow,
            userId: userId,
            sessionId: currentSessionId,
            ipAddress: clientContext.IpAddress,
            userAgent: clientContext.UserAgent,
            correlationId: clientContext.CorrelationId));

        if (revokedOtherSessionsCount > 0)
        {
            securityEventRepository.Add(SecurityEvent.Create(
                SecurityEventType.SessionsRevoked,
                utcNow,
                userId: userId,
                sessionId: currentSessionId,
                ipAddress: clientContext.IpAddress,
                userAgent: clientContext.UserAgent,
                correlationId: clientContext.CorrelationId,
                metadata: $"{{\"reason\":\"password_changed\",\"revokedCount\":{revokedOtherSessionsCount}}}"));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private static bool AreEqualConstantTime(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        try
        {
            return CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(leftBytes);
            CryptographicOperations.ZeroMemory(rightBytes);
        }
    }
}

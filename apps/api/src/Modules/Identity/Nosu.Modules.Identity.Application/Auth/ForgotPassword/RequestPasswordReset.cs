using FluentValidation;
using Nosu.BuildingBlocks.Application.Messaging;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.PasswordReset;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Application.Auth.ForgotPassword;

public sealed record RequestPasswordResetCommand(string Email) : ICommand
{
    public override string ToString() =>
        "RequestPasswordResetCommand { Email = [REDACTED] }";
}

public sealed class RequestPasswordResetCommandValidator : AbstractValidator<RequestPasswordResetCommand>
{
    public RequestPasswordResetCommandValidator()
    {
        RuleFor(x => x.Email)
            .Must(email => Domain.Users.Email.Create(email).IsSuccess)
            .WithErrorCode(IdentityErrors.User.InvalidEmail.Code)
            .WithMessage(IdentityErrors.User.InvalidEmail.Description);
    }
}

public sealed class RequestPasswordResetCommandHandler(
    IIdentityUserService identityUserService,
    IRefreshTokenGenerator tokenGenerator,
    IPasswordResetTokenRepository passwordResetTokenRepository,
    IPasswordResetEmailSender passwordResetEmailSender,
    ISecurityEventRepository securityEventRepository,
    IIdentityUnitOfWork unitOfWork,
    IClientContext clientContext,
    TimeProvider timeProvider)
    : ICommandHandler<RequestPasswordResetCommand>
{
    public async ValueTask<Result> Handle(
        RequestPasswordResetCommand command,
        CancellationToken cancellationToken)
    {
        var emailResult = Email.Create(command.Email);
        if (emailResult.IsFailure)
        {
            return Result.Failure(emailResult.Error);
        }

        var email = emailResult.Value;
        var user = await identityUserService.FindByEmailAsync(email.Normalized, cancellationToken);
        if (user is null || !user.IsActive())
        {
            // Dummy hash work keeps response behavior neutral without revealing account existence (RN-AUTH-06).
            _ = tokenGenerator.ComputeHash(email.Normalized);
            return Result.Success();
        }

        var utcNow = timeProvider.GetUtcNow();
        var generated = tokenGenerator.Generate();
        var resetToken = PasswordResetToken.Create(user.Id, generated.TokenHash, utcNow);

        await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                await passwordResetTokenRepository.RevokeAllPendingAsync(user.Id, utcNow, ct);
                passwordResetTokenRepository.Add(resetToken);
                securityEventRepository.Add(SecurityEvent.Create(
                    SecurityEventType.PasswordResetRequested,
                    utcNow,
                    userId: user.Id,
                    ipAddress: clientContext.IpAddress,
                    userAgent: clientContext.UserAgent,
                    correlationId: clientContext.CorrelationId));

                await unitOfWork.SaveChangesAsync(ct);
            },
            cancellationToken);

        await passwordResetEmailSender.SendPasswordResetAsync(
            user.Email,
            user.DisplayName,
            generated.RawToken,
            resetToken.ExpiresAt,
            cancellationToken);

        return Result.Success();
    }
}

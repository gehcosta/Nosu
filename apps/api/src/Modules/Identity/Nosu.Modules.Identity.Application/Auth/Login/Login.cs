using System.Text;
using FluentValidation;
using Nosu.BuildingBlocks.Application.Messaging;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Application.Auth.Login;

public sealed record LoginCommand(
    string Email,
    string Password) : ICommand<LoginResult>
{
    public override string ToString() => "LoginCommand { Email = [REDACTED], Password = [REDACTED] }";
}

public sealed record LoginUserSummary(
    Guid Id,
    string Email,
    string DisplayName);

public sealed record LoginResult(
    string AccessToken,
    string TokenType,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    LoginUserSummary User)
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

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .MaximumLength(Email.MaxLength)
            .WithErrorCode(IdentityErrors.User.InvalidEmail.Code);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MaximumLength(4096);
    }
}

public sealed class LoginCommandHandler(
    IIdentityUserService identityUserService,
    IPasswordHasher passwordHasher,
    IAccessTokenIssuer accessTokenIssuer,
    IRefreshTokenGenerator refreshTokenGenerator,
    IUserSessionRepository sessionRepository,
    ISecurityEventRepository securityEventRepository,
    IIdentityUnitOfWork unitOfWork,
    IClientContext clientContext,
    TimeProvider timeProvider)
    : ICommandHandler<LoginCommand, LoginResult>
{
    private const string _dummyConstantPassword = "Dummy#Password!ForTiming00000000";

    public async ValueTask<Result<LoginResult>> Handle(
        LoginCommand command,
        CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow();
        var normalizedEmail = Email.Normalize(command.Email);
        var user = await identityUserService.FindByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null)
        {
            passwordHasher.VerifyDummy(_dummyConstantPassword);
            securityEventRepository.Add(SecurityEvent.Create(
                SecurityEventType.LoginFailed,
                utcNow,
                userId: null,
                ipAddress: clientContext.IpAddress,
                userAgent: clientContext.UserAgent,
                correlationId: clientContext.CorrelationId));
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Failure<LoginResult>(IdentityErrors.Auth.InvalidCredentials);
        }

        if (!user.IsActive())
        {
            passwordHasher.VerifyDummy(_dummyConstantPassword);
            securityEventRepository.Add(SecurityEvent.Create(
                SecurityEventType.LoginFailed,
                utcNow,
                userId: user.Id,
                ipAddress: clientContext.IpAddress,
                userAgent: clientContext.UserAgent,
                correlationId: clientContext.CorrelationId,
                metadata: """{"reason":"account_disabled"}"""));
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Failure<LoginResult>(IdentityErrors.Auth.InvalidCredentials);
        }

        if (await identityUserService.IsLockedOutAsync(user, cancellationToken))
        {
            passwordHasher.VerifyDummy(_dummyConstantPassword);
            securityEventRepository.Add(SecurityEvent.Create(
                SecurityEventType.LoginFailed,
                utcNow,
                userId: user.Id,
                ipAddress: clientContext.IpAddress,
                userAgent: clientContext.UserAgent,
                correlationId: clientContext.CorrelationId,
                metadata: """{"reason":"account_locked_out"}"""));
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Failure<LoginResult>(IdentityErrors.Auth.InvalidCredentials);
        }

        PasswordVerificationOutcome verificationOutcome;
        if (command.Password.Length > PasswordPolicy.MaxLength)
        {
            passwordHasher.VerifyDummy(_dummyConstantPassword);
            verificationOutcome = PasswordVerificationOutcome.Failed;
        }
        else
        {
            verificationOutcome = await identityUserService.CheckPasswordAsync(
                user,
                command.Password,
                cancellationToken);
        }

        if (verificationOutcome == PasswordVerificationOutcome.Failed)
        {
            var lockedOutNow = await identityUserService.RecordFailedLoginAsync(user, cancellationToken);

            securityEventRepository.Add(SecurityEvent.Create(
                SecurityEventType.LoginFailed,
                utcNow,
                userId: user.Id,
                ipAddress: clientContext.IpAddress,
                userAgent: clientContext.UserAgent,
                correlationId: clientContext.CorrelationId));

            if (lockedOutNow)
            {
                securityEventRepository.Add(SecurityEvent.Create(
                    SecurityEventType.AccountLockedOut,
                    utcNow,
                    userId: user.Id,
                    ipAddress: clientContext.IpAddress,
                    userAgent: clientContext.UserAgent,
                    correlationId: clientContext.CorrelationId));
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Failure<LoginResult>(IdentityErrors.Auth.InvalidCredentials);
        }

        string? rehashedPassword = verificationOutcome == PasswordVerificationOutcome.SuccessRehashNeeded
            ? passwordHasher.Hash(command.Password)
            : null;

        await identityUserService.RecordSuccessfulLoginAsync(user, rehashedPassword, cancellationToken);

        var generatedRefresh = refreshTokenGenerator.Generate();
        var (session, initialToken) = UserSession.Create(
            user.Id,
            generatedRefresh.TokenHash,
            clientContext.IpAddress,
            clientContext.UserAgent,
            utcNow);

        sessionRepository.Add(session);
        securityEventRepository.Add(SecurityEvent.Create(
            SecurityEventType.LoginSucceeded,
            utcNow,
            userId: user.Id,
            sessionId: session.Id,
            ipAddress: clientContext.IpAddress,
            userAgent: clientContext.UserAgent,
            correlationId: clientContext.CorrelationId));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var accessToken = accessTokenIssuer.Issue(user.Id, user.Email, session.Id);

        return Result.Success(new LoginResult(
            accessToken.Token,
            "Bearer",
            accessToken.ExpiresAt,
            generatedRefresh.RawToken,
            initialToken.ExpiresAt,
            new LoginUserSummary(user.Id.Value, user.Email, user.DisplayName)));
    }
}

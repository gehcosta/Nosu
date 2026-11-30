using System.Text;
using FluentValidation;
using Nosu.BuildingBlocks.Application.Messaging;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.Authorization;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Application.Auth.Register;

public sealed record RegisterUserCommand(
    string DisplayName,
    string Email,
    string Password) : ICommand<RegisterUserResult>
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("DisplayName = ");
        builder.Append(DisplayName);
        builder.Append(", Email = [REDACTED], Password = [REDACTED]");
        return true;
    }
}

public sealed record RegisterUserResult(
    Guid Id,
    string Email,
    string DisplayName);

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator(ICommonPasswordList commonPasswordList)
    {
        RuleFor(x => x.DisplayName)
            .Must(name => Domain.Users.DisplayName.Create(name).IsSuccess)
            .WithErrorCode(IdentityErrors.User.InvalidDisplayName.Code)
            .WithMessage(IdentityErrors.User.InvalidDisplayName.Description);

        RuleFor(x => x.Email)
            .Must(email => Domain.Users.Email.Create(email).IsSuccess)
            .WithErrorCode(IdentityErrors.User.InvalidEmail.Code)
            .WithMessage(IdentityErrors.User.InvalidEmail.Description);

        RuleFor(x => x.Password)
            .MustSatisfyPasswordPolicy(commonPasswordList);
    }
}

public sealed class RegisterUserCommandHandler(
    IIdentityUserService identityUserService,
    IRoleRepository roleRepository,
    ISecurityEventRepository securityEventRepository,
    IIdentityUnitOfWork unitOfWork,
    IClientContext clientContext,
    TimeProvider timeProvider)
    : ICommandHandler<RegisterUserCommand, RegisterUserResult>
{
    public async ValueTask<Result<RegisterUserResult>> Handle(
        RegisterUserCommand command,
        CancellationToken cancellationToken)
    {
        var emailResult = Email.Create(command.Email);
        if (emailResult.IsFailure)
        {
            return Result.Failure<RegisterUserResult>(emailResult.Error);
        }

        var displayNameResult = DisplayName.Create(command.DisplayName);
        if (displayNameResult.IsFailure)
        {
            return Result.Failure<RegisterUserResult>(displayNameResult.Error);
        }

        var defaultRole = await roleRepository.FindByCodeAsync(Role.DefaultUserCode, cancellationToken);
        if (defaultRole is null)
        {
            return Result.Failure<RegisterUserResult>(
                Error.Failure("Identity.Role.DefaultNotFound", "Default platform role is not seeded."));
        }

        var createResult = await identityUserService.CreateUserAsync(
            emailResult.Value,
            displayNameResult.Value,
            command.Password,
            defaultRole,
            cancellationToken);

        if (createResult.IsFailure)
        {
            return Result.Failure<RegisterUserResult>(createResult.Error);
        }

        var user = createResult.Value;
        securityEventRepository.Add(SecurityEvent.Create(
            SecurityEventType.UserRegistered,
            timeProvider.GetUtcNow(),
            userId: user.Id,
            ipAddress: clientContext.IpAddress,
            userAgent: clientContext.UserAgent,
            correlationId: clientContext.CorrelationId));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new RegisterUserResult(user.Id.Value, user.Email, user.DisplayName));
    }
}

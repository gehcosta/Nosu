using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.Authorization;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Infrastructure.IdentityCore;

internal sealed class IdentityUserService(
    UserManager<User> userManager,
    IPasswordHasher<User> passwordHasher,
    TimeProvider timeProvider)
    : IIdentityUserService
{
    public async Task<Result<User>> CreateUserAsync(
        Email email,
        DisplayName displayName,
        string password,
        Role defaultRole,
        CancellationToken cancellationToken = default)
    {
        var existing = await userManager.FindByEmailAsync(email.Normalized);
        if (existing is not null)
        {
            return Result.Failure<User>(IdentityErrors.User.EmailAlreadyInUse);
        }

        var utcNow = timeProvider.GetUtcNow();
        var user = User.Register(email, displayName, "PENDING_HASH", utcNow);
        var roleResult = user.AssignRole(defaultRole, utcNow);
        if (roleResult.IsFailure)
        {
            return Result.Failure<User>(roleResult.Error);
        }

        var identityResult = await userManager.CreateAsync(user, password);
        if (!identityResult.Succeeded)
        {
            return Result.Failure<User>(MapIdentityFailure(identityResult));
        }

        return Result.Success(user);
    }

    public Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        userManager.FindByEmailAsync(normalizedEmail);

    public Task<User?> FindByIdAsync(UserId userId, CancellationToken cancellationToken = default) =>
        userManager.FindByIdAsync(userId.Value.ToString());

    public Task<bool> IsLockedOutAsync(User user, CancellationToken cancellationToken = default) =>
        Task.FromResult(user.IsLockedOut(timeProvider.GetUtcNow()));

    public Task<PasswordVerificationOutcome> CheckPasswordAsync(
        User user,
        string password,
        CancellationToken cancellationToken = default)
    {
        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        var outcome = result switch
        {
            PasswordVerificationResult.Success => PasswordVerificationOutcome.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordVerificationOutcome.SuccessRehashNeeded,
            _ => PasswordVerificationOutcome.Failed,
        };

        return Task.FromResult(outcome);
    }

    public async Task<bool> RecordFailedLoginAsync(User user, CancellationToken cancellationToken = default)
    {
        try
        {
            var utcNow = timeProvider.GetUtcNow();
            var wasLockedOut = user.IsLockedOut(utcNow);
            var lockedOutNow = user.RecordFailedLogin(utcNow);
            await userManager.UpdateAsync(user);
            return !wasLockedOut && lockedOutNow;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Best-effort counter update under extreme concurrent login failures; rate limiter protects IP.
            return false;
        }
    }

    public async Task RecordSuccessfulLoginAsync(
        User user,
        string? newPasswordHash,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(newPasswordHash))
        {
            user.UpdatePasswordHash(newPasswordHash);
        }

        user.RecordSuccessfulLogin(timeProvider.GetUtcNow());
        await userManager.UpdateAsync(user);
    }

    public async Task<Result> ChangePasswordAsync(
        User user,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var identityResult = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!identityResult.Succeeded)
        {
            return Result.Failure(MapIdentityFailure(identityResult));
        }

        user.ChangePasswordHash(user.PasswordHash, timeProvider.GetUtcNow());
        await userManager.UpdateAsync(user);
        return Result.Success();
    }

    public async Task<Result> ResetPasswordAsync(
        User user,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        foreach (var validator in userManager.PasswordValidators)
        {
            var validationResult = await validator.ValidateAsync(userManager, user, newPassword);
            if (!validationResult.Succeeded)
            {
                return Result.Failure(MapIdentityFailure(validationResult));
            }
        }

        var newHash = passwordHasher.HashPassword(user, newPassword);
        user.ResetPasswordHash(newHash, timeProvider.GetUtcNow());
        var updateResult = await userManager.UpdateAsync(user);
        return updateResult.Succeeded
            ? Result.Success()
            : Result.Failure(MapIdentityFailure(updateResult));
    }

    private static Error MapIdentityFailure(IdentityResult identityResult)
    {
        var errors = identityResult.Errors.ToArray();
        if (errors.Any(e =>
            string.Equals(e.Code, IdentityErrors.User.EmailAlreadyInUse.Code, StringComparison.Ordinal) ||
            string.Equals(e.Code, "DuplicateEmail", StringComparison.Ordinal) ||
            string.Equals(e.Code, "DuplicateUserName", StringComparison.Ordinal)))
        {
            return IdentityErrors.User.EmailAlreadyInUse;
        }

        if (errors.Any(e => string.Equals(e.Code, "PasswordMismatch", StringComparison.Ordinal)))
        {
            return IdentityErrors.User.InvalidCurrentPassword;
        }

        var validationErrors = errors
            .Select(e => Error.Validation(e.Code, e.Description))
            .ToArray();

        return validationErrors.Length == 1
            ? validationErrors[0]
            : new ValidationError(validationErrors);
    }
}

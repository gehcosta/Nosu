using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.Modules.Identity.Infrastructure.Persistence;
using Nosu.SharedKernel;
using Npgsql;

namespace Nosu.Modules.Identity.Infrastructure.IdentityCore;

internal sealed class NosuUserStore(
    IdentityDbContext dbContext,
    TimeProvider timeProvider)
    : IUserStore<User>,
      IUserPasswordStore<User>,
      IUserEmailStore<User>,
      IUserLockoutStore<User>,
      IUserSecurityStampStore<User>
{
    public void Dispose()
    {
        // Lifetime of IdentityDbContext is managed by DI container.
    }

    public Task<string> GetUserIdAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult(user.Id.Value.ToString());

    public Task<string?> GetUserNameAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(user.Email);

    public Task SetUserNameAsync(User user, string? userName, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(userName))
        {
            user.SetEmail(userName, userName);
        }

        return Task.CompletedTask;
    }

    public Task<string?> GetNormalizedUserNameAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(user.NormalizedEmail);

    public Task SetNormalizedUserNameAsync(User user, string? normalizedName, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(normalizedName))
        {
            user.SetEmail(user.Email, normalizedName);
        }

        return Task.CompletedTask;
    }

    public async Task<IdentityResult> CreateAsync(User user, CancellationToken cancellationToken)
    {
        dbContext.Users.Add(user);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return IdentityResult.Success;
        }
        catch (DbUpdateException ex) when (IsUniqueEmailViolation(ex))
        {
            dbContext.Entry(user).State = EntityState.Detached;
            return IdentityResult.Failed(new IdentityError
            {
                Code = IdentityErrors.User.EmailAlreadyInUse.Code,
                Description = IdentityErrors.User.EmailAlreadyInUse.Description,
            });
        }
    }

    public async Task<IdentityResult> UpdateAsync(User user, CancellationToken cancellationToken)
    {
        if (dbContext.Entry(user).State == EntityState.Detached)
        {
            dbContext.Users.Update(user);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return IdentityResult.Success;
        }
        catch (DbUpdateException ex) when (IsUniqueEmailViolation(ex))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = IdentityErrors.User.EmailAlreadyInUse.Code,
                Description = IdentityErrors.User.EmailAlreadyInUse.Description,
            });
        }
    }

    public async Task<IdentityResult> DeleteAsync(User user, CancellationToken cancellationToken)
    {
        dbContext.Users.Remove(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        return IdentityResult.Success;
    }

    public async Task<User?> FindByIdAsync(string userId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(userId, out var parsed))
        {
            return null;
        }

        return await dbContext.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == new UserId(parsed), cancellationToken);
    }

    public async Task<User?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken) =>
        await dbContext.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedUserName, cancellationToken);

    public Task SetPasswordHashAsync(User user, string? passwordHash, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(passwordHash))
        {
            user.UpdatePasswordHash(passwordHash);
        }

        return Task.CompletedTask;
    }

    public Task<string?> GetPasswordHashAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(user.PasswordHash);

    public Task<bool> HasPasswordAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult(!string.IsNullOrWhiteSpace(user.PasswordHash));

    public Task SetEmailAsync(User user, string? email, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(email))
        {
            user.SetEmail(email, email);
        }

        return Task.CompletedTask;
    }

    public Task<string?> GetEmailAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(user.Email);

    public Task<bool> GetEmailConfirmedAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult(user.EmailConfirmedAt.HasValue);

    public Task SetEmailConfirmedAsync(User user, bool confirmed, CancellationToken cancellationToken)
    {
        if (confirmed)
        {
            user.ConfirmEmail(timeProvider.GetUtcNow());
        }

        return Task.CompletedTask;
    }

    public async Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        await dbContext.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

    public Task<string?> GetNormalizedEmailAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(user.NormalizedEmail);

    public Task SetNormalizedEmailAsync(User user, string? normalizedEmail, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(normalizedEmail))
        {
            user.SetEmail(user.Email, normalizedEmail);
        }

        return Task.CompletedTask;
    }

    public Task<DateTimeOffset?> GetLockoutEndDateAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult(user.LockoutEndAt);

    public Task SetLockoutEndDateAsync(User user, DateTimeOffset? lockoutEnd, CancellationToken cancellationToken)
    {
        user.SetLockoutEnd(lockoutEnd);
        return Task.CompletedTask;
    }

    public Task<int> IncrementAccessFailedCountAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult(user.IncrementFailedLoginAttempt(timeProvider.GetUtcNow()));

    public Task ResetAccessFailedCountAsync(User user, CancellationToken cancellationToken)
    {
        user.ResetAccessFailedCount();
        return Task.CompletedTask;
    }

    public Task<int> GetAccessFailedCountAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult(user.AccessFailedCount);

    public Task<bool> GetLockoutEnabledAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult(true);

    public Task SetLockoutEnabledAsync(User user, bool enabled, CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public Task SetSecurityStampAsync(User user, string stamp, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(stamp))
        {
            user.SetSecurityStamp(stamp);
        }

        return Task.CompletedTask;
    }

    public Task<string?> GetSecurityStampAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(user.SecurityStamp);

    private static bool IsUniqueEmailViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException pgEx &&
        string.Equals(pgEx.SqlState, PostgresErrorCodes.UniqueViolation, StringComparison.Ordinal) &&
        string.Equals(pgEx.ConstraintName, "uq_users_normalized_email", StringComparison.Ordinal);
}

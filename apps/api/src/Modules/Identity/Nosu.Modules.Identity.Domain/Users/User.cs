using Nosu.Modules.Identity.Domain.Authorization;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Domain.Users;

public sealed class User : AggregateRoot<UserId>, IAuditableEntity, ISoftDeletable
{
    public const int MaxFailedAccessAttempts = 5;
    public static readonly TimeSpan FailedAccessWindow = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly List<UserRole> _userRoles = [];

    private User()
    {
    }

    private User(
        UserId id,
        Email email,
        DisplayName displayName,
        string passwordHash,
        string securityStamp,
        DateTimeOffset utcNow)
        : base(id)
    {
        Email = email.Value;
        NormalizedEmail = email.Normalized;
        DisplayName = displayName.Value;
        PasswordHash = passwordHash;
        SecurityStamp = securityStamp;
        PasswordChangedAt = utcNow;
        Status = UserStatus.Active;
        CreatedAt = utcNow;
    }

    public string Email { get; private set; } = string.Empty;

    public string NormalizedEmail { get; private set; } = string.Empty;

    public string DisplayName { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public string SecurityStamp { get; private set; } = string.Empty;

    public DateTimeOffset PasswordChangedAt { get; private set; }

    public DateTimeOffset? EmailConfirmedAt { get; private set; }

    public UserStatus Status { get; private set; }

    public int AccessFailedCount { get; private set; }

    public DateTimeOffset? LastAccessFailedAt { get; private set; }

    public DateTimeOffset? LockoutEndAt { get; private set; }

    public DateTimeOffset? LastLoginAt { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public IReadOnlyCollection<UserRole> UserRoles => _userRoles.AsReadOnly();

    public static User Register(
        Email email,
        DisplayName displayName,
        string passwordHash,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        return new User(
            UserId.New(),
            email,
            displayName,
            passwordHash,
            GenerateSecurityStamp(),
            utcNow);
    }

    public bool IsActive() => Status == UserStatus.Active && DeletedAt is null;

    public bool IsLockedOut(DateTimeOffset utcNow) =>
        LockoutEndAt.HasValue && LockoutEndAt.Value > utcNow;

    public bool RecordFailedLogin(DateTimeOffset utcNow)
    {
        var count = IncrementFailedLoginAttempt(utcNow);
        if (count >= MaxFailedAccessAttempts)
        {
            LockoutEndAt = utcNow.Add(LockoutDuration);
            AccessFailedCount = 0;
            return true;
        }

        return false;
    }

    public int IncrementFailedLoginAttempt(DateTimeOffset utcNow)
    {
        if (LastAccessFailedAt is null || utcNow - LastAccessFailedAt.Value > FailedAccessWindow)
        {
            AccessFailedCount = 1;
        }
        else
        {
            AccessFailedCount++;
        }

        LastAccessFailedAt = utcNow;
        return AccessFailedCount;
    }

    public void SetLockoutEnd(DateTimeOffset? lockoutEnd) => LockoutEndAt = lockoutEnd;

    public void ResetAccessFailedCount()
    {
        AccessFailedCount = 0;
        LastAccessFailedAt = null;
    }

    public void RecordSuccessfulLogin(DateTimeOffset utcNow)
    {
        AccessFailedCount = 0;
        LastAccessFailedAt = null;
        LockoutEndAt = null;
        LastLoginAt = utcNow;
    }

    public void ChangePasswordHash(string newPasswordHash, DateTimeOffset utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newPasswordHash);

        PasswordHash = newPasswordHash;
        PasswordChangedAt = utcNow;
        SecurityStamp = GenerateSecurityStamp();
    }

    public void ResetPasswordHash(string newPasswordHash, DateTimeOffset utcNow)
    {
        ChangePasswordHash(newPasswordHash, utcNow);
        AccessFailedCount = 0;
        LastAccessFailedAt = null;
        LockoutEndAt = null;
    }

    public void UpdatePasswordHash(string rehashedPasswordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rehashedPasswordHash);
        PasswordHash = rehashedPasswordHash;
    }

    public void SetSecurityStamp(string securityStamp)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(securityStamp);
        SecurityStamp = securityStamp;
    }

    public void SetEmail(string email, string normalizedEmail)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedEmail);

        Email = email.Trim();
        NormalizedEmail = normalizedEmail.Trim().ToUpperInvariant();
    }

    public void ConfirmEmail(DateTimeOffset utcNow) => EmailConfirmedAt = utcNow;

    public void Disable()
    {
        Status = UserStatus.Disabled;
        SecurityStamp = GenerateSecurityStamp();
    }

    public Result AssignRole(Role role, DateTimeOffset utcNow, UserId? assignedBy = null)
    {
        ArgumentNullException.ThrowIfNull(role);

        if (role.Scope != RoleScope.Platform)
        {
            return Result.Failure(IdentityErrors.Role.InvalidScope);
        }

        if (_userRoles.Any(ur => ur.RoleId == role.Id))
        {
            return Result.Success();
        }

        _userRoles.Add(UserRole.Create(Id, role.Id, utcNow, assignedBy));
        return Result.Success();
    }

    private static string GenerateSecurityStamp() => Guid.CreateVersion7().ToString("N");
}

using System.Net;
using Nosu.Modules.Identity.Domain.Authorization;
using Nosu.Modules.Identity.Domain.PasswordReset;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Application.Abstractions;

public enum PasswordVerificationOutcome
{
    Failed = 0,
    Success = 1,
    SuccessRehashNeeded = 2,
}

public interface IPasswordHasher
{
    string Hash(string password);

    PasswordVerificationOutcome Verify(string password, string passwordHash);

    void VerifyDummy(string password);
}

public interface ICommonPasswordList
{
    bool IsCommon(string password);
}

public sealed record AccessTokenResult(string Token, DateTimeOffset ExpiresAt);

public interface IAccessTokenIssuer
{
    AccessTokenResult Issue(UserId userId, string email, UserSessionId sessionId);
}

public interface IAccessTokenSessionResolver
{
    bool TryResolveSessionId(string bearerToken, out UserSessionId sessionId);
}

public sealed record GeneratedRefreshToken(string RawToken, byte[] TokenHash);

public interface IRefreshTokenGenerator
{
    GeneratedRefreshToken Generate();

    byte[] ComputeHash(string rawToken);
}

public interface IClientContext
{
    IPAddress? IpAddress { get; }

    string? UserAgent { get; }

    string? CorrelationId { get; }
}

public interface IIdentityUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default);
}

public interface IIdentityUserService
{
    Task<Result<User>> CreateUserAsync(
        Email email,
        DisplayName displayName,
        string password,
        Role defaultRole,
        CancellationToken cancellationToken = default);

    Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    Task<User?> FindByIdAsync(UserId userId, CancellationToken cancellationToken = default);

    Task<bool> IsLockedOutAsync(User user, CancellationToken cancellationToken = default);

    Task<PasswordVerificationOutcome> CheckPasswordAsync(
        User user,
        string password,
        CancellationToken cancellationToken = default);

    Task<bool> RecordFailedLoginAsync(User user, CancellationToken cancellationToken = default);

    Task RecordSuccessfulLoginAsync(
        User user,
        string? newPasswordHash,
        CancellationToken cancellationToken = default);

    Task<Result> ChangePasswordAsync(
        User user,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task<Result> ResetPasswordAsync(
        User user,
        string newPassword,
        CancellationToken cancellationToken = default);
}

public interface IRoleRepository
{
    Task<Role?> FindByCodeAsync(string code, CancellationToken cancellationToken = default);
}

public sealed record RefreshTokenLookup(
    RefreshToken Token,
    UserSession Session,
    User User);

public interface IUserSessionRepository
{
    void Add(UserSession session);

    void AddRefreshToken(RefreshToken refreshToken);

    Task<UserSession?> FindByIdAsync(UserSessionId sessionId, CancellationToken cancellationToken = default);

    Task<RefreshTokenLookup?> FindByRefreshTokenHashAsync(
        byte[] tokenHash,
        CancellationToken cancellationToken = default);

    Task<int> RevokeAllOtherSessionsAsync(
        UserId userId,
        UserSessionId currentSessionId,
        SessionRevocationReason reason,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);

    Task<int> RevokeAllSessionsAsync(
        UserId userId,
        SessionRevocationReason reason,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);

    Task RevokeSessionAsync(
        UserSessionId sessionId,
        SessionRevocationReason reason,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);
}

public sealed record PasswordResetTokenLookup(
    PasswordResetToken Token,
    User User);

public interface IPasswordResetTokenRepository
{
    void Add(PasswordResetToken token);

    Task<PasswordResetTokenLookup?> FindByTokenHashAsync(
        byte[] tokenHash,
        CancellationToken cancellationToken = default);

    Task RevokeAllPendingAsync(
        UserId userId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);

    Task<bool> TryConsumeAsync(
        PasswordResetTokenId tokenId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);
}

public interface IPasswordResetEmailSender
{
    Task SendPasswordResetAsync(
        string recipientEmail,
        string displayName,
        string rawResetToken,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);
}

public interface IRefreshTokenConsumer
{
    Task<bool> TryConsumeAsync(
        RefreshTokenId tokenId,
        RefreshTokenId replacedByTokenId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);
}

public interface ISecurityEventRepository
{
    void Add(SecurityEvent securityEvent);
}

public sealed record CurrentUserReadModel(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsEmailConfirmed,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);

public interface ICurrentUserReader
{
    Task<CurrentUserReadModel?> GetByIdAsync(UserId userId, CancellationToken cancellationToken = default);
}

public sealed record MenuItemReadModel(
    Guid Id,
    Guid? ParentId,
    string Code,
    string LabelKey,
    string? Route,
    string? Icon,
    MenuPlacement Placement,
    int SortOrder,
    string? RequiredPermissionCode,
    bool IsActive);

public interface IMenuReader
{
    Task<IReadOnlyList<MenuItemReadModel>> GetActiveMenusAsync(CancellationToken cancellationToken = default);
}

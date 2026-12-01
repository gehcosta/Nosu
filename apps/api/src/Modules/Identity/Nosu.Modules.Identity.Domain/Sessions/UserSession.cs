using System.Net;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Domain.Sessions;

public readonly record struct UserSessionId(Guid Value)
{
    public static UserSessionId Empty => new(Guid.Empty);

    public static UserSessionId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public readonly record struct RefreshTokenId(Guid Value)
{
    public static RefreshTokenId Empty => new(Guid.Empty);

    public static RefreshTokenId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public enum SessionRevocationReason
{
    Logout = 0,
    PasswordChanged = 1,
    RefreshTokenReuse = 2,
    UserDisabled = 3,
    PasswordReset = 4,
}

public sealed class UserSession : AggregateRoot<UserSessionId>
{
    public const int MaxUserAgentLength = 512;
    public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(30);

    private readonly List<RefreshToken> _refreshTokens = [];

    private UserSession()
    {
    }

    private UserSession(
        UserSessionId id,
        UserId userId,
        IPAddress? ipAddress,
        string? userAgent,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt)
        : base(id)
    {
        UserId = userId;
        IpAddress = ipAddress;
        UserAgent = TruncateUserAgent(userAgent);
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public UserId UserId { get; private set; }

    public IPAddress? IpAddress { get; private set; }

    public string? UserAgent { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? LastRefreshedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public SessionRevocationReason? RevokedReason { get; private set; }

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    public static (UserSession Session, RefreshToken InitialToken) Create(
        UserId userId,
        byte[] initialTokenHash,
        IPAddress? ipAddress,
        string? userAgent,
        DateTimeOffset utcNow,
        TimeSpan? refreshLifetime = null)
    {
        ArgumentNullException.ThrowIfNull(initialTokenHash);
        if (initialTokenHash.Length == 0)
        {
            throw new ArgumentException("Token hash cannot be empty.", nameof(initialTokenHash));
        }

        var expiresAt = utcNow.Add(refreshLifetime ?? RefreshTokenLifetime);
        var session = new UserSession(
            UserSessionId.New(),
            userId,
            ipAddress,
            userAgent,
            utcNow,
            expiresAt);

        var initialToken = RefreshToken.Create(session.Id, initialTokenHash, utcNow, expiresAt);
        session._refreshTokens.Add(initialToken);

        return (session, initialToken);
    }

    public bool IsActive(DateTimeOffset utcNow) =>
        RevokedAt is null && ExpiresAt > utcNow;

    public Result<RefreshToken> RotateRefreshToken(
        RefreshToken currentToken,
        byte[] newTokenHash,
        DateTimeOffset utcNow,
        TimeSpan? refreshLifetime = null)
    {
        ArgumentNullException.ThrowIfNull(currentToken);
        ArgumentNullException.ThrowIfNull(newTokenHash);

        if (currentToken.SessionId != Id)
        {
            return Result.Failure<RefreshToken>(IdentityErrors.Auth.InvalidRefreshToken);
        }

        if (currentToken.UsedAt is not null)
        {
            Revoke(SessionRevocationReason.RefreshTokenReuse, utcNow);
            return Result.Failure<RefreshToken>(IdentityErrors.Auth.InvalidRefreshToken);
        }

        if (!IsActive(utcNow) || currentToken.RevokedAt is not null || currentToken.ExpiresAt <= utcNow)
        {
            return Result.Failure<RefreshToken>(IdentityErrors.Auth.InvalidRefreshToken);
        }

        var newExpiresAt = utcNow.Add(refreshLifetime ?? RefreshTokenLifetime);
        var nextToken = RefreshToken.Create(Id, newTokenHash, utcNow, newExpiresAt);
        currentToken.MarkUsed(utcNow, nextToken.Id);

        _refreshTokens.Add(nextToken);
        LastRefreshedAt = utcNow;
        ExpiresAt = newExpiresAt;

        return Result.Success(nextToken);
    }

    public void RecordRefreshExtension(DateTimeOffset utcNow, DateTimeOffset newExpiresAt)
    {
        LastRefreshedAt = utcNow;
        ExpiresAt = newExpiresAt;
    }

    public void Revoke(SessionRevocationReason reason, DateTimeOffset utcNow)
    {
        if (RevokedAt is null)
        {
            RevokedAt = utcNow;
            RevokedReason = reason;
        }

        foreach (var token in _refreshTokens)
        {
            token.Revoke(utcNow);
        }
    }

    private static string? TruncateUserAgent(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return null;
        }

        var trimmed = userAgent.Trim();
        return trimmed.Length <= MaxUserAgentLength
            ? trimmed
            : trimmed[..MaxUserAgentLength];
    }
}

public sealed class RefreshToken : Entity<RefreshTokenId>
{
    private RefreshToken()
    {
    }

    private RefreshToken(
        RefreshTokenId id,
        UserSessionId sessionId,
        byte[] tokenHash,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt)
        : base(id)
    {
        SessionId = sessionId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public UserSessionId SessionId { get; private set; }

    public byte[] TokenHash { get; private set; } = [];

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? UsedAt { get; private set; }

    public RefreshTokenId? ReplacedByTokenId { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public static RefreshToken Create(
        UserSessionId sessionId,
        byte[] tokenHash,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt) =>
        new(RefreshTokenId.New(), sessionId, tokenHash, createdAt, expiresAt);

    public void MarkUsed(DateTimeOffset utcNow, RefreshTokenId replacedByTokenId)
    {
        UsedAt = utcNow;
        ReplacedByTokenId = replacedByTokenId;
    }

    public void Revoke(DateTimeOffset utcNow)
    {
        RevokedAt ??= utcNow;
    }
}

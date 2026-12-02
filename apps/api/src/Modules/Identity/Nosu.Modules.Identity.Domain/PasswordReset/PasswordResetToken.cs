using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Domain.PasswordReset;

public readonly record struct PasswordResetTokenId(Guid Value)
{
    public static PasswordResetTokenId Empty => new(Guid.Empty);

    public static PasswordResetTokenId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public sealed class PasswordResetToken : Entity<PasswordResetTokenId>
{
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromHours(1);

    private PasswordResetToken()
    {
    }

    private PasswordResetToken(
        PasswordResetTokenId id,
        UserId userId,
        byte[] tokenHash,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt)
        : base(id)
    {
        UserId = userId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public UserId UserId { get; private set; }

    public byte[] TokenHash { get; private set; } = [];

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? UsedAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public static PasswordResetToken Create(
        UserId userId,
        byte[] tokenHash,
        DateTimeOffset utcNow,
        TimeSpan? lifetime = null)
    {
        ArgumentNullException.ThrowIfNull(tokenHash);
        if (tokenHash.Length == 0)
        {
            throw new ArgumentException("Token hash cannot be empty.", nameof(tokenHash));
        }

        return new PasswordResetToken(
            PasswordResetTokenId.New(),
            userId,
            tokenHash,
            utcNow,
            utcNow.Add(lifetime ?? DefaultLifetime));
    }

    public bool IsUsable(DateTimeOffset utcNow) =>
        UsedAt is null && RevokedAt is null && ExpiresAt > utcNow;

    public void MarkUsed(DateTimeOffset utcNow)
    {
        UsedAt ??= utcNow;
    }

    public void Revoke(DateTimeOffset utcNow)
    {
        RevokedAt ??= utcNow;
    }
}

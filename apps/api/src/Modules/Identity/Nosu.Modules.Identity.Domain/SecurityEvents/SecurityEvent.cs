using System.Net;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Domain.SecurityEvents;

public readonly record struct SecurityEventId(Guid Value)
{
    public static SecurityEventId Empty => new(Guid.Empty);

    public static SecurityEventId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public enum SecurityEventType
{
    UserRegistered = 0,
    LoginSucceeded = 1,
    LoginFailed = 2,
    AccountLockedOut = 3,
    SessionRefreshed = 4,
    RefreshTokenReuseDetected = 5,
    LoggedOut = 6,
    PasswordChanged = 7,
    SessionsRevoked = 8,
    RoleAssigned = 9,
    PasswordResetRequested = 10,
    PasswordResetCompleted = 11,
}

public sealed class SecurityEvent : Entity<SecurityEventId>
{
    public const int MaxUserAgentLength = 512;
    public const int MaxCorrelationIdLength = 128;

    private SecurityEvent()
    {
    }

    private SecurityEvent(
        SecurityEventId id,
        SecurityEventType eventType,
        UserId? userId,
        UserSessionId? sessionId,
        IPAddress? ipAddress,
        string? userAgent,
        string? correlationId,
        string? metadata,
        DateTimeOffset occurredAt)
        : base(id)
    {
        EventType = eventType;
        UserId = userId;
        SessionId = sessionId;
        IpAddress = ipAddress;
        UserAgent = Truncate(userAgent, MaxUserAgentLength);
        CorrelationId = Truncate(correlationId, MaxCorrelationIdLength);
        Metadata = metadata;
        OccurredAt = occurredAt;
    }

    public SecurityEventType EventType { get; private set; }

    public UserId? UserId { get; private set; }

    public UserSessionId? SessionId { get; private set; }

    public IPAddress? IpAddress { get; private set; }

    public string? UserAgent { get; private set; }

    public string? CorrelationId { get; private set; }

    public string? Metadata { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public static SecurityEvent Create(
        SecurityEventType eventType,
        DateTimeOffset occurredAt,
        UserId? userId = null,
        UserSessionId? sessionId = null,
        IPAddress? ipAddress = null,
        string? userAgent = null,
        string? correlationId = null,
        string? metadata = null) =>
        new(
            SecurityEventId.New(),
            eventType,
            userId,
            sessionId,
            ipAddress,
            userAgent,
            correlationId,
            metadata,
            occurredAt);

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}

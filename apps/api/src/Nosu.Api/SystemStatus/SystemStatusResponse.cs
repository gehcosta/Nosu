namespace Nosu.Api.SystemStatus;

public sealed record SystemStatusResponse(
    string Status,
    string Version,
    DateTimeOffset TimestampUtc);

namespace Nosu.BuildingBlocks.Infrastructure.Outbox;

public sealed class OutboxMessage
{
    public Guid Id { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public string Type { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public DateTimeOffset? ProcessedAt { get; set; }

    public string? Error { get; set; }
}

namespace Nosu.SharedKernel;

public interface IDomainEvent
{
    Guid Id { get; }

    DateTimeOffset OccurredOnUtc { get; }
}

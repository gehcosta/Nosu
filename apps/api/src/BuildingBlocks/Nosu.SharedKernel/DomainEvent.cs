namespace Nosu.SharedKernel;

public abstract record DomainEvent(Guid Id, DateTimeOffset OccurredAt) : IDomainEvent
{
    protected DomainEvent(DateTimeOffset occurredAt)
        : this(Guid.CreateVersion7(), occurredAt)
    {
    }
}

namespace Nosu.SharedKernel;

public abstract record DomainEvent(Guid Id, DateTimeOffset OccurredOnUtc) : IDomainEvent
{
    protected DomainEvent(DateTimeOffset occurredOnUtc)
        : this(Guid.CreateVersion7(), occurredOnUtc)
    {
    }
}

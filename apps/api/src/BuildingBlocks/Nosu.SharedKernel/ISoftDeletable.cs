namespace Nosu.SharedKernel;

public interface ISoftDeletable
{
    DateTimeOffset? DeletedAtUtc { get; set; }

    bool IsDeleted => DeletedAtUtc.HasValue;
}

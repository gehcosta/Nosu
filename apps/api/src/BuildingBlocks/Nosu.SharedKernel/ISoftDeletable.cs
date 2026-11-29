namespace Nosu.SharedKernel;

public interface ISoftDeletable
{
    DateTimeOffset? DeletedAt { get; set; }

    bool IsDeleted => DeletedAt.HasValue;
}

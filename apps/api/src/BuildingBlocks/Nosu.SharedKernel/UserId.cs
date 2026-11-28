namespace Nosu.SharedKernel;

public readonly record struct UserId(Guid Value)
{
    public static UserId Empty => new(Guid.Empty);

    public static UserId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

namespace Nosu.SharedKernel;

public readonly record struct HouseholdId(Guid Value)
{
    public static HouseholdId Empty => new(Guid.Empty);

    public static HouseholdId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

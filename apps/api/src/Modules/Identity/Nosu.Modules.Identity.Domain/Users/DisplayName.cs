using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Domain.Users;

public sealed class DisplayName : ValueObject
{
    public const int MinLength = 1;
    public const int MaxLength = 100;

    private DisplayName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<DisplayName> Create(string? rawDisplayName)
    {
        if (string.IsNullOrWhiteSpace(rawDisplayName))
        {
            return Result.Failure<DisplayName>(IdentityErrors.User.InvalidDisplayName);
        }

        var trimmed = rawDisplayName.Trim();
        if (trimmed.Length < MinLength || trimmed.Length > MaxLength || trimmed.Any(char.IsControl))
        {
            return Result.Failure<DisplayName>(IdentityErrors.User.InvalidDisplayName);
        }

        return Result.Success(new DisplayName(trimmed));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}

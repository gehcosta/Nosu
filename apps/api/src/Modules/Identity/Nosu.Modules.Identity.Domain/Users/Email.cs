using System.Net.Mail;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Domain.Users;

public sealed class Email : ValueObject
{
    public const int MaxLength = 254;

    private Email(string value, string normalized)
    {
        Value = value;
        Normalized = normalized;
    }

    public string Value { get; }

    public string Normalized { get; }

    public static Result<Email> Create(string? rawEmail)
    {
        if (string.IsNullOrWhiteSpace(rawEmail))
        {
            return Result.Failure<Email>(IdentityErrors.User.InvalidEmail);
        }

        var trimmed = rawEmail.Trim();
        if (trimmed.Length > MaxLength)
        {
            return Result.Failure<Email>(IdentityErrors.User.InvalidEmail);
        }

        if (trimmed.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
        {
            return Result.Failure<Email>(IdentityErrors.User.InvalidEmail);
        }

        var atIndex = trimmed.IndexOf('@', StringComparison.Ordinal);
        if (atIndex <= 0 || atIndex != trimmed.LastIndexOf('@') || atIndex == trimmed.Length - 1)
        {
            return Result.Failure<Email>(IdentityErrors.User.InvalidEmail);
        }

        var domain = trimmed[(atIndex + 1)..];
        if (!domain.Contains('.', StringComparison.Ordinal) ||
            domain.StartsWith('.') ||
            domain.EndsWith('.') ||
            domain.Contains("..", StringComparison.Ordinal))
        {
            return Result.Failure<Email>(IdentityErrors.User.InvalidEmail);
        }

        if (!MailAddress.TryCreate(trimmed, out var parsed) ||
            !string.Equals(parsed.Address, trimmed, StringComparison.Ordinal))
        {
            return Result.Failure<Email>(IdentityErrors.User.InvalidEmail);
        }

        return Result.Success(new Email(trimmed, Normalize(trimmed)));
    }

    public static string Normalize(string email) => email.Trim().ToUpperInvariant();

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Normalized;
    }

    public override string ToString() => Value;
}

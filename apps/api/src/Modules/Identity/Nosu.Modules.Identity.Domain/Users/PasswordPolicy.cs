using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Domain.Users;

public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 128;

    public static IReadOnlyList<Error> Evaluate(string? password)
    {
        var value = password ?? string.Empty;
        var errors = new List<Error>(capacity: 7);

        if (value.Length < MinLength)
        {
            errors.Add(IdentityErrors.Password.TooShort);
        }

        if (value.Length > MaxLength)
        {
            errors.Add(IdentityErrors.Password.TooLong);
        }

        var hasUpper = false;
        var hasLower = false;
        var hasDigit = false;
        var hasSpecial = false;
        var hasInvalidChar = false;

        foreach (var ch in value)
        {
            if (ch != ' ' && (char.IsControl(ch) || char.IsWhiteSpace(ch)))
            {
                hasInvalidChar = true;
                continue;
            }

            if (char.IsUpper(ch))
            {
                hasUpper = true;
            }
            else if (char.IsLower(ch))
            {
                hasLower = true;
            }
            else if (char.IsDigit(ch))
            {
                hasDigit = true;
            }
            else if (ch != ' ')
            {
                hasSpecial = true;
            }
        }

        if (!hasUpper)
        {
            errors.Add(IdentityErrors.Password.MissingUppercase);
        }

        if (!hasLower)
        {
            errors.Add(IdentityErrors.Password.MissingLowercase);
        }

        if (!hasDigit)
        {
            errors.Add(IdentityErrors.Password.MissingDigit);
        }

        if (!hasSpecial)
        {
            errors.Add(IdentityErrors.Password.MissingSpecialCharacter);
        }

        if (hasInvalidChar)
        {
            errors.Add(IdentityErrors.Password.InvalidCharacters);
        }

        return errors;
    }
}

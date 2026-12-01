using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Domain;

public static class IdentityErrors
{
    public static class User
    {
        public static readonly Error EmailAlreadyInUse = Error.Conflict(
            "Identity.User.EmailAlreadyInUse",
            "A user with this email address already exists.");

        public static readonly Error InvalidEmail = Error.Validation(
            "Identity.User.InvalidEmail",
            "The email address is invalid.");

        public static readonly Error InvalidDisplayName = Error.Validation(
            "Identity.User.InvalidDisplayName",
            "Display name must be between 1 and 100 characters and cannot contain control characters.");

        public static readonly Error InvalidCurrentPassword = Error.Validation(
            "Identity.User.InvalidCurrentPassword",
            "The current password is incorrect.");

        public static readonly Error NotFound = Error.NotFound(
            "Identity.User.NotFound",
            "The requested user was not found.");
    }

    public static class Password
    {
        public static readonly Error TooShort = Error.Validation(
            "Identity.Password.TooShort",
            "Password must be at least 8 characters long.");

        public static readonly Error TooLong = Error.Validation(
            "Identity.Password.TooLong",
            "Password must be at most 128 characters long.");

        public static readonly Error MissingUppercase = Error.Validation(
            "Identity.Password.MissingUppercase",
            "Password must contain at least one uppercase letter.");

        public static readonly Error MissingLowercase = Error.Validation(
            "Identity.Password.MissingLowercase",
            "Password must contain at least one lowercase letter.");

        public static readonly Error MissingDigit = Error.Validation(
            "Identity.Password.MissingDigit",
            "Password must contain at least one digit.");

        public static readonly Error MissingSpecialCharacter = Error.Validation(
            "Identity.Password.MissingSpecialCharacter",
            "Password must contain at least one special character.");

        public static readonly Error InvalidCharacters = Error.Validation(
            "Identity.Password.InvalidCharacters",
            "Password cannot contain control characters or whitespace other than simple spaces.");

        public static readonly Error TooCommon = Error.Validation(
            "Identity.Password.TooCommon",
            "Password is too common and cannot be used.");

        public static readonly Error SameAsCurrent = Error.Validation(
            "Identity.Password.SameAsCurrent",
            "New password must be different from the current password.");
    }

    public static class Auth
    {
        public static readonly Error InvalidCredentials = Error.Unauthorized(
            "Identity.Auth.InvalidCredentials",
            "Invalid email or password.");

        public static readonly Error InvalidRefreshToken = Error.Unauthorized(
            "Identity.Auth.InvalidRefreshToken",
            "The refresh token is invalid or expired.");

        public static readonly Error InvalidPasswordResetToken = Error.Validation(
            "Identity.Auth.InvalidPasswordResetToken",
            "The password reset link is invalid or has expired.");

        public static readonly Error CsrfValidationFailed = Error.Forbidden(
            "Identity.Auth.CsrfValidationFailed",
            "Request origin or client header validation failed.");
    }

    public static class Role
    {
        public static readonly Error InvalidScope = Error.Validation(
            "Identity.Role.InvalidScope",
            "Only platform-scoped roles can be assigned directly to a user.");

        public static readonly Error SystemRoleProtected = Error.Validation(
            "Identity.Role.SystemRoleProtected",
            "System roles cannot be deleted.");
    }
}

namespace Nosu.Modules.Identity.Presentation.Contracts;

public sealed record RegisterRequest(
    string DisplayName,
    string Email,
    string Password);

public sealed record RegisterResponse(
    Guid Id,
    string Email,
    string DisplayName);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record LoginUserResponse(
    Guid Id,
    string Email,
    string DisplayName);

public sealed record LoginResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset AccessTokenExpiresAt,
    LoginUserResponse User);

public sealed record RefreshResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset AccessTokenExpiresAt);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);

public sealed record ForgotPasswordRequest(
    string Email);

public sealed record ResetPasswordRequest(
    string Token,
    string NewPassword);

public sealed record CurrentUserResponse(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsEmailConfirmed,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);

public sealed record MenuItemResponse(
    string Code,
    string LabelKey,
    string? Route,
    string? Icon,
    string Placement,
    IReadOnlyList<MenuItemResponse> Children);
